using Orientir.Application.Common.Exceptions;

namespace Orientir.Desktop.Services;

internal static class ClientExceptionMapper
{
    public static Exception Map(Exception ex) => ex switch
    {
        UnauthorizedException => new UnauthorizedAccessException(ex.Message),
        NotFoundException => new InvalidOperationException(ex.Message),
        ValidationAppException => new InvalidOperationException(ex.Message),
        ConflictException => new InvalidOperationException(ex.Message),
        AppException => new InvalidOperationException(ex.Message),
        _ => ex,
    };
}
