using CommunityToolkit.Mvvm.ComponentModel;
using Orientir.Desktop.Services;
using System.ComponentModel;

namespace Orientir.Desktop.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private ViewModelBase? _subscribedViewModel;

    [ObservableProperty]
    private ViewModelBase? currentViewModel;

    [ObservableProperty]
    private string windowTitle = "Ориентир";

    [ObservableProperty]
    private string? successMessage;

    public MainWindowViewModel(INavigationService navigationService, IUserFeedbackService userFeedbackService)
    {
        SuccessMessage = userFeedbackService.SuccessMessage;
        userFeedbackService.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IUserFeedbackService.SuccessMessage))
                SuccessMessage = userFeedbackService.SuccessMessage;
        };

        navigationService.Navigated += (_, viewModel) =>
        {
            CurrentViewModel = viewModel;
            SubscribeToViewModel(viewModel);
            WindowTitle = viewModel switch
            {
                PsychologistShellViewModel => "Ориентир – Кабинет психолога",
                StudentShellViewModel => "Ориентир – Кабинет учащегося",
                _ => "Ориентир"
            };
        };
    }

    private void SubscribeToViewModel(ViewModelBase? viewModel)
    {
        if (_subscribedViewModel is not null)
            _subscribedViewModel.PropertyChanged -= OnCurrentViewModelPropertyChanged;

        _subscribedViewModel = viewModel;

        if (_subscribedViewModel is null)
        {
            IsBusy = false;
            BusyMessage = null;
            ErrorMessage = null;
            return;
        }

        _subscribedViewModel.PropertyChanged += OnCurrentViewModelPropertyChanged;
        SyncWindowState(_subscribedViewModel);
    }

    private void OnCurrentViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ViewModelBase viewModel)
            return;

        if (e.PropertyName is nameof(IsBusy) or nameof(BusyMessage) or nameof(ErrorMessage))
            SyncWindowState(viewModel);
    }

    private void SyncWindowState(ViewModelBase viewModel)
    {
        IsBusy = viewModel.IsBusy;
        BusyMessage = viewModel.BusyMessage;
        ErrorMessage = viewModel.ErrorMessage;
    }
}
