namespace MeetIQ.Application.Features.Tasks.Services
{
    public interface ITaskPermissionService
    {
        Task<bool> CanViewAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<bool> CanEditAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<bool> CanDeleteAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<bool> CanChangeStatusAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<bool> CanReleaseAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<bool> CanClaimAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<bool> CanAssignToAsync(string requesterId, Guid? meetingId, string? assigneeId, CancellationToken cancellationToken = default);
        Task<(bool Allowed, string? DenialReason)> CheckAssignToAsync(string requesterId, Guid? meetingId, string? assigneeId, CancellationToken cancellationToken = default);
        Task<TaskPermissions?> GetPermissionsAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<TaskPermissionContext?> GetContextAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
    }
}
