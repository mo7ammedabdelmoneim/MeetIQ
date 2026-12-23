using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Tasks.Commands.RespondToTaskReleaseRequestCommand
{
    public sealed record RespondToTaskReleaseRequestResult(bool Handled, string? ErrorMessage = null);

    public class RespondToTaskReleaseRequestCommand : ICommand<RespondToTaskReleaseRequestResult>
    {
        public Guid TaskId { get; set; }
        public Guid RequestId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
        public bool Accept { get; set; }
    }
}
