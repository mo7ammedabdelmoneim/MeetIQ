using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Common.Options;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;
using Microsoft.Extensions.Options;

namespace MeetIQ.Application.Features.Meetings.Commands.StartMeetingCommand
{
    public class StartMeetingCommandHandler : IRequestHandler<StartMeetingCommand, bool>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly INotificationService notificationService;
        private readonly ILiveUpdateService liveUpdateService;
        private readonly MeetingsOptions meetingsOptions;

        public StartMeetingCommandHandler(
            IMeetingRepository meetingRepository,
            INotificationService notificationService,
            ILiveUpdateService liveUpdateService,
            IOptions<MeetingsOptions> meetingsOptions)
        {
            this.meetingRepository = meetingRepository;
            this.notificationService = notificationService;
            this.liveUpdateService = liveUpdateService;
            this.meetingsOptions = meetingsOptions.Value;
        }

        public async Task<bool> Handle(
            StartMeetingCommand request,
            CancellationToken cancellationToken)
        {
            var meeting = await meetingRepository.GetAsync(x => x.Id == request.MeetingId);

            if (meeting == null)
                throw new NotFoundException("Meeting not found");

            if (meeting.HostId != request.UserId)
                throw new UnauthorizedException("Only the host can start the meeting");

            if (meeting.Status != MeetingStatus.Scheduled)
                throw new BadRequestException("Meeting cannot be started in its current status");

            var windowStartUtc = meetingsOptions.GetWindowStartUtc(meeting.ScheduledAt);
            if (DateTime.UtcNow < windowStartUtc && !request.ForceStartEarly)
                throw new BadRequestException(
                    $"Meeting cannot be started more than {Math.Max(0, meetingsOptions.EarlyStartWindowMinutes)} minutes before its scheduled time without confirmation.");

            meeting.Status = MeetingStatus.InProgress;
            meeting.StartedAt = DateTime.UtcNow;

            meetingRepository.Update(meeting);
            await meetingRepository.SaveChangesAsync();

            var audienceIds = await meetingRepository.GetMeetingViewerUserIdsAsync(meeting.Id, cancellationToken);
            liveUpdateService.Queue(LiveTopics.Meeting(meeting.Id), meeting.Id, audienceIds);
            liveUpdateService.Queue(LiveTopics.Meetings, meeting.Id, audienceIds);

            var recipientIds = await meetingRepository.GetNotificationRecipientIdsAsync(request.MeetingId);

            foreach (var uid in recipientIds)
            {
                await notificationService.NotifyMeetingAsync(
                    userId: uid,
                    type: NotificationType.YouWereAddedToMeeting,
                    title: "Meeting Started!",
                    message: $"\"{meeting.Title}\" is now live. Join now!",
                    meetingId: meeting.Id,
                    actionUrl: $"/Meetings/Room/{meeting.Id}");
            }

            return true;
        }
    }
}