using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Meetings.Commands.JoinMeetingCommand
{
    public class JoinMeetingCommandHandler : IRequestHandler<JoinMeetingCommand, bool>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly ILiveUpdateService liveUpdateService;

        public JoinMeetingCommandHandler(
            IMeetingRepository meetingRepository,
            ILiveUpdateService liveUpdateService)
        {
            this.meetingRepository = meetingRepository;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<bool> Handle(
            JoinMeetingCommand request,
            CancellationToken cancellationToken)
        {
            var meeting = await meetingRepository.GetAsync(x => x.Id == request.MeetingId);

            if (meeting == null)
                throw new NotFoundException("Meeting not found");

            if (meeting.Status != MeetingStatus.InProgress)
                throw new BadRequestException("Meeting is not in progress");

            // Upsert participant — avoid duplicates
            var existing = await meetingRepository.GetParticipantAsync(request.MeetingId, request.UserId);

            if (existing == null)
            {
                var participant = new MeetingParticipant
                {
                    Id = Guid.NewGuid(),
                    MeetingId = request.MeetingId,
                    UserId = request.UserId,
                    JoinedAt = DateTime.UtcNow
                };
                await meetingRepository.AddParticipantAsync(participant);
            }
            else
            {
                // Re-joining — reset LeftAt
                existing.LeftAt = null;
                existing.JoinedAt = DateTime.UtcNow;
                meetingRepository.UpdateParticipant(existing);
            }

            await meetingRepository.SaveChangesAsync();

            var audienceIds = await meetingRepository.GetMeetingViewerUserIdsAsync(request.MeetingId, cancellationToken);
            liveUpdateService.Queue(LiveTopics.Meeting(request.MeetingId), request.MeetingId, audienceIds);

            return true;
        }
    }
}