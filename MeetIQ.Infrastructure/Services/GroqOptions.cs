namespace MeetIQ.Infrastructure.Services
{
    public class GroqOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "openai/gpt-oss-120b";
        public string WhisperModel { get; set; } = "whisper-large-v3-turbo";
        public int MaxTokens { get; set; } = 8192;
    }
}
