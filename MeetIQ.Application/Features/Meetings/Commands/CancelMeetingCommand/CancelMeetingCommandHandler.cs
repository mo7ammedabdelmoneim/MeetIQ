using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Meetings.Commands.CancelMeetingCommand
{
    public class CancelMeetingCommandHandler : IRequestHandler<CancelMeetingCommand, bool>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly INotificationService notificationService;
        private readonly ILiveUpdateService liveUpdateService;

        public CancelMeetingCommandHandler(
            IMeetingRepository meetingRepository,
            INotificationService notificationService,
            ILiveUpdateService liveUpdateService)
        {
            this.meetingRepository = meetingRepository;
            this.notificationService = notificationService;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<bool> Handle(
            CancelMeetingCommand request,
            CancellationToken cancellationToken)
        {
            var meeting = await meetingRepository.GetAsync(x => x.Id == request.MeetingId);

            if (meeting == null)
                throw new NotFoundException("Meeting not found");

            if (meeting.HostId != request.UserId)
                throw new UnauthorizedException("Only the host can cancel the meeting");

            if (request.IsAutoCancelMissed)
            {
                if (meeting.Status != MeetingStatus.Scheduled)
                    return false;
            }
            else
            {
                if (meeting.Status == MeetingStatus.Ended || meeting.Status == MeetingStatus.Cancelled)
                    throw new BadRequestException("Meeting is already ended or cancelled");
            }

            meeting.Status = MeetingStatus.Cancelled;

            meetingRepository.Update(meeting);
            await meetingRepository.SaveChangesAsync();

            var audienceIds = await meetingRepository.GetMeetingViewerUserIdsAsync(meeting.Id, cancellationToken);
            liveUpdateService.Queue(LiveTopics.Meeting(meeting.Id), meeting.Id, audienceIds);
            liveUpdateService.Queue(LiveTopics.Meetings, meeting.Id, audienceIds);

            var notificationRecipientIds = await meetingRepository.GetNotificationRecipientIdsAsync(request.MeetingId);

            var recipientIds = request.IsAutoCancelMissed
                ? notificationRecipientIds.Append(meeting.HostId).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct()
                : notificationRecipientIds;

            var title = request.IsAutoCancelMissed
                ? "Missed meeting cancelled"
                : "Meeting Cancelled";

            var message = request.IsAutoCancelMissed
                ? $"{meeting.Title} was cancelled because it was not started."
                : $"\"{meeting.Title}\" has been cancelled";

            foreach (var uid in recipientIds)
            {
                await notificationService.NotifyMeetingAsync(
                    userId: uid,
                    type: NotificationType.MeetingCancelled,
                    title: title,
                    message: message,
                    meetingId: meeting.Id,
                    actionUrl: "/Meetings");
            }

            return true;
        }
    }
}