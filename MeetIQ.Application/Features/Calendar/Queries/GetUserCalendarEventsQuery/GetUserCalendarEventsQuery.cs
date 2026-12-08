using MediatR;
using MeetIQ.Application.Features.Calendar.DTOs;

namespace MeetIQ.Application.Features.Calendar.Queries.GetUserCalendarEventsQuery
{
    public class GetUserCalendarEventsQuery : IRequest<IEnumerable<CalendarEventSelectDto>>
    {
        public string UserId { get; set; } = string.Empty;
    }
}