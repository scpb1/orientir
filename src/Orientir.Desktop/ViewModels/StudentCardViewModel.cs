using System.Windows.Media;
using System.Windows.Input;

namespace Orientir.Desktop.ViewModels;

public sealed class StudentCardViewModel
{
    public required string FullName { get; init; }
    public required string Subtitle { get; init; }
    public required string Description { get; init; }
    public required string ActionText { get; init; }
    public required ImageSource Avatar { get; init; }
    public required Brush AccentBrush { get; init; }
    public required ICommand ActionCommand { get; init; }
    public required object ActionParameter { get; init; }
    public int Priority { get; init; }
}
