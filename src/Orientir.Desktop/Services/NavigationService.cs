using Microsoft.Extensions.DependencyInjection;
using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop.Services;

internal sealed class NavigationService(IServiceProvider serviceProvider) : INavigationService
{
    private readonly Stack<ViewModelBase> _history = new();

    public event EventHandler<ViewModelBase?>? Navigated;

    public ViewModelBase? CurrentViewModel { get; private set; }

    public bool CanGoBack => _history.Count > 0;

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase =>
        NavigateTo<TViewModel>(parameter: null);

    public void NavigateTo<TViewModel>(object? parameter) where TViewModel : ViewModelBase
    {
        if (CurrentViewModel is not null)
            _history.Push(CurrentViewModel);

        var viewModel = serviceProvider.GetRequiredService<TViewModel>();
        CurrentViewModel = viewModel;

        if (viewModel is INavigationAware navigationAware)
            navigationAware.OnNavigatedTo(parameter);

        Navigated?.Invoke(this, viewModel);
    }

    public void GoBack()
    {
        if (_history.Count == 0)
            return;

        CurrentViewModel = _history.Pop();
        Navigated?.Invoke(this, CurrentViewModel);
    }

    public void OpenPsychologistResultDetail(int sessionId)
    {
        if (CurrentViewModel is PsychologistShellViewModel shell)
        {
            shell.OpenResultsWithDetail(sessionId);
            return;
        }

        NavigateTo<ResultDetailsViewModel>(sessionId);
    }
}
