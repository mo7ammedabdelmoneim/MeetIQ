using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Tasks.Commands.ReleaseTaskCommand
{
    public class ReleaseTaskCommand : ICommand<bool>
    {
        public Guid TaskId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
    }
}
