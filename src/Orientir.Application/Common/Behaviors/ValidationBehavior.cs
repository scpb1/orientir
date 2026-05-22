using FluentValidation;
using MediatR;
using Orientir.Application.Common.Exceptions;

namespace Orientir.Application.Common.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior, который автоматически запускает FluentValidation-валидаторы
/// перед каждым обработчиком команды или запроса.
/// Если валидаторов нет — пропускает.
/// Если есть нарушения — выбрасывает <see cref="ValidationAppException"/>
/// со словарём ошибок для последующего преобразования в ProblemDetails 400.
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!validators.Any())
            return await next(ct);

        var context = new ValidationContext<TRequest>(request);

        var failures = (await Task.WhenAll(
                validators.Select(v => v.ValidateAsync(context, ct))))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
            throw new ValidationAppException(failures);

        return await next(ct);
    }
}
