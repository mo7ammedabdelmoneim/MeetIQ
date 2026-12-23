using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Tasks.Commands.ClaimTaskCommand
{
    public class ClaimTaskCommandHandler : IRequestHandler<ClaimTaskCommand, bool>
    {
        private readonly ITaskRepository taskRepository;
        private readonly ITaskPermissionService permissionService;
        private readonly ITaskLiveUpdateService taskLiveUpdateService;

        public ClaimTaskCommandHandler(
            ITaskRepository taskRepository,
            ITaskPermissionService permissionService,
            ITaskLiveUpdateService taskLiveUpdateService)
        {
            this.taskRepository = taskRepository;
            this.permissionService = permissionService;
            this.taskLiveUpdateService = taskLiveUpdateService;
        }

        public async Task<bool> Handle(ClaimTaskCommand request, CancellationToken cancellationToken)
        {
            var perms = await permissionService.GetPermissionsAsync(
                request.RequesterId,
                request.TaskId,
                cancellationToken);

            if (perms == null || !perms.CanView)
                throw new NotFoundException("Task not found");

            if (!perms.CanClaim)
                throw new BadRequestException("You cannot claim this task.");

            var claimed = await taskRepository.TryClaimAsync(
                request.TaskId,
                request.RequesterId,
                cancellationToken);

            if (!claimed)
                throw new BadRequestException("This task was already claimed or is no longer available.");

            await taskLiveUpdateService.QueueTaskUpdatedAsync(
                request.TaskId,
                wasPool: true,
                cancellationToken: cancellationToken);

            return true;
        }
    }
}
