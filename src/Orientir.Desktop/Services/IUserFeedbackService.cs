using System.ComponentModel;

namespace Orientir.Desktop.Services;

public interface IUserFeedbackService : INotifyPropertyChanged
{
    string? SuccessMessage { get; }
    void ShowSuccess(string message);
    void ClearSuccess();
}
