using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Meetings.DTOs
{
    public class MeetingListItemDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string JitsiRoomId { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public MeetingStatus Status { get; set; }
        public string HostId { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
        public int ParticipantsCount { get; set; }
        public bool HasTranscript { get; set; }
        public bool HasSummary { get; set; }
    }
}