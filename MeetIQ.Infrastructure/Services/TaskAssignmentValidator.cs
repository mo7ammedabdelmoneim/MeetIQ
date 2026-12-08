using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Tasks.Services;
using SqlKata.Execution;

namespace MeetIQ.Infrastructure.Services
{
    public class TaskAssignmentValidator : ITaskAssignmentValidator
    {
        private readonly QueryFactory db;

        public TaskAssignmentValidator(QueryFactory db)
        {
            this.db = db;
        }

        public async Task<string> ValidateAndResolveAsync(
            string assigneeEmail,
            Guid? meetingId,
            string requesterId)
        {
            var assignee = await db.Query("AspNetUsers")
                .Where("NormalizedEmail", assigneeEmail.ToUpperInvariant())
                .Where("IsActive", true)
                .Select("Id")
                .FirstOrDefaultAsync<dynamic>();

            if (assignee == null)
                throw new BadRequestException("No active user found with this email address.");

            string assigneeId = assignee.Id;

            if (assigneeId == requesterId)
                return assigneeId;

            if (!meetingId.HasValue)
                throw new BadRequestException(
                    "You can only assign tasks to yourself when no meeting is selected.");

            return assigneeId;
        }
    }
}