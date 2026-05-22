namespace Orientir.Desktop.Services;

public interface IAuthTokenStore
{
    string? Token { get; }
    void SetToken(string token);
    void Clear();
}
