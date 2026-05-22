namespace Orientir.Desktop.Services;

internal sealed class AuthTokenStore : IAuthTokenStore
{
    public string? Token { get; private set; }

    public void SetToken(string token) => Token = token;

    public void Clear() => Token = null;
}
