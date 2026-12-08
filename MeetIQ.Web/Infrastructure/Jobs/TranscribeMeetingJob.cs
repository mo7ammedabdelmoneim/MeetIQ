using System.Text.RegularExpressions;
using Hangfire;
using MediatR;
using MeetIQ.Application.Features.Meetings.Commands.TranscribeMeetingCommand;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Web.Infrastructure.Jobs
{
    public class TranscribeMeetingJob
    {
        private readonly IMediator mediator;
        private readonly ITranscriptRepository transcriptRepository;
        private readonly INotificationService notificationService;
        private readonly ILogger<TranscribeMeetingJob> logger;

        public TranscribeMeetingJob(
            IMediator mediator,
            ITranscriptRepository transcriptRepository,
            INotificationService notificationService,
            ILogger<TranscribeMeetingJob> logger)
        {
            this.mediator = mediator;
            this.transcriptRepository = transcriptRepository;
            this.notificationService = notificationService;
            this.logger = logger;
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task RunAsync(Guid meetingId, string requestedByUserId)
        {
            logger.LogInformation("[TranscribeMeetingJob] Starting transcription for meeting {MeetingId}", meetingId);

            try
            {
                var transcript = await transcriptRepository.GetAsync(t => t.MeetingId == meetingId);
                if (transcript is not null)
                {
                    transcript.Status = TranscriptStatus.Transcribing;
                    transcript.UpdatedAt = DateTime.UtcNow;
                    await transcriptRepository.SaveChangesAsync();
                }

                var result = await mediator.Send(new TranscribeMeetingCommand
                {
                    MeetingId = meetingId,
                    RequestedByUserId = requestedByUserId
                });

                if (result.Success)
                {
                    try
                    {
                        await notificationService.NotifyAsync(
                            userId: requestedByUserId,
                            type: NotificationType.TranscriptReady,
                            title: "Transcript Ready",
                            message: "Your meeting recording has been transcribed.",
                            actionUrl: $"/Meetings/Details/{meetingId}",
                            referenceId: meetingId,
                            referenceType: NotificationReferenceType.Meeting
                        );
                    }
                    catch (Exception notifyEx)
                    {
                        logger.LogError(notifyEx, "[TranscribeMeetingJob] Failed to send TranscriptReady notification for meeting {MeetingId}", meetingId);
                    }

                    logger.LogInformation("[TranscribeMeetingJob] Completed transcription for meeting {MeetingId}", meetingId);
                    return;
                }

                await MarkTranscriptFailedAsync(meetingId);

                var failureMessage = BuildFailureMessage(result.Error);
                await NotifyFailureAsync(requestedByUserId, meetingId, failureMessage);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[TranscribeMeetingJob] Unhandled error transcribing meeting {MeetingId}", meetingId);

                await MarkTranscriptFailedAsync(meetingId);

                await NotifyFailureAsync(
                    requestedByUserId,
                    meetingId,
                    "Transcription failed due to an unexpected error. Please try again.");
            }
        }

        private async Task MarkTranscriptFailedAsync(Guid meetingId)
        {
            try
            {
                var transcript = await transcriptRepository.GetAsync(t => t.MeetingId == meetingId);
                if (transcript is not null &&
                    transcript.Status != TranscriptStatus.Completed &&
                    transcript.Status != TranscriptStatus.Failed)
                {
                    transcript.Status = TranscriptStatus.Failed;
                    transcript.UpdatedAt = DateTime.UtcNow;
                    await transcriptRepository.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[TranscribeMeetingJob] Failed to mark transcript as Failed for meeting {MeetingId}", meetingId);
            }
        }

        private async Task NotifyFailureAsync(string userId, Guid meetingId, string message)
        {
            try
            {
                await notificationService.NotifyAsync(
                    userId: userId,
                    type: NotificationType.SystemAlert,
                    title: "Transcription Failed",
                    message: message,
                    actionUrl: $"/Meetings/Details/{meetingId}",
                    referenceId: meetingId,
                    referenceType: NotificationReferenceType.Meeting
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[TranscribeMeetingJob] Failed to send failure notification for meeting {MeetingId}", meetingId);
            }
        }

        private static string BuildFailureMessage(string? rawError)
        {
            const string prefix = "Transcription failed: ";
            const int maxLength = 200;

            if (string.IsNullOrWhiteSpace(rawError))
                return $"{prefix}Unknown error";

            var singleLine = rawError.Replace('\r', ' ').Replace('\n', ' ').Trim();
            singleLine = Regex.Replace(singleLine, @"[A-Za-z]:\\[^\s""']+|(?<!\w)/(?:[^\s/""']+/)*[^\s/""']+", "[path]");

            var full = $"{prefix}{singleLine}";
            return full.Length <= maxLength ? full : full[..(maxLength - 3)] + "...";
        }
    }
}
