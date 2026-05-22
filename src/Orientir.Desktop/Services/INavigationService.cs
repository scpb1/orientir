using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop.Services;

public interface INavigationService
{
    event EventHandler<ViewModelBase?>? Navigated;
    ViewModelBase? CurrentViewModel { get; }
    bool CanGoBack { get; }
    void NavigateTo<TViewModel>() where TViewModel : ViewModelBase;
    void NavigateTo<TViewModel>(object? parameter) where TViewModel : ViewModelBase;
    void GoBack();

    /// <summary>Открыть детали сессии внутри кабинета психолога (раздел «Результаты»), если он активен.</summary>
    void OpenPsychologistResultDetail(int sessionId);
}
