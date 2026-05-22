using MediatR;
using Orientir.Application.Common;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Students.Commands;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Команда создания нового учащегося.
/// После выполнения возвращает профиль и сгенерированный пароль в открытом виде —
/// психолог должен передать его ученику.
/// </summary>
/// <param name="FullName">Полное ФИО.</param>
/// <param name="Gender">Пол.</param>
/// <param name="BirthDate">Дата рождения.</param>
/// <param name="EnrollmentYear">Год поступления в 1-й класс.</param>
/// <param name="ClassLetter">Буква класса (А, Б, В...).</param>
public record CreateStudentCommand(
    string   FullName,
    Gender   Gender,
    DateOnly BirthDate,
    int      EnrollmentYear,
    char     ClassLetter)
    : IRequest<CreateStudentResponseDto>;

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>
/// Результат создания учащегося: полный профиль + пароль в открытом виде.
/// </summary>
/// <param name="Student">Профиль созданного учащегося.</param>
/// <param name="PlainPassword">Автогенерированный пароль (дублируется в ответе и сохраняется для кабинета психолога).</param>
public record CreateStudentResponseDto(StudentDto Student, string PlainPassword);

// ── Handler ──────────────────────────────────────────────────────────────────

/// <summary>
/// Обрабатывает создание учащегося в два шага:
/// <list type="number">
///   <item>Сохраняет пользователя с временным пустым логином — БД возвращает Id.</item>
///   <item>Генерирует логин по формуле <c>фамилия_строчными + userId</c> и обновляет запись.</item>
/// </list>
/// </summary>
internal sealed class CreateStudentCommandHandler(
    IStudentRepository studentRepository,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher)
    : IRequestHandler<CreateStudentCommand, CreateStudentResponseDto>
{
    public async Task<CreateStudentResponseDto> Handle(
        CreateStudentCommand request, CancellationToken ct)
    {
        var normalizedClassLetter = char.ToUpperInvariant(request.ClassLetter);

        // Проверка дубликата перед созданием (оптимизация для быстрого отказа)
        if (await studentRepository.DuplicateProfileExistsAsync(
                request.FullName,
                request.BirthDate,
                request.EnrollmentYear,
                normalizedClassLetter,
                ct))
        {
            throw new AppException("Учащийся с такими ФИО, датой рождения и классом уже существует.");
        }

        var plainPassword = PasswordGenerator.Generate();

        var user = new User
        {
            FullName                     = request.FullName,
            Login                        = string.Empty,   // заполняется после получения Id
            PasswordHash                 = passwordHasher.Hash(plainPassword),
            PsychologistVisiblePassword  = plainPassword,
            Role                         = UserRole.Student,
            Student      = new Student
            {
                Gender         = request.Gender,
                BirthDate      = request.BirthDate,
                EnrollmentYear = request.EnrollmentYear,
                ClassLetter    = normalizedClassLetter,
            }
        };

        try
        {
            // Шаг 1 — сохранить, получить Id
            await userRepository.CreateAsync(user, ct);

            // Шаг 2 — проставить логин и сохранить снова
            user.Login = LoginGenerator.Generate(user.FullName, user.Id);
            await userRepository.UpdateAsync(user, ct);
        }
        catch (Exception ex) when (ex.Message.Contains("duplicate") || ex.Message.Contains("уже существует"))
        {
            // Race condition: между проверкой и созданием другой запрос создал такого же студента
            // Повторяем проверку для точного сообщения об ошибке
            if (await studentRepository.DuplicateProfileExistsAsync(
                    request.FullName,
                    request.BirthDate,
                    request.EnrollmentYear,
                    normalizedClassLetter,
                    ct))
            {
                throw new AppException("Учащийся с такими ФИО, датой рождения и классом уже существует.");
            }

            // Если дубликат не найден, значит это другая ошибка
            throw;
        }

        return new CreateStudentResponseDto(user.ToDto(), plainPassword);
    }
}
