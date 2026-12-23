namespace MeetIQ.Application.Features.Series.DTOs
{
    public class SeriesDetailsDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public bool IsOwner { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<SeriesMemberDto> Members { get; set; } = new();
        public List<SeriesMeetingDto> Meetings { get; set; } = new();
        public List<SeriesInvitationDto> PendingInvitations { get; set; } = new();
    }
}
