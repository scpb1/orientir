using FluentValidation;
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
/// Команда пакетного импорта учащихся из Excel-файла.
/// </summary>
/// <param name="FileStream">Поток Excel-файла (.xlsx).</param>
public record ImportStudentsCommand(Stream FileStream) : IRequest<IReadOnlyList<ImportStudentResultDto>>;

// ── Handler ──────────────────────────────────────────────────────────────────

/// <summary>
/// Обрабатывает импорт учащихся из Excel:
/// <list type="number">
///   <item>Разбирает файл через <see cref="IStudentImportService"/>.</item>
///   <item>Для каждой строки без ошибок разбора валидирует данные.</item>
///   <item>Создаёт учащегося по той же логике, что и <see cref="CreateStudentCommandHandler"/>.</item>
///   <item>Возвращает результат каждой строки (успех или описание ошибки).</item>
/// </list>
/// Строки с ошибками не прерывают импорт остальных.
/// </summary>
internal sealed class ImportStudentsCommandHandler(
    IStudentImportService importService,
    IStudentRepository    studentRepository,
    IUserRepository       userRepository,
    IPasswordHasher       passwordHasher,
    IValidator<CreateStudentCommand> validator)
    : IRequestHandler<ImportStudentsCommand, IReadOnlyList<ImportStudentResultDto>>
{
    public async Task<IReadOnlyList<ImportStudentResultDto>> Handle(
        ImportStudentsCommand request, CancellationToken ct)
    {
        var rows    = importService.ParseExcel(request.FileStream);
        var results = new List<ImportStudentResultDto>();
        var seenStudents = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            // Ошибка разбора самой строки Excel
            if (row.ParseError is not null)
            {
                results.Add(new ImportStudentResultDto(row.RowNumber, row.FullName, null, null, row.ParseError));
                continue;
            }

            // Собираем фиктивную команду для переиспользования логики валидации
            var command = new CreateStudentCommand(
                row.FullName!,
                row.Gender!.Value,
                row.BirthDate!.Value,
                row.EnrollmentYear!.Value,
                row.ClassLetter!.Value);

            var validation = await validator.ValidateAsync(command, ct);
            if (!validation.IsValid)
            {
                var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                results.Add(new ImportStudentResultDto(row.RowNumber, row.FullName, null, null, errors));
                continue;
            }

            var duplicateKey = BuildDuplicateKey(
                row.FullName!,
                row.BirthDate!.Value,
                row.EnrollmentYear!.Value,
                row.ClassLetter!.Value);

            if (!seenStudents.Add(duplicateKey))
            {
                results.Add(new ImportStudentResultDto(
                    row.RowNumber,
                    row.FullName,
                    null,
                    null,
                    "Дубликат в файле импорта: учащийся с такими ФИО, датой рождения и классом уже встречался выше."));
                continue;
            }

            if (await studentRepository.DuplicateProfileExistsAsync(
                    row.FullName!,
                    row.BirthDate!.Value,
                    row.EnrollmentYear!.Value,
                    row.ClassLetter!.Value,
                    ct))
            {
                results.Add(new ImportStudentResultDto(
                    row.RowNumber,
                    row.FullName,
                    null,
                    null,
                    "Учащийся с такими ФИО, датой рождения и классом уже существует в системе."));
                continue;
            }

            try
            {
                var normalizedLogin = row.RequestedLogin is null
                    ? null
                    : StudentImportCredentials.NormalizeLogin(row.RequestedLogin);

                if (normalizedLogin is not null)
                {
                    if (await userRepository.GetByLoginAsync(normalizedLogin, ct) is not null)
                    {
                        results.Add(new ImportStudentResultDto(
                            row.RowNumber,
                            row.FullName,
                            null,
                            null,
                            $"Логин «{normalizedLogin}» уже занят."));
                        continue;
                    }
                }

                var plainPassword = row.RequestedPassword ?? PasswordGenerator.Generate();

                var user = new User
                {
                    FullName                    = command.FullName,
                    Login                       = normalizedLogin ?? string.Empty,
                    PasswordHash                = passwordHasher.Hash(plainPassword),
                    PsychologistVisiblePassword = plainPassword,
                    Role                        = UserRole.Student,
                    Student      = new Student
                    {
                        Gender         = command.Gender,
                        BirthDate      = command.BirthDate,
                        EnrollmentYear = command.EnrollmentYear,
                        ClassLetter    = command.ClassLetter,
                    }
                };

                await userRepository.CreateAsync(user, ct);

                if (normalizedLogin is null)
                {
                    user.Login = LoginGenerator.Generate(user.FullName, user.Id);
                    await userRepository.UpdateAsync(user, ct);
                }

                results.Add(new ImportStudentResultDto(row.RowNumber, user.FullName, user.Login, plainPassword, null));
            }
            catch (Exception ex) when (ex.Message.Contains("duplicate") || ex.Message.Contains("уже существует"))
            {
                // Race condition: между проверкой и созданием другой запрос создал такого же студента
                results.Add(new ImportStudentResultDto(
                    row.RowNumber,
                    row.FullName,
                    null,
                    null,
                    "Учащийся с такими ФИО, датой рождения и классом уже существует в системе."));
            }
            catch (Exception ex)
            {
                results.Add(new ImportStudentResultDto(row.RowNumber, row.FullName, null, null,
                    $"Ошибка сохранения: {ex.Message}"));
            }
        }

        return results;
    }

    private static string BuildDuplicateKey(string fullName, DateOnly birthDate, int enrollmentYear, char classLetter) =>
        $"{fullName.Trim().ToLowerInvariant()}|{birthDate:yyyy-MM-dd}|{enrollmentYear}|{char.ToUpperInvariant(classLetter)}";
}
