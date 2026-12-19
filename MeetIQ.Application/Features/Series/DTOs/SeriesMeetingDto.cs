using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Series.DTOs
{
    public class SeriesMeetingDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public MeetingStatus Status { get; set; }
        public string HostId { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
    }
}
