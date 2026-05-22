using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Application.Auth;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Install.Commands;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.Commands;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Results.Queries;
using Orientir.Application.Sessions.Commands;
using Orientir.Application.Sessions.DTOs;
using Orientir.Application.Sessions.Queries;
using Orientir.Application.Students.Commands;
using Orientir.Application.Students.DTOs;
using Orientir.Application.Students.Queries;
using Orientir.Application.Tests.Commands;
using Orientir.Application.Tests.DTOs;
using Orientir.Application.Tests.Queries;
using Orientir.Desktop.Models.Auth;
using Orientir.Desktop.Models.Sessions;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Models.Tests;
using Orientir.Domain.Enums;
using AppGender = Orientir.Domain.Enums.Gender;
using AppResultSortBy = Orientir.Application.Results.DTOs.ResultSortBy;
using AppStudentSortBy = Orientir.Application.Students.DTOs.StudentSortBy;
using AppUpsertBookmark = Orientir.Application.Students.DTOs.UpsertPsychologistStudentBookmarkRequest;

namespace Orientir.Desktop.Services;

/// <summary>
/// Локальная реализация <see cref="IApiClient"/> — вызывает MediatR и сервисы напрямую, без HTTP.
/// </summary>
internal sealed class LocalApiClient(
    IServiceScopeFactory scopeFactory,
    IAuthTokenStore tokenStore) : IApiClient
{
    private static readonly JsonSerializerOptions JsonWriteOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public void SetToken(string token) => tokenStore.SetToken(token);

    public void ClearToken() => tokenStore.Clear();

    public Task<T?> GetAsync<T>(string path, CancellationToken ct = default) =>
        ExecuteAsync<T>(path, HttpMethod.Get, body: null, ct);

    public async Task<byte[]> DownloadBytesAsync(string path, CancellationToken ct = default)
    {
        var (route, _) = Parse(path);

        return route switch
        {
            "api/students/template" => await ExecuteRawAsync(
                sp => sp.GetRequiredService<IStudentTemplateService>().GenerateTemplate(), ct),
            "api/tests/template" => await ExecuteRawAsync(
                sp => sp.GetRequiredService<ITestTemplateService>().GenerateTemplate(), ct),
            _ => throw new InvalidOperationException($"Маршрут не найден: {path}"),
        };
    }

    public Task PostAsync<TRequest>(string path, TRequest body, CancellationToken ct = default) =>
        ExecuteAsync<object>(path, HttpMethod.Post, body, ct);

    public Task<TResponse?> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken ct = default) =>
        ExecuteAsync<TResponse>(path, HttpMethod.Post, body, ct);

    public Task<TResponse?> PostAsync<TResponse>(string path, CancellationToken ct = default) =>
        ExecuteAsync<TResponse>(path, HttpMethod.Post, body: null, ct);

    public Task<TResponse?> PostFileAsync<TResponse>(string path, string filePath, string fieldName = "file", CancellationToken ct = default) =>
        ExecuteFileAsync<TResponse>(path, filePath, ct);

    public Task PatchNoContentAsync<TRequest>(string path, TRequest body, CancellationToken ct = default) =>
        ExecuteAsync<object>(path, new HttpMethod("PATCH"), body, ct);

    public Task PutNoContentAsync<TRequest>(string path, TRequest body, CancellationToken ct = default) =>
        ExecuteAsync<object>(path, HttpMethod.Put, body, ct);

    public Task<TResponse?> PatchAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken ct = default) =>
        ExecuteAsync<TResponse>(path, new HttpMethod("PATCH"), body, ct);

    public Task<TResponse?> PutAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken ct = default) =>
        ExecuteAsync<TResponse>(path, HttpMethod.Put, body, ct);

    public Task DeleteAsync(string path, CancellationToken ct = default) =>
        ExecuteAsync<object>(path, HttpMethod.Delete, body: null, ct);

    private async Task<T?> ExecuteAsync<T>(
        string path,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        var result = await ExecuteCoreAsync(path, method, body, ct);
        if (result is null)
            return default;

        if (result is T typed)
            return typed;

        return JsonTypeMapper.Map<T>(result);
    }

    private Task<T> ExecuteRawAsync<T>(Func<IServiceProvider, T> action, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        PrepareUser(scope);
        try
        {
            return Task.FromResult(action(scope.ServiceProvider));
        }
        catch (Exception ex)
        {
            throw ClientExceptionMapper.Map(ex);
        }
    }

    private async Task<object?> ExecuteCoreAsync(
        string path,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        PrepareUser(scope);

        try
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var (route, query) = Parse(path);
            var segments = route.Split('/', StringSplitOptions.RemoveEmptyEntries);

            return await DispatchAsync(mediator, scope.ServiceProvider, segments, query, method, body, ct);
        }
        catch (Exception ex)
        {
            throw ClientExceptionMapper.Map(ex);
        }
    }

    private async Task<TResponse?> ExecuteFileAsync<TResponse>(string path, string filePath, CancellationToken ct)
    {
        await using var stream = File.OpenRead(filePath);
        var (route, _) = Parse(path);

        return route switch
        {
            "api/students/import" => await ExecuteAsync<TResponse>(
                path,
                HttpMethod.Post,
                new FileUploadPayload(stream),
                ct),
            "api/tests/import" => await ExecuteAsync<TResponse>(
                path,
                HttpMethod.Post,
                new FileUploadPayload(stream),
                ct),
            _ => throw new HttpRequestException($"Маршрут не найден: {path}"),
        };
    }

    private void PrepareUser(IServiceScope scope)
    {
        var user = scope.ServiceProvider.GetRequiredService<ICurrentUserContext>();
        user.SetFromToken(tokenStore.Token);
    }

    private static async Task<object?> DispatchAsync(
        IMediator mediator,
        IServiceProvider sp,
        string[] segments,
        IReadOnlyDictionary<string, string> query,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        if (segments.Length < 2 || !string.Equals(segments[0], "api", StringComparison.OrdinalIgnoreCase))
            throw new HttpRequestException($"Маршрут не найден: {string.Join('/', segments)}");

        var resource = segments[1];

        return resource switch
        {
            "auth" => await DispatchAuthAsync(mediator, segments, method, body, ct),
            "students" => await DispatchStudentsAsync(mediator, sp, segments, query, method, body, ct),
            "tests" => await DispatchTestsAsync(mediator, sp, segments, query, method, body, ct),
            "sessions" => await DispatchSessionsAsync(mediator, sp, segments, query, method, body, ct),
            "results" => await DispatchResultsAsync(mediator, sp, segments, query, method, body, ct),
            _ => throw new HttpRequestException($"Маршрут не найден: api/{resource}"),
        };
    }

    private static async Task<object?> DispatchAuthAsync(
        IMediator mediator,
        string[] segments,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        if (segments.Length == 3
            && string.Equals(segments[2], "login", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Post
            && body is LoginRequest login)
        {
            var dto = await mediator.Send(new LoginCommand(login.Login, login.Password), ct);
            return new LoginResponse(
                dto.Token,
                Enum.Parse<Models.Shared.UserRole>(dto.Role.ToString()),
                dto.UserId,
                dto.FullName);
        }

        throw new HttpRequestException("Маршрут не найден: api/auth");
    }

    private static async Task<object?> DispatchStudentsAsync(
        IMediator mediator,
        IServiceProvider sp,
        string[] segments,
        IReadOnlyDictionary<string, string> query,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        var user = sp.GetRequiredService<ICurrentUserContext>();
        user.RequireRole(UserRole.Psychologist);
        var psychologistId = user.RequireUserId();

        if (segments.Length == 2 && method == HttpMethod.Get)
        {
            var filter = BuildStudentFilter(query);
            return await mediator.Send(new GetStudentsQuery(psychologistId, filter), ct);
        }

        if (segments.Length == 2 && method == HttpMethod.Post && body is CreateStudentRequest create)
        {
            var command = JsonTypeMapper.MapRequest<CreateStudentRequest, CreateStudentCommand>(create);
            return await mediator.Send(command, ct);
        }

        if (segments.Length == 3 && int.TryParse(segments[2], out var studentId))
        {
            if (method == HttpMethod.Get)
                return await mediator.Send(new GetStudentByIdQuery(studentId, psychologistId), ct);

            if (method == HttpMethod.Put && body is UpdateStudentRequest update)
            {
                var command = JsonTypeMapper.MapRequest<UpdateStudentRequest, UpdateStudentCommand>(update) with { Id = studentId };
                return await mediator.Send(command, ct);
            }

            if (method == HttpMethod.Delete)
            {
                await mediator.Send(new DeleteStudentCommand(studentId), ct);
                return null;
            }
        }

        if (segments.Length == 4
            && int.TryParse(segments[2], out var bookmarkStudentId)
            && string.Equals(segments[3], "bookmark", StringComparison.OrdinalIgnoreCase)
            && (method == HttpMethod.Put || method.Method == "PATCH")
            && body is Models.Students.UpsertPsychologistStudentBookmarkRequest bookmark)
        {
            var request = JsonTypeMapper.MapRequest<Models.Students.UpsertPsychologistStudentBookmarkRequest, AppUpsertBookmark>(bookmark);
            await mediator.Send(
                new UpsertPsychologistStudentBookmarkCommand(
                    psychologistId,
                    bookmarkStudentId,
                    request.IsFavorite,
                    request.Note),
                ct);
            return null;
        }

        if (segments.Length == 4
            && int.TryParse(segments[2], out var regenId)
            && string.Equals(segments[3], "regenerate-password", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Post)
        {
            return await mediator.Send(new RegenerateStudentPasswordCommand(regenId), ct);
        }

        if (segments.Length == 3
            && string.Equals(segments[2], "import", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Post
            && body is FileUploadPayload file)
        {
            return await mediator.Send(new ImportStudentsCommand(file.Stream), ct);
        }

        throw new HttpRequestException("Маршрут не найден: api/students");
    }

    private static async Task<object?> DispatchTestsAsync(
        IMediator mediator,
        IServiceProvider sp,
        string[] segments,
        IReadOnlyDictionary<string, string> query,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        var user = sp.GetRequiredService<ICurrentUserContext>();
        user.RequireRole(UserRole.Psychologist);
        var ownerId = user.RequireUserId();

        if (segments.Length == 2 && method == HttpMethod.Get)
        {
            query.TryGetValue("search", out var search);
            return await mediator.Send(new GetTestsQuery(ownerId, search), ct);
        }

        if (segments.Length == 3
            && string.Equals(segments[2], "import", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Post
            && body is FileUploadPayload file)
        {
            return await mediator.Send(new ImportTestCommand(file.Stream, ownerId), ct);
        }

        if (segments.Length == 3 && int.TryParse(segments[2], out var testId))
        {
            if (method == HttpMethod.Get)
                return await mediator.Send(new GetTestByIdQuery(testId, ownerId), ct);

            if (method == HttpMethod.Put && body is UpdateTestRequest update)
            {
                return await mediator.Send(new UpdateTestCommand(testId, ownerId, update.Name, update.Description), ct);
            }

            if (method == HttpMethod.Delete)
            {
                await mediator.Send(new DeleteTestCommand(testId, ownerId), ct);
                return null;
            }
        }

        if (segments.Length == 4
            && int.TryParse(segments[2], out var questionsTestId)
            && string.Equals(segments[3], "questions", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Get)
        {
            return await mediator.Send(new GetTestQuestionsQuery(questionsTestId, ownerId), ct);
        }

        throw new HttpRequestException("Маршрут не найден: api/tests");
    }

    private static async Task<object?> DispatchSessionsAsync(
        IMediator mediator,
        IServiceProvider sp,
        string[] segments,
        IReadOnlyDictionary<string, string> query,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        var user = sp.GetRequiredService<ICurrentUserContext>();
        user.RequireRole(UserRole.Student);
        var studentId = user.RequireUserId();

        if (segments.Length == 3
            && string.Equals(segments[2], "find", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Get)
        {
            if (!query.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
                throw new AppException("Код теста не указан.");

            return await mediator.Send(new FindTestByCodeQuery(studentId, code), ct);
        }

        if (segments.Length == 3
            && string.Equals(segments[2], "start", StringComparison.OrdinalIgnoreCase)
            && method == HttpMethod.Post
            && body is Models.Sessions.StartSessionRequest start)
        {
            return await mediator.Send(new StartSessionCommand(start.TestId, studentId), ct);
        }

        if (segments.Length == 3
            && int.TryParse(segments[2], out var cancelSessionId)
            && method == HttpMethod.Delete)
        {
            await mediator.Send(new CancelSessionCommand(cancelSessionId, studentId), ct);
            return null;
        }

        if (segments.Length >= 4 && int.TryParse(segments[2], out var sessionId))
        {
            if (segments.Length == 5
                && string.Equals(segments[3], "question", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(segments[4], out var questionNumber)
                && method == HttpMethod.Get)
            {
                return await mediator.Send(new GetSessionQuestionQuery(sessionId, studentId, questionNumber), ct);
            }

            if (segments.Length == 4
                && string.Equals(segments[3], "answer", StringComparison.OrdinalIgnoreCase)
                && method == HttpMethod.Post
                && body is Models.Sessions.SubmitSessionAnswerRequest answer)
            {
                await mediator.Send(
                    new SubmitSessionAnswerCommand(
                        sessionId,
                        studentId,
                        answer.QuestionNumber,
                        answer.AnswerOptionId,
                        answer.AnsweredInSec),
                    ct);
                return null;
            }

            if (segments.Length == 4
                && string.Equals(segments[3], "finish", StringComparison.OrdinalIgnoreCase)
                && method == HttpMethod.Post)
            {
                return await mediator.Send(new FinishSessionCommand(sessionId, studentId), ct);
            }
        }

        throw new HttpRequestException("Маршрут не найден: api/sessions");
    }

    private static async Task<object?> DispatchResultsAsync(
        IMediator mediator,
        IServiceProvider sp,
        string[] segments,
        IReadOnlyDictionary<string, string> query,
        HttpMethod method,
        object? body,
        CancellationToken ct)
    {
        var user = sp.GetRequiredService<ICurrentUserContext>();
        user.RequireRole(UserRole.Psychologist);
        var ownerId = user.RequireUserId();

        if (segments.Length == 2 && method == HttpMethod.Get)
        {
            var filter = BuildResultFilter(query);
            return await mediator.Send(new GetResultsQuery(ownerId, filter), ct);
        }

        if (segments.Length == 3 && string.Equals(segments[2], "unreviewed-count", StringComparison.OrdinalIgnoreCase) && method == HttpMethod.Get)
            return await mediator.Send(new GetUnreviewedResultCountQuery(ownerId), ct);

        if (segments.Length == 3 && string.Equals(segments[2], "support-needed", StringComparison.OrdinalIgnoreCase) && method == HttpMethod.Get)
        {
            var onlyUnreviewed = !query.TryGetValue("onlyUnreviewed", out var raw) || !string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase);
            return await mediator.Send(new GetSupportNeededResultsQuery(ownerId, onlyUnreviewed), ct);
        }

        if (segments.Length == 3 && string.Equals(segments[2], "risk-zones", StringComparison.OrdinalIgnoreCase) && method == HttpMethod.Get)
            return await mediator.Send(new GetRiskZonesQuery(ownerId), ct);

        if (segments.Length == 3 && string.Equals(segments[2], "timing-anomalies", StringComparison.OrdinalIgnoreCase) && method == HttpMethod.Get)
            return await mediator.Send(new GetTimingAnomalyResultsQuery(ownerId), ct);

        if (segments.Length == 3
            && int.TryParse(segments[2], out var sessionId)
            && method == HttpMethod.Get)
        {
            return await mediator.Send(new GetResultByIdQuery(sessionId, ownerId), ct);
        }

        if (segments.Length == 4
            && int.TryParse(segments[2], out var checkedSessionId)
            && string.Equals(segments[3], "checked", StringComparison.OrdinalIgnoreCase)
            && (method == HttpMethod.Patch || method.Method == "PATCH")
            && body is Models.Results.SetResultCheckedRequest checkedRequest)
        {
            return await mediator.Send(new SetResultCheckedCommand(checkedSessionId, ownerId, checkedRequest.IsChecked), ct);
        }

        throw new HttpRequestException("Маршрут не найден: api/results");
    }

    private static StudentListFilter BuildStudentFilter(IReadOnlyDictionary<string, string> query)
    {
        AppGender? gender = null;
        if (query.TryGetValue("gender", out var genderRaw) && Enum.TryParse<AppGender>(genderRaw, true, out var parsedGender))
            gender = parsedGender;

        AppStudentSortBy sortBy = AppStudentSortBy.ClassAsc;
        if (query.TryGetValue("sortBy", out var sortRaw))
            Enum.TryParse(sortRaw, true, out sortBy);

        return new StudentListFilter
        {
            Search = query.GetValueOrDefault("search"),
            ClassFilter = query.GetValueOrDefault("classFilter"),
            Gender = gender,
            AgeFrom = ParseNullableInt(query, "ageFrom"),
            AgeTo = ParseNullableInt(query, "ageTo"),
            OnlyFavorites = query.TryGetValue("onlyFavorites", out var fav) && string.Equals(fav, "true", StringComparison.OrdinalIgnoreCase),
            SortBy = sortBy,
            Page = ParseNullableInt(query, "page") ?? 1,
            PageSize = ParseNullableInt(query, "pageSize") ?? 50,
        };
    }

    private static ResultListFilter BuildResultFilter(IReadOnlyDictionary<string, string> query)
    {
        AppGender? gender = null;
        if (query.TryGetValue("gender", out var genderRaw) && Enum.TryParse<AppGender>(genderRaw, true, out var parsedGender))
            gender = parsedGender;

        AppResultSortBy sortBy = AppResultSortBy.NewFirst;
        if (query.TryGetValue("sortBy", out var sortRaw))
            Enum.TryParse(sortRaw, true, out sortBy);

        return new ResultListFilter
        {
            ClassFilter = query.GetValueOrDefault("classFilter"),
            Gender = gender,
            TestId = ParseNullableInt(query, "testId"),
            AgeFrom = ParseNullableInt(query, "ageFrom"),
            AgeTo = ParseNullableInt(query, "ageTo"),
            OnlyUnreviewed = query.TryGetValue("onlyUnreviewed", out var unreviewed)
                && string.Equals(unreviewed, "true", StringComparison.OrdinalIgnoreCase),
            SortBy = sortBy,
        };
    }

    private static int? ParseNullableInt(IReadOnlyDictionary<string, string> query, string key) =>
        query.TryGetValue(key, out var raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    private static (string Route, Dictionary<string, string> Query) Parse(string path)
    {
        var trimmed = path.Trim();
        var questionIndex = trimmed.IndexOf('?', StringComparison.Ordinal);
        var route = questionIndex >= 0 ? trimmed[..questionIndex] : trimmed;
        var queryString = questionIndex >= 0 ? trimmed[(questionIndex + 1)..] : string.Empty;

        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in queryString.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq < 0)
                continue;

            var key = Uri.UnescapeDataString(pair[..eq]);
            var value = Uri.UnescapeDataString(pair[(eq + 1)..]);
            query[key] = value;
        }

        return (route.Trim('/'), query);
    }

    private sealed record FileUploadPayload(Stream Stream);
}
