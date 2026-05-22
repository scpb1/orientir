using Orientir.Desktop.Models.Shared;

namespace Orientir.Desktop.Models.Auth;

public sealed record LoginRequest(string Login, string Password);

public sealed record LoginResponse(string Token, UserRole Role, int UserId, string FullName);
