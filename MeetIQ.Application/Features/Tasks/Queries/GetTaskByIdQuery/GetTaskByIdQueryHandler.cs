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

            var perms = await _permissionService.GetPermissionsAsync(request.RequesterId, request.Id, cancellationToken);
            if (perms == null || !perms.CanView)
                throw new NotFoundException("Task not found");

            task.CanEdit = perms.CanEdit;
            task.CanDelete = perms.CanDelete;
            task.CanChangeStatus = perms.CanChangeStatus;
            task.CanClaim = perms.CanClaim;
            task.CanRelease = perms.CanRelease;
            task.IsReadOnly = perms.IsReadOnly;

            return task;
        }
    }
}
