namespace MeetIQ.Application.Features.Series.DTOs
{
    public class SeriesMemberDto
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool IsOwner { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
