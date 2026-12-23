using MeetIQ.Application.Interfaces.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace MeetIQ.Infrastructure.SignalR
{
    public class LiveUpdateService : ILiveUpdateService
    {
        private readonly IHubContext<NotificationHub> hubContext;
        private readonly ILogger<LiveUpdateService> logger;
        private readonly Dictionary<(string Topic, Guid? EntityId), HashSet<string>> pending = new();

        public LiveUpdateService(
            IHubContext<NotificationHub> hubContext,
            ILogger<LiveUpdateService> logger)
        {
            this.hubContext = hubContext;
            this.logger = logger;
        }

        public void Queue(string topic, Guid? entityId, IEnumerable<string> userIds)
        {
            if (string.IsNullOrWhiteSpace(topic) || userIds == null)
                return;

            var key = (topic, entityId);
            if (!pending.TryGetValue(key, out var recipients))
            {
                recipients = new HashSet<string>(StringComparer.Ordinal);
                pending[key] = recipients;
            }

            foreach (var userId in userIds)
            {
                if (!string.IsNullOrWhiteSpace(userId))
                    recipients.Add(userId);
            }
        }

        public async Task FlushAsync(CancellationToken cancellationToken = default)
        {
            if (pending.Count == 0)
                return;

            try
            {
                foreach (var ((topic, entityId), recipients) in pending)
                {
                    var distinctUserIds = recipients
                        .Where(id => !string.IsNullOrWhiteSpace(id))
                        .Distinct(StringComparer.Ordinal)
                        .ToList();

                    if (distinctUserIds.Count == 0)
                        continue;

                    var groups = distinctUserIds
                        .Select(userId => $"user-{userId}")
                        .ToList();

                    try
                    {
                        await hubContext.Clients
                            .Groups(groups)
                            .SendAsync("LiveUpdate", new { topic, entityId }, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(
                            ex,
                            "Failed to send live update for topic {Topic} ({EntityId})",
                            topic,
                            entityId);
                    }
                }
            }
            finally
            {
                pending.Clear();
            }
        }

        public void Clear()
        {
            pending.Clear();
        }

        public Task PublishAsync(
            string topic,
            Guid? entityId,
            IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            Queue(topic, entityId, userIds);
            return FlushAsync(cancellationToken);
        }
    }
}
