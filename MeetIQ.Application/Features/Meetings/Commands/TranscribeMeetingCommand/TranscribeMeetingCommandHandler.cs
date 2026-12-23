using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MeetIQ.Application.Features.Meetings.Commands.TranscribeMeetingCommand
{
    public class TranscribeMeetingCommandHandler
        : IRequestHandler<TranscribeMeetingCommand, TranscribeMeetingResult>
    {
        private readonly ITranscriptRepository transcriptionRepository;
        private readonly IMeetingRepository _meetingRepository;
        private readonly ITranscriptionService _transcription;
        private readonly IRecordingService _recordingService;
        private readonly ILiveUpdateService _liveUpdateService;
        private readonly ILogger<TranscribeMeetingCommandHandler> _logger;

        public TranscribeMeetingCommandHandler(
            ITranscriptRepository transcriptionRepository,
            IMeetingRepository meetingRepository,
            ITranscriptionService transcription,
            IRecordingService recordingService,
            ILiveUpdateService liveUpdateService,
            ILogger<TranscribeMeetingCommandHandler> logger)
        {
            this.transcriptionRepository = transcriptionRepository;
            _meetingRepository = meetingRepository;
            _transcription = transcription;
            _recordingService = recordingService;
            _liveUpdateService = liveUpdateService;
            _logger = logger;
        }

        public async Task<TranscribeMeetingResult> Handle(
            TranscribeMeetingCommand request,
            CancellationToken ct)
        {
            if (!await _meetingRepository.CanUserViewTranscriptAsync(request.MeetingId, request.RequestedByUserId, ct))
                return new(false, null, "Only the host can transcribe this meeting.");

            var transcript = await transcriptionRepository.GetAsync(t => t.MeetingId == request.MeetingId);

            if (transcript is null)
                return new(false, null, "No recording found for this meeting.");

            if (string.IsNullOrEmpty(transcript.AudioFilePath))
                return new(false, null, "Audio file path is missing.");

            var trimmedPath = transcript.AudioFilePath.Trim();
            if (trimmedPath.StartsWith("/recordings/", StringComparison.OrdinalIgnoreCase) ||
                trimmedPath.StartsWith("recordings/", StringComparison.OrdinalIgnoreCase))
            {
                return new(false, null,
                    "Recording uses a legacy public path and is no longer accessible. Please re-record or re-upload the meeting audio.");
            }

            var absolutePath = await _recordingService.GetPathAsync(request.MeetingId, ct);

            if (string.IsNullOrEmpty(absolutePath))
                return new(false, null, "Audio file not found on disk.");

            var previousStatus = transcript.Status;
            var hasExistingTranscript = !string.IsNullOrWhiteSpace(transcript.Text);

            transcript.Status = TranscriptStatus.Transcribing;
            transcript.UpdatedAt = DateTime.UtcNow;
            await transcriptionRepository.SaveChangesAsync();

            try
            {
                // Call Whisper
                var result = await _transcription.TranscribeAsync(absolutePath, ct);

                if (string.IsNullOrWhiteSpace(result?.Text))
                {
                    _logger.LogWarning(
                        "Transcription returned empty text (no speech detected) for meeting {MeetingId}",
                        request.MeetingId);

                    if (hasExistingTranscript)
                    {
                        transcript.Status = previousStatus == TranscriptStatus.Transcribing
                            ? TranscriptStatus.Completed
                            : previousStatus;
                    }
                    else
                    {
                        transcript.Text = string.Empty;
                        transcript.Language = result?.Language;
                        transcript.Status = TranscriptStatus.Failed;
                    }

                    transcript.UpdatedAt = DateTime.UtcNow;
                    await transcriptionRepository.SaveChangesAsync();

                    _liveUpdateService.Queue(LiveTopics.Meeting(request.MeetingId), request.MeetingId, new[] { request.RequestedByUserId });

                    return new(false, null, TranscriptionMessages.NoSpeechDetected, IsNoSpeech: true);
                }

                transcript.Text = result.Text;
                transcript.Language = result.Language;
                transcript.Status = TranscriptStatus.Completed;
                transcript.UpdatedAt = DateTime.UtcNow;
                await transcriptionRepository.SaveChangesAsync();

                _liveUpdateService.Queue(LiveTopics.Meeting(request.MeetingId), request.MeetingId, new[] { request.RequestedByUserId });

                return new(true, result.Text, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transcription failed for meeting {MeetingId}", request.MeetingId);

                if (hasExistingTranscript)
                {
                    transcript.Status = previousStatus == TranscriptStatus.Transcribing
                        ? TranscriptStatus.Completed
                        : previousStatus;
                }
                else
                {
                    transcript.Text = null;
                    transcript.Status = TranscriptStatus.Failed;
                }

                transcript.UpdatedAt = DateTime.UtcNow;
                await transcriptionRepository.SaveChangesAsync();

                _liveUpdateService.Queue(LiveTopics.Meeting(request.MeetingId), request.MeetingId, new[] { request.RequestedByUserId });

                return new(false, null, TranscriptionMessages.GenericFailure);
            }
        }
    }
}