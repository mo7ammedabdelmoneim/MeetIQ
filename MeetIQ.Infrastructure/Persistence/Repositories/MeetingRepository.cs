using Dapper;
using MeetIQ.Application.Common.Results;
using MeetIQ.Application.Features.Meetings.DTOs;
using MeetIQ.Application.Features.Meetings.Queries.GetMeetingsQuery;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;
using MeetIQ.Infrastructure.Persistence.Repositories;
using MeetIQ.Infrastructure.Persistence;
using SqlKata.Execution;
using Microsoft.EntityFrameworkCore;
using MeetIQ.Application.Features.Notifications.Job.DTOs;

namespace MeetIQ.Infrastructure.Persistence.Repositories
{
    public class MeetingRepository : Repository<Meeting>, IMeetingRepository
    {
        public MeetingRepository(ApplicationDbContext context, QueryFactory db)
            : base(context, db)
        {
        }

        public async Task<MeetingDetailsDto?> GetByIdAsync(Guid id)
        {
            var meeting = await db.Query("Meetings as m")
                .Join("AspNetUsers as u", "u.Id", "m.HostId")
                .LeftJoin("MeetingTranscripts as tr", "tr.MeetingId", "m.Id")
                .LeftJoin("MeetingSummaries as sm", "sm.MeetingId", "m.Id")
                .Select(
                    "m.Id", "m.Title", "m.JitsiRoomId", "m.ScheduledAt",
                    "m.StartedAt", "m.EndedAt", "m.Status", "m.CreatedAt",
                    "m.HostId",
                    "u.FullName as HostName",
                    "u.Email as HostEmail",
                    "u.AvatarUrl as HostAvatarUrl",
                    "tr.Id as TranscriptId",
                    "tr.Status as TranscriptStatus",
                    "tr.AudioFilePath as AudioFilePath",
                    "sm.Id as SummaryId"
                )
                .SelectRaw("CASE WHEN tr.Id IS NOT NULL THEN 1 ELSE 0 END as HasTranscript")
                .SelectRaw($"CASE WHEN tr.Status = {(int)TranscriptStatus.Failed} AND tr.Text IS NOT NULL AND tr.Text = N'' THEN 1 ELSE 0 END as IsNoSpeech")
                .SelectRaw("CASE WHEN sm.Id IS NOT NULL THEN 1 ELSE 0 END as HasSummary")
                .SelectRaw("CASE WHEN tr.AudioFilePath IS NOT NULL THEN 1 ELSE 0 END as HasRecording")
                .Where("m.Id", id)
                .FirstOrDefaultAsync<MeetingDetailsDto>();

            if (meeting == null) return null;

            // Participants
            meeting.Participants = (await db.Query("MeetingParticipants as mp")
                .Join("AspNetUsers as u", "u.Id", "mp.UserId")
                .Select(
                    "mp.Id", "mp.UserId", "mp.JoinedAt", "mp.LeftAt",
                    "u.FullName", "u.Email", "u.AvatarUrl"
                )
                .Where("mp.MeetingId", id)
                .OrderBy("mp.JoinedAt")
                .GetAsync<MeetingParticipantDto>())
                .ToList();

            meeting.ParticipantsCount = meeting.Participants.Count;

            meeting.Invitations = (await db.Query("MeetingInvitations as mi")
                .Join("AspNetUsers as u", "u.Id", "mi.InvitedUserId")
                .Join("AspNetUsers as ib", "ib.Id", "mi.InvitedByUserId")
                .Select(
                    "mi.Id", "mi.MeetingId", "mi.InvitedUserId",
                    "mi.Status", "mi.InvitedAt", "mi.RespondedAt",
                    "u.FullName as InvitedUserName",
                    "u.Email as InvitedUserEmail",
                    "u.AvatarUrl as InvitedUserAvatarUrl",
                    "ib.FullName as InvitedByName"
                )
                .Where("mi.MeetingId", id)
                .OrderBy("mi.InvitedAt")
                .GetAsync<MeetingInvitationDto>())
                .ToList();

            return meeting;
        }

        internal static SqlKata.Query ApplyMeetingViewerFilter(
            SqlKata.Query query,
            QueryFactory db,
            string userId,
            bool includePendingInvitation = false,
            string meetingAlias = "m")
        {
            return query.Where(q =>
            {
                q.Where($"{meetingAlias}.HostId", userId)
                 .OrWhereExists(
                     db.Query("MeetingParticipants")
                         .WhereRaw($"MeetingId = {meetingAlias}.Id")
                         .Where("UserId", userId))
                 .OrWhereExists(inv =>
                 {
                     inv.From("MeetingInvitations")
                        .WhereRaw($"MeetingId = {meetingAlias}.Id")
                        .Where("InvitedUserId", userId);

                     if (includePendingInvitation)
                         inv.WhereIn("Status", new[] { (int)InvitationStatus.Accepted, (int)InvitationStatus.Pending });
                     else
                         inv.Where("Status", (int)InvitationStatus.Accepted);

                     return inv;
                 })
                 .OrWhere(sq => sq
                     .WhereNotNull($"{meetingAlias}.SeriesId")
                     .WhereExists(
                         db.Query("SeriesMembers as sm")
                             .Join("AspNetUsers as su", "su.Id", "sm.UserId")
                             .WhereRaw($"sm.SeriesId = {meetingAlias}.SeriesId")
                             .Where("sm.UserId", userId)
                             .Where("su.IsActive", true)));

                return q;
            });
        }

        public async Task<bool> CanUserViewMeetingAsync(
            Guid meetingId,
            string userId,
            bool includePendingInvitation = false,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            var query = db.Query("Meetings as m")
                .Where("m.Id", meetingId);

            ApplyMeetingViewerFilter(query, db, userId, includePendingInvitation);

            var count = await query.CountAsync<int>();
            return count > 0;
        }

        public async Task<bool> CanUserViewTranscriptAsync(
            Guid meetingId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            var count = await db.Query("Meetings")
                .Where("Id", meetingId)
                .Where("HostId", userId)
                .CountAsync<int>();

            return count > 0;
        }

        public async Task<PagedResult<MeetingListItemDto>> GetMeetingsAsync(GetMeetingsQuery query)
        {
            var baseQuery = db.Query("Meetings as m")
                .Join("AspNetUsers as u", "u.Id", "m.HostId")
                .LeftJoin("MeetingTranscripts as tr", "tr.MeetingId", "m.Id")
                .LeftJoin("MeetingSummaries as sm", "sm.MeetingId", "m.Id");

            ApplyMeetingViewerFilter(baseQuery, db, query.UserId);

            if (query.Status.HasValue)
                baseQuery.Where("m.Status", (int)query.Status);

            if (!string.IsNullOrEmpty(query.Search))
                baseQuery.WhereLike("m.Title", $"%{query.Search}%");

            if (query.From.HasValue)
                baseQuery.Where("m.ScheduledAt", ">=", query.From.Value);

            if (query.To.HasValue)
                baseQuery.Where("m.ScheduledAt", "<=", query.To.Value);

            var countQuery = baseQuery.Clone();
            var total = await countQuery.CountAsync<int>();

            var items = await baseQuery
                .OrderByDesc("m.ScheduledAt")
                .ForPage(query.Page, query.PageSize)
                .Select(
                    "m.Id", "m.Title", "m.JitsiRoomId", "m.ScheduledAt",
                    "m.StartedAt", "m.EndedAt", "m.Status",
                    "m.HostId", "u.FullName as HostName"
                )
                .SelectRaw("CASE WHEN tr.Id IS NOT NULL THEN 1 ELSE 0 END as HasTranscript")
                .SelectRaw("CASE WHEN sm.Id IS NOT NULL THEN 1 ELSE 0 END as HasSummary")
                .SelectRaw("CASE WHEN tr.AudioFilePath IS NOT NULL THEN 1 ELSE 0 END as HasRecording")
                .SelectRaw("(SELECT COUNT(*) FROM MeetingParticipants WHERE MeetingId = m.Id) as ParticipantsCount")
                .GetAsync<MeetingListItemDto>();

            return new PagedResult<MeetingListItemDto>
            {
                Items = items.ToList(),
                TotalCount = total,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }

        public async Task<IReadOnlyList<CalendarMeetingDto>> GetCalendarMeetingsAsync(
            string userId,
            DateTime rangeStartUtc,
            DateTime rangeEndUtc,
            int blockDurationMinutes,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return Array.Empty<CalendarMeetingDto>();

            var query = db.Query("Meetings as m")
                .LeftJoin("MeetingSeries as ms", "ms.Id", "m.SeriesId");

            ApplyMeetingViewerFilter(query, db, userId);

            var items = await query
                .WhereIn("m.Status", new[] { (int)MeetingStatus.Scheduled, (int)MeetingStatus.InProgress })
                .Where("m.ScheduledAt", "<", rangeEndUtc)
                .Where("m.ScheduledAt", ">", rangeStartUtc.AddMinutes(-blockDurationMinutes))
                .OrderBy("m.ScheduledAt")
                .Select(
                    "m.Id",
                    "m.Title",
                    "m.ScheduledAt",
                    "m.Status",
                    "m.SeriesId",
                    "ms.Name as SeriesName",
                    "m.HostId")
                .GetAsync<CalendarMeetingDto>(cancellationToken: cancellationToken);

            return items.ToList().AsReadOnly();
        }

        public async Task<List<MeetingSelectDto>> GetUserMeetingSelectListAsync(string userId)
        {
            var query = db.Query("Meetings as m");
            ApplyMeetingViewerFilter(query, db, userId);

            var items = await query
                .WhereIn("m.Status", new[] { (int)MeetingStatus.Scheduled, (int)MeetingStatus.InProgress })
                .OrderByDesc("m.ScheduledAt")
                .Select("m.Id", "m.Title")
                .GetAsync<MeetingSelectDto>();

            return items.ToList();
        }

        public async Task<MeetingParticipant?> GetParticipantAsync(Guid meetingId, string userId)
        {
            return await context.Set<MeetingParticipant>()
                .FirstOrDefaultAsync(x => x.MeetingId == meetingId && x.UserId == userId);
        }

        public async Task AddParticipantAsync(MeetingParticipant participant)
        {
            await context.Set<MeetingParticipant>().AddAsync(participant);
        }

        public void UpdateParticipant(MeetingParticipant participant)
        {
            context.Set<MeetingParticipant>().Update(participant);
        }

        public async Task MarkAllParticipantsLeftAsync(Guid meetingId, DateTime leftAt)
        {
            await context.Set<MeetingParticipant>()
                .Where(p => p.MeetingId == meetingId && p.LeftAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.LeftAt, leftAt));
        }

        public async Task<List<MeetingStartingDto>> GetMeetingsStartingBetweenAsync(DateTime from, DateTime to)
        {
            var meetings = (await db.Query("Meetings as m")
                .WhereBetween("m.ScheduledAt", from, to)
                .Where("m.Status", (int)MeetingStatus.Scheduled)
                .Select("m.Id", "m.Title", "m.HostId", "m.ScheduledAt")
                .GetAsync<MeetingStartingDto>()).ToList();

            if (!meetings.Any()) return meetings;

            var meetingIds = meetings.Select(m => m.Id).ToList();

            var participants = (await db.Query("MeetingParticipants")
                .WhereIn("MeetingId", meetingIds)
                .Select("MeetingId", "UserId")
                .GetAsync()).ToList();

            var invitees = (await db.Query("MeetingInvitations")
                .WhereIn("MeetingId", meetingIds)
                .WhereNot("Status", (int)InvitationStatus.Declined)
                .Select("MeetingId", "InvitedUserId")
                .GetAsync()).ToList();

            foreach (var meeting in meetings)
            {
                meeting.ParticipantIds = participants
                    .Where(p => (Guid)p.MeetingId == meeting.Id)
                    .Select(p => (string)p.UserId)
                    .Concat(invitees
                        .Where(i => (Guid)i.MeetingId == meeting.Id)
                        .Select(i => (string)i.InvitedUserId))
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Distinct()
                    .ToList();
            }

            return meetings;
        }

        public async Task<bool> WasNotifiedRecentlyAsync(
            Guid meetingId, NotificationType type, int withinHours)
        {
            var since = DateTime.UtcNow.AddHours(-withinHours);

            var count = await db.Query("Notifications")
                .Where("ReferenceId", meetingId)
                .Where("Type", (int)type)
                .Where("CreatedAt", ">", since)
                .CountAsync<int>();

            return count > 0;
        }

        public async Task<MeetingInvitation?> GetInvitationAsync(Guid meetingId, string userId)
        {
            return await context.Set<MeetingInvitation>()
                .FirstOrDefaultAsync(x => x.MeetingId == meetingId && x.InvitedUserId == userId);
        }

        public async Task<MeetingInvitation?> GetInvitationByIdAsync(Guid invitationId)
        {
            return await context.Set<MeetingInvitation>()
                .FirstOrDefaultAsync(x => x.Id == invitationId);
        }

        public async Task<List<MeetingInvitationDto>> GetUserPendingInvitationsAsync(string userId)
        {
            var items = await db.Query("MeetingInvitations as mi")
                .Join("Meetings as m", "m.Id", "mi.MeetingId")
                .Join("AspNetUsers as ib", "ib.Id", "mi.InvitedByUserId")
                .Select(
                    "mi.Id", "mi.MeetingId", "mi.InvitedUserId",
                    "mi.Status", "mi.InvitedAt", "mi.RespondedAt",
                    "m.Title as MeetingTitle",
                    "m.ScheduledAt as MeetingScheduledAt",
                    "ib.FullName as InvitedByName"
                )
                .Where("mi.InvitedUserId", userId)
                .Where("mi.Status", (int)Domain.Enums.InvitationStatus.Pending)
                .OrderByDesc("mi.InvitedAt")
                .GetAsync<MeetingInvitationDto>();

            return items.ToList();
        }

        public async Task AddInvitationAsync(MeetingInvitation invitation)
        {
            await context.Set<MeetingInvitation>().AddAsync(invitation);
        }

        public void UpdateInvitation(MeetingInvitation invitation)
        {
            context.Set<MeetingInvitation>().Update(invitation);
        }

        public void DeleteInvitation(MeetingInvitation invitation)
        {
            context.Set<MeetingInvitation>().Remove(invitation);
        }

        public async Task<List<string>> GetInvitedUserIdsAsync(Guid meetingId)
        {
            var items = await db.Query("MeetingInvitations")
                .Where("MeetingId", meetingId)
                .Select("InvitedUserId")
                .GetAsync<string>();

            return items.ToList();
        }

        public async Task<List<string>> GetNotificationRecipientIdsAsync(Guid meetingId)
        {
            var invitedUserIds = await db.Query("MeetingInvitations")
                .Where("MeetingId", meetingId)
                .WhereNot("Status", (int)InvitationStatus.Declined)
                .Select("InvitedUserId")
                .GetAsync<string>();

            var participantUserIds = await db.Query("MeetingParticipants")
                .Where("MeetingId", meetingId)
                .Select("UserId")
                .GetAsync<string>();

            return invitedUserIds
                .Concat(participantUserIds)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
        }

        public async Task<List<string>> GetMeetingViewerUserIdsAsync(
            Guid meetingId,
            CancellationToken cancellationToken = default)
        {
            const string sql = """
                SELECT m.HostId AS UserId
                FROM Meetings m
                WHERE m.Id = @MeetingId AND m.HostId IS NOT NULL

                UNION

                SELECT mp.UserId
                FROM MeetingParticipants mp
                WHERE mp.MeetingId = @MeetingId AND mp.UserId IS NOT NULL

                UNION

                SELECT mi.InvitedUserId AS UserId
                FROM MeetingInvitations mi
                WHERE mi.MeetingId = @MeetingId
                  AND mi.Status = @AcceptedStatus
                  AND mi.InvitedUserId IS NOT NULL

                UNION

                SELECT sm.UserId
                FROM Meetings m
                INNER JOIN SeriesMembers sm ON sm.SeriesId = m.SeriesId
                INNER JOIN AspNetUsers u ON u.Id = sm.UserId
                WHERE m.Id = @MeetingId
                  AND m.SeriesId IS NOT NULL
                  AND u.IsActive = 1
                  AND sm.UserId IS NOT NULL
                """;

            var ids = await db.Connection.QueryAsync<string>(
                new CommandDefinition(
                    sql,
                    new { MeetingId = meetingId, AcceptedStatus = (int)InvitationStatus.Accepted },
                    cancellationToken: cancellationToken));

            return ids
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
        }

        public async Task<List<UserSearchResultDto>> SearchUsersToInviteAsync(
            string term, Guid meetingId, string hostId, int limit)
        {
            var alreadyInvited = await db.Query("MeetingInvitations")
                .Where("MeetingId", meetingId)
                .Select("InvitedUserId")
                .GetAsync<string>();

            var excludedIds = alreadyInvited.Append(hostId).ToList();

            var query = db.Query("AspNetUsers")
                .Where("IsActive", true)
                .Where(q => q
                    .WhereLike("FullName", $"%{term}%")
                    .OrWhereLike("Email", $"%{term}%")
                );

            foreach (var id in excludedIds)
                query.WhereNot("Id", id);

            var items = await query
                .Select("Id", "FullName", "Email", "AvatarUrl")
                .Limit(limit)
                .GetAsync<UserSearchResultDto>();

            return items.ToList();
        }

        public Task<Meeting?> GetMeetingWithTranscription(Guid meetingId, CancellationToken ct)
        {
            return context.Meetings.Include(m => m.Transcript)
                    .FirstOrDefaultAsync(m => m.Id == meetingId, ct);
        }

        private IQueryable<Meeting> IdleInProgressMeetingsQuery(DateTime cutoffUtc)
        {
            return context.Meetings
                .Where(m => m.Status == MeetingStatus.InProgress)
                .Where(m => !m.Participants.Any(p => p.LeftAt == null))
                .Where(m => (m.Participants.Max(p => p.LeftAt) ?? m.StartedAt ?? m.CreatedAt) < cutoffUtc);
        }

        public async Task<List<(Guid Id, string HostId)>> GetIdleInProgressMeetingsAsync(
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default)
        {
            var rows = await IdleInProgressMeetingsQuery(cutoffUtc)
                .AsNoTracking()
                .Select(m => new { m.Id, m.HostId })
                .ToListAsync(cancellationToken);

            return rows.Select(r => (r.Id, r.HostId)).ToList();
        }

        public Task<bool> IsMeetingIdleForAutoEndAsync(
            Guid meetingId,
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default)
        {
            return IdleInProgressMeetingsQuery(cutoffUtc)
                .AnyAsync(m => m.Id == meetingId, cancellationToken);
        }

        public async Task<List<(Guid Id, string HostId)>> GetMissedScheduledMeetingsAsync(
            DateTime cutoffUtc,
            CancellationToken cancellationToken = default)
        {
            var rows = await context.Meetings
                .AsNoTracking()
                .Where(m => m.Status == MeetingStatus.Scheduled && m.ScheduledAt < cutoffUtc)
                .Select(m => new { m.Id, m.HostId })
                .ToListAsync(cancellationToken);

            return rows.Select(r => (r.Id, r.HostId)).ToList();
        }
    }
}