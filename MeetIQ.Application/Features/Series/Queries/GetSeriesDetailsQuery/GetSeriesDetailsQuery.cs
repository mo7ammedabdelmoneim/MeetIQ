using MediatR;
using MeetIQ.Application.Features.Series.DTOs;

namespace MeetIQ.Application.Features.Series.Queries.GetSeriesDetailsQuery
{
    public class GetSeriesDetailsQuery : IRequest<SeriesDetailsDto>
    {
        public Guid SeriesId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
    }
}
