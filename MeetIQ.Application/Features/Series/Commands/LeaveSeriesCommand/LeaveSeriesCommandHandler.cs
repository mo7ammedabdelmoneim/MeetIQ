using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Series.Commands.LeaveSeriesCommand
{
    public class LeaveSeriesCommandHandler : IRequestHandler<LeaveSeriesCommand, bool>
    {
        private readonly ISeriesRepository seriesRepository;
        private readonly ILiveUpdateService liveUpdateService;
        private readonly ITaskReassignmentService taskReassignmentService;

        public LeaveSeriesCommandHandler(
            ISeriesRepository seriesRepository,
            ILiveUpdateService liveUpdateService,
            ITaskReassignmentService taskReassignmentService)
        {
            this.seriesRepository = seriesRepository;
            this.liveUpdateService = liveUpdateService;
            this.taskReassignmentService = taskReassignmentService;
        }

        public async Task<bool> Handle(LeaveSeriesCommand request, CancellationToken cancellationToken)
        {
            var series = await seriesRepository.GetAsync(s => s.Id == request.SeriesId);
            if (series == null)
                throw new NotFoundException("Series not found");

            if (series.OwnerId == request.RequesterId)
                throw new BadRequestException("The series owner cannot leave the series");

            var member = await seriesRepository.GetMemberAsync(request.SeriesId, request.RequesterId);
            if (member == null)
                throw new NotFoundException("You are not a member of this series");

            seriesRepository.RemoveMember(member);
            await seriesRepository.SaveChangesAsync();

            await taskReassignmentService.ReassignOpenTasksAsync(
                request.SeriesId,
                request.RequesterId,
                cancellationToken);

            var remainingMemberIds = await seriesRepository.GetMemberIdsAsync(request.SeriesId);
            liveUpdateService.Queue(LiveTopics.Series(request.SeriesId), request.SeriesId, remainingMemberIds.Append(request.RequesterId));
            liveUpdateService.Queue(LiveTopics.SeriesIndex, null, new[] { request.RequesterId });
            liveUpdateService.Queue(LiveTopics.Meetings, null, new[] { request.RequesterId });

            return true;
        }
    }
}
