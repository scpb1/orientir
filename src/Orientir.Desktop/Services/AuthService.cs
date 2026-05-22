using Orientir.Desktop.Models.Auth;

namespace Orientir.Desktop.Services;

internal sealed class AuthService(IApiClient apiClient) : IAuthService
{
    public AuthenticatedUser? CurrentUser { get; private set; }

    public async Task<AuthenticatedUser> LoginAsync(string login, string password, CancellationToken ct = default)
    {
        var response = await apiClient.PostAsync<LoginRequest, LoginResponse>(
            "api/auth/login",
            new LoginRequest(login.Trim(), password),
            ct) ?? throw new InvalidOperationException("Сервер не вернул данные пользователя.");

        apiClient.SetToken(response.Token);
        CurrentUser = new AuthenticatedUser(response.Token, response.Role, response.UserId, response.FullName);
        return CurrentUser;
    }

    public void Logout()
    {
        CurrentUser = null;
        apiClient.ClearToken();
    }
}
