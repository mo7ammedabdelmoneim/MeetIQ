using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Series.Commands.DeleteSeriesCommand
{
    public class DeleteSeriesCommandHandler : IRequestHandler<DeleteSeriesCommand, bool>
    {
        private readonly ISeriesRepository seriesRepository;
        private readonly ITaskRepository taskRepository;
        private readonly ILiveUpdateService liveUpdateService;

        public DeleteSeriesCommandHandler(
            ISeriesRepository seriesRepository,
            ITaskRepository taskRepository,
            ILiveUpdateService liveUpdateService)
        {
            this.seriesRepository = seriesRepository;
            this.taskRepository = taskRepository;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<bool> Handle(DeleteSeriesCommand request, CancellationToken cancellationToken)
        {
            var series = await seriesRepository.GetAsync(s => s.Id == request.SeriesId);
            if (series == null)
                throw new NotFoundException("Series not found");

            if (series.OwnerId != request.RequesterId)
                throw new UnauthorizedException("Only the series owner can delete this series");

            var memberIds = await seriesRepository.GetMemberIdsAsync(request.SeriesId);

            await taskRepository.CancelPendingReleaseRequestsForSeriesAsync(request.SeriesId, cancellationToken);

            seriesRepository.Delete(series);
            await seriesRepository.SaveChangesAsync();

            if (memberIds.Any())
            {
                liveUpdateService.Queue(LiveTopics.Series(request.SeriesId), request.SeriesId, memberIds);
                liveUpdateService.Queue(LiveTopics.SeriesIndex, null, memberIds);
                liveUpdateService.Queue(LiveTopics.Meetings, null, memberIds);
            }

            return true;
        }
    }
}
