using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Series.Commands.RespondToSeriesInvitationCommand
{
    public class RespondToSeriesInvitationCommand : ICommand<bool>
    {
        public Guid InvitationId { get; set; }
        public bool Accept { get; set; }
        public string RequesterId { get; set; } = string.Empty;
    }
}
