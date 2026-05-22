using System.Windows;
using System.Windows.Controls;

namespace Orientir.Desktop.Views.Controls;

public partial class SuccessBanner : UserControl
{
    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(SuccessBanner), new PropertyMetadata(null, OnMessageChanged));

    private static readonly DependencyPropertyKey HasMessagePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasMessage), typeof(bool), typeof(SuccessBanner), new PropertyMetadata(false));

    public static readonly DependencyProperty HasMessageProperty = HasMessagePropertyKey.DependencyProperty;

    public string? Message
    {
        get => (string?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool HasMessage
    {
        get => (bool)GetValue(HasMessageProperty);
        private set => SetValue(HasMessagePropertyKey, value);
    }

    public SuccessBanner()
    {
        InitializeComponent();
    }

    private static void OnMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SuccessBanner)d).HasMessage = !string.IsNullOrWhiteSpace(e.NewValue as string);
    }
}
