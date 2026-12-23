using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Series.Commands.RemoveSeriesMemberCommand
{
    public class RemoveSeriesMemberCommandHandler : IRequestHandler<RemoveSeriesMemberCommand, bool>
    {
        private readonly ISeriesRepository seriesRepository;
        private readonly ILiveUpdateService liveUpdateService;
        private readonly ITaskReassignmentService taskReassignmentService;

        public RemoveSeriesMemberCommandHandler(
            ISeriesRepository seriesRepository,
            ILiveUpdateService liveUpdateService,
            ITaskReassignmentService taskReassignmentService)
        {
            this.seriesRepository = seriesRepository;
            this.liveUpdateService = liveUpdateService;
            this.taskReassignmentService = taskReassignmentService;
        }

        public async Task<bool> Handle(RemoveSeriesMemberCommand request, CancellationToken cancellationToken)
        {
            var series = await seriesRepository.GetAsync(s => s.Id == request.SeriesId);
            if (series == null)
                throw new NotFoundException("Series not found");

            if (series.OwnerId != request.RequesterId)
                throw new UnauthorizedException("Only the series owner can remove members");

            if (request.UserId == series.OwnerId)
                throw new BadRequestException("The series owner cannot be removed");

            var member = await seriesRepository.GetMemberAsync(request.SeriesId, request.UserId);
            if (member == null)
                throw new NotFoundException("Member not found in this series");

            seriesRepository.RemoveMember(member);
            await seriesRepository.SaveChangesAsync();

            await taskReassignmentService.ReassignOpenTasksAsync(
                request.SeriesId,
                request.UserId,
                cancellationToken);

            var remainingMemberIds = await seriesRepository.GetMemberIdsAsync(request.SeriesId);
            liveUpdateService.Queue(LiveTopics.Series(request.SeriesId), request.SeriesId, remainingMemberIds.Append(request.UserId));
            liveUpdateService.Queue(LiveTopics.SeriesIndex, null, new[] { request.UserId });
            liveUpdateService.Queue(LiveTopics.Meetings, null, new[] { request.UserId });

            return true;
        }
    }
}
