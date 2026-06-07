using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ArizaTakip.Common;
using ArizaTakip.Common.Models;

namespace TeknikPanel
{
    public partial class LoginWindow : Window
    {
        private const string RememberKey = "teknik";
        private const int MaxUiFailedAttempts = 5;
        private int failedAttempts;
        private DispatcherTimer? lockoutTimer;

        public LoginWindow()
        {
            InitializeComponent();
            LoadRememberedUsername();
            Loaded += (_, _) =>
            {
                txtUsername.Focus();
                txtUsername.Foreground = Brushes.Black;
                txtPassword.Foreground = Brushes.Black;
                txtUsername.CaretBrush = Brushes.Black;
            };
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton == MouseButton.Left)
                    DragMove();
            }
            catch (Exception ex)
            {
                LogHelper.Error("Pencere taşıma hatası", ex);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

        private void BtnLogin_Click(object sender, RoutedEventArgs e) => PerformLogin();

        private void TxtUsername_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                txtPassword.Focus();
                e.Handled = true;
            }
        }

        private void TxtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PerformLogin();
                e.Handled = true;
            }
        }

        private async void PerformLogin()
        {
            try
            {
                string username = txtUsername.Text.Trim();
                string password = txtPassword.Password;

                if (string.IsNullOrWhiteSpace(username))
                {
                    ShowError("Lütfen kullanıcı adınızı girin.");
                    txtUsername.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(password))
                {
                    ShowError("Lütfen şifrenizi girin.");
                    txtPassword.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidUsername(username))
                {
                    ShowError("Geçersiz kullanıcı adı formatı.");
                    txtUsername.Focus();
                    return;
                }

                ShowLoading(true);
                btnLogin.IsEnabled = false;

                var loginResult = await System.Threading.Tasks.Task.Run(() =>
                    AuthService.Authenticate(username, password));

                ShowLoading(false);
                btnLogin.IsEnabled = true;

                if (loginResult.Success)
                {
                    if (!AuthService.IsRoleAllowed(loginResult.User, "Admin", "Teknisyen"))
                    {
                        ShowError("Bu panel sadece teknisyen ve admin kullanıcıları içindir.");
                        txtPassword.Clear();
                        txtPassword.Focus();
                        return;
                    }

                    SessionInfo.Instance.Login(loginResult.User, loginResult.SessionToken);

                    if (chkRememberMe.IsChecked == true)
                        RememberMeHelper.Save(RememberKey, username);
                    else
                        RememberMeHelper.Clear(RememberKey);

                    new MainWindow().Show();
                    Close();
                    return;
                }

                failedAttempts++;
                ShowError(loginResult.Message);

                if (failedAttempts >= MaxUiFailedAttempts)
                    StartUiLockout();
                else
                {
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                ShowLoading(false);
                btnLogin.IsEnabled = true;
                ShowError("Giriş işlemi sırasında bir hata oluştu.");
                LogHelper.Error("Login hatası", ex);
            }
        }

        private void StartUiLockout()
        {
            ShowError("Çok fazla başarısız deneme. Uygulama 10 saniye içinde kapanacak...");
            btnLogin.IsEnabled = false;
            txtUsername.IsEnabled = false;
            txtPassword.IsEnabled = false;

            int countdown = 10;
            lockoutTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            lockoutTimer.Tick += (_, _) =>
            {
                countdown--;
                if (countdown > 0)
                    ShowError($"Çok fazla başarısız deneme. Uygulama {countdown} saniye içinde kapanacak...");
                else
                {
                    lockoutTimer?.Stop();
                    Application.Current.Shutdown();
                }
            };
            lockoutTimer.Start();
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            errorPanel.Visibility = Visibility.Visible;
            loadingPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowLoading(bool show)
        {
            if (show)
            {
                errorPanel.Visibility = Visibility.Collapsed;
                loadingPanel.Visibility = Visibility.Visible;
            }
            else
            {
                loadingPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadRememberedUsername()
        {
            string? username = RememberMeHelper.Load(RememberKey);
            if (string.IsNullOrWhiteSpace(username))
                return;

            txtUsername.Text = username;
            chkRememberMe.IsChecked = true;
            Dispatcher.BeginInvoke(new Action(() => txtPassword.Focus()), DispatcherPriority.Loaded);
        }

        private void TxtUsername_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (errorPanel.Visibility == Visibility.Visible)
                errorPanel.Visibility = Visibility.Collapsed;
        }

        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (errorPanel.Visibility == Visibility.Visible)
                errorPanel.Visibility = Visibility.Collapsed;
        }

        private void Label_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBlock textBlock)
            {
                if (textBlock.Text == "KULLANICI ADI")
                    txtUsername.Focus();
                else if (textBlock.Text == "ŞİFRE")
                    txtPassword.Focus();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            lockoutTimer?.Stop();
            if (!SessionInfo.Instance.IsLoggedIn)
                Application.Current.Shutdown();
        }
    }
}
