using CommunityToolkit.Mvvm.ComponentModel;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public sealed record PlaceholderPageParameters(string Title, string Description);

public partial class PlaceholderPageViewModel : ViewModelBase, INavigationAware
{
    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    public PlaceholderPageViewModel()
    {
    }

    public PlaceholderPageViewModel(string title, string description)
    {
        Title = title;
        Description = description;
    }

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not PlaceholderPageParameters page)
            return;

        Title = page.Title;
        Description = page.Description;
    }
}
