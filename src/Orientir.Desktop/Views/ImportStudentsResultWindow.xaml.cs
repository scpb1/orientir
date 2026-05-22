using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Orientir.Desktop.Models.Students;

namespace Orientir.Desktop.Views;

public partial class ImportStudentsResultWindow : Window
{
    public ImportStudentsResultWindow(string summary, IReadOnlyList<ImportCredentialRow>? credentialRows, string? errorsText)
    {
        InitializeComponent();
        SummaryTextBlock.Text = summary;

        if (credentialRows is null || credentialRows.Count == 0)
        {
            CredentialsSection.Visibility = Visibility.Collapsed;
            CopyCredentialsButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            CredentialsDataGrid.ItemsSource = credentialRows;
            CredentialsDataGrid.Columns.Clear();
            CredentialsDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ФИО",
                Binding = new System.Windows.Data.Binding(nameof(ImportCredentialRow.FullName)),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 180
            });
            CredentialsDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Логин",
                Binding = new System.Windows.Data.Binding(nameof(ImportCredentialRow.Login)),
                Width = 140
            });
            CredentialsDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Пароль",
                Binding = new System.Windows.Data.Binding(nameof(ImportCredentialRow.Password)),
                Width = 120,
                ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters = { new Setter(TextBlock.FontFamilyProperty, new System.Windows.Media.FontFamily("Consolas")) }
                }
            });
        }

        if (string.IsNullOrWhiteSpace(errorsText))
            return;

        ErrorsSection.Visibility = Visibility.Visible;
        ErrorsTextBox.Text = errorsText;
    }

    private void CopyCredentials_Click(object sender, RoutedEventArgs e)
    {
        if (CredentialsDataGrid.ItemsSource is not IReadOnlyList<ImportCredentialRow> rows || rows.Count == 0)
            return;

        var lines = rows.Select(r => $"{r.FullName}\t{r.Login}\t{r.Password}");
        Clipboard.SetText(string.Join(System.Environment.NewLine, lines));
        MessageBox.Show(this, "Таблица скопирована в буфер обмена (колонки через табуляцию, удобно вставить в Excel).", "Копирование", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
