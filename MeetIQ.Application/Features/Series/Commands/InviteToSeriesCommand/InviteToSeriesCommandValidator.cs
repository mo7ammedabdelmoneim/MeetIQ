using FluentValidation;

namespace MeetIQ.Application.Features.Series.Commands.InviteToSeriesCommand
{
    public class InviteToSeriesCommandValidator : AbstractValidator<InviteToSeriesCommand>
    {
        public InviteToSeriesCommandValidator()
        {
            RuleFor(x => x.SeriesId)
                .NotEmpty().WithMessage("SeriesId is required");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Please enter a valid email address");

            RuleFor(x => x.RequesterId)
                .NotEmpty().WithMessage("RequesterId is required");
        }
    }
}
