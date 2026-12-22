using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Tasks.Commands.ChangeTaskStatusCommand
{
    public class ChangeTaskStatusCommandHandler : IRequestHandler<ChangeTaskStatusCommand, Unit>
    {
        private readonly ITaskRepository taskRepository;
        private readonly ITaskPermissionService permissionService;
        private readonly ITaskLiveUpdateService taskLiveUpdateService;

        public ChangeTaskStatusCommandHandler(
            ITaskRepository taskRepository,
            ITaskPermissionService permissionService,
            ITaskLiveUpdateService taskLiveUpdateService)
        {
            this.taskRepository = taskRepository;
            this.permissionService = permissionService;
            this.taskLiveUpdateService = taskLiveUpdateService;
        }

        public async Task<Unit> Handle(ChangeTaskStatusCommand request, CancellationToken cancellationToken)
        {
            var task = await taskRepository.GetAsync(x => x.Id == request.TaskId && !x.IsDeleted);
            if (task == null)
                throw new NotFoundException("Task not found");

            var perms = await permissionService.GetPermissionsAsync(request.RequesterId, request.TaskId, cancellationToken);
            if (perms == null || !perms.CanView)
                throw new NotFoundException("Task not found");

            if (!perms.CanChangeStatus)
                throw new UnauthorizedException("You don't have permission to change the status of this task");

            task.Status = request.Status;

            taskRepository.Update(task);
            if (task.Status == Domain.Enums.TaskStatus.Done)
                await taskRepository.CancelPendingReleaseRequestsAsync(task.Id, cancellationToken);
            await taskRepository.SaveChangesAsync();

            await taskLiveUpdateService.QueueTaskUpdatedAsync(
                task.Id,
                cancellationToken: cancellationToken);

            return Unit.Value;
        }
    }
}
