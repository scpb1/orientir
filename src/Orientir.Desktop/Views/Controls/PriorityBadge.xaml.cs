using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orientir.Desktop.Views.Controls;

public partial class PriorityBadge : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(PriorityBadge), new PropertyMetadata("Норма"));

    public static readonly DependencyProperty BadgeBrushProperty =
        DependencyProperty.Register(nameof(BadgeBrush), typeof(Brush), typeof(PriorityBadge), new PropertyMetadata(Brushes.Gray));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Brush BadgeBrush
    {
        get => (Brush)GetValue(BadgeBrushProperty);
        set => SetValue(BadgeBrushProperty, value);
    }

    public PriorityBadge()
    {
        InitializeComponent();
    }
}
