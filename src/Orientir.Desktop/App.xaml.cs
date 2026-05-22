using System.Windows;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Desktop.Services;
using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var directory = Path.Combine(appData, "Orientir");
                Directory.CreateDirectory(directory);
                var logPath = Path.Combine(directory, "frontend-crash.log");
                File.AppendAllText(
                    logPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {args.Exception}{Environment.NewLine}{Environment.NewLine}");
            }
            catch
            {
            }
        };

        var configuration = DatabaseInitializer.BuildConfiguration();
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddDesktopApplication(configuration);
        _services = serviceCollection.BuildServiceProvider();

        await DatabaseInitializer.InitializeAsync(_services);

        var mainWindow = _services.GetRequiredService<MainWindow>();
        var navigationService = _services.GetRequiredService<INavigationService>();
        navigationService.NavigateTo<LoginViewModel>();

        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
