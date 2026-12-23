using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using MeetIQ.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetIQ.Infrastructure.Services
{
    /// <summary>
    /// Transcribes meeting audio via Groq's Whisper API (whisper-large-v3-turbo)
    /// and automatically falls back to local <see cref="WhisperTranscriptionService"/>
    /// if the API key is missing, the file exceeds Groq's upload limit, or the request fails.
    /// </summary>
    public class GroqTranscriptionService : ITranscriptionService
    {
        private const string GroqAudioUrl = "https://api.groq.com/openai/v1/audio/transcriptions";
        private const long MaxGroqAudioBytes = 25L * 1024 * 1024; // 25 MB standard limit

        private readonly GroqOptions _opts;
        private readonly HttpClient _http;
        private readonly WhisperTranscriptionService _fallback;
        private readonly ILogger<GroqTranscriptionService> _logger;

        public GroqTranscriptionService(
            IOptions<GroqOptions> opts,
            HttpClient http,
            WhisperTranscriptionService fallback,
            ILogger<GroqTranscriptionService> logger)
        {
            _opts = opts.Value;
            _http = http;
            _fallback = fallback;
            _logger = logger;
        }

        public async Task<TranscriptionResult> TranscribeAsync(
            string audioFilePath,
            CancellationToken ct = default)
        {
            if (!File.Exists(audioFilePath))
                throw new FileNotFoundException("Audio file not found.", audioFilePath);

            if (string.IsNullOrWhiteSpace(_opts.ApiKey))
            {
                _logger.LogInformation("Groq API key not configured; using local Whisper fallback.");
                return await _fallback.TranscribeAsync(audioFilePath, ct);
            }

            var fileLength = new FileInfo(audioFilePath).Length;
            if (fileLength > MaxGroqAudioBytes)
            {
                _logger.LogWarning(
                    "Audio file {File} is {Size:N0} bytes (> 25 MB Groq limit); using local Whisper fallback.",
                    audioFilePath, fileLength);
                return await _fallback.TranscribeAsync(audioFilePath, ct);
            }

            var model = string.IsNullOrWhiteSpace(_opts.WhisperModel)
                ? "whisper-large-v3-turbo"
                : _opts.WhisperModel;

            _logger.LogInformation(
                "Starting Groq Whisper transcription: {File} (model={Model}, size={Size:N0} bytes)",
                audioFilePath, model, fileLength);

            try
            {
                await using var fileStream = File.OpenRead(audioFilePath);
                using var form = new MultipartFormDataContent();

                var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetContentType(audioFilePath));
                form.Add(fileContent, "file", Path.GetFileName(audioFilePath));
                form.Add(new StringContent(model), "model");
                form.Add(new StringContent("verbose_json"), "response_format");
                form.Add(new StringContent("0"), "temperature");

                using var request = new HttpRequestMessage(HttpMethod.Post, GroqAudioUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opts.ApiKey);
                request.Content = form;

                using var response = await _http.SendAsync(request, ct);
                var body = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Groq Whisper API returned {Status}: {Body}. Falling back to local Whisper.",
                        response.StatusCode, body);
                    return await _fallback.TranscribeAsync(audioFilePath, ct);
                }

                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                var text = root.TryGetProperty("text", out var textProp)
                    ? (textProp.GetString() ?? string.Empty).Trim()
                    : string.Empty;

                var language = root.TryGetProperty("language", out var langProp)
                    ? (langProp.GetString() ?? "unknown")
                    : "unknown";

                var duration = root.TryGetProperty("duration", out var durProp) && durProp.ValueKind == JsonValueKind.Number
                    ? durProp.GetDouble()
                    : 0d;

                _logger.LogInformation(
                    "Groq transcription done in {Sec}s — {Chars} chars, language={Lang}",
                    duration.ToString("0.00", CultureInfo.InvariantCulture), text.Length, language);

                return new TranscriptionResult(text, language, duration);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Groq Whisper transcription failed for {File}; falling back to local Whisper.",
                    audioFilePath);
                return await _fallback.TranscribeAsync(audioFilePath, ct);
            }
        }

        private static string GetContentType(string path) =>
            Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".webm" => "audio/webm",
                ".ogg" => "audio/ogg",
                ".mp4" or ".m4a" => "audio/mp4",
                ".mp3" => "audio/mpeg",
                ".wav" => "audio/wav",
                _ => "application/octet-stream"
            };
    }
}
