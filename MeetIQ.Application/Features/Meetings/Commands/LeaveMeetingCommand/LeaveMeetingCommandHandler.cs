using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Meetings.Commands.LeaveMeetingCommand
{
    public class LeaveMeetingCommandHandler : IRequestHandler<LeaveMeetingCommand, bool>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly ILiveUpdateService liveUpdateService;

        public LeaveMeetingCommandHandler(
            IMeetingRepository meetingRepository,
            ILiveUpdateService liveUpdateService)
        {
            this.meetingRepository = meetingRepository;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<bool> Handle(
            LeaveMeetingCommand request,
            CancellationToken cancellationToken)
        {
            var participant = await meetingRepository.GetParticipantAsync(
                request.MeetingId, request.UserId);

            if (participant == null)
                return true;

            participant.LeftAt = DateTime.UtcNow;
            meetingRepository.UpdateParticipant(participant);
            await meetingRepository.SaveChangesAsync();

            var audienceIds = await meetingRepository.GetMeetingViewerUserIdsAsync(request.MeetingId, cancellationToken);
            liveUpdateService.Queue(LiveTopics.Meeting(request.MeetingId), request.MeetingId, audienceIds);

            return true;
        }
    }
}