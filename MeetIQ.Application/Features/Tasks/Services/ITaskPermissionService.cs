namespace MeetIQ.Application.Features.Tasks.Services
{
    public interface ITaskPermissionService
    {
        Task<(bool Allowed, string? DenialReason)> CheckAssignToAsync(string requesterId, Guid? meetingId, string? assigneeId, CancellationToken cancellationToken = default);
        Task<TaskPermissions?> GetPermissionsAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
        Task<TaskPermissionContext?> GetContextAsync(string requesterId, Guid taskId, CancellationToken cancellationToken = default);
    }
}
