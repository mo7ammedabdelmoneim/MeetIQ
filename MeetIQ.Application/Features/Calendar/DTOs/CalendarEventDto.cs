namespace MeetIQ.Application.Features.Calendar.DTOs
{
    public class CalendarEventDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Color { get; set; } = "#3B82F6";
        public Guid? MeetingId { get; set; }
        public string? MeetingTitle { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public string Kind { get; set; } = "event";
        public bool ReadOnly { get; set; }
        public string? Status { get; set; }
        public string? SeriesName { get; set; }
    }
}