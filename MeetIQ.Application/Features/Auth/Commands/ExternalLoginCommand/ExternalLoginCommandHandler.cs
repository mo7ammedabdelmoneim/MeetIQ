using MediatR;
using MeetIQ.Application.Features.Auth.DTOs;
using MeetIQ.Application.Interfaces.Services;

namespace MeetIQ.Application.Features.Auth.Commands.ExternalLoginCommand
{
    public class ExternalLoginCommandHandler : IRequestHandler<ExternalLoginCommand, AuthResponse>
    {
        private readonly IAuthService _authService;

        public ExternalLoginCommandHandler(IAuthService authService)
        {
            _authService = authService;
        }

        public async Task<AuthResponse> Handle(ExternalLoginCommand request, CancellationToken cancellationToken)
        {
            return await _authService.ExternalLoginAsync(request.Info);
        }
    }
}
