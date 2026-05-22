using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Application.Common.Behaviors;
using Orientir.Application.Results.Services;
using Orientir.Application.Sessions.Services;

namespace Orientir.Application;

/// <summary>
/// Регистрация сервисов Application-слоя в DI-контейнере.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Добавляет MediatR, FluentValidation и pipeline-поведение валидации.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // MediatR — обработчики команд и запросов из этой сборки
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // ValidationBehavior должен идти первым (до бизнес-логики)
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // FluentValidation — все валидаторы из этой сборки
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddScoped<ISessionScoreCalculator, SessionScoreCalculator>();
        services.AddScoped<ITestKeyActualScoreEvaluator, TestKeyActualScoreEvaluator>();
        services.AddScoped<ISessionResultCompiler, SessionResultCompiler>();
        services.AddScoped<IResultDetailsBuilder, ResultDetailsBuilder>();

        return services;
    }
}
