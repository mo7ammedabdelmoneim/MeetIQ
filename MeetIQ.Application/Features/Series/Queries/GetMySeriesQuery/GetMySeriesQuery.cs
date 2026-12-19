using MediatR;
using MeetIQ.Application.Features.Series.DTOs;

namespace MeetIQ.Application.Features.Series.Queries.GetMySeriesQuery
{
    public class GetMySeriesQuery : IRequest<List<SeriesListItemDto>>
    {
        public string UserId { get; set; } = string.Empty;
    }
}
