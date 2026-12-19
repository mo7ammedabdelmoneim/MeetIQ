using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Series.DTOs;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Application.Features.Series.Queries.GetSeriesDetailsQuery
{
    public class GetSeriesDetailsQueryHandler : IRequestHandler<GetSeriesDetailsQuery, SeriesDetailsDto>
    {
        private readonly ISeriesRepository seriesRepository;

        public GetSeriesDetailsQueryHandler(ISeriesRepository seriesRepository)
        {
            this.seriesRepository = seriesRepository;
        }

        public async Task<SeriesDetailsDto> Handle(GetSeriesDetailsQuery request, CancellationToken cancellationToken)
        {
            var series = await seriesRepository.GetAsync(s => s.Id == request.SeriesId);
            if (series == null)
                throw new NotFoundException("Series not found");

            var isMember = await seriesRepository.IsMemberAsync(request.SeriesId, request.RequesterId);
            if (!isMember)
                throw new NotFoundException("Series not found");

            var isOwner = series.OwnerId == request.RequesterId;
            var details = await seriesRepository.GetSeriesDetailsAsync(
                request.SeriesId,
                request.RequesterId,
                includePendingInvitations: isOwner);

            if (details == null)
                throw new NotFoundException("Series not found");

            return details;
        }
    }
}
