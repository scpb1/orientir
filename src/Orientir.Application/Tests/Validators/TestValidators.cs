using FluentValidation;
using Orientir.Application.Tests.Commands;

namespace Orientir.Application.Tests.Validators;

internal sealed class UpdateTestValidator : AbstractValidator<UpdateTestCommand>
{
    public UpdateTestValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Некорректный идентификатор теста.");

        RuleFor(x => x.OwnerId)
            .GreaterThan(0).WithMessage("Не удалось определить владельца теста.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название теста обязательно для заполнения.")
            .MaximumLength(300).WithMessage("Название теста не должно превышать 300 символов.");

        RuleFor(x => x.Description)
            .MaximumLength(10_000).WithMessage("Описание теста не должно превышать 10000 символов.")
            .When(x => x.Description is not null);
    }
}
