namespace MeetIQ.Application.Features.Series.DTOs
{
    public class SeriesListItemDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public bool IsOwner { get; set; }
        public int MemberCount { get; set; }
        public int MeetingCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
