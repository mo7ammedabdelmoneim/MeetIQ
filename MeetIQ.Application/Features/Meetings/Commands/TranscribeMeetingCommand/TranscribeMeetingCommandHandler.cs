using MediatR;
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
        private readonly ITranscriptionService _transcription;
        private readonly IRecordingService _recordingService;
        private readonly ILogger<TranscribeMeetingCommandHandler> _logger;

        public TranscribeMeetingCommandHandler(
            ITranscriptRepository transcriptionRepository,
            ITranscriptionService transcription,
            IRecordingService recordingService,
            ILogger<TranscribeMeetingCommandHandler> logger)
        {
            this.transcriptionRepository = transcriptionRepository;
            _transcription = transcription;
            _recordingService = recordingService;
            _logger = logger;
        }

        public async Task<TranscribeMeetingResult> Handle(
            TranscribeMeetingCommand request,
            CancellationToken ct)
        {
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

            transcript.Status = TranscriptStatus.Transcribing;
            transcript.UpdatedAt = DateTime.UtcNow;
            await transcriptionRepository.SaveChangesAsync();

            try
            {
                // Call Whisper
                var result = await _transcription.TranscribeAsync(absolutePath, ct);

                transcript.Text = result.Text;
                transcript.Language = result.Language;
                transcript.Status = TranscriptStatus.Completed;
                transcript.UpdatedAt = DateTime.UtcNow;
                await transcriptionRepository.SaveChangesAsync();

                return new(true, result.Text, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transcription failed for meeting {MeetingId}", request.MeetingId);

                transcript.Status = TranscriptStatus.Failed;
                transcript.UpdatedAt = DateTime.UtcNow;
                await transcriptionRepository.SaveChangesAsync();

                return new(false, null, ex.Message);
            }
        }
    }
}