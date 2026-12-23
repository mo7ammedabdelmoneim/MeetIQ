using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Tasks.Commands.ClaimTaskCommand
{
    public class ClaimTaskCommand : ICommand<bool>
    {
        public Guid TaskId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
    }
}
