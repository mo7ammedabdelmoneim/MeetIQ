using MeetIQ.Application.Interfaces;

namespace MeetIQ.Application.Features.Series.Commands.CreateSeriesCommand
{
    public class CreateSeriesCommand : ICommand<Guid>
    {
        public string Name { get; set; } = string.Empty;
        public string RequesterId { get; set; } = string.Empty;
    }
}
