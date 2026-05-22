using Orientir.Desktop.Models.Shared;

namespace Orientir.Desktop.Models.Auth;

public sealed record AuthenticatedUser(string Token, UserRole Role, int UserId, string FullName);
