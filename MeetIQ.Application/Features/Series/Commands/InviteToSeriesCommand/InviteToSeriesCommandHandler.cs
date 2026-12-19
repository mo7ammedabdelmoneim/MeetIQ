using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Series.Commands.InviteToSeriesCommand
{
    public class InviteToSeriesCommandHandler : IRequestHandler<InviteToSeriesCommand, Guid>
    {
        private readonly ISeriesRepository seriesRepository;
        private readonly IUserRepository userRepository;
        private readonly INotificationService notificationService;
        private readonly ILiveUpdateService liveUpdateService;

        public InviteToSeriesCommandHandler(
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

        public async Task<Guid> Handle(InviteToSeriesCommand request, CancellationToken cancellationToken)
        {
            var series = await seriesRepository.GetAsync(s => s.Id == request.SeriesId);
            if (series == null)
                throw new NotFoundException("Series not found");

            if (series.OwnerId != request.RequesterId)
                throw new UnauthorizedException("Only the series owner can invite members");

            var invitee = await seriesRepository.FindActiveUserByEmailAsync(request.Email);
            if (invitee == null)
                throw new BadRequestException("No active user found with this email address.");

            if (await seriesRepository.IsMemberAsync(series.Id, invitee.Value.Id))
                throw new BadRequestException("User is already a member of this series.");

            var existing = await seriesRepository.GetInvitationAsync(series.Id, invitee.Value.Id);
            Guid invitationId;

            if (existing != null)
            {
                if (existing.Status == InvitationStatus.Pending)
                    throw new BadRequestException("User already has a pending invitation to this series.");

                existing.Status = InvitationStatus.Pending;
                existing.InvitedByUserId = request.RequesterId;
                existing.InvitedAt = DateTime.UtcNow;
                existing.RespondedAt = null;

                seriesRepository.UpdateInvitation(existing);
                invitationId = existing.Id;
            }
            else
            {
                var invitation = new SeriesInvitation
                {
                    Id = Guid.NewGuid(),
                    SeriesId = series.Id,
                    InvitedUserId = invitee.Value.Id,
                    InvitedByUserId = request.RequesterId,
                    Status = InvitationStatus.Pending,
                    InvitedAt = DateTime.UtcNow
                };

                await seriesRepository.AddInvitationAsync(invitation);
                invitationId = invitation.Id;
            }

            await seriesRepository.SaveChangesAsync();

            var invitedBy = await userRepository.GetAsync(u => u.Id == request.RequesterId);

            await notificationService.NotifyAsync(
                userId: invitee.Value.Id,
                type: NotificationType.SeriesInvitation,
                title: "Series Invitation",
                message: $"{invitedBy?.FullName ?? "Someone"} invited you to join series \"{series.Name}\"",
                actionUrl: "/Series",
                referenceId: invitationId,
                referenceType: NotificationReferenceType.Series);

            liveUpdateService.Queue(LiveTopics.SeriesIndex, null, new[] { invitee.Value.Id });
            liveUpdateService.Queue(LiveTopics.Series(series.Id), series.Id, new[] { series.OwnerId });

            return invitationId;
        }
    }
}
