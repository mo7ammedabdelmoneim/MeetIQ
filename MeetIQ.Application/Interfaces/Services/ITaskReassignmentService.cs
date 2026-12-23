namespace MeetIQ.Application.Interfaces.Services
{
    public interface ITaskReassignmentService
    {
        Task ReassignOpenTasksAsync(
            Guid? seriesId,
            string leavingUserId,
            CancellationToken cancellationToken = default);
    }
}
