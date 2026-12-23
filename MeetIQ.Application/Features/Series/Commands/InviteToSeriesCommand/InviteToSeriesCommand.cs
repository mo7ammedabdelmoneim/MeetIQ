using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Series.Commands.InviteToSeriesCommand
{
    public class InviteToSeriesCommand : ICommand<Guid>
    {
        public Guid SeriesId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string RequesterId { get; set; } = string.Empty;
    }
}
