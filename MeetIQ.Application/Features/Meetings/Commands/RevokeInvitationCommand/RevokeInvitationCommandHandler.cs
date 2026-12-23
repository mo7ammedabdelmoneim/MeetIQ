using MediatR;
using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Meetings.Commands.RevokeInvitationCommand
{
    public class RevokeInvitationCommandHandler : IRequestHandler<RevokeInvitationCommand, bool>
    {
        private readonly IMeetingRepository meetingRepository;
        private readonly ILiveUpdateService liveUpdateService;

        public RevokeInvitationCommandHandler(
            IMeetingRepository meetingRepository,
            ILiveUpdateService liveUpdateService)
        {
            this.meetingRepository = meetingRepository;
            this.liveUpdateService = liveUpdateService;
        }

        public async Task<bool> Handle(
            RevokeInvitationCommand request,
            CancellationToken cancellationToken)
        {
            var invitation = await meetingRepository.GetInvitationByIdAsync(request.InvitationId);

            if (invitation == null)
                throw new NotFoundException("Invitation not found");

            var meeting = await meetingRepository.GetAsync(x => x.Id == invitation.MeetingId);

            if (meeting?.HostId != request.HostId)
                throw new UnauthorizedException("Only the host can revoke invitations");

            meetingRepository.DeleteInvitation(invitation);
            await meetingRepository.SaveChangesAsync();

            liveUpdateService.Queue(LiveTopics.Invitations, invitation.Id, new[] { invitation.InvitedUserId });
            liveUpdateService.Queue(LiveTopics.Meeting(meeting.Id), meeting.Id, new[] { meeting.HostId });

            return true;
        }
    }
}