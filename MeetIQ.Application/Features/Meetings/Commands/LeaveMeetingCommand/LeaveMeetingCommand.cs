using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Meetings.Commands.LeaveMeetingCommand
{
    public class LeaveMeetingCommand : ICommand<bool>
    {
        public Guid MeetingId { get; set; }
        public string UserId { get; set; } = string.Empty;
    }
}