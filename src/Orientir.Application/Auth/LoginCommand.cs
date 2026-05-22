using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Domain.Enums;

namespace Orientir.Application.Auth;

// ── Request ─────────────────────────────────────────────────────────────────

/// <summary>Команда входа в систему.</summary>
/// <param name="Login">Логин пользователя.</param>
/// <param name="Password">Открытый текст пароля.</param>
public record LoginCommand(string Login, string Password) : IRequest<LoginResponseDto>;

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>Результат успешной аутентификации.</summary>
/// <param name="Token">JWT Bearer-токен.</param>
/// <param name="Role">Роль пользователя (<c>Psychologist</c> или <c>Student</c>).</param>
/// <param name="UserId">Идентификатор пользователя.</param>
/// <param name="FullName">Полное ФИО.</param>
public record LoginResponseDto(string Token, UserRole Role, int UserId, string FullName);

// ── Handler ──────────────────────────────────────────────────────────────────

/// <summary>
/// Обрабатывает команду входа согласно требованиям системного анализа:
/// <list type="number">
///   <item>Проверяет заполненность полей (до вызова этого обработчика — через FluentValidation).</item>
///   <item>Идентифицирует пользователя по логину.</item>
///   <item>Проверяет пароль.</item>
///   <item>Возвращает JWT-токен с ролью и данными пользователя.</item>
/// </list>
/// </summary>
internal sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtService jwtService)
    : IRequestHandler<LoginCommand, LoginResponseDto>
{
    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByLoginAsync(request.Login, ct);

        if (user is null)
            throw new UnauthorizedException(
                "Такого пользователя не существует. Пожалуйста, проверьте правильность ввода логина.");

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException(
                "Пароль неверный. Пожалуйста, проверьте правильность ввода пароля.");

        var token = jwtService.GenerateToken(user);
        return new LoginResponseDto(token, user.Role, user.Id, user.FullName);
    }
}
