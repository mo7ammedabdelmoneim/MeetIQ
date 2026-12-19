using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Series.DTOs
{
    public class SeriesInvitationDto
    {
        public Guid Id { get; set; }
        public Guid SeriesId { get; set; }
        public string SeriesName { get; set; } = string.Empty;
        public string InvitedUserId { get; set; } = string.Empty;
        public string InvitedUserName { get; set; } = string.Empty;
        public string InvitedUserEmail { get; set; } = string.Empty;
        public string InvitedByName { get; set; } = string.Empty;
        public InvitationStatus Status { get; set; }
        public DateTime InvitedAt { get; set; }
    }
}
