using MediatR;
using MeetIQ.Application.Features.Meetings.Commands.CancelMeetingCommand;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Web.Infrastructure.Jobs
{
    public class AutoCancelMissedMeetingsJob
    {
        private const int DefaultAutoCancelMissedAfterMinutes = 60;

        private readonly IMeetingRepository meetingRepository;
        private readonly IMediator mediator;
        private readonly IConfiguration configuration;
        private readonly ILogger<AutoCancelMissedMeetingsJob> logger;

        public AutoCancelMissedMeetingsJob(
            IMeetingRepository meetingRepository,
            IMediator mediator,
            IConfiguration configuration,
            ILogger<AutoCancelMissedMeetingsJob> logger)
        {
            this.meetingRepository = meetingRepository;
            this.mediator = mediator;
            this.configuration = configuration;
            this.logger = logger;
        }

        // Runs every 5 minutes
        public async Task RunAsync()
        {
            var minutes = configuration.GetValue<int?>("Meetings:AutoCancelMissedAfterMinutes")
                ?? DefaultAutoCancelMissedAfterMinutes;
            if (minutes <= 0)
                minutes = DefaultAutoCancelMissedAfterMinutes;

            var cutoffUtc = DateTime.UtcNow.AddMinutes(-minutes);
            logger.LogInformation(
                "[AutoCancelMissedMeetingsJob] Checking for scheduled meetings missed since before {CutoffUtc}",
                cutoffUtc);

            var missedMeetings = await meetingRepository.GetMissedScheduledMeetingsAsync(cutoffUtc);
            logger.LogInformation(
                "[AutoCancelMissedMeetingsJob] Found {Count} candidate missed meetings",
                missedMeetings.Count);

            int cancelledCount = 0;

            foreach (var (meetingId, hostId) in missedMeetings)
            {
                try
                {
                    var cancelled = await mediator.Send(new CancelMeetingCommand
                    {
                        MeetingId = meetingId,
                        UserId = hostId,
                        IsAutoCancelMissed = true
                    });

                    if (cancelled)
                        cancelledCount++;
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "[AutoCancelMissedMeetingsJob] Failed to auto-cancel missed meeting {MeetingId}",
                        meetingId);
                }
            }

            logger.LogInformation(
                "[AutoCancelMissedMeetingsJob] Auto-cancelled {CancelledCount} missed meetings",
                cancelledCount);
        }
    }
}
