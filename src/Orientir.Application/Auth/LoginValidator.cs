using FluentValidation;

namespace Orientir.Application.Auth;

/// <summary>
/// Валидатор команды входа.
/// Проверяет заполненность полей до обращения к базе данных,
/// возвращая ошибку «Необходимо заполнить все поля» согласно ТЗ.
/// </summary>
internal sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Login)
            .NotEmpty()
            .WithMessage("Необходимо заполнить все поля.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Необходимо заполнить все поля.");
    }
}
