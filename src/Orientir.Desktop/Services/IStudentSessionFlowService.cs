using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop.Services;

public interface IStudentSessionFlowService
{
    event EventHandler<StudentSessionFlowState>? Navigated;
    ViewModelBase? CurrentViewModel { get; }
    string ShellTitle { get; }
    int? ActiveSessionId { get; }
    bool IsSessionInProgress { get; }
    void ShowCodeEntry();
    void ShowTestTaking(int sessionId);
    void ShowFinished(object? parameter);
    void SetShellTitle(string title);
    Task CancelActiveSessionAsync(CancellationToken ct = default);
}

public sealed record StudentSessionFlowState(ViewModelBase ViewModel, string ShellTitle);
