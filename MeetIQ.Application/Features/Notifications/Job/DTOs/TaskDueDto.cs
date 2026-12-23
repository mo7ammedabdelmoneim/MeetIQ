namespace MeetIQ.Application.Features.Notifications.Job.DTOs
{
    public class TaskDueDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = null!;
        public string RecipientId { get; set; } = null!;
        public DateTime DueDate { get; set; }
    }
}