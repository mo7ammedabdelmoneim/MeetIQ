using MediatR;
using MeetIQ.Application.Features.Series.DTOs;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Application.Features.Series.Queries.GetMySeriesQuery
{
    public class GetMySeriesQueryHandler : IRequestHandler<GetMySeriesQuery, List<SeriesListItemDto>>
    {
        private readonly ISeriesRepository seriesRepository;

        public GetMySeriesQueryHandler(ISeriesRepository seriesRepository)
        {
            this.seriesRepository = seriesRepository;
        }

        public async Task<List<SeriesListItemDto>> Handle(GetMySeriesQuery request, CancellationToken cancellationToken)
        {
            return await seriesRepository.GetMySeriesAsync(request.UserId);
        }
    }
}
