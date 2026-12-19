using Dapper;
using MeetIQ.Application.Features.Dashboard.DTOs;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Domain.Enums;
using SqlKata.Execution;

namespace MeetIQ.Infrastructure.Persistence.Repositories
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly QueryFactory db;

        public DashboardRepository(QueryFactory db)
        {
            this.db = db;
        }

        public async Task<DashboardStatsDto> GetStatsAsync(string userId)
        {
            var now = DateTime.UtcNow;

            var totalMeetings = await db.Query("Meetings")
                .Where("HostId", userId)
                .CountAsync<int>();

            var upcomingCount = await db.Query("Meetings as m")
                .Where(q => q
                    .Where("m.HostId", userId)
                    .OrWhereExists(
                        db.Query("MeetingParticipants")
                            .WhereRaw("MeetingId = m.Id")
                            .Where("UserId", userId))
                    .OrWhereExists(
                        db.Query("MeetingInvitations")
                            .WhereRaw("MeetingId = m.Id")
                            .Where("InvitedUserId", userId)
                            .Where("Status", (int)InvitationStatus.Accepted))
                    .OrWhere(sq => sq
                        .WhereNotNull("m.SeriesId")
                        .WhereExists(
                            db.Query("SeriesMembers as sm")
                                .Join("AspNetUsers as su", "su.Id", "sm.UserId")
                                .WhereRaw("sm.SeriesId = m.SeriesId")
                                .Where("sm.UserId", userId)
                                .Where("su.IsActive", true))))
                .Where("m.Status", (int)MeetingStatus.Scheduled)
                .Where("m.ScheduledAt", ">", now)
                .CountAsync<int>();

            // owned OR assigned
            var pendingTasks = await db.Query("TaskItems")
                .Where("IsDeleted", false)
                .Where("Status", 0) // ToDo
                .Where(q => q
                    .Where("UserId", userId)
                    .OrWhere("AssigneeId", userId))
                .CountAsync<int>();

            var totalNotes = await db.Query("Notes")
                .Where("AuthorId", userId)
                .Where("IsDeleted", false)
                .CountAsync<int>();

            // only transcripts that have audio but not yet processed
            var unprocessedTranscripts = await db.Query("MeetingTranscripts as t")
                .Join("Meetings as m", "m.Id", "t.MeetingId")
                .Where("m.HostId", userId)
                .Where("t.Status", 0) // TranscriptStatus.PendingTranscription
                .CountAsync<int>();

            return new DashboardStatsDto
            {
                TotalMeetingsHosted = totalMeetings,
                UpcomingMeetingsCount = upcomingCount,
                PendingTasksCount = pendingTasks,
                TotalNotesCount = totalNotes,
                UnprocessedTranscriptsCount = unprocessedTranscripts
            };
        }

        public async Task<List<UpcomingMeetingDto>> GetUpcomingMeetingsAsync(string userId, int count = 5)
        {
            var now = DateTime.UtcNow;

            var sql = """
                SELECT
                    m.Id,
                    m.Title,
                    m.ScheduledAt,
                    m.Status,
                    m.JitsiRoomId,
                    (SELECT COUNT(*) FROM MeetingParticipants WHERE MeetingId = m.Id) AS ParticipantsCount,
                    CASE WHEN m.HostId = @UserId THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsHost
                FROM Meetings m
                WHERE (
                    m.HostId = @UserId
                    OR EXISTS (SELECT 1 FROM MeetingParticipants mp WHERE mp.MeetingId = m.Id AND mp.UserId = @UserId)
                    OR EXISTS (SELECT 1 FROM MeetingInvitations mi WHERE mi.MeetingId = m.Id AND mi.InvitedUserId = @UserId AND mi.Status = @AcceptedStatus)
                    OR (
                        m.SeriesId IS NOT NULL
                        AND EXISTS (
                            SELECT 1
                            FROM SeriesMembers sm
                            INNER JOIN AspNetUsers su ON su.Id = sm.UserId
                            WHERE sm.SeriesId = m.SeriesId
                              AND sm.UserId = @UserId
                              AND su.IsActive = 1
                        )
                    )
                )
                  AND m.Status = @ScheduledStatus
                  AND m.ScheduledAt > @Now
                ORDER BY m.ScheduledAt
                OFFSET 0 ROWS FETCH NEXT @Count ROWS ONLY
                """;

            var connection = db.Connection;

            var items = await connection.QueryAsync<UpcomingMeetingDto>(sql, new
            {
                UserId = userId,
                AcceptedStatus = (int)InvitationStatus.Accepted,
                ScheduledStatus = (int)MeetingStatus.Scheduled,
                Now = now,
                Count = count
            });

            return items.ToList();
        }

        public async Task<List<RecentTaskDto>> GetRecentTasksAsync(string userId, int count = 5)
        {
            var items = await db.Query("TaskItems as t")
                .Select(
                    "t.Id",
                    "t.Title",
                    "t.Priority",
                    "t.Status",
                    "t.DueDate",
                    "t.IsAutoGenerated",
                    "m.Title as MeetingTitle"
                )
                .LeftJoin("Meetings as m", "m.Id", "t.MeetingId")
                .Where("t.IsDeleted", false)
                .Where(q => q
                    .Where("t.UserId", userId)
                    .OrWhere("t.AssigneeId", userId))
                .OrderByDesc("t.CreatedAt")
                .Limit(count)
                .GetAsync<RecentTaskDto>();

            return items.ToList();
        }

        public async Task<List<RecentNoteDto>> GetRecentNotesAsync(string userId, int count = 5)
        {
            var items = await db.Query("Notes as n")
                .Select(
                    "n.Id",
                    "n.Title",
                    "n.Content",
                    "n.IsAutoGenerated",
                    "n.CreatedAt",
                    "m.Title as MeetingTitle"
                )
                .LeftJoin("Meetings as m", "m.Id", "n.MeetingId")
                .Where("n.AuthorId", userId)
                .Where("n.IsDeleted", false)
                .OrderByDesc("n.CreatedAt")
                .Limit(count)
                .GetAsync<RecentNoteDto>();

            return items.ToList();
        }
    }
}