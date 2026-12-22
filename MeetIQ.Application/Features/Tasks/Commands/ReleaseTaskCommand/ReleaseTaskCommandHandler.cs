using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Tasks.Commands.ReleaseTaskCommand
{
    public class ReleaseTaskCommandHandler : IRequestHandler<ReleaseTaskCommand, bool>
    {
        private readonly ITaskRepository taskRepository;
        private readonly IUserRepository userRepository;
        private readonly ITaskPermissionService permissionService;
        private readonly INotificationService notificationService;
        private readonly ITaskLiveUpdateService taskLiveUpdateService;

        public ReleaseTaskCommandHandler(
            ITaskRepository taskRepository,
            IUserRepository userRepository,
            ITaskPermissionService permissionService,
            INotificationService notificationService,
            ITaskLiveUpdateService taskLiveUpdateService)
        {
            this.taskRepository = taskRepository;
            this.userRepository = userRepository;
            this.permissionService = permissionService;
            this.notificationService = notificationService;
            this.taskLiveUpdateService = taskLiveUpdateService;
        }

        public async Task<bool> Handle(ReleaseTaskCommand request, CancellationToken cancellationToken)
        {
            var ctx = await permissionService.GetContextAsync(
                request.RequesterId,
                request.TaskId,
                cancellationToken);

            if (ctx == null || !TaskPermissionRules.CanView(ctx))
                throw new NotFoundException("Task not found");

            if (ctx.HasPendingReleaseRequest)
                throw new BadRequestException("A release request is already pending for this task.");

            if (!TaskPermissionRules.CanRelease(ctx))
                throw new BadRequestException("You cannot release this task.");

            var task = await taskRepository.GetAsync(
                x => x.Id == request.TaskId && !x.IsDeleted);

            if (task == null)
                throw new NotFoundException("Task not found");

            if (task.IsDeleted || task.Status == Domain.Enums.TaskStatus.Done || task.AssigneeId != request.RequesterId)
                throw new BadRequestException("This task is no longer assigned to you.");

            var approverId = TaskPermissionRules.ResolveReleaseApprover(ctx, request.RequesterId);

            // If there is no other active creator/owner (e.g. series owner releasing an AI-generated task),
            // release directly to the pool.
            if (string.IsNullOrEmpty(approverId))
            {
                var target = TaskPermissionRules.ResolveReturnTarget(ctx, request.RequesterId);
                task.AssigneeId = target;
                taskRepository.Update(task);
                await taskRepository.SaveChangesAsync();

                await taskLiveUpdateService.QueueTaskUpdatedAsync(
                    task.Id,
                    extraUserIds: new[] { request.RequesterId },
                    cancellationToken: cancellationToken);

                return true;
            }

            var releaseRequest = new TaskReleaseRequest
            {
                Id = Guid.NewGuid(),
                TaskId = task.Id,
                RequestedByUserId = request.RequesterId,
                ApproverUserId = approverId,
                Status = TaskReleaseRequestStatus.Pending,
                RequestedAt = DateTime.UtcNow
            };

            await taskRepository.AddReleaseRequestAsync(releaseRequest, cancellationToken);
            await taskRepository.SaveChangesAsync();

            var requester = await userRepository.GetUserByIdAsync(request.RequesterId);
            var requesterName = requester?.FullName ?? "A member";

            await notificationService.NotifyAsync(
                userId: approverId,
                type: NotificationType.TaskReleaseRequested,
                title: "Task release requested",
                message: $"{requesterName} requested to release \"{task.Title}\".",
                actionUrl: $"/Tasks/Details/{task.Id}",
                referenceId: task.Id,
                referenceType: NotificationReferenceType.Task);

            await taskLiveUpdateService.QueueTaskUpdatedAsync(
                task.Id,
                extraUserIds: new[] { request.RequesterId, approverId },
                cancellationToken: cancellationToken);

            return false;
        }
    }
}
