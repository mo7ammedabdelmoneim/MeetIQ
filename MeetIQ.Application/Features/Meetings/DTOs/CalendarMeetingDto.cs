using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Meetings.DTOs
{
    public class CalendarMeetingDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public MeetingStatus Status { get; set; }
        public Guid? SeriesId { get; set; }
        public string? SeriesName { get; set; }
        public string HostId { get; set; } = string.Empty;
    }
}
