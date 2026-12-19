using Hangfire;
using MediatR;
using MeetIQ.Application.Common.Constants;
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
        private readonly ILiveUpdateService liveUpdateService;
        private readonly ILogger<TranscribeMeetingJob> logger;

        public TranscribeMeetingJob(
            IMediator mediator,
            ITranscriptRepository transcriptRepository,
            INotificationService notificationService,
            ILiveUpdateService liveUpdateService,
            ILogger<TranscribeMeetingJob> logger)
        {
            this.mediator = mediator;
            this.transcriptRepository = transcriptRepository;
            this.notificationService = notificationService;
            this.liveUpdateService = liveUpdateService;
            this.logger = logger;
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task RunAsync(Guid meetingId, string requestedByUserId)
        {
            logger.LogInformation("[TranscribeMeetingJob] Starting transcription for meeting {MeetingId}", meetingId);

            try
            {
                var transcript = await transcriptRepository.GetAsync(t => t.MeetingId == meetingId);
                if (transcript is not null && string.IsNullOrWhiteSpace(transcript.Text))
                {
                    transcript.Status = TranscriptStatus.Transcribing;
                    transcript.UpdatedAt = DateTime.UtcNow;
                    await transcriptRepository.SaveChangesAsync();
                    await liveUpdateService.PublishAsync(LiveTopics.Meeting(meetingId), meetingId, new[] { requestedByUserId });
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

                if (result.IsNoSpeech)
                {
                    await NotifyFailureAsync(
                        requestedByUserId,
                        meetingId,
                        TranscriptionMessages.NoSpeechNotificationTitle,
                        TranscriptionMessages.NoSpeechDetected);
                    return;
                }

                await MarkTranscriptFailedAsync(meetingId, requestedByUserId);

                await NotifyFailureAsync(
                    requestedByUserId,
                    meetingId,
                    TranscriptionMessages.FailureNotificationTitle,
                    TranscriptionMessages.GenericFailure);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[TranscribeMeetingJob] Unhandled error transcribing meeting {MeetingId}", meetingId);

                await MarkTranscriptFailedAsync(meetingId, requestedByUserId);

                await NotifyFailureAsync(
                    requestedByUserId,
                    meetingId,
                    TranscriptionMessages.FailureNotificationTitle,
                    TranscriptionMessages.GenericFailure);
            }
        }

        private async Task MarkTranscriptFailedAsync(Guid meetingId, string hostId)
        {
            try
            {
                var transcript = await transcriptRepository.GetAsync(t => t.MeetingId == meetingId);
                if (transcript is null) return;

                if (!string.IsNullOrWhiteSpace(transcript.Text))
                {
                    if (transcript.Status == TranscriptStatus.Transcribing)
                    {
                        transcript.Status = TranscriptStatus.Completed;
                        transcript.UpdatedAt = DateTime.UtcNow;
                        await transcriptRepository.SaveChangesAsync();
                        await liveUpdateService.PublishAsync(LiveTopics.Meeting(meetingId), meetingId, new[] { hostId });
                    }
                    return;
                }

                if (transcript.Status != TranscriptStatus.Completed &&
                    transcript.Status != TranscriptStatus.Failed)
                {
                    transcript.Text = null;
                    transcript.Status = TranscriptStatus.Failed;
                    transcript.UpdatedAt = DateTime.UtcNow;
                    await transcriptRepository.SaveChangesAsync();
                    await liveUpdateService.PublishAsync(LiveTopics.Meeting(meetingId), meetingId, new[] { hostId });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[TranscribeMeetingJob] Failed to mark transcript as Failed for meeting {MeetingId}", meetingId);
            }
        }

        private async Task NotifyFailureAsync(string userId, Guid meetingId, string title, string message)
        {
            try
            {
                await notificationService.NotifyAsync(
                    userId: userId,
                    type: NotificationType.SystemAlert,
                    title: title,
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
    }
}
