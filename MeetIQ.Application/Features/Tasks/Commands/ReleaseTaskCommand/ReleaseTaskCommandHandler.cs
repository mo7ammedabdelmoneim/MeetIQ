using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Tasks.Commands.ReleaseTaskCommand
{
    public class ReleaseTaskCommandHandler : IRequestHandler<ReleaseTaskCommand, bool>
    {
        private readonly ITaskRepository taskRepository;
        private readonly ITaskPermissionService permissionService;
        private readonly INotificationService notificationService;
        private readonly ITaskLiveUpdateService taskLiveUpdateService;

        public ReleaseTaskCommandHandler(
            ITaskRepository taskRepository,
            ITaskPermissionService permissionService,
            INotificationService notificationService,
            ITaskLiveUpdateService taskLiveUpdateService)
        {
            this.taskRepository = taskRepository;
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

            if (!TaskPermissionRules.CanRelease(ctx))
                throw new BadRequestException("You cannot release this task.");

            var task = await taskRepository.GetAsync(
                x => x.Id == request.TaskId && !x.IsDeleted);

            if (task == null)
                throw new NotFoundException("Task not found");

            if (task.IsDeleted || task.Status == Domain.Enums.TaskStatus.Done || task.AssigneeId != request.RequesterId)
                throw new BadRequestException("This task is no longer assigned to you.");

            var target = TaskPermissionRules.ResolveReturnTarget(ctx, request.RequesterId);

            task.AssigneeId = target;
            taskRepository.Update(task);
            await taskRepository.SaveChangesAsync();

            if (!string.IsNullOrEmpty(target))
            {
                await notificationService.NotifyAsync(
                    userId: target,
                    type: NotificationType.TaskAssigned,
                    title: "Task returned",
                    message: $"\"{task.Title}\" was returned to you.",
                    actionUrl: $"/Tasks/Details/{task.Id}",
                    referenceId: task.Id,
                    referenceType: NotificationReferenceType.Task);
            }

            await taskLiveUpdateService.QueueTaskUpdatedAsync(
                task.Id,
                extraUserIds: new[] { request.RequesterId },
                cancellationToken: cancellationToken);

            return true;
        }
    }
}
