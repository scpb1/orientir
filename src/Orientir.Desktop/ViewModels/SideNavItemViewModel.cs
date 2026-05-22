using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;

namespace Orientir.Desktop.ViewModels;

public partial class SideNavItemViewModel : ObservableObject
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public required string Tooltip { get; init; }
    public required ImageSource Icon { get; init; }

    [ObservableProperty]
    private bool isSelected;
}
