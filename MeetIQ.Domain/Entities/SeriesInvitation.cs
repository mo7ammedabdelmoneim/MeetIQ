using MeetIQ.Domain.Enums;

namespace MeetIQ.Domain.Entities
{
    public class SeriesInvitation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SeriesId { get; set; }
        public MeetingSeries Series { get; set; } = null!;

        public string InvitedUserId { get; set; } = string.Empty;
        public ApplicationUser InvitedUser { get; set; } = null!;

        public string InvitedByUserId { get; set; } = string.Empty;
        public ApplicationUser InvitedBy { get; set; } = null!;

        public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
        public DateTime InvitedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }
    }
}
