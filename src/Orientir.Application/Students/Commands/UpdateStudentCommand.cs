using MediatR;
using Orientir.Application.Common;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;
using Orientir.Domain.Enums;

namespace Orientir.Application.Students.Commands;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Команда редактирования данных учащегося.
/// Изменяет ФИО пользователя и анкетные данные Student.
/// Логин пересчитывается, если изменилось ФИО.
/// </summary>
/// <param name="Id">Идентификатор пользователя.</param>
/// <param name="FullName">Новое ФИО.</param>
/// <param name="Gender">Пол.</param>
/// <param name="BirthDate">Дата рождения.</param>
/// <param name="EnrollmentYear">Год поступления в 1-й класс.</param>
/// <param name="ClassLetter">Буква класса.</param>
public record UpdateStudentCommand(
    int      Id,
    string   FullName,
    Gender   Gender,
    DateOnly BirthDate,
    int      EnrollmentYear,
    char     ClassLetter)
    : IRequest<StudentDto>;

// ── Handler ──────────────────────────────────────────────────────────────────

internal sealed class UpdateStudentCommandHandler(
    IStudentRepository studentRepository,
    IUserRepository    userRepository)
    : IRequestHandler<UpdateStudentCommand, StudentDto>
{
    public async Task<StudentDto> Handle(UpdateStudentCommand request, CancellationToken ct)
    {
        var user = await studentRepository.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException("Учащийся", request.Id);

        var student = user.Student!;

        // Обновляем поля
        user.FullName          = request.FullName;
        user.Login             = LoginGenerator.Generate(request.FullName, user.Id);
        student.Gender         = request.Gender;
        student.BirthDate      = request.BirthDate;
        student.EnrollmentYear = request.EnrollmentYear;
        student.ClassLetter    = request.ClassLetter;

        await userRepository.UpdateAsync(user, ct);

        return user.ToDto();
    }
}
