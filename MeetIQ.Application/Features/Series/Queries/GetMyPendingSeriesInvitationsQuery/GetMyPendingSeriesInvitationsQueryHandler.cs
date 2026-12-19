using MediatR;
using MeetIQ.Application.Features.Series.DTOs;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Application.Features.Series.Queries.GetMyPendingSeriesInvitationsQuery
{
    public class GetMyPendingSeriesInvitationsQueryHandler
        : IRequestHandler<GetMyPendingSeriesInvitationsQuery, List<SeriesInvitationDto>>
    {
        private readonly ISeriesRepository seriesRepository;

        public GetMyPendingSeriesInvitationsQueryHandler(ISeriesRepository seriesRepository)
        {
            this.seriesRepository = seriesRepository;
        }

        public async Task<List<SeriesInvitationDto>> Handle(
            GetMyPendingSeriesInvitationsQuery request,
            CancellationToken cancellationToken)
        {
            return await seriesRepository.GetUserPendingInvitationsAsync(request.UserId);
        }
    }
}
