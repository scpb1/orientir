using Orientir.Desktop.Models.Auth;

namespace Orientir.Desktop.Services;

public interface IAuthService
{
    AuthenticatedUser? CurrentUser { get; }
    Task<AuthenticatedUser> LoginAsync(string login, string password, CancellationToken ct = default);
    void Logout();
}
