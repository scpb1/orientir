using MediatR;
using Orientir.Application.Common;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Domain.Enums;

namespace Orientir.Application.Students.Commands;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Сгенерировать новый пароль для учащегося. Открытый пароль возвращается один раз;
/// предыдущий пароль перестаёт действовать.
/// </summary>
/// <param name="StudentUserId">Идентификатор пользователя с ролью Student.</param>
public record RegenerateStudentPasswordCommand(int StudentUserId)
    : IRequest<RegenerateStudentPasswordResponseDto>;

// ── Response ─────────────────────────────────────────────────────────────────

/// <param name="Login">Логин учащегося (без изменений).</param>
/// <param name="PlainPassword">Новый пароль в открытом виде (однократно).</param>
public record RegenerateStudentPasswordResponseDto(string Login, string PlainPassword);

// ── Handler ──────────────────────────────────────────────────────────────────

internal sealed class RegenerateStudentPasswordCommandHandler(
    IStudentRepository studentRepository,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher)
    : IRequestHandler<RegenerateStudentPasswordCommand, RegenerateStudentPasswordResponseDto>
{
    public async Task<RegenerateStudentPasswordResponseDto> Handle(
        RegenerateStudentPasswordCommand request,
        CancellationToken ct)
    {
        var user = await studentRepository.GetByIdAsync(request.StudentUserId, ct)
            ?? throw new NotFoundException("Учащийся", request.StudentUserId);

        if (user.Role != UserRole.Student)
            throw new NotFoundException("Учащийся", request.StudentUserId);

        var plainPassword = PasswordGenerator.Generate();
        user.PasswordHash                 = passwordHasher.Hash(plainPassword);
        user.PsychologistVisiblePassword  = plainPassword;
        await userRepository.UpdateAsync(user, ct);

        return new RegenerateStudentPasswordResponseDto(user.Login, plainPassword);
    }
}
