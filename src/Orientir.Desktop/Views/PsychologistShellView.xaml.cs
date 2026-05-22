using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Orientir.Desktop.Views;

public partial class PsychologistShellView : UserControl
{
    public PsychologistShellView()
    {
        InitializeComponent();
    }

    private void Button_Click(object sender, System.Windows.RoutedEventArgs e)
    {

    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        var sourcePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Assets",
            "manual.pdf");

        var saveDialog = new SaveFileDialog
        {
            FileName = "Инструкция.pdf",
            Filter = "PDF files (*.pdf)|*.pdf"
        };

        if (saveDialog.ShowDialog() == true)
        {
            File.Copy(sourcePath, saveDialog.FileName, true);
        }
    }
}
