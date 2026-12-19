namespace MeetIQ.Domain.Entities
{
    public class MeetingSeries
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser Owner { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<SeriesMember> Members { get; set; } = new List<SeriesMember>();
        public ICollection<Meeting> Meetings { get; set; } = new List<Meeting>();
        public ICollection<SeriesInvitation> Invitations { get; set; } = new List<SeriesInvitation>();
    }
}
