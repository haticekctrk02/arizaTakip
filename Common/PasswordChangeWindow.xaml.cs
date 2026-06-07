using System.Windows;
using ArizaTakip.Common.Models;

namespace ArizaTakip.Common
{
    public partial class PasswordChangeWindow : Window
    {
        private readonly int _userId;

        public PasswordChangeWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;
        }

        public static bool ShowDialog(Window owner, int userId)
        {
            var window = new PasswordChangeWindow(userId) { Owner = owner };
            return window.ShowDialog() == true;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            txtError.Visibility = Visibility.Collapsed;

            string current = txtCurrent.Password;
            string newPass = txtNew.Password;
            string confirm = txtConfirm.Password;

            if (string.IsNullOrWhiteSpace(current))
            {
                ShowError("Mevcut şifrenizi girin.");
                return;
            }

            if (!ValidationHelper.IsValidPassword(newPass))
            {
                ShowError("Yeni şifre güvenlik kurallarına uymuyor.");
                return;
            }

            if (newPass != confirm)
            {
                ShowError("Yeni şifreler eşleşmiyor.");
                return;
            }

            if (AuthService.ChangePassword(_userId, current, newPass))
            {
                MessageBox.Show("Şifreniz başarıyla güncellendi.", "Başarılı",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
                return;
            }

            ShowError("Mevcut şifre hatalı veya işlem başarısız.");
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }
    }
}
