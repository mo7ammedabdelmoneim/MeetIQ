using MeetIQ.Application.Features.Series.DTOs;
using MeetIQ.Application.Features.Tasks.Queries.GetAssigneeOptionsQuery;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using SqlKata.Execution;

namespace MeetIQ.Infrastructure.Persistence.Repositories
{
    public class SeriesRepository : Repository<MeetingSeries>, ISeriesRepository
    {
        public SeriesRepository(ApplicationDbContext context, QueryFactory db)
            : base(context, db)
        {
        }

        public async Task AddMemberAsync(SeriesMember member)
            => await context.SeriesMembers.AddAsync(member);

        public async Task<SeriesMember?> GetMemberAsync(Guid seriesId, string userId)
            => await context.SeriesMembers
                .FirstOrDefaultAsync(m => m.SeriesId == seriesId && m.UserId == userId);

        public async Task<List<string>> GetMemberIdsAsync(Guid seriesId)
            => await context.SeriesMembers
                .Where(m => m.SeriesId == seriesId)
                .Select(m => m.UserId)
                .ToListAsync();

        public async Task<List<AssigneeOptionDto>> GetActiveMembersAsync(
            Guid seriesId,
            CancellationToken cancellationToken = default)
        {
            var rows = await db.Query("SeriesMembers as sm")
                .Join("AspNetUsers as u", "u.Id", "sm.UserId")
                .Where("sm.SeriesId", seriesId)
                .Where("u.IsActive", true)
                .Select(
                    "u.Id",
                    "u.FullName",
                    "u.Email"
                )
                .OrderBy("u.FullName", "u.Email")
                .GetAsync<AssigneeOptionDto>(cancellationToken: cancellationToken);

            return rows.ToList();
        }

        public void RemoveMember(SeriesMember member)
            => context.SeriesMembers.Remove(member);

        public async Task<bool> IsMemberAsync(Guid seriesId, string userId)
            => await context.SeriesMembers
                .AnyAsync(m => m.SeriesId == seriesId && m.UserId == userId);

        public async Task<bool> IsActiveMemberAsync(
            Guid seriesId,
            string userId,
            CancellationToken cancellationToken = default)
            => await context.SeriesMembers
                .AnyAsync(
                    m => m.SeriesId == seriesId && m.UserId == userId && m.User.IsActive,
                    cancellationToken);

        public async Task<(string Id, string FullName, string Email)?> FindActiveUserByEmailAsync(string email)
        {
            var user = await db.Query("AspNetUsers")
                .Where("NormalizedEmail", email.Trim().ToUpperInvariant())
                .Where("IsActive", true)
                .Select("Id", "FullName", "Email")
                .FirstOrDefaultAsync<dynamic>();

            if (user == null)
                return null;

            return ((string)user.Id, (string)user.FullName, (string)user.Email);
        }

        public async Task<SeriesInvitation?> GetInvitationAsync(Guid seriesId, string invitedUserId)
            => await context.SeriesInvitations
                .FirstOrDefaultAsync(i => i.SeriesId == seriesId && i.InvitedUserId == invitedUserId);

        public async Task<SeriesInvitation?> GetInvitationByIdAsync(Guid invitationId)
            => await context.SeriesInvitations
                .FirstOrDefaultAsync(i => i.Id == invitationId);

        public async Task AddInvitationAsync(SeriesInvitation invitation)
            => await context.SeriesInvitations.AddAsync(invitation);

        public void UpdateInvitation(SeriesInvitation invitation)
            => context.SeriesInvitations.Update(invitation);

        public async Task<List<SeriesListItemDto>> GetMySeriesAsync(string userId)
        {
            var rows = await db.Query("MeetingSeries as s")
                .Join("SeriesMembers as sm", j => j.On("sm.SeriesId", "s.Id").Where("sm.UserId", userId))
                .Join("AspNetUsers as u", "u.Id", "s.OwnerId")
                .Select(
                    "s.Id",
                    "s.Name",
                    "s.OwnerId",
                    "u.FullName as OwnerName",
                    "s.CreatedAt"
                )
                .SelectRaw("(SELECT COUNT(*) FROM SeriesMembers m WHERE m.SeriesId = s.Id) as MemberCount")
                .SelectRaw("(SELECT COUNT(*) FROM Meetings mt WHERE mt.SeriesId = s.Id) as MeetingCount")
                .OrderByDesc("s.CreatedAt")
                .GetAsync<SeriesListItemDto>();

            var list = rows.ToList();
            foreach (var item in list)
                item.IsOwner = item.OwnerId == userId;

            return list;
        }

        public async Task<SeriesDetailsDto?> GetSeriesDetailsAsync(
            Guid seriesId,
            string requesterId,
            bool includePendingInvitations)
        {
            var series = await db.Query("MeetingSeries as s")
                .Join("AspNetUsers as u", "u.Id", "s.OwnerId")
                .Select(
                    "s.Id",
                    "s.Name",
                    "s.OwnerId",
                    "u.FullName as OwnerName",
                    "s.CreatedAt"
                )
                .Where("s.Id", seriesId)
                .FirstOrDefaultAsync<SeriesDetailsDto>();

            if (series == null)
                return null;

            series.IsOwner = series.OwnerId == requesterId;

            var members = (await db.Query("SeriesMembers as sm")
                .Join("AspNetUsers as u", "u.Id", "sm.UserId")
                .Select(
                    "sm.UserId",
                    "u.FullName",
                    "u.Email",
                    "u.AvatarUrl",
                    "sm.JoinedAt"
                )
                .Where("sm.SeriesId", seriesId)
                .OrderBy("sm.JoinedAt")
                .GetAsync<SeriesMemberDto>())
                .ToList();

            foreach (var m in members)
                m.IsOwner = m.UserId == series.OwnerId;

            series.Members = members;

            series.Meetings = (await db.Query("Meetings as mt")
                .Join("AspNetUsers as h", "h.Id", "mt.HostId")
                .Select(
                    "mt.Id",
                    "mt.Title",
                    "mt.ScheduledAt",
                    "mt.Status",
                    "mt.HostId",
                    "h.FullName as HostName"
                )
                .Where("mt.SeriesId", seriesId)
                .OrderByDesc("mt.ScheduledAt")
                .GetAsync<SeriesMeetingDto>())
                .ToList();

            if (includePendingInvitations)
            {
                series.PendingInvitations = (await db.Query("SeriesInvitations as si")
                    .Join("MeetingSeries as s", "s.Id", "si.SeriesId")
                    .Join("AspNetUsers as iu", "iu.Id", "si.InvitedUserId")
                    .Join("AspNetUsers as ib", "ib.Id", "si.InvitedByUserId")
                    .Select(
                        "si.Id",
                        "si.SeriesId",
                        "s.Name as SeriesName",
                        "si.InvitedUserId",
                        "iu.FullName as InvitedUserName",
                        "iu.Email as InvitedUserEmail",
                        "ib.FullName as InvitedByName",
                        "si.Status",
                        "si.InvitedAt"
                    )
                    .Where("si.SeriesId", seriesId)
                    .Where("si.Status", (int)InvitationStatus.Pending)
                    .OrderByDesc("si.InvitedAt")
                    .GetAsync<SeriesInvitationDto>())
                    .ToList();
            }

            return series;
        }

        public async Task<List<SeriesInvitationDto>> GetUserPendingInvitationsAsync(string userId)
        {
            return (await db.Query("SeriesInvitations as si")
                .Join("MeetingSeries as s", "s.Id", "si.SeriesId")
                .Join("AspNetUsers as iu", "iu.Id", "si.InvitedUserId")
                .Join("AspNetUsers as ib", "ib.Id", "si.InvitedByUserId")
                .Select(
                    "si.Id",
                    "si.SeriesId",
                    "s.Name as SeriesName",
                    "si.InvitedUserId",
                    "iu.FullName as InvitedUserName",
                    "iu.Email as InvitedUserEmail",
                    "ib.FullName as InvitedByName",
                    "si.Status",
                    "si.InvitedAt"
                )
                .Where("si.InvitedUserId", userId)
                .Where("si.Status", (int)InvitationStatus.Pending)
                .OrderByDesc("si.InvitedAt")
                .GetAsync<SeriesInvitationDto>())
                .ToList();
        }
    }
}
