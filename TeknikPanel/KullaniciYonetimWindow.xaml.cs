using System.Windows;
using ArizaTakip.Common;
using ArizaTakip.Common.Models;

namespace TeknikPanel
{
    public partial class KullaniciYonetimWindow : Window
    {
        private readonly int _adminUserId;

        public KullaniciYonetimWindow(int adminUserId)
        {
            InitializeComponent();
            _adminUserId = adminUserId;
            Yukle();
        }

        private void Yukle()
        {
            dgUsers.ItemsSource = AuthService.GetAllUsers();
            cmbNewRole.ItemsSource = AuthService.GetRoles();
            if (cmbNewRole.Items.Count > 0)
                cmbNewRole.SelectedIndex = 0;
        }

        private UserListItem? SeciliKullanici() =>
            dgUsers.SelectedItem as UserListItem;

        private void BtnYenile_Click(object sender, RoutedEventArgs e) => Yukle();

        private void BtnPasif_Click(object sender, RoutedEventArgs e)
        {
            var user = SeciliKullanici();
            if (user == null)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (user.UserId == _adminUserId)
            {
                MessageBox.Show("Kendi hesabınızı pasifleştiremezsiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AuthService.SetUserActive(user.UserId, false, _adminUserId))
                Yukle();
        }

        private void BtnAktif_Click(object sender, RoutedEventArgs e)
        {
            var user = SeciliKullanici();
            if (user == null)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AuthService.SetUserActive(user.UserId, true, _adminUserId))
                Yukle();
        }

        private void BtnKilitAc_Click(object sender, RoutedEventArgs e)
        {
            var user = SeciliKullanici();
            if (user == null)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AuthService.UnlockUser(_adminUserId, user.UserId))
            {
                MessageBox.Show($"{user.Username} hesabının kilidi açıldı.", "Başarılı",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Yukle();
            }
            else
            {
                MessageBox.Show("Kilidi açılamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSifreSifirla_Click(object sender, RoutedEventArgs e)
        {
            var user = SeciliKullanici();
            if (user == null)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (user.UserId == _adminUserId)
            {
                MessageBox.Show("Kendi şifrenizi bu ekrandan sıfırlayamazsınız. Şifre butonunu kullanın.",
                    "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newPassword = txtResetPassword.Password;
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                MessageBox.Show("Yeni şifreyi girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidationHelper.IsValidPassword(newPassword))
            {
                MessageBox.Show("Şifre en az 8 karakter, büyük-küçük harf, rakam ve özel karakter içermelidir.",
                    "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"{user.Username} kullanıcısının şifresini sıfırlamak istediğinize emin misiniz?",
                "Onay", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            if (AuthService.ResetPasswordByAdmin(_adminUserId, user.UserId, newPassword))
            {
                txtResetPassword.Clear();
                MessageBox.Show("Şifre sıfırlandı ve hesap kilidi kaldırıldı.", "Başarılı",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Şifre sıfırlanamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnEkle_Click(object sender, RoutedEventArgs e)
        {
            string username = txtNewUsername.Text.Trim();
            string fullName = txtNewFullName.Text.Trim();
            string password = txtNewPassword.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Kullanıcı adı, ad soyad ve şifre zorunludur.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbNewRole.SelectedItem is not Role role)
            {
                MessageBox.Show("Rol seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AuthService.CreateUser(username, password, fullName, "", role.RoleId, null, _adminUserId))
            {
                txtNewUsername.Clear();
                txtNewFullName.Clear();
                txtNewPassword.Clear();
                Yukle();
                MessageBox.Show("Kullanıcı oluşturuldu.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Kullanıcı oluşturulamadı. Kullanıcı adı mevcut olabilir veya şifre kurallara uymuyor.",
                    "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
