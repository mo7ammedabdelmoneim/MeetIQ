using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Users.Commands.ToggleUserStatusCommand
{
    public class ToggleUserStatusCommandHandler : IRequestHandler<ToggleUserStatusCommand, bool>
    {
        private readonly IUserRepository userRepository;
        private readonly ITaskReassignmentService taskReassignmentService;

        public ToggleUserStatusCommandHandler(
            IUserRepository userRepository,
            ITaskReassignmentService taskReassignmentService)
        {
            this.userRepository = userRepository;
            this.taskReassignmentService = taskReassignmentService;
        }

        public async Task<bool> Handle(
            ToggleUserStatusCommand request,
            CancellationToken cancellationToken)
        {
            var user = await userRepository.GetAsync(x => x.Id == request.UserId);

            if (user == null)
                throw new NotFoundException("User not found");

            user.IsActive = !user.IsActive;

            userRepository.Update(user);
            await userRepository.SaveChangesAsync();

            if (!user.IsActive)
            {
                await taskReassignmentService.ReassignOpenTasksAsync(
                    null,
                    user.Id,
                    cancellationToken);
            }

            return user.IsActive;
        }
    }
}