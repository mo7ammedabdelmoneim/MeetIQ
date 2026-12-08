using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Tasks.Commands.UpdateTaskCommand
{
    public class UpdateTaskCommandHandler : IRequestHandler<UpdateTaskCommand, bool>
    {
        private readonly ITaskRepository taskRepository;
        private readonly ITaskAssignmentValidator assignmentValidator;
        private readonly INotificationService notificationService;

        public UpdateTaskCommandHandler(
            ITaskRepository taskRepository,
            ITaskAssignmentValidator assignmentValidator,
            INotificationService notificationService)
        {
            this.taskRepository = taskRepository;
            this.assignmentValidator = assignmentValidator;
            this.notificationService = notificationService;
        }

        public async Task<bool> Handle(
            UpdateTaskCommand request,
            CancellationToken cancellationToken)
        {
            var task = await taskRepository.GetAsync(
                x => x.Id == request.TaskId && !x.IsDeleted);

            if (task == null)
                throw new NotFoundException("Task not found");

            // Only creator or assignee can update
            if (task.UserId != request.RequesterId &&
                task.AssigneeId != request.RequesterId)
                throw new UnauthorizedException("You don't have permission to update this task");

            task.Title = request.Title;
            task.Description = request.Description;
            task.Priority = request.Priority;
            task.Status = request.Status;
            task.DueDate = request.DueDate;

            var previousAssigneeId = task.AssigneeId;

            // Assignee 
            if (request.ClearAssignee)
            {
                task.AssigneeId = null;
            }
            else if (!string.IsNullOrEmpty(request.AssigneeEmail))
            {
                task.AssigneeId = await assignmentValidator.ValidateAndResolveAsync(
                    request.AssigneeEmail,
                    task.MeetingId,
                    request.RequesterId);
            }

            taskRepository.Update(task);
            await taskRepository.SaveChangesAsync();

            if (!string.IsNullOrEmpty(task.AssigneeId) &&
                task.AssigneeId != previousAssigneeId &&
                task.AssigneeId != request.RequesterId)
            {
                await notificationService.NotifyAsync(
                    userId: task.AssigneeId,
                    type: NotificationType.TaskAssigned,
                    title: "New Task Assigned",
                    message: $"You have been assigned to \"{task.Title}\".",
                    actionUrl: $"/Tasks/Details/{task.Id}",
                    referenceId: task.Id,
                    referenceType: NotificationReferenceType.Task);
            }

            return true;
        }
    }
}