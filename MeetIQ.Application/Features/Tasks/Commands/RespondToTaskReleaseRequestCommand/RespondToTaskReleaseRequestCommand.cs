using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Tasks.Commands.RespondToTaskReleaseRequestCommand
{
    public class RespondToTaskReleaseRequestCommand : ICommand<bool>
    {
        public Guid TaskId { get; set; }
        public Guid RequestId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
        public bool Accept { get; set; }
    }
}
