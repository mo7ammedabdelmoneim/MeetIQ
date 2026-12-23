using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Series.Commands.RespondToSeriesInvitationCommand
{
    public class RespondToSeriesInvitationCommandHandler : IRequestHandler<RespondToSeriesInvitationCommand, bool>
    {
        private readonly ISeriesRepository seriesRepository;
        private readonly IUserRepository userRepository;
        private readonly INotificationService notificationService;
        private readonly ILiveUpdateService liveUpdateService;

        public RespondToSeriesInvitationCommandHandler(
            ISeriesRepository seriesRepository,
            IUserRepository userRepository,
            INotificationService notificationService,
            ILiveUpdateService liveUpdateService)
        {
            this.seriesRepository = seriesRepository;
            this.userRepository = userRepository;
            this.notificationService = notificationService;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<bool> Handle(RespondToSeriesInvitationCommand request, CancellationToken cancellationToken)
        {
            var invitation = await seriesRepository.GetInvitationByIdAsync(request.InvitationId);
            if (invitation == null)
                throw new NotFoundException("Invitation not found");

            if (invitation.InvitedUserId != request.RequesterId)
                throw new UnauthorizedException("You can only respond to your own invitations");

            if (invitation.Status != InvitationStatus.Pending)
                throw new BadRequestException("Invitation has already been responded to");

            var series = await seriesRepository.GetAsync(s => s.Id == invitation.SeriesId);
            if (series == null)
                throw new NotFoundException("Series not found");

            var now = DateTime.UtcNow;
            invitation.Status = request.Accept ? InvitationStatus.Accepted : InvitationStatus.Declined;
            invitation.RespondedAt = now;
            seriesRepository.UpdateInvitation(invitation);

            if (request.Accept && !await seriesRepository.IsMemberAsync(series.Id, request.RequesterId))
            {
                await seriesRepository.AddMemberAsync(new SeriesMember
                {
                    SeriesId = series.Id,
                    UserId = request.RequesterId,
                    JoinedAt = now
                });
            }

            await seriesRepository.SaveChangesAsync();

            var responder = await userRepository.GetAsync(u => u.Id == request.RequesterId);

            await notificationService.NotifyAsync(
                userId: series.OwnerId,
                type: NotificationType.SeriesInvitationResponse,
                title: request.Accept ? "Series Invitation Accepted" : "Series Invitation Declined",
                message: $"{responder?.FullName ?? "Someone"} {(request.Accept ? "accepted" : "declined")} your invitation to series \"{series.Name}\"",
                actionUrl: $"/Series/Details/{series.Id}",
                referenceId: series.Id,
                referenceType: NotificationReferenceType.Series);

            var memberIds = await seriesRepository.GetMemberIdsAsync(series.Id);
            liveUpdateService.Queue(LiveTopics.Series(series.Id), series.Id, memberIds.Append(series.OwnerId));
            liveUpdateService.Queue(LiveTopics.SeriesIndex, null, new[] { request.RequesterId });
            if (request.Accept)
                liveUpdateService.Queue(LiveTopics.Meetings, null, new[] { request.RequesterId });

            return true;
        }
    }
}
