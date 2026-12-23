namespace MeetIQ.Application.Interfaces.Services
{
    public interface ILiveUpdateService
    {
        void Queue(string topic, Guid? entityId, IEnumerable<string> userIds);
        Task FlushAsync(CancellationToken cancellationToken = default);
        void Clear();
        Task PublishAsync(string topic, Guid? entityId, IEnumerable<string> userIds, CancellationToken cancellationToken = default);
    }
}
