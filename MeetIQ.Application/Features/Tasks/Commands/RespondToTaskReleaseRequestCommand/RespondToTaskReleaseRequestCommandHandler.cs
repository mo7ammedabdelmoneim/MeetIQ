using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Tasks.Commands.RespondToTaskReleaseRequestCommand
{
    public class RespondToTaskReleaseRequestCommandHandler
        : IRequestHandler<RespondToTaskReleaseRequestCommand, RespondToTaskReleaseRequestResult>
    {
        private readonly ITaskRepository taskRepository;
        private readonly ITaskPermissionService permissionService;
        private readonly INotificationService notificationService;
        private readonly ITaskLiveUpdateService taskLiveUpdateService;

        public RespondToTaskReleaseRequestCommandHandler(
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

        public async Task<RespondToTaskReleaseRequestResult> Handle(
            RespondToTaskReleaseRequestCommand request,
            CancellationToken cancellationToken)
        {
            var releaseRequest = await taskRepository.GetReleaseRequestByIdAsync(
                request.RequestId,
                cancellationToken);

            if (releaseRequest == null || releaseRequest.TaskId != request.TaskId)
                throw new NotFoundException("Release request not found.");

            if (releaseRequest.Status != TaskReleaseRequestStatus.Pending)
                throw new BadRequestException("This release request has already been handled.");

            var ctx = await permissionService.GetContextAsync(
                request.RequesterId,
                request.TaskId,
                cancellationToken);

            if (ctx == null || !TaskPermissionRules.CanView(ctx))
                throw new NotFoundException("Task not found");

            if (!TaskPermissionRules.CanRespondToReleaseRequest(
                    ctx,
                    releaseRequest.RequestedByUserId,
                    releaseRequest.ApproverUserId))
                throw new UnauthorizedException("You are not authorized to respond to this release request.");

            var task = await taskRepository.GetAsync(
                x => x.Id == request.TaskId && !x.IsDeleted);

            if (task == null)
                throw new NotFoundException("Task not found");

            if (task.Status == Domain.Enums.TaskStatus.Done ||
                task.AssigneeId != releaseRequest.RequestedByUserId)
            {
                releaseRequest.Status = TaskReleaseRequestStatus.Cancelled;
                releaseRequest.RespondedAt = DateTime.UtcNow;
                releaseRequest.RespondedByUserId = request.RequesterId;
                taskRepository.UpdateReleaseRequest(releaseRequest);
                await taskRepository.SaveChangesAsync();

                await taskLiveUpdateService.QueueTaskUpdatedAsync(
                    task.Id,
                    extraUserIds: new[] { releaseRequest.RequestedByUserId, request.RequesterId },
                    cancellationToken: cancellationToken);

                return new RespondToTaskReleaseRequestResult(false, "This task is no longer eligible for release.");
            }

            var now = DateTime.UtcNow;
            releaseRequest.Status = request.Accept
                ? TaskReleaseRequestStatus.Approved
                : TaskReleaseRequestStatus.Declined;
            releaseRequest.RespondedAt = now;
            releaseRequest.RespondedByUserId = request.RequesterId;
            taskRepository.UpdateReleaseRequest(releaseRequest);

            string? returnTarget = null;
            if (request.Accept)
            {
                returnTarget = TaskPermissionRules.ResolveReturnTarget(
                    ctx,
                    releaseRequest.RequestedByUserId);

                task.AssigneeId = returnTarget;
                taskRepository.Update(task);
            }

            await taskRepository.SaveChangesAsync();

            if (request.Accept)
            {
                var requesterCtx = await permissionService.GetContextAsync(
                    releaseRequest.RequestedByUserId,
                    task.Id,
                    cancellationToken);
                var canRequesterView = requesterCtx != null && TaskPermissionRules.CanView(requesterCtx);

                await notificationService.NotifyAsync(
                    userId: releaseRequest.RequestedByUserId,
                    type: NotificationType.TaskReleaseApproved,
                    title: "Release request approved",
                    message: $"Your request to release \"{task.Title}\" was approved.",
                    actionUrl: canRequesterView ? $"/Tasks/Details/{task.Id}" : "/Tasks",
                    referenceId: task.Id,
                    referenceType: NotificationReferenceType.Task);

                if (!string.IsNullOrEmpty(returnTarget) && returnTarget != request.RequesterId)
                {
                    await notificationService.NotifyAsync(
                        userId: returnTarget,
                        type: NotificationType.TaskAssigned,
                        title: "Task returned",
                        message: $"\"{task.Title}\" was returned to you.",
                        actionUrl: $"/Tasks/Details/{task.Id}",
                        referenceId: task.Id,
                        referenceType: NotificationReferenceType.Task);
                }
            }
            else
            {
                await notificationService.NotifyAsync(
                    userId: releaseRequest.RequestedByUserId,
                    type: NotificationType.TaskReleaseDeclined,
                    title: "Release request declined",
                    message: $"Your request to release \"{task.Title}\" was declined.",
                    actionUrl: $"/Tasks/Details/{task.Id}",
                    referenceId: task.Id,
                    referenceType: NotificationReferenceType.Task);
            }

            await taskLiveUpdateService.QueueTaskUpdatedAsync(
                task.Id,
                extraUserIds: new[] { releaseRequest.RequestedByUserId, request.RequesterId, returnTarget },
                cancellationToken: cancellationToken);

            return new RespondToTaskReleaseRequestResult(true);
        }
    }
}
