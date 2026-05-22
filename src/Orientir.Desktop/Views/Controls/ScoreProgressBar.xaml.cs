using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orientir.Desktop.Views.Controls;

public partial class ScoreProgressBar : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ScoreProgressBar), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty AccentBrushProperty =
        DependencyProperty.Register(nameof(AccentBrush), typeof(Brush), typeof(ScoreProgressBar), new PropertyMetadata(Brushes.SteelBlue));

    public static readonly DependencyProperty FillWidthProperty =
        DependencyProperty.Register(nameof(FillWidth), typeof(double), typeof(ScoreProgressBar), new PropertyMetadata(120d));

    public static readonly DependencyProperty MinimumLabelProperty =
        DependencyProperty.Register(nameof(MinimumLabel), typeof(string), typeof(ScoreProgressBar), new PropertyMetadata("0"));

    public static readonly DependencyProperty MaximumLabelProperty =
        DependencyProperty.Register(nameof(MaximumLabel), typeof(string), typeof(ScoreProgressBar), new PropertyMetadata("100"));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public Brush AccentBrush
    {
        get => (Brush)GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    public double FillWidth
    {
        get => (double)GetValue(FillWidthProperty);
        set => SetValue(FillWidthProperty, value);
    }

    public string MinimumLabel
    {
        get => (string)GetValue(MinimumLabelProperty);
        set => SetValue(MinimumLabelProperty, value);
    }

    public string MaximumLabel
    {
        get => (string)GetValue(MaximumLabelProperty);
        set => SetValue(MaximumLabelProperty, value);
    }

    public ScoreProgressBar()
    {
        InitializeComponent();
    }
}
