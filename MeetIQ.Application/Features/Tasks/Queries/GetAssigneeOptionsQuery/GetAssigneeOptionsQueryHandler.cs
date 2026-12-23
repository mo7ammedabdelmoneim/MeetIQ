using MediatR;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Application.Features.Tasks.Queries.GetAssigneeOptionsQuery
{
    public class GetAssigneeOptionsQueryHandler
        : IRequestHandler<GetAssigneeOptionsQuery, AssigneeOptionsDto>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly ISeriesRepository seriesRepository;
        private readonly IUserRepository userRepository;
        private readonly ITaskPermissionService permissionService;

        public GetAssigneeOptionsQueryHandler(
            IMeetingRepository meetingRepository,
            ISeriesRepository seriesRepository,
            IUserRepository userRepository,
            ITaskPermissionService permissionService)
        {
            this.meetingRepository = meetingRepository;
            this.seriesRepository = seriesRepository;
            this.userRepository = userRepository;
            this.permissionService = permissionService;
        }

        public async Task<AssigneeOptionsDto> Handle(
            GetAssigneeOptionsQuery request,
            CancellationToken cancellationToken)
        {
            if (request.MeetingId.HasValue)
            {
                var canView = await meetingRepository.CanUserViewMeetingAsync(
                    request.MeetingId.Value,
                    request.RequesterId,
                    cancellationToken: cancellationToken);

                if (canView)
                {
                    var meeting = await meetingRepository.GetAsync(m => m.Id == request.MeetingId.Value);
                    if (meeting?.SeriesId != null)
                    {
                        var series = await seriesRepository.GetAsync(s => s.Id == meeting.SeriesId.Value);
                        var (allowed, _) = await permissionService.CheckAssignToAsync(
                            request.RequesterId,
                            request.MeetingId,
                            null,
                            cancellationToken);

                        if (allowed && series != null && series.OwnerId == request.RequesterId)
                        {
                            var members = await seriesRepository.GetActiveMembersAsync(
                                meeting.SeriesId.Value,
                                cancellationToken);

                            foreach (var m in members)
                                m.IsMe = m.Id == request.RequesterId;

                            return new AssigneeOptionsDto
                            {
                                CanAssignToOthers = true,
                                Items = members
                            };
                        }
                    }
                }
            }

            var me = await userRepository.GetUserByIdAsync(request.RequesterId);
            var items = new List<AssigneeOptionDto>();
            if (me != null)
            {
                items.Add(new AssigneeOptionDto
                {
                    Id = me.Id,
                    FullName = me.FullName,
                    Email = me.Email,
                    IsMe = true
                });
            }

            return new AssigneeOptionsDto
            {
                CanAssignToOthers = false,
                Items = items
            };
        }
    }
}
