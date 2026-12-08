using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MeetIQ.Application.Interfaces.Services;
using Microsoft.AspNetCore.Hosting;
using MeetIQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Infrastructure.Services
{
    public class RecordingService : IRecordingService
    {
        private readonly IWebHostEnvironment env;
        private readonly IConfiguration configuration;
        private readonly ApplicationDbContext db;
        private readonly ILogger<RecordingService> logger;

        public RecordingService(
            IWebHostEnvironment env,
            IConfiguration configuration,
            ApplicationDbContext db,
            ILogger<RecordingService> logger)
        {
            this.env = env;
            this.configuration = configuration;
            this.db = db;
            this.logger = logger;
        }

        public async Task<string> SaveAsync(
            Guid meetingId,
            IFormFile audio,
            CancellationToken ct = default)
        {
            // 1. Build destination path
            var ext = GetExtension(audio.ContentType, audio.FileName);
            var fileName = $"{meetingId}{ext}";
            var dir = GetBaseDirectory();
            Directory.CreateDirectory(dir);                        // no-op if exists

            var fullPath = Path.Combine(dir, fileName);
            var relativePath = fileName;

            // 2. Stream to disk (avoids loading 100s of MB into memory)
            await using var fs = new FileStream(
                fullPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81_920,          // 80 KB chunks
                useAsync: true);

            await audio.CopyToAsync(fs, ct);

            logger.LogInformation(
                "Recording saved for meeting {MeetingId}: {Path} ({Size:N0} bytes)",
                meetingId, relativePath, audio.Length);

            // 3. Persist the path on the Meeting entity
            //    MeetingTranscript stores the raw audio path before transcription.
            var transcript = await db.MeetingTranscripts
                .FirstOrDefaultAsync(t => t.MeetingId == meetingId, ct);

            if (transcript == null)
            {
                transcript = new MeetingTranscript
                {
                    MeetingId = meetingId,
                    AudioFilePath = relativePath,
                    CreatedAt = DateTime.UtcNow,
                    Status = TranscriptStatus.PendingTranscription
                };
                db.MeetingTranscripts.Add(transcript);
            }
            else
            {
                // Replace existing recording (re-upload scenario)
                transcript.AudioFilePath = relativePath;
                transcript.Status = TranscriptStatus.PendingTranscription;
                transcript.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(ct);

            return relativePath;
        }

        public async Task<string?> GetPathAsync(Guid meetingId, CancellationToken ct = default)
        {
            var transcript = await db.MeetingTranscripts
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.MeetingId == meetingId, ct);

            if (string.IsNullOrWhiteSpace(transcript?.AudioFilePath))
                return null;

            var storedPath = transcript.AudioFilePath.Trim();
            if (storedPath.StartsWith("/recordings/", StringComparison.OrdinalIgnoreCase) ||
                storedPath.StartsWith("recordings/", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var normalizedRelativePath = storedPath
                .TrimStart('/', '\\')
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);

            var baseDir = Path.GetFullPath(GetBaseDirectory());
            var fullPath = Path.GetFullPath(Path.Combine(baseDir, normalizedRelativePath));

            if (!fullPath.StartsWith(baseDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return null;

            return File.Exists(fullPath) ? fullPath : null;
        }

        // Helpers 

        private string GetBaseDirectory()
        {
            var configuredPath = configuration["Storage:RecordingsPath"];
            if (string.IsNullOrWhiteSpace(configuredPath))
                return Path.Combine(env.ContentRootPath, "App_Data", "recordings");

            return Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(env.ContentRootPath, configuredPath);
        }

        private static string GetExtension(string contentType, string fileName)
        {
            // Prefer content-type; fall back to file extension from the original name
            return contentType switch
            {
                "audio/webm" => ".webm",
                "audio/ogg" => ".ogg",
                "audio/mp4" or "audio/mpeg" => ".mp4",
                "audio/wav" => ".wav",
                _ => Path.GetExtension(fileName).ToLowerInvariant() is { Length: > 0 } ext
                         ? ext
                         : ".webm"             
            };
        }
    }
}