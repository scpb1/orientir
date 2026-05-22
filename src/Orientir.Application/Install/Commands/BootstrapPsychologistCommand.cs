using MediatR;
using Orientir.Application.Common;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Install.Commands;

/// <summary>Создаёт первого психолога при пустой БД (первичная установка коробки).</summary>
public record BootstrapPsychologistCommand(string FullName, string Password) : IRequest<BootstrapPsychologistResponseDto>;

/// <param name="Login">Сгенерированный логин для входа.</param>
/// <param name="FullName">ФИО.</param>
public record BootstrapPsychologistResponseDto(string Login, string FullName);

internal sealed class BootstrapPsychologistCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher)
    : IRequestHandler<BootstrapPsychologistCommand, BootstrapPsychologistResponseDto>
{
    public async Task<BootstrapPsychologistResponseDto> Handle(
        BootstrapPsychologistCommand request,
        CancellationToken ct)
    {
        if (await userRepository.AnyPsychologistExistsAsync(ct))
        {
            throw new ConflictException(
                "Первичная установка уже выполнена: в системе есть психолог. Создайте учётные записи через поддержку или восстановите БД.");
        }

        var user = new User
        {
            FullName                    = request.FullName.Trim(),
            Login                       = string.Empty,
            PasswordHash                = passwordHasher.Hash(request.Password),
            PsychologistVisiblePassword = null,
            Role                        = UserRole.Psychologist,
        };

        await userRepository.CreateAsync(user, ct);

        user.Login = LoginGenerator.Generate(user.FullName, user.Id);
        await userRepository.UpdateAsync(user, ct);

        return new BootstrapPsychologistResponseDto(user.Login, user.FullName);
    }
}
