namespace Orientir.Desktop.Services;

public interface IApiClient
{
    void SetToken(string token);
    void ClearToken();
    Task<T?> GetAsync<T>(string path, CancellationToken ct = default);
    Task<byte[]> DownloadBytesAsync(string path, CancellationToken ct = default);
    Task PostAsync<TRequest>(string path, TRequest body, CancellationToken ct = default);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken ct = default);
    Task<TResponse?> PostAsync<TResponse>(string path, CancellationToken ct = default);
    Task<TResponse?> PostFileAsync<TResponse>(string path, string filePath, string fieldName = "file", CancellationToken ct = default);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken ct = default);
    Task<TResponse?> PatchAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken ct = default);
    Task PatchNoContentAsync<TRequest>(string path, TRequest body, CancellationToken ct = default);
    Task PutNoContentAsync<TRequest>(string path, TRequest body, CancellationToken ct = default);
    Task DeleteAsync(string path, CancellationToken ct = default);
}
