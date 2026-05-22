using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Application.Interfaces;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;
using Orientir.Infrastructure.Data;

namespace Orientir.Desktop.Services;

internal static class DatabaseInitializer
{
    public static string GetDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var directory = Path.Combine(appData, "Orientir");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "orientir.db");
    }

    public static IConfiguration BuildConfiguration()
    {
        var dbPath = GetDatabasePath();

        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Data Source={dbPath}",
            })
            .Build();
    }

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(ct);
        await EnsureDemoPsychologistAsync(scope.ServiceProvider, ct);
    }

    /// <summary>
    /// Демо-психолог как в серверной версии: логин <c>psychologist</c>, пароль <c>Test1234</c>.
    /// </summary>
    private static async Task EnsureDemoPsychologistAsync(IServiceProvider scoped, CancellationToken ct)
    {
        var config = scoped.GetRequiredService<IConfiguration>();
        if (!config.GetValue("FirstRun:SeedDemoPsychologist", true))
            return;

        var userRepository = scoped.GetRequiredService<IUserRepository>();
        if (await userRepository.AnyPsychologistExistsAsync(ct))
            return;

        var login = config["FirstRun:DemoLogin"] ?? "psychologist";
        var password = config["FirstRun:DemoPassword"] ?? "Test1234";
        var fullName = config["FirstRun:DemoFullName"] ?? "Демо психолог";

        var passwordHasher = scoped.GetRequiredService<IPasswordHasher>();

        var user = new User
        {
            FullName = fullName,
            Login = login,
            PasswordHash = passwordHasher.Hash(password),
            PsychologistVisiblePassword = null,
            Role = UserRole.Psychologist,
        };

        await userRepository.CreateAsync(user, ct);
    }
}
