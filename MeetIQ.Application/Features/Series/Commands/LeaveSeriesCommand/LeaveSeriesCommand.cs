using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Series.Commands.LeaveSeriesCommand
{
    public class LeaveSeriesCommand : ICommand<bool>
    {
        public Guid SeriesId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
    }
}
