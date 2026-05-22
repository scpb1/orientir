using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Application;
using Orientir.Infrastructure;
using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddDesktopApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(configuration);

        services.AddApplication();
        services.AddInfrastructure(configuration);

        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddSingleton<IAuthTokenStore, AuthTokenStore>();
        services.AddSingleton<IApiClient, LocalApiClient>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IStudentSessionFlowService, StudentSessionFlowService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IUserFeedbackService, UserFeedbackService>();
        services.AddSingleton<IUiAssetService, UiAssetService>();

        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();

        services.AddTransient<DashboardViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<StudentEditorViewModel>();
        services.AddTransient<StudentProfileViewModel>();
        services.AddTransient<ResultDetailsViewModel>();
        services.AddTransient<ResultsViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<TestDetailsViewModel>();
        services.AddTransient<TestFinishedViewModel>();
        services.AddTransient<TestTakingViewModel>();
        services.AddTransient<TestsViewModel>();
        services.AddTransient<StudentsViewModel>();
        services.AddTransient<TestCodeViewModel>();
        services.AddTransient<PsychologistShellViewModel>();
        services.AddTransient<StudentShellViewModel>();

        return services;
    }
}
