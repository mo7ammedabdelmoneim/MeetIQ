using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Tasks.Commands.DeleteTaskCommand
{
    public class DeleteTaskCommandHandler : IRequestHandler<DeleteTaskCommand, Unit>
    {
        private readonly ITaskRepository repo;
        private readonly ITaskPermissionService permissionService;
        private readonly ITaskLiveUpdateService taskLiveUpdateService;

        public DeleteTaskCommandHandler(
            ITaskRepository repo,
            ITaskPermissionService permissionService,
            ITaskLiveUpdateService taskLiveUpdateService)
        {
            this.repo = repo;
            this.permissionService = permissionService;
            this.taskLiveUpdateService = taskLiveUpdateService;
        }

        public async Task<Unit> Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
        {
            var task = await repo.GetAsync(x => x.Id == request.TaskId && !x.IsDeleted);
            if (task == null)
                throw new NotFoundException("Task not found");

            var perms = await permissionService.GetPermissionsAsync(request.RequesterId, request.TaskId, cancellationToken);
            if (perms == null || !perms.CanView)
                throw new NotFoundException("Task not found");

            if (!perms.CanDelete)
                throw new UnauthorizedException("You don't have permission to delete this task");

            // Soft delete
            task.IsDeleted = true;
            task.DeletedAt = DateTime.UtcNow;

            repo.Update(task);
            await repo.CancelPendingReleaseRequestsAsync(task.Id, cancellationToken);
            await repo.SaveChangesAsync();

            await taskLiveUpdateService.QueueTaskUpdatedAsync(
                task.Id,
                cancellationToken: cancellationToken);

            return Unit.Value;
        }
    }
}
