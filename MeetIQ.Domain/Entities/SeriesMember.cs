namespace MeetIQ.Domain.Entities
{
    public class SeriesMember
    {
        public Guid SeriesId { get; set; }
        public MeetingSeries Series { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
