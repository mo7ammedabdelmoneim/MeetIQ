using Dapper;
using MeetIQ.Application.Common.Results;
using MeetIQ.Application.Features.Notifications.Job.DTOs;
using MeetIQ.Application.Features.Tasks.DTOs;
using MeetIQ.Application.Features.Tasks.Queries.GetTasksQuery;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SqlKata.Execution;

namespace MeetIQ.Infrastructure.Persistence.Repositories
{
    public class TaskRepository : Repository<TaskItem>, ITaskRepository
    {
        public TaskRepository(ApplicationDbContext context, QueryFactory db) : base(context, db)
        {
        }

        internal static SqlKata.Query ApplyTaskViewerFilter(
            SqlKata.Query query,
            QueryFactory db,
            string userId,
            string taskAlias = "t")
        {
            query.Where($"{taskAlias}.IsDeleted", false);

            return query.Where(q => q
                // Standalone task (no meeting or meeting without series): creator or assignee
                .Where(st => st
                    .Where(c => c
                        .Where($"{taskAlias}.UserId", userId)
                        .OrWhere($"{taskAlias}.AssigneeId", userId))
                    .Where(nm => nm
                        .WhereNull($"{taskAlias}.MeetingId")
                        .OrWhereExists(
                            db.Query("Meetings as m")
                                .WhereRaw($"m.Id = {taskAlias}.MeetingId")
                                .WhereNull("m.SeriesId"))))
                // Series task
                .OrWhereExists(
                    db.Query("Meetings as m")
                        .Join("MeetingSeries as ms", "ms.Id", "m.SeriesId")
                        .Join("AspNetUsers as ownerU", "ownerU.Id", "ms.OwnerId")
                        .WhereRaw($"m.Id = {taskAlias}.MeetingId")
                        .WhereNotNull("m.SeriesId")
                        .Where(sr => sr
                            // (creator or assignee) AND activeMember
                            .Where(ca => ca
                                .Where(c => c
                                    .Where($"{taskAlias}.UserId", userId)
                                    .OrWhere($"{taskAlias}.AssigneeId", userId))
                                .WhereExists(
                                    db.Query("SeriesMembers as sm")
                                        .Join("AspNetUsers as u", "u.Id", "sm.UserId")
                                        .WhereRaw("sm.SeriesId = m.SeriesId")
                                        .Where("sm.UserId", userId)
                                        .Where("u.IsActive", true)))
                            // OR series owner (active)
                            .OrWhere(ow => ow
                                .Where("ms.OwnerId", userId)
                                .Where("ownerU.IsActive", true))
                            // OR pool task (AssigneeId IS NULL) AND activeMember
                            .OrWhere(pool => pool
                                .WhereNull($"{taskAlias}.AssigneeId")
                                .WhereExists(
                                    db.Query("SeriesMembers as sm")
                                        .Join("AspNetUsers as u", "u.Id", "sm.UserId")
                                        .WhereRaw("sm.SeriesId = m.SeriesId")
                                        .Where("sm.UserId", userId)
                                        .Where("u.IsActive", true)))
                            // OR Done exception: creator or assignee can view read-only
                            .OrWhere(done => done
                                .Where($"{taskAlias}.Status", (int)Domain.Enums.TaskStatus.Done)
                                .Where(c => c
                                    .Where($"{taskAlias}.UserId", userId)
                                    .OrWhere($"{taskAlias}.AssigneeId", userId))))));
        }

        internal static SqlKata.Query ApplyTaskDoerFilter(
            SqlKata.Query query,
            QueryFactory db,
            string userId,
            string taskAlias = "t")
        {
            ApplyTaskViewerFilter(query, db, userId, taskAlias);

            return query.Where(doer => doer
                .Where($"{taskAlias}.AssigneeId", userId)
                .OrWhere(standalone => standalone
                    .WhereNull($"{taskAlias}.AssigneeId")
                    .Where($"{taskAlias}.UserId", userId)
                    .Where(nm => nm
                        .WhereNull($"{taskAlias}.MeetingId")
                        .OrWhereExists(
                            db.Query("Meetings as m")
                                .WhereRaw($"m.Id = {taskAlias}.MeetingId")
                                .WhereNull("m.SeriesId")))));
        }

        public async Task<TaskDetailsDto?> GetByIdAsync(Guid id, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var query = db.Query("TaskItems as t")
                .LeftJoin("AspNetUsers as a", "a.Id", "t.AssigneeId")
                .LeftJoin("Meetings as m", "m.Id", "t.MeetingId")
                .Select(
                    "t.Id", "t.Title", "t.Description", "t.Priority",
                    "t.Status", "t.DueDate", "t.IsAutoGenerated",
                    "t.UserId", "t.MeetingId",
                    "t.AssigneeId",
                    "a.Email as AssigneeEmail",
                    "a.FullName as AssigneeName",
                    "m.Title as MeetingTitle",
                    "m.SeriesId"
                )
                .Where("t.Id", id);

            ApplyTaskViewerFilter(query, db, userId, "t");

            return await query.FirstOrDefaultAsync<TaskDetailsDto>();
        }

        public async Task<PagedResult<TaskListItemDto>> GetTasksAsync(GetTasksQuery query)
        {
            if (string.IsNullOrWhiteSpace(query.UserId))
            {
                return new PagedResult<TaskListItemDto>
                {
                    Items = new List<TaskListItemDto>(),
                    TotalCount = 0,
                    Page = query.Page,
                    PageSize = query.PageSize
                };
            }

            var baseQuery = db.Query("TaskItems as t");
            ApplyTaskViewerFilter(baseQuery, db, query.UserId, "t");

            // Filtering
            if (query.Status.HasValue)
                baseQuery.Where("t.Status", (int)query.Status);

            if (query.Priority.HasValue)
                baseQuery.Where("t.Priority", (int)query.Priority);

            if (!string.IsNullOrEmpty(query.Search))
                baseQuery.WhereLike("t.Title", $"%{query.Search}%");

            // Count
            var countQuery = baseQuery.Clone();
            var total = await countQuery.CountAsync<int>();

            // Pagination + Sorting + batch permission context
            var rows = await baseQuery
                .LeftJoin("AspNetUsers as a", "a.Id", "t.AssigneeId")
                .LeftJoin("Meetings as m", "m.Id", "t.MeetingId")
                .LeftJoin("MeetingSeries as ms", "ms.Id", "m.SeriesId")
                .LeftJoin("AspNetUsers as ownerU", "ownerU.Id", "ms.OwnerId")
                .LeftJoin("SeriesMembers as smCreator", j => j
                    .On("smCreator.SeriesId", "m.SeriesId")
                    .On("smCreator.UserId", "t.UserId"))
                .LeftJoin("AspNetUsers as uCreator", j => j
                    .On("uCreator.Id", "smCreator.UserId")
                    .Where("uCreator.IsActive", true))
                .LeftJoin("SeriesMembers as smAssignee", j => j
                    .On("smAssignee.SeriesId", "m.SeriesId")
                    .On("smAssignee.UserId", "t.AssigneeId"))
                .LeftJoin("AspNetUsers as uAssignee", j => j
                    .On("uAssignee.Id", "smAssignee.UserId")
                    .Where("uAssignee.IsActive", true))
                .LeftJoin("SeriesMembers as smReq", j => j
                    .On("smReq.SeriesId", "m.SeriesId")
                    .Where("smReq.UserId", query.UserId))
                .LeftJoin("AspNetUsers as uReq", j => j
                    .On("uReq.Id", "smReq.UserId")
                    .Where("uReq.IsActive", true))
                .OrderByDesc("t.CreatedAt")
                .ForPage(query.Page, query.PageSize)
                .Select(
                    "t.Id",
                    "t.Title",
                    "a.FullName as AssigneeName",
                    "t.Status",
                    "t.Priority",
                    "t.DueDate",
                    "t.IsAutoGenerated",
                    "t.UserId as CreatorId",
                    "t.AssigneeId",
                    "t.IsDeleted",
                    "m.SeriesId",
                    "ms.OwnerId as SeriesOwnerId"
                )
                .SelectRaw("CASE WHEN ownerU.IsActive = 1 THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS SeriesOwnerIsActive")
                .SelectRaw("CASE WHEN uCreator.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CreatorIsActiveMember")
                .SelectRaw("CASE WHEN uAssignee.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS AssigneeIsActiveMember")
                .SelectRaw("CASE WHEN uReq.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS RequesterIsActiveMember")
                .SelectRaw("CASE WHEN EXISTS (SELECT 1 FROM TaskReleaseRequests trr WHERE trr.TaskId = t.Id AND trr.Status = 0) THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasPendingReleaseRequest")
                .GetAsync<TaskListRow>();

            var items = rows.Select(r =>
            {
                var perms = TaskPermissionRules.Evaluate(new TaskPermissionContext(
                    RequesterId: query.UserId,
                    CreatorId: r.CreatorId,
                    AssigneeId: r.AssigneeId,
                    Status: r.Status,
                    IsDeleted: r.IsDeleted,
                    IsAutoGenerated: r.IsAutoGenerated,
                    SeriesId: r.SeriesId,
                    SeriesOwnerId: r.SeriesOwnerId,
                    SeriesOwnerIsActive: r.SeriesOwnerIsActive,
                    CreatorIsActiveMember: r.CreatorIsActiveMember,
                    AssigneeIsActiveMember: r.AssigneeIsActiveMember,
                    RequesterIsActiveMember: r.RequesterIsActiveMember,
                    HasPendingReleaseRequest: r.HasPendingReleaseRequest));

                return new TaskListItemDto
                {
                    Id = r.Id,
                    Title = r.Title,
                    AssigneeName = r.AssigneeName,
                    Status = r.Status,
                    Priority = r.Priority,
                    DueDate = r.DueDate,
                    IsAutoGenerated = r.IsAutoGenerated,
                    IsPoolTask = r.SeriesId.HasValue
                                 && string.IsNullOrEmpty(r.AssigneeId)
                                 && r.Status != Domain.Enums.TaskStatus.Done
                                 && !r.IsDeleted,
                    CanEdit = perms.CanEdit,
                    CanDelete = perms.CanDelete,
                    CanChangeStatus = perms.CanChangeStatus,
                    CanClaim = perms.CanClaim,
                    CanRelease = perms.CanRelease,
                    HasPendingReleaseRequest = r.HasPendingReleaseRequest,
                    IsReadOnly = perms.IsReadOnly
                };
            }).ToList();

            return new PagedResult<TaskListItemDto>
            {
                Items = items,
                TotalCount = total,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }

        public async Task<int> GetPendingTasksCount(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return 0;

            var query = db.Query("TaskItems as t")
                .Where("t.Status", (int)Domain.Enums.TaskStatus.ToDo);

            ApplyTaskDoerFilter(query, db, userId, "t");

            return await query.CountAsync<int>();
        }

        private sealed class TaskListRow
        {
            public Guid Id { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? AssigneeName { get; set; }
            public Domain.Enums.TaskStatus Status { get; set; }
            public TaskPriority Priority { get; set; }
            public DateTime? DueDate { get; set; }
            public bool IsAutoGenerated { get; set; }
            public string CreatorId { get; set; } = string.Empty;
            public string? AssigneeId { get; set; }
            public bool IsDeleted { get; set; }
            public Guid? SeriesId { get; set; }
            public string? SeriesOwnerId { get; set; }
            public bool SeriesOwnerIsActive { get; set; }
            public bool CreatorIsActiveMember { get; set; }
            public bool AssigneeIsActiveMember { get; set; }
            public bool RequesterIsActiveMember { get; set; }
            public bool HasPendingReleaseRequest { get; set; }
        }

        public async Task<bool> TryClaimAsync(Guid taskId, string userId, CancellationToken cancellationToken = default)
        {
            var affected = await context.TaskItems
                .Where(t => t.Id == taskId
                         && t.AssigneeId == null
                         && !t.IsDeleted
                         && t.Status != Domain.Enums.TaskStatus.Done)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.AssigneeId, userId),
                    cancellationToken);

            return affected == 1;
        }

        public async Task<List<string>> GetTaskAudienceUserIdsAsync(
            Guid taskId,
            bool includeSeriesMembers = false,
            CancellationToken cancellationToken = default)
        {
            var taskQuery = db.Query("TaskItems as t")
                .LeftJoin("Meetings as m", "m.Id", "t.MeetingId")
                .LeftJoin("MeetingSeries as ms", "ms.Id", "m.SeriesId")
                .Where("t.Id", taskId)
                .Select(
                    "t.UserId as CreatorId",
                    "t.AssigneeId",
                    "m.SeriesId",
                    "ms.OwnerId as SeriesOwnerId");

            var compiledTask = db.Compiler.Compile(taskQuery);
            var connection = context.Database.GetDbConnection();
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction();

            var row = await connection.QueryFirstOrDefaultAsync<TaskAudienceRow>(
                new CommandDefinition(
                    compiledTask.Sql,
                    compiledTask.NamedBindings,
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            if (row == null)
                return new List<string>();

            var audience = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(row.CreatorId))
                audience.Add(row.CreatorId);
            if (!string.IsNullOrWhiteSpace(row.AssigneeId))
                audience.Add(row.AssigneeId);
            if (row.SeriesId.HasValue && !string.IsNullOrWhiteSpace(row.SeriesOwnerId))
                audience.Add(row.SeriesOwnerId);

            if (row.SeriesId.HasValue && (includeSeriesMembers || string.IsNullOrEmpty(row.AssigneeId)))
            {
                var membersQuery = db.Query("SeriesMembers as sm")
                    .Join("AspNetUsers as u", "u.Id", "sm.UserId")
                    .Where("sm.SeriesId", row.SeriesId.Value)
                    .Where("u.IsActive", true)
                    .Select("sm.UserId");

                var compiledMembers = db.Compiler.Compile(membersQuery);
                var memberIds = await connection.QueryAsync<string>(
                    new CommandDefinition(
                        compiledMembers.Sql,
                        compiledMembers.NamedBindings,
                        transaction: transaction,
                        cancellationToken: cancellationToken));

                foreach (var memberId in memberIds)
                {
                    if (!string.IsNullOrWhiteSpace(memberId))
                        audience.Add(memberId);
                }
            }

            return audience.ToList();
        }

        private sealed class TaskAudienceRow
        {
            public string CreatorId { get; set; } = string.Empty;
            public string? AssigneeId { get; set; }
            public Guid? SeriesId { get; set; }
            public string? SeriesOwnerId { get; set; }
        }

        public async Task<List<TaskDueDto>> GetTasksDueBetweenAsync(DateTime from, DateTime to)
        {
            return (await db.Query("TaskItems as t")
                .LeftJoin("Meetings as m", "m.Id", "t.MeetingId")
                .Join("AspNetUsers as u", j => j
                    .WhereRaw("u.Id = COALESCE(t.AssigneeId, t.UserId)")
                    .Where("u.IsActive", true))
                .WhereBetween("t.DueDate", from, to)
                .WhereNotIn("t.Status", new[]
                {
                    (int)Domain.Enums.TaskStatus.Done,
                })
                .Where("t.IsDeleted", false)
                .Where(q => q
                    .WhereNotNull("t.AssigneeId")
                    .OrWhereNull("m.SeriesId"))
                .Select("t.Id", "t.Title", "t.DueDate")
                .SelectRaw("COALESCE(t.AssigneeId, t.UserId) as RecipientId")
                .GetAsync<TaskDueDto>()).ToList();
        }

        public async Task<List<TaskDueDto>> GetOverdueTasksAsync()
        {
            return (await db.Query("TaskItems as t")
                .LeftJoin("Meetings as m", "m.Id", "t.MeetingId")
                .Join("AspNetUsers as u", j => j
                    .WhereRaw("u.Id = COALESCE(t.AssigneeId, t.UserId)")
                    .Where("u.IsActive", true))
                .Where("t.DueDate", "<", DateTime.UtcNow)
                .WhereNotIn("t.Status", new[]
                {
                    (int)Domain.Enums.TaskStatus.Done,
                })
                .Where("t.IsDeleted", false)
                .Where(q => q
                    .WhereNotNull("t.AssigneeId")
                    .OrWhereNull("m.SeriesId"))
                .Select("t.Id", "t.Title", "t.DueDate")
                .SelectRaw("COALESCE(t.AssigneeId, t.UserId) as RecipientId")
                .GetAsync<TaskDueDto>()).ToList();
        }

        public async Task<bool> WasNotifiedRecentlyAsync(
            Guid taskId, string recipientId, NotificationType type, int withinHours)
        {
            var since = DateTime.UtcNow.AddHours(-withinHours);

            var count = await db.Query("Notifications")
                .Where("ReferenceId", taskId)
                .Where("UserId", recipientId)
                .Where("Type", (int)type)
                .Where("CreatedAt", ">", since)
                .Where("IsDeleted", false)
                .CountAsync<int>();

            return count > 0;
        }

        public Task<TaskReleaseRequest?> GetPendingReleaseRequestByTaskIdAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
        {
            return context.TaskReleaseRequests
                .Include(r => r.RequestedBy)
                .FirstOrDefaultAsync(
                    r => r.TaskId == taskId && r.Status == TaskReleaseRequestStatus.Pending,
                    cancellationToken);
        }

        public Task<TaskReleaseRequest?> GetReleaseRequestByIdAsync(
            Guid requestId,
            CancellationToken cancellationToken = default)
        {
            return context.TaskReleaseRequests
                .Include(r => r.RequestedBy)
                .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);
        }

        public async Task AddReleaseRequestAsync(
            TaskReleaseRequest request,
            CancellationToken cancellationToken = default)
        {
            await context.TaskReleaseRequests.AddAsync(request, cancellationToken);
        }

        public void UpdateReleaseRequest(TaskReleaseRequest request)
        {
            context.TaskReleaseRequests.Update(request);
        }

        public async Task CancelPendingReleaseRequestsAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
        {
            var pending = await context.TaskReleaseRequests
                .Where(r => r.TaskId == taskId && r.Status == TaskReleaseRequestStatus.Pending)
                .ToListAsync(cancellationToken);

            if (pending.Count == 0)
                return;

            var now = DateTime.UtcNow;
            foreach (var req in pending)
            {
                req.Status = TaskReleaseRequestStatus.Cancelled;
                req.RespondedAt = now;
            }
        }

        public async Task CancelPendingReleaseRequestsForSeriesAsync(
            Guid seriesId,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            await context.TaskReleaseRequests
                .Where(r => r.Status == TaskReleaseRequestStatus.Pending
                    && r.Task.Meeting != null
                    && r.Task.Meeting.SeriesId == seriesId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(r => r.Status, TaskReleaseRequestStatus.Cancelled)
                        .SetProperty(r => r.RespondedAt, now),
                    cancellationToken);
        }
    }
}