using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Application.Interfaces;
using Orientir.Infrastructure.Data;
using Orientir.Infrastructure.Repositories;
using Orientir.Infrastructure.Services;
using Orientir.Infrastructure.Settings;

namespace Orientir.Infrastructure;

/// <summary>
/// Регистрация сервисов Infrastructure-слоя в DI-контейнере.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Добавляет EF Core (SQLite), репозитории и прикладные сервисы (JWT, хэшер паролей, импорт).
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── База данных ───────────────────────────────────────────────────
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' not found. Set it in appsettings.json.");

        services.AddDbContext<AppDbContext>(options =>
            options
                .UseSqlite(connectionString)
                .UseSnakeCaseNamingConvention());

        // ── JWT ───────────────────────────────────────────────────────────
        services.Configure<JwtSettings>(opts =>
            configuration.GetSection(JwtSettings.SectionName).Bind(opts));

        // ── Репозитории ───────────────────────────────────────────────────
        services.AddScoped<IUserRepository,    UserRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IPsychologistStudentBookmarkRepository, PsychologistStudentBookmarkRepository>();
        services.AddScoped<ITestRepository,    TestRepository>();
        services.AddScoped<ITestSessionRepository, TestSessionRepository>();

        // ── Сервисы ───────────────────────────────────────────────────────
        services.AddScoped<IJwtService,            JwtService>();
        services.AddScoped<IPasswordHasher,        PasswordHasher>();
        services.AddScoped<IStudentImportService,      StudentImportService>();
        services.AddScoped<IStudentTemplateService,    StudentTemplateService>();
        services.AddScoped<ITestAccessCodeGenerator, TestAccessCodeGenerator>();
        services.AddScoped<ITestImportService,       TestExcelImportService>();
        services.AddScoped<ITestTemplateService,     TestTemplateService>();

        return services;
    }
}
