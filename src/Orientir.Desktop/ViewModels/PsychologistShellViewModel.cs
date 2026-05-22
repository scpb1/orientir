using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Desktop.Services;
using System.Collections.ObjectModel;

namespace Orientir.Desktop.ViewModels;

public partial class PsychologistShellViewModel : ViewModelBase, INavigationAware
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;

    [ObservableProperty]
    private string shellTitle = "Личный кабинет психолога";

    [ObservableProperty]
    private ViewModelBase? currentContentViewModel;

    public ObservableCollection<SideNavItemViewModel> NavigationItems { get; }

    public PsychologistShellViewModel(
        IServiceProvider serviceProvider,
        IUiAssetService uiAssetService,
        IAuthService authService,
        INavigationService navigationService)
    {
        _serviceProvider = serviceProvider;
        _authService = authService;
        _navigationService = navigationService;

        NavigationItems =
        [
            new SideNavItemViewModel { Key = "dashboard", Title = "Главная", Tooltip = "Главная", Icon = uiAssetService.GetIcon("HomeIcon"), IsSelected = true },
            new SideNavItemViewModel { Key = "tests", Title = "Тесты", Tooltip = "Тесты", Icon = uiAssetService.GetIcon("TestsIcon") },
            new SideNavItemViewModel { Key = "students", Title = "Учащиеся", Tooltip = "Учащиеся", Icon = uiAssetService.GetIcon("StudentsIcon") },
            new SideNavItemViewModel { Key = "results", Title = "Результаты", Tooltip = "Последние результаты", Icon = uiAssetService.GetIcon("HistoryIcon") },
            new SideNavItemViewModel { Key = "settings", Title = "Настройки", Tooltip = "Настройки профиля", Icon = uiAssetService.GetIcon("SettingsIcon") }
        ];

        // Контент задаётся в OnNavigatedTo — иначе создавались два экземпляра Dashboard подряд (конструктор + первый вход).
    }

    public void OnNavigatedTo(object? parameter)
    {
        var state = parameter as PsychologistShellNavigationState
            ?? (parameter is string section ? new PsychologistShellNavigationState(section) : null);
        var sectionKey = state?.SectionKey
            ?? parameter as string
            ?? "dashboard";
        var openResultSessionId = state?.OpenResultSessionId;

        var item = NavigationItems.FirstOrDefault(x => string.Equals(x.Key, sectionKey, StringComparison.OrdinalIgnoreCase))
            ?? NavigationItems.First();

        var passResultsState = string.Equals(sectionKey, "results", StringComparison.OrdinalIgnoreCase) ? state : null;
        OpenSection(item, passResultsState);

        if (openResultSessionId is > 0 && string.Equals(sectionKey, "results", StringComparison.OrdinalIgnoreCase)
            && CurrentContentViewModel is ResultsViewModel resultsViewModel)
            resultsViewModel.OpenResultBySessionId(openResultSessionId.Value);
    }

    /// <summary>Раздел «Результаты» и карточка сессии поверх списка (без смены главного окна).</summary>
    public void OpenResultsWithDetail(int sessionId)
    {
        var resultsItem = NavigationItems.First(x => x.Key == "results");
        foreach (var navigationItem in NavigationItems)
            navigationItem.IsSelected = navigationItem == resultsItem;

        CurrentContentViewModel = _serviceProvider.GetRequiredService<ResultsViewModel>();
        ShowContent(CurrentContentViewModel);

        if (CurrentContentViewModel is ResultsViewModel rvm)
            rvm.OpenResultBySessionId(sessionId);
    }

    [RelayCommand]
    private void Logout()
    {
        _authService.Logout();
        _navigationService.NavigateTo<LoginViewModel>();
    }

    [RelayCommand]
    private void OpenSection(SideNavItemViewModel item) =>
        OpenSection(item, null);

    private void OpenSection(SideNavItemViewModel item, PsychologistShellNavigationState? resultsNavigationState)
    {
        foreach (var navigationItem in NavigationItems)
            navigationItem.IsSelected = navigationItem == item;

        CurrentContentViewModel = item.Key switch
        {
            "dashboard" => _serviceProvider.GetRequiredService<DashboardViewModel>(),
            "tests" => _serviceProvider.GetRequiredService<TestsViewModel>(),
            "students" => _serviceProvider.GetRequiredService<StudentsViewModel>(),
            "results" => _serviceProvider.GetRequiredService<ResultsViewModel>(),
            "settings" => _serviceProvider.GetRequiredService<SettingsViewModel>(),
            _ => CurrentContentViewModel
        };

        if (CurrentContentViewModel is not null)
        {
            var navParameter = item.Key == "results" ? resultsNavigationState : null;
            ShowContent(CurrentContentViewModel, navParameter);
        }
    }

    private void ShowContent(ViewModelBase viewModel, object? navigationParameter = null)
    {
        CurrentContentViewModel = viewModel;

        if (viewModel is INavigationAware navigationAware)
            navigationAware.OnNavigatedTo(navigationParameter);
    }
}

public sealed record PsychologistShellNavigationState(
    string SectionKey,
    int? OpenResultSessionId = null,
    string? ResultsInitialClassFilter = null,
    int? ResultsInitialTestId = null,
    bool? ResultsOnlyUnreviewed = null);
