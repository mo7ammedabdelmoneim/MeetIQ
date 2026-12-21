using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Infrastructure.Persistence.Repositories;
using SqlKata.Execution;

namespace MeetIQ.Infrastructure.Services
{
    public class TaskPermissionService : ITaskPermissionService
    {
        private readonly QueryFactory db;

        public TaskPermissionService(QueryFactory db)
        {
            this.db = db;
        }

        public async Task<bool> CanViewAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is not null && TaskPermissionRules.CanView(ctx);
        }

        public async Task<bool> CanEditAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is not null && TaskPermissionRules.CanEdit(ctx);
        }

        public async Task<bool> CanDeleteAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is not null && TaskPermissionRules.CanDelete(ctx);
        }

        public async Task<bool> CanChangeStatusAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is not null && TaskPermissionRules.CanChangeStatus(ctx);
        }

        public async Task<bool> CanReleaseAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is not null && TaskPermissionRules.CanRelease(ctx);
        }

        public async Task<bool> CanClaimAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is not null && TaskPermissionRules.CanClaim(ctx);
        }

        public async Task<TaskPermissions?> GetPermissionsAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
        {
            var ctx = await LoadContextAsync(requesterId, taskId, cancellationToken);
            return ctx is null ? null : TaskPermissionRules.Evaluate(ctx);
        }

        public Task<TaskPermissionContext?> GetContextAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default)
            => LoadContextAsync(requesterId, taskId, cancellationToken);

        public async Task<bool> CanAssignToAsync(
            string requesterId,
            Guid? meetingId,
            string? assigneeId,
            CancellationToken cancellationToken = default)
        {
            var (allowed, _) = await CheckAssignToAsync(requesterId, meetingId, assigneeId, cancellationToken);
            return allowed;
        }

        public async Task<(bool Allowed, string? DenialReason)> CheckAssignToAsync(
            string requesterId,
            Guid? meetingId,
            string? assigneeId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(requesterId))
                return (false, "You cannot create tasks for this meeting.");

            if (!meetingId.HasValue)
            {
                var isActiveUser = !string.IsNullOrWhiteSpace(assigneeId)
                    && await db.Query("AspNetUsers")
                        .Where("Id", assigneeId)
                        .Where("IsActive", true)
                        .CountAsync<int>(cancellationToken: cancellationToken) > 0;

                return TaskPermissionRules.CheckAssignTo(new TaskAssignmentPermissionContext(
                    RequesterId: requesterId,
                    MeetingId: null,
                    CanRequesterViewMeeting: false,
                    SeriesId: null,
                    RequesterIsActiveMember: false,
                    AssigneeId: assigneeId,
                    AssigneeIsActiveUser: isActiveUser,
                    AssigneeIsActiveMember: false));
            }

            var targetAssigneeId = assigneeId ?? string.Empty;

            var query = db.Query("Meetings as m")
                .Where("m.Id", meetingId.Value);

            MeetingRepository.ApplyMeetingViewerFilter(query, db, requesterId, meetingAlias: "m");

            var row = await query
                .LeftJoin("SeriesMembers as smReq", j => j
                    .On("smReq.SeriesId", "m.SeriesId")
                    .Where("smReq.UserId", requesterId))
                .LeftJoin("AspNetUsers as uReq", j => j
                    .On("uReq.Id", "smReq.UserId")
                    .Where("uReq.IsActive", true))
                .LeftJoin("AspNetUsers as uAss", j => j
                    .Where("uAss.Id", targetAssigneeId)
                    .Where("uAss.IsActive", true))
                .LeftJoin("SeriesMembers as smAss", j => j
                    .On("smAss.SeriesId", "m.SeriesId")
                    .Where("smAss.UserId", targetAssigneeId))
                .LeftJoin("AspNetUsers as uAssMember", j => j
                    .On("uAssMember.Id", "smAss.UserId")
                    .Where("uAssMember.IsActive", true))
                .Select("m.SeriesId")
                .SelectRaw("CASE WHEN uReq.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS RequesterIsActiveMember")
                .SelectRaw("CASE WHEN uAss.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS AssigneeIsActiveUser")
                .SelectRaw("CASE WHEN uAssMember.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS AssigneeIsActiveMember")
                .FirstOrDefaultAsync<AssignRow>(cancellationToken: cancellationToken);

            if (row is null)
                return (false, "You cannot create tasks for this meeting.");

            return TaskPermissionRules.CheckAssignTo(new TaskAssignmentPermissionContext(
                RequesterId: requesterId,
                MeetingId: meetingId,
                CanRequesterViewMeeting: true,
                SeriesId: row.SeriesId,
                RequesterIsActiveMember: row.RequesterIsActiveMember,
                AssigneeId: assigneeId,
                AssigneeIsActiveUser: row.AssigneeIsActiveUser,
                AssigneeIsActiveMember: row.AssigneeIsActiveMember));
        }

        private async Task<TaskPermissionContext?> LoadContextAsync(
            string requesterId,
            Guid taskId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(requesterId))
                return null;

            var row = await db.Query("TaskItems as t")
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
                    .Where("smReq.UserId", requesterId))
                .LeftJoin("AspNetUsers as uReq", j => j
                    .On("uReq.Id", "smReq.UserId")
                    .Where("uReq.IsActive", true))
                .Where("t.Id", taskId)
                .Select(
                    "t.UserId as CreatorId",
                    "t.AssigneeId",
                    "t.Status",
                    "t.IsDeleted",
                    "t.IsAutoGenerated",
                    "m.SeriesId",
                    "ms.OwnerId as SeriesOwnerId")
                .SelectRaw("CASE WHEN ownerU.IsActive = 1 THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS SeriesOwnerIsActive")
                .SelectRaw("CASE WHEN uCreator.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CreatorIsActiveMember")
                .SelectRaw("CASE WHEN uAssignee.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS AssigneeIsActiveMember")
                .SelectRaw("CASE WHEN uReq.Id IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS RequesterIsActiveMember")
                .FirstOrDefaultAsync<TaskRow>(cancellationToken: cancellationToken);

            if (row is null)
                return null;

            return new TaskPermissionContext(
                RequesterId: requesterId,
                CreatorId: row.CreatorId,
                AssigneeId: row.AssigneeId,
                Status: (Domain.Enums.TaskStatus)row.Status,
                IsDeleted: row.IsDeleted,
                IsAutoGenerated: row.IsAutoGenerated,
                SeriesId: row.SeriesId,
                SeriesOwnerId: row.SeriesOwnerId,
                SeriesOwnerIsActive: row.SeriesOwnerIsActive,
                CreatorIsActiveMember: row.CreatorIsActiveMember,
                AssigneeIsActiveMember: row.AssigneeIsActiveMember,
                RequesterIsActiveMember: row.RequesterIsActiveMember);
        }

        private sealed class TaskRow
        {
            public string CreatorId { get; set; } = string.Empty;
            public string? AssigneeId { get; set; }
            public int Status { get; set; }
            public bool IsDeleted { get; set; }
            public bool IsAutoGenerated { get; set; }
            public Guid? SeriesId { get; set; }
            public string? SeriesOwnerId { get; set; }
            public bool SeriesOwnerIsActive { get; set; }
            public bool CreatorIsActiveMember { get; set; }
            public bool AssigneeIsActiveMember { get; set; }
            public bool RequesterIsActiveMember { get; set; }
        }

        private sealed class AssignRow
        {
            public Guid? SeriesId { get; set; }
            public bool RequesterIsActiveMember { get; set; }
            public bool AssigneeIsActiveUser { get; set; }
            public bool AssigneeIsActiveMember { get; set; }
        }
    }
}
