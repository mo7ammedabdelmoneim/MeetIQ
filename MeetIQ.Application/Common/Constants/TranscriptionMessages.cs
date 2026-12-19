using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Common.Constants
{
    public static class TranscriptionMessages
    {
        public const string GenericFailure = "Transcription failed, please try again";
        public const string FailureNotificationTitle = "Transcription Failed";
        public const string NoSpeechDetected = "No speech was detected in the recording.";
        public const string NoSpeechNotificationTitle = "No Speech Detected";

        public static string SanitizeNotificationMessage(
            NotificationType type,
            string? title,
            string message) =>
            type == NotificationType.SystemAlert &&
            string.Equals(title, FailureNotificationTitle, StringComparison.OrdinalIgnoreCase)
                ? GenericFailure
                : message;
    }
}
