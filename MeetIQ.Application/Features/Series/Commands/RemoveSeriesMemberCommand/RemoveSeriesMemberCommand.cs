using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Series.Commands.RemoveSeriesMemberCommand
{
    public class RemoveSeriesMemberCommand : ICommand<bool>
    {
        public Guid SeriesId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string RequesterId { get; set; } = string.Empty;
    }
}
