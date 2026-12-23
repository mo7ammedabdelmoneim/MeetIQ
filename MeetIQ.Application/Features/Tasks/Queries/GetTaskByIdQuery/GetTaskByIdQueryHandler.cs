using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.DTOs;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Application.Features.Tasks.Queries.GetTaskByIdQuery
{
    public class GetTaskByIdQueryHandler : IRequestHandler<GetTaskByIdQuery, TaskDetailsDto?>
    {
        private readonly ITaskRepository _repo;
        private readonly ITaskPermissionService _permissionService;

        public GetTaskByIdQueryHandler(ITaskRepository repo, ITaskPermissionService permissionService)
        {
            _repo = repo;
            _permissionService = permissionService;
        }

        public async Task<TaskDetailsDto?> Handle(GetTaskByIdQuery request, CancellationToken cancellationToken)
        {
            var task = await _repo.GetByIdAsync(request.Id, request.RequesterId);

            if (task == null)
                throw new NotFoundException("Task not found");

            var ctx = await _permissionService.GetContextAsync(request.RequesterId, request.Id, cancellationToken);
            if (ctx == null || !TaskPermissionRules.CanView(ctx))
                throw new NotFoundException("Task not found");

            var perms = TaskPermissionRules.Evaluate(ctx);

            task.CanEdit = perms.CanEdit;
            task.CanDelete = perms.CanDelete;
            task.CanChangeStatus = perms.CanChangeStatus;
            task.CanClaim = perms.CanClaim;
            task.CanRelease = perms.CanRelease;
            task.HasPendingReleaseRequest = ctx.HasPendingReleaseRequest;
            task.IsReadOnly = perms.IsReadOnly;

            if (ctx.HasPendingReleaseRequest)
            {
                var pending = await _repo.GetPendingReleaseRequestByTaskIdAsync(request.Id, cancellationToken);
                if (pending != null)
                {
                    task.PendingReleaseRequestId = pending.Id;
                    task.ReleaseRequestedByName = pending.RequestedBy?.FullName;
                    task.CanRespondToReleaseRequest = TaskPermissionRules.CanRespondToReleaseRequest(
                        ctx,
                        pending.RequestedByUserId,
                        pending.ApproverUserId);
                }
            }

            return task;
        }
    }
}
