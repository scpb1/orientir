using FluentValidation;

namespace Orientir.Application.Install.Commands;

internal sealed class BootstrapPsychologistCommandValidator : AbstractValidator<BootstrapPsychologistCommand>
{
    public BootstrapPsychologistCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(300);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(256);
    }
}
