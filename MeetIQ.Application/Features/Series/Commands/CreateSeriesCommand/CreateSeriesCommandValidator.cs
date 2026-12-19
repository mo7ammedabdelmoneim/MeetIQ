using FluentValidation;

namespace MeetIQ.Application.Features.Series.Commands.CreateSeriesCommand
{
    public class CreateSeriesCommandValidator : AbstractValidator<CreateSeriesCommand>
    {
        public CreateSeriesCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Series name is required")
                .MaximumLength(100).WithMessage("Series name cannot exceed 100 characters");

            RuleFor(x => x.RequesterId)
                .NotEmpty().WithMessage("RequesterId is required");
        }
    }
}
