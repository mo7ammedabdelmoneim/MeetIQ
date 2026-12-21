using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Tasks.Services
{
    public class TaskLiveUpdateService : ITaskLiveUpdateService
    {
        private readonly ITaskRepository taskRepository;
        private readonly ILiveUpdateService liveUpdateService;

        public TaskLiveUpdateService(
            ITaskRepository taskRepository,
            ILiveUpdateService liveUpdateService)
        {
            this.taskRepository = taskRepository;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task QueueTaskUpdatedAsync(
            Guid taskId,
            bool wasPool = false,
            IEnumerable<string?>? extraUserIds = null,
            CancellationToken cancellationToken = default)
        {
            var audience = await taskRepository.GetTaskAudienceUserIdsAsync(
                taskId,
                includeSeriesMembers: wasPool,
                cancellationToken: cancellationToken);

            var recipients = new HashSet<string>(audience, StringComparer.Ordinal);
            if (extraUserIds != null)
            {
                foreach (var userId in extraUserIds)
                {
                    if (!string.IsNullOrWhiteSpace(userId))
                        recipients.Add(userId);
                }
            }

            if (recipients.Count == 0)
                return;

            liveUpdateService.Queue(LiveTopics.Task(taskId), taskId, recipients);
            liveUpdateService.Queue(LiveTopics.Tasks, null, recipients);
        }
    }
}
