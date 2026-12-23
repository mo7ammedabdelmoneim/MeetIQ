namespace MeetIQ.Application.Interfaces.Services
{
    public interface ITaskLiveUpdateService
    {
        Task QueueTaskUpdatedAsync(
            Guid taskId,
            bool wasPool = false,
            IEnumerable<string?>? extraUserIds = null,
            CancellationToken cancellationToken = default);
    }
}
