using MediatR;

namespace MeetIQ.Application.Features.Tasks.Queries.GetAssigneeOptionsQuery
{
    public class GetAssigneeOptionsQuery : IRequest<AssigneeOptionsDto>
    {
        public string RequesterId { get; set; } = string.Empty;
        public Guid? MeetingId { get; set; }
    }

    public class AssigneeOptionsDto
    {
        public bool CanAssignToOthers { get; set; }
        public List<AssigneeOptionDto> Items { get; set; } = new();
    }

    public class AssigneeOptionDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsMe { get; set; }
    }
}
