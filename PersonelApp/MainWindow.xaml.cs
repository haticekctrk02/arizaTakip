using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArizaTakip.Common;
using ArizaTakip.Common.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace PersonelApp
{
    public partial class MainWindow : Window
    {
        private readonly string dbPath = DatabaseHelper.GetDatabasePath();
        private string? currentTelefon;
        private string? selectedFilePath;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (SessionInfo.Instance.IsLoggedIn)
            {
                var user = SessionInfo.Instance.CurrentUser;
                txtKullanici.Text = $"{user.FullName} ({user.Role.RoleName})";

                if (!string.IsNullOrWhiteSpace(user.FullName))
                    txtAd.Text = user.FullName;
                if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
                {
                    txtTelefon.Text = user.PhoneNumber;
                    txtTelefonArama.Text = user.PhoneNumber;
                    currentTelefon = ValidationHelper.NormalizePhoneNumber(user.PhoneNumber);
                }
            }
        }

        private SqliteConnection GetConnection() => DatabaseHelper.GetConnection();

        private void BtnSifre_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionInfo.Instance.IsLoggedIn)
                return;

            PasswordChangeWindow.ShowDialog(this, SessionInfo.Instance.CurrentUser.UserId);
        }

        private void BtnCikis_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Çıkış yapmak istediğinize emin misiniz?", "Çıkış",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
                return;

            SessionInfo.Instance.Logout();
            new LoginWindow().Show();
            Close();
        }

        private void BtnGonder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(cmbBirim.Text) ||
                string.IsNullOrWhiteSpace(txtSikayet.Text) ||
                string.IsNullOrWhiteSpace(cmbAciliyet.Text))
            {
                MessageBox.Show("Lütfen tüm zorunlu alanları doldurun!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var con = GetConnection();
                con.Open();

                int yeniFisNo = 1;
                using (var maxFisCmd = new SqliteCommand("SELECT COALESCE(MAX(FisNo), 0) + 1 FROM Arizalar", con))
                {
                    var result = maxFisCmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        yeniFisNo = Convert.ToInt32(result);
                }

                string personelAdi = string.IsNullOrWhiteSpace(txtAd.Text)
                    ? SessionInfo.Instance.CurrentUser?.FullName ?? ""
                    : txtAd.Text;
                string personelTelefon = string.IsNullOrWhiteSpace(txtTelefon.Text)
                    ? SessionInfo.Instance.CurrentUser?.PhoneNumber ?? ""
                    : txtTelefon.Text;
                personelTelefon = ValidationHelper.NormalizePhoneNumber(personelTelefon);

                string query = @"INSERT INTO Arizalar
                                (FisNo, Birim, Sikayet, Tarih, Aciliyet, Durum, PersonelAdi, PersonelTelefon, EklenmeTarihi)
                                VALUES (@FisNo, @Birim, @Sikayet, @Tarih, @Aciliyet, 'İnceleniyor', @PersonelAdi, @PersonelTelefon, @EklenmeTarihi)";

                using var cmd = new SqliteCommand(query, con);
                cmd.Parameters.AddWithValue("@FisNo", yeniFisNo);
                cmd.Parameters.AddWithValue("@Birim", cmbBirim.Text);
                cmd.Parameters.AddWithValue("@Sikayet", txtSikayet.Text);
                cmd.Parameters.AddWithValue("@Tarih", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@Aciliyet", cmbAciliyet.Text);
                cmd.Parameters.AddWithValue("@PersonelAdi", string.IsNullOrWhiteSpace(personelAdi) ? (object)DBNull.Value : personelAdi);
                cmd.Parameters.AddWithValue("@PersonelTelefon", string.IsNullOrWhiteSpace(personelTelefon) ? (object)DBNull.Value : personelTelefon);
                cmd.Parameters.AddWithValue("@EklenmeTarihi", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.ExecuteNonQuery();

                long arizaId = Convert.ToInt64(new SqliteCommand("SELECT last_insert_rowid()", con).ExecuteScalar());

                if (!string.IsNullOrEmpty(selectedFilePath))
                {
                    int? userId = SessionInfo.Instance.CurrentUser?.UserId;
                    if (!AttachmentHelper.SaveAttachment((int)arizaId, selectedFilePath, userId, out string? attachError))
                    {
                        MessageBox.Show($"Arıza kaydedildi ancak dosya eklenemedi:\n{attachError}",
                            "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }

                LogHelper.Info($"Yeni arıza bildirimi: Fiş #{yeniFisNo}");
                AuditHelper.Log("FAULT_CREATE", true, SessionInfo.Instance.CurrentUser?.UserId,
                    SessionInfo.Instance.CurrentUser?.Username, $"Fiş #{yeniFisNo} - {cmbBirim.Text}");
                MessageBox.Show("Arıza bildirimi başarıyla gönderildi!", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                TemizleForm();
            }
            catch (SqliteException sqlEx)
            {
                MessageBox.Show($"Veritabanı Hatası:\n\n{sqlEx.Message}\n\nDosya: {dbPath}",
                    "Veritabanı Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                LogHelper.Error("Arıza bildirimi hatası", ex);
                MessageBox.Show($"Beklenmeyen hata:\n\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDosyaSec_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Arıza eki seçin",
                Filter = "Desteklenen dosyalar|*.jpg;*.jpeg;*.png;*.gif;*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.txt;*.zip|Tüm dosyalar|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                selectedFilePath = dialog.FileName;
                txtSeciliDosya.Text = System.IO.Path.GetFileName(selectedFilePath);
            }
        }

        private void TemizleForm()
        {
            cmbBirim.SelectedIndex = -1;
            cmbAciliyet.SelectedIndex = -1;
            txtSikayet.Clear();
            selectedFilePath = null;
            txtSeciliDosya.Text = "Dosya seçilmedi";
            if (!SessionInfo.Instance.IsLoggedIn)
            {
                txtAd.Clear();
                txtTelefon.Clear();
            }
        }

        private void BtnTabBildirim_Click(object sender, RoutedEventArgs e)
        {
            panelBildirim.Visibility = Visibility.Visible;
            panelTakip.Visibility = Visibility.Collapsed;
            btnTabBildirim.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3F51B5"));
            btnTabBildirim.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
            btnTabTakip.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7986CB"));
            btnTabTakip.BorderBrush = Brushes.Transparent;
        }

        private void BtnTabTakip_Click(object sender, RoutedEventArgs e)
        {
            panelBildirim.Visibility = Visibility.Collapsed;
            panelTakip.Visibility = Visibility.Visible;
            btnTabTakip.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3F51B5"));
            btnTabTakip.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
            btnTabBildirim.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7986CB"));
            btnTabBildirim.BorderBrush = Brushes.Transparent;

            if (SessionInfo.Instance.IsLoggedIn &&
                !string.IsNullOrWhiteSpace(txtTelefonArama.Text))
            {
                currentTelefon = ValidationHelper.NormalizePhoneNumber(txtTelefonArama.Text);
                if (!string.IsNullOrEmpty(currentTelefon))
                    ArizalariYukle();
            }
        }

        private void BtnArizalarimGoster_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTelefonArama.Text))
            {
                MessageBox.Show("Lütfen telefon numaranızı girin!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            currentTelefon = ValidationHelper.NormalizePhoneNumber(txtTelefonArama.Text.Trim());
            if (string.IsNullOrEmpty(currentTelefon))
            {
                MessageBox.Show("Geçerli bir telefon numarası girin!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ArizalariYukle();
        }

        private void BtnYenileArizalarim_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(currentTelefon))
            {
                MessageBox.Show("Lütfen önce telefon numaranızı girerek arızalarınızı görüntüleyin!", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ArizalariYukle();
        }

        private void ArizalariYukle()
        {
            var arizalar = new List<ArizaDetay>();

            try
            {
                using var con = GetConnection();
                con.Open();

                string query = @"SELECT Id, COALESCE(FisNo, Id) as FisNo, Birim, Sikayet, Tarih, Aciliyet, Durum, TeknikNot
                                FROM Arizalar WHERE PersonelTelefon = @Telefon ORDER BY Tarih DESC";

                using var cmd = new SqliteCommand(query, con);
                cmd.Parameters.AddWithValue("@Telefon", currentTelefon);

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    DateTime tarihSaat = DateTime.Parse(reader.GetString(4));
                    string? teknikNot = reader.IsDBNull(7) ? null : reader.GetString(7);

                    arizalar.Add(new ArizaDetay
                    {
                        Id = reader.GetInt32(0),
                        FisNo = $"Fiş #{reader.GetInt32(1):D3}",
                        TarihSaat = tarihSaat.ToString("dd.MM.yyyy HH:mm"),
                        Birim = reader.GetString(2),
                        Sikayet = reader.GetString(3),
                        Aciliyet = reader.GetString(5),
                        Durum = reader.GetString(6),
                        TeknikNot = string.IsNullOrWhiteSpace(teknikNot) ? "Henüz teknik not eklenmedi" : teknikNot,
                        TeknikNotVarMi = string.IsNullOrWhiteSpace(teknikNot) ? Visibility.Collapsed : Visibility.Visible
                    });
                }

                lstArizalarim.ItemsSource = arizalar;
                txtToplamArizalarim.Text = $"Toplam: {arizalar.Count}";
                borderBosListe.Visibility = arizalar.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                LogHelper.Error("Arıza listesi yükleme hatası", ex);
                MessageBox.Show($"Arızalar yüklenirken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Label_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is TextBlock textBlock)
            {
                var parent = VisualTreeHelper.GetParent(textBlock) as FrameworkElement;
                var focusableControl = parent != null ? FindFirstFocusableControl(parent) : null;
                focusableControl?.Focus();
            }
        }

        private UIElement? FindFirstFocusableControl(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is UIElement element && element.Focusable)
                    return element;

                var found = FindFirstFocusableControl(child);
                if (found != null)
                    return found;
            }
            return null;
        }
    }

    public class ArizaDetay
    {
        public int Id { get; set; }
        public string FisNo { get; set; } = string.Empty;
        public string TarihSaat { get; set; } = string.Empty;
        public string Birim { get; set; } = string.Empty;
        public string Sikayet { get; set; } = string.Empty;
        public string Aciliyet { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
        public string TeknikNot { get; set; } = string.Empty;
        public Visibility TeknikNotVarMi { get; set; } = Visibility.Collapsed;
    }
}
