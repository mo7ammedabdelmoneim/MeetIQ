using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Series.Commands.DeleteSeriesCommand
{
    public class DeleteSeriesCommand : ICommand<bool>
    {
        public Guid SeriesId { get; set; }
        public string RequesterId { get; set; } = string.Empty;
    }
}
