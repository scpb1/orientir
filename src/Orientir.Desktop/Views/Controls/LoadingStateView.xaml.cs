using System.Windows;
using System.Windows.Controls;

namespace Orientir.Desktop.Views.Controls;

public partial class LoadingStateView : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(LoadingStateView), new PropertyMetadata("Загрузка данных"));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(LoadingStateView), new PropertyMetadata("Подождите немного, данные скоро появятся."));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public LoadingStateView()
    {
        InitializeComponent();
    }
}
