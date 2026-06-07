using System.Windows;
using System.Windows.Controls;

namespace ArizaTakip.Common
{
    public partial class AuditLogWindow : Window
    {
        public AuditLogWindow()
        {
            InitializeComponent();
            Yukle();
        }

        public static void ShowDialog(Window owner)
        {
            var window = new AuditLogWindow { Owner = owner };
            window.ShowDialog();
        }

        private void Yukle()
        {
            string? filter = null;
            if (cmbFilter.SelectedItem is ComboBoxItem item &&
                item.Content?.ToString() is string text &&
                text != "Tümü")
            {
                filter = text;
            }

            dgLogs.ItemsSource = AuditLogService.GetRecentLogs(300, filter);
        }

        private void CmbFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => Yukle();

        private void BtnYenile_Click(object sender, RoutedEventArgs e) => Yukle();

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}
