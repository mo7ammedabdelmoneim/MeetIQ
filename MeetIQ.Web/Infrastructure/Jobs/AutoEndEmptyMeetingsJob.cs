using MediatR;
using MeetIQ.Application.Features.Meetings.Commands.EndMeetingCommand;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Web.Infrastructure.Jobs
{
    public class AutoEndEmptyMeetingsJob
    {
        private const int DefaultAutoEndAfterMinutes = 5;

        private readonly IMeetingRepository meetingRepository;
        private readonly IMediator mediator;
        private readonly IConfiguration configuration;
        private readonly ILogger<AutoEndEmptyMeetingsJob> logger;

        public AutoEndEmptyMeetingsJob(
            IMeetingRepository meetingRepository,
            IMediator mediator,
            IConfiguration configuration,
            ILogger<AutoEndEmptyMeetingsJob> logger)
        {
            this.meetingRepository = meetingRepository;
            this.mediator = mediator;
            this.configuration = configuration;
            this.logger = logger;
        }

        // Runs every 1 minute
        public async Task RunAsync()
        {
            var minutes = configuration.GetValue<int?>("Meetings:AutoEndAfterMinutes") ?? DefaultAutoEndAfterMinutes;
            if (minutes <= 0)
                minutes = DefaultAutoEndAfterMinutes;

            var cutoffUtc = DateTime.UtcNow.AddMinutes(-minutes);
            logger.LogInformation("[AutoEndEmptyMeetingsJob] Checking for meetings idle since before {CutoffUtc}", cutoffUtc);

            var idleMeetings = await meetingRepository.GetIdleInProgressMeetingsAsync(cutoffUtc);
            logger.LogInformation("[AutoEndEmptyMeetingsJob] Found {Count} candidate idle meetings", idleMeetings.Count);

            int endedCount = 0;

            foreach (var (meetingId, hostId) in idleMeetings)
            {
                try
                {
                    var ended = await mediator.Send(new EndMeetingCommand
                    {
                        MeetingId = meetingId,
                        UserId = hostId,
                        AutoEndCutoffUtc = cutoffUtc
                    });

                    if (ended)
                        endedCount++;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "[AutoEndEmptyMeetingsJob] Failed to auto-end meeting {MeetingId}", meetingId);
                }
            }

            logger.LogInformation("[AutoEndEmptyMeetingsJob] Auto-ended {EndedCount} meetings", endedCount);
        }
    }
}
