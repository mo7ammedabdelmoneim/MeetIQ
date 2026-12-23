using MeetIQ.Application.Common.Results;
using MeetIQ.Application.Features.Notifications.Job.DTOs;
using MeetIQ.Application.Features.Tasks.DTOs;
using MeetIQ.Application.Features.Tasks.Queries.GetTasksQuery;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Interfaces.Repositories
{
    public interface ITaskRepository:IRepository<TaskItem>
    {
        Task<TaskDetailsDto?> GetByIdAsync(Guid id, string userId);
        Task<PagedResult<TaskListItemDto>> GetTasksAsync(GetTasksQuery query);
        Task<int> GetPendingTasksCount(string userId);

        Task<List<TaskDueDto>> GetTasksDueBetweenAsync(DateTime from, DateTime to);
        Task<List<TaskDueDto>> GetOverdueTasksAsync();
        Task<bool> WasNotifiedRecentlyAsync(Guid taskId, string recipientId, NotificationType type, int withinHours);
        Task<bool> TryClaimAsync(Guid taskId, string userId, CancellationToken cancellationToken = default);
        Task<List<string>> GetTaskAudienceUserIdsAsync(Guid taskId, bool includeSeriesMembers = false, CancellationToken cancellationToken = default);

        Task<TaskReleaseRequest?> GetPendingReleaseRequestByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default);
        Task<TaskReleaseRequest?> GetReleaseRequestByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
        Task AddReleaseRequestAsync(TaskReleaseRequest request, CancellationToken cancellationToken = default);
        void UpdateReleaseRequest(TaskReleaseRequest request);
        Task CancelPendingReleaseRequestsAsync(Guid taskId, CancellationToken cancellationToken = default);
        Task CancelPendingReleaseRequestsForSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default);
    }
}
