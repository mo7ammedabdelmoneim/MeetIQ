using MeetIQ.Domain.Enums;

namespace MeetIQ.Domain.Entities
{
    public class TaskReleaseRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid TaskId { get; set; }
        public TaskItem Task { get; set; } = null!;

        public string RequestedByUserId { get; set; } = string.Empty;
        public ApplicationUser RequestedBy { get; set; } = null!;

        public string ApproverUserId { get; set; } = string.Empty;
        public ApplicationUser Approver { get; set; } = null!;

        public TaskReleaseRequestStatus Status { get; set; } = TaskReleaseRequestStatus.Pending;
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }

        public string? RespondedByUserId { get; set; }
        public ApplicationUser? RespondedBy { get; set; }
    }
}
