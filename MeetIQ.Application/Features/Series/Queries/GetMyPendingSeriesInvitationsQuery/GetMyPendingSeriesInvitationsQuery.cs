using MediatR;
using MeetIQ.Application.Features.Series.DTOs;

namespace MeetIQ.Application.Features.Series.Queries.GetMyPendingSeriesInvitationsQuery
{
    public class GetMyPendingSeriesInvitationsQuery : IRequest<List<SeriesInvitationDto>>
    {
        public string UserId { get; set; } = string.Empty;
    }
}
