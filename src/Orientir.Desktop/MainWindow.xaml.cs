using System.ComponentModel;
using System.Windows;
using Orientir.Desktop.Models.Shared;
using Orientir.Desktop.Services;
using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop;

public partial class MainWindow : Window
{
    private readonly IAuthService _authService;
    private readonly IDialogService _dialogService;
    private readonly IStudentSessionFlowService _studentSessionFlowService;

    public MainWindow(
        MainWindowViewModel viewModel,
        IAuthService authService,
        IDialogService dialogService,
        IStudentSessionFlowService studentSessionFlowService)
    {
        InitializeComponent();
        DataContext = viewModel;
        _authService = authService;
        _dialogService = dialogService;
        _studentSessionFlowService = studentSessionFlowService;
        Closing += OnClosing;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_authService.CurrentUser?.Role != UserRole.Student || !_studentSessionFlowService.IsSessionInProgress)
            return;

        var confirmed = _dialogService
            .ConfirmAsync(
                "Прервать прохождение теста",
                "Тест ещё не завершён. При закрытии окна текущая сессия будет отменена. Закрыть приложение?")
            .GetAwaiter()
            .GetResult();

        if (!confirmed)
        {
            e.Cancel = true;
            return;
        }

        _studentSessionFlowService.CancelActiveSessionAsync()
            .GetAwaiter()
            .GetResult();
    }
}
