using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Enums;
using Orientir.Infrastructure.Settings;

namespace Orientir.Desktop.Services;

internal sealed class CurrentUserContext(IOptions<JwtSettings> jwtOptions) : ICurrentUserContext
{
    private readonly JwtSettings _settings = jwtOptions.Value;

    public int? UserId { get; private set; }
    public UserRole? Role { get; private set; }

    public void Clear()
    {
        UserId = null;
        Role = null;
    }

    public void SetFromToken(string? token)
    {
        Clear();

        if (string.IsNullOrWhiteSpace(token))
            return;

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _settings.Issuer,
            ValidAudience = _settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)),
            ClockSkew = TimeSpan.FromMinutes(1),
        };

        var principal = new JwtSecurityTokenHandler()
            .ValidateToken(token, parameters, out _);

        var rawUserId =
            principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ??
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (int.TryParse(rawUserId, out var userId) && userId > 0)
            UserId = userId;

        var rawRole = principal.FindFirst(ClaimTypes.Role)?.Value;
        if (!string.IsNullOrWhiteSpace(rawRole) && Enum.TryParse<UserRole>(rawRole, out var role))
            Role = role;
    }

    public int RequireUserId() =>
        UserId is > 0
            ? UserId.Value
            : throw new UnauthorizedException("Требуется повторный вход в систему.");

    public void RequireRole(UserRole role)
    {
        RequireUserId();

        if (Role != role)
            throw new UnauthorizedException("Недостаточно прав для выполнения операции.");
    }
}
