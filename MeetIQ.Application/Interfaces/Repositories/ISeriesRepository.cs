using MeetIQ.Application.Features.Series.DTOs;
using MeetIQ.Application.Features.Tasks.Queries.GetAssigneeOptionsQuery;
using MeetIQ.Domain.Entities;

namespace MeetIQ.Application.Interfaces.Repositories
{
    public interface ISeriesRepository : IRepository<MeetingSeries>
    {
        Task AddMemberAsync(SeriesMember member);
        Task<SeriesMember?> GetMemberAsync(Guid seriesId, string userId);
        Task<List<string>> GetMemberIdsAsync(Guid seriesId);
        Task<List<AssigneeOptionDto>> GetActiveMembersAsync(Guid seriesId, CancellationToken cancellationToken = default);
        void RemoveMember(SeriesMember member);
        Task<bool> IsMemberAsync(Guid seriesId, string userId);
        Task<bool> IsActiveMemberAsync(Guid seriesId, string userId, CancellationToken cancellationToken = default);
        Task<(string Id, string FullName, string Email)?> FindActiveUserByEmailAsync(string email);
        Task<SeriesInvitation?> GetInvitationAsync(Guid seriesId, string invitedUserId);
        Task<SeriesInvitation?> GetInvitationByIdAsync(Guid invitationId);
        Task AddInvitationAsync(SeriesInvitation invitation);
        void UpdateInvitation(SeriesInvitation invitation);
        Task<List<SeriesListItemDto>> GetMySeriesAsync(string userId);
        Task<SeriesDetailsDto?> GetSeriesDetailsAsync(Guid seriesId, string requesterId, bool includePendingInvitations);
        Task<List<SeriesInvitationDto>> GetUserPendingInvitationsAsync(string userId);
    }
}
