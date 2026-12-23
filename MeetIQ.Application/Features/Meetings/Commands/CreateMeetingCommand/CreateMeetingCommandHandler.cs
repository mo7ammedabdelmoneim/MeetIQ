using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Meetings.Commands.CreateMeetingCommand
{
    public class CreateMeetingCommandHandler : IRequestHandler<CreateMeetingCommand, Guid>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly IUserRepository userRepository;
        private readonly ISeriesRepository seriesRepository;
        private readonly ILiveUpdateService liveUpdateService;

        public CreateMeetingCommandHandler(
            IMeetingRepository meetingRepository,
            IUserRepository userRepository,
            ISeriesRepository seriesRepository,
            ILiveUpdateService liveUpdateService)
        {
            this.meetingRepository = meetingRepository;
            this.userRepository = userRepository;
            this.seriesRepository = seriesRepository;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<Guid> Handle(
            CreateMeetingCommand request,
            CancellationToken cancellationToken)
        {
            var host = await userRepository.GetAsync(x => x.Id == request.HostId);
            if (host == null)
                throw new NotFoundException("Host user not found");

            if (!host.IsActive)
                throw new UnauthorizedException("Your account is inactive.");

            if (request.SeriesId.HasValue)
            {
                var series = await seriesRepository.GetAsync(s => s.Id == request.SeriesId.Value);
                if (series == null)
                    throw new NotFoundException("Series not found");

                var isActiveMember = await seriesRepository.IsActiveMemberAsync(
                    request.SeriesId.Value,
                    request.HostId,
                    cancellationToken);
                if (!isActiveMember)
                    throw new UnauthorizedException("You must be an active member of the series to create a meeting in it");
            }

            // Generate a unique Jitsi room id: slugified title + short guid
            var slug = new string(request.Title
                .ToLower()
                .Where(c => char.IsLetterOrDigit(c) || c == ' ')
                .ToArray())
                .Replace(' ', '-');

            var jitsiRoomId = $"meetiq-{slug}-{Guid.NewGuid().ToString("N")[..8]}";

            var now = DateTime.UtcNow;

            var meeting = new Meeting
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                JitsiRoomId = jitsiRoomId,
                ScheduledAt = request.StartImmediately ? now : request.ScheduledAt,
                StartedAt = request.StartImmediately ? now : null,
                Status = request.StartImmediately ? MeetingStatus.InProgress : MeetingStatus.Scheduled,
                HostId = request.HostId,
                SeriesId = request.SeriesId,
                CreatedAt = now
            };

            await meetingRepository.AddAsync(meeting);
            await meetingRepository.SaveChangesAsync();

            if (request.SeriesId.HasValue)
            {
                var memberIds = await seriesRepository.GetMemberIdsAsync(request.SeriesId.Value);
                liveUpdateService.Queue(LiveTopics.Series(request.SeriesId.Value), request.SeriesId.Value, memberIds);
            }

            var viewerIds = await meetingRepository.GetMeetingViewerUserIdsAsync(meeting.Id, cancellationToken);
            liveUpdateService.Queue(LiveTopics.Meetings, meeting.Id, viewerIds);

            return meeting.Id;
        }
    }
}