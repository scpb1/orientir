using FluentValidation;
using Orientir.Application.Students.Commands;
using Orientir.Domain.Enums;

namespace Orientir.Application.Students.Validators;

/// <summary>
/// Валидатор команды создания учащегося.
/// </summary>
internal sealed class CreateStudentValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("ФИО обязательно для заполнения.")
            .MaximumLength(300).WithMessage("ФИО не должно превышать 300 символов.");

        RuleFor(x => x.Gender)
            .Must(g => g is Gender.Male or Gender.Female)
            .WithMessage("Укажите пол: Male или Female.");

        RuleFor(x => x.BirthDate)
            .NotEmpty().WithMessage("Дата рождения обязательна.")
            .LessThan(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Дата рождения должна быть в прошлом.");

        RuleFor(x => x.EnrollmentYear)
            .InclusiveBetween(2000, DateTime.Today.Year)
            .WithMessage($"Год поступления должен быть между 2000 и {DateTime.Today.Year}.");

        RuleFor(x => x.ClassLetter)
            .Must(c => char.IsLetter(c))
            .WithMessage("Буква класса должна быть буквой.");
    }
}

/// <summary>
/// Валидатор команды редактирования учащегося.
/// Аналогичен валидатору создания, но также проверяет Id.
/// </summary>
internal sealed class UpdateStudentValidator : AbstractValidator<UpdateStudentCommand>
{
    public UpdateStudentValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Некорректный идентификатор учащегося.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("ФИО обязательно для заполнения.")
            .MaximumLength(300).WithMessage("ФИО не должно превышать 300 символов.");

        RuleFor(x => x.Gender)
            .Must(g => g is Gender.Male or Gender.Female)
            .WithMessage("Укажите пол: Male или Female.");

        RuleFor(x => x.BirthDate)
            .NotEmpty().WithMessage("Дата рождения обязательна.")
            .LessThan(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Дата рождения должна быть в прошлом.");

        RuleFor(x => x.EnrollmentYear)
            .InclusiveBetween(2000, DateTime.Today.Year)
            .WithMessage($"Год поступления должен быть между 2000 и {DateTime.Today.Year}.");

        RuleFor(x => x.ClassLetter)
            .Must(c => char.IsLetter(c))
            .WithMessage("Буква класса должна быть буквой.");
    }
}
