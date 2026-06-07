using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArizaTakip.Common;
using ArizaTakip.Common.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace TeknikPanel
{
    public partial class MainWindow : Window
    {
        private readonly string dbPath = DatabaseHelper.GetDatabasePath();
        private readonly string connectionString = DatabaseHelper.GetConnectionString();
        private DispatcherTimer? autoRefreshTimer;
        private FileSystemWatcher? dbWatcher;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            ArizalariYukle();
            BaslatOtomatikYenileme();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (SessionInfo.Instance.IsLoggedIn)
            {
                var user = SessionInfo.Instance.CurrentUser;
                txtKullanici.Text = $"{user.FullName} ({user.Role.RoleName})";
                btnKullanicilar.Visibility = AuthService.IsRoleAllowed(user, "Admin")
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                btnAuditLog.Visibility = btnKullanicilar.Visibility;
            }
        }

        private void BtnAuditLog_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionInfo.Instance.IsLoggedIn ||
                !AuthService.IsRoleAllowed(SessionInfo.Instance.CurrentUser, "Admin"))
                return;

            AuditLogWindow.ShowDialog(this);
        }

        private void BtnSifre_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionInfo.Instance.IsLoggedIn)
                return;

            PasswordChangeWindow.ShowDialog(this, SessionInfo.Instance.CurrentUser.UserId);
        }

        private void BtnKullanicilar_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionInfo.Instance.IsLoggedIn ||
                !AuthService.IsRoleAllowed(SessionInfo.Instance.CurrentUser, "Admin"))
                return;

            var window = new KullaniciYonetimWindow(SessionInfo.Instance.CurrentUser.UserId)
            {
                Owner = this
            };
            window.ShowDialog();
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

        private SqliteConnection GetConnection() => DatabaseHelper.GetConnection();

        private void ArizalariYukle()
        {
            var arizaListesi = new List<ArizaKaydi>();
            string hataDetay = "";

            try
            {
                using (var con = GetConnection())
                {
                    con.Open();

                    string query = @"SELECT 
                                        Id,
                                        COALESCE(FisNo, Id) as FisNo,
                                        Birim, 
                                        Sikayet, 
                                        Tarih, 
                                        Aciliyet, 
                                        Durum,
                                        PersonelAdi,
                                        PersonelTelefon
                                     FROM Arizalar 
                                     ORDER BY Tarih DESC";

                    using (var cmd = new SqliteCommand(query, con))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                DateTime tarihSaat = DateTime.Parse(reader.GetString(4));
                                
                                arizaListesi.Add(new ArizaKaydi
                                {
                                    Id = reader.GetInt32(0),
                                    FisNo = reader.GetInt32(1).ToString("D3"),
                                    Tarih = tarihSaat.ToString("dd.MM.yyyy"),
                                    Saat = tarihSaat.ToString("HH:mm"),
                                    Birim = reader.GetString(2),
                                    Sikayet = reader.GetString(3),
                                    Personel = reader.IsDBNull(7) ? "-" : reader.GetString(7),
                                    Telefon = reader.IsDBNull(8) ? "-" : reader.GetString(8),
                                    Aciliyet = reader.GetString(5),
                                    Durum = reader.GetString(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (SqliteException sqlEx)
            {
                hataDetay = $"SQLite Hatası:\n" +
                           $"Mesaj: {sqlEx.Message}\n\n" +
                           $"Veritabanı dosyası: {dbPath}\n\n" +
                           $"Detay: {sqlEx.ToString()}";
                
                MessageBox.Show(hataDetay, "Veritabanı Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
                
                // Hata durumunda örnek veri yükle
                arizaListesi = GetOrnekVeriler();
            }
            catch (Exception ex)
            {
                hataDetay = $"Genel Hata:\n{ex.Message}\n\nDetay:\n{ex.ToString()}";
                MessageBox.Show(hataDetay, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                
                // Hata durumunda örnek veri yükle
                arizaListesi = GetOrnekVeriler();
            }

            dgArizalar.ItemsSource = arizaListesi;

            // İstatistikleri güncelle
            txtToplam.Text = arizaListesi.Count.ToString();
            txtBekleyen.Text = arizaListesi.FindAll(a => a.Durum == "İnceleniyor" || a.Durum == "Onarılma Esnasında").Count.ToString();
            txtTamamlanan.Text = arizaListesi.FindAll(a => a.Durum == "Tamamlandı").Count.ToString();
            
            // Son yenileme zamanını güncelle
            txtSonYenileme.Text = $"Son güncelleme: {DateTime.Now:HH:mm:ss}";
        }

        private List<ArizaKaydi> GetOrnekVeriler()
        {
            return new List<ArizaKaydi>()
            {
                new ArizaKaydi
                {
                    FisNo="001",
                    Tarih=DateTime.Now.ToString("dd.MM.yyyy"),
                    Saat=DateTime.Now.ToString("HH:mm"),
                    Birim="Ameliyathane",
                    Personel="Özcan",
                    Aciliyet="Acil",
                    Durum="Servise Bildirilmiş"
                },
                new ArizaKaydi
                {
                    FisNo="002",
                    Tarih=DateTime.Now.ToString("dd.MM.yyyy"),
                    Saat=DateTime.Now.ToString("HH:mm"),
                    Birim="Röntgen",
                    Personel="Ahmet",
                    Aciliyet="Normal",
                    Durum="Gidilen Arıza"
                }
            };
        }

        // SATIR RENKLENDİRME
        private void dgArizalar_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.Item is ArizaKaydi ariza)
            {
                switch (ariza.Aciliyet)
                {
                    case "Acil":
                        e.Row.Background = new SolidColorBrush(Color.FromRgb(255, 120, 120)); // kırmızı
                        break;

                    case "Normal":
                        e.Row.Background = new SolidColorBrush(Color.FromRgb(255, 240, 150)); // sarı
                        break;

                    case "Düşük":
                        e.Row.Background = new SolidColorBrush(Color.FromRgb(180, 255, 180)); // yeşil
                        break;

                    default:
                        e.Row.Background = Brushes.White;
                        break;
                }
            }
        }

        private void cmbAciliyet_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Otomatik filtreleme için BtnFiltrele_Click çağırılabilir
        }

        private void BtnFiltrele_Click(object sender, RoutedEventArgs e)
        {
            var arizaListesi = new List<ArizaKaydi>();

            try
            {
                using (var con = GetConnection())
                {
                    con.Open();

                    // Dinamik sorgu oluştur
                    string query = @"SELECT 
                                        Id,
                                        COALESCE(FisNo, Id) as FisNo,
                                        Birim, 
                                        Sikayet, 
                                        Tarih, 
                                        Aciliyet, 
                                        Durum,
                                        PersonelAdi,
                                        PersonelTelefon
                                     FROM Arizalar 
                                     WHERE 1=1";

                    // Birim filtresi
                    var selectedBirim = (cmbBirim.SelectedItem as ComboBoxItem)?.Content.ToString();
                    if (selectedBirim != null && selectedBirim != "Tümü")
                    {
                        query += " AND Birim = @Birim";
                    }

                    // Durum filtresi
                    var selectedDurum = (cmbDurum.SelectedItem as ComboBoxItem)?.Content.ToString();
                    if (selectedDurum != null && selectedDurum != "Tümü")
                    {
                        query += " AND Durum = @Durum";
                    }

                    // Aciliyet filtresi
                    var selectedAciliyet = (cmbAciliyet.SelectedItem as ComboBoxItem)?.Content.ToString();
                    if (selectedAciliyet != null && selectedAciliyet != "Tümü")
                    {
                        query += " AND Aciliyet = @Aciliyet";
                    }

                    query += " ORDER BY Tarih DESC";

                    using (var cmd = new SqliteCommand(query, con))
                    {
                        // Parametreleri ekle
                        if (selectedBirim != null && selectedBirim != "Tümü")
                        {
                            cmd.Parameters.AddWithValue("@Birim", selectedBirim);
                        }
                        if (selectedDurum != null && selectedDurum != "Tümü")
                        {
                            cmd.Parameters.AddWithValue("@Durum", selectedDurum);
                        }
                        if (selectedAciliyet != null && selectedAciliyet != "Tümü")
                        {
                            cmd.Parameters.AddWithValue("@Aciliyet", selectedAciliyet);
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                DateTime tarihSaat = DateTime.Parse(reader.GetString(4));
                                
                                arizaListesi.Add(new ArizaKaydi
                                {
                                    Id = reader.GetInt32(0),
                                    FisNo = reader.GetInt32(1).ToString("D3"),
                                    Tarih = tarihSaat.ToString("dd.MM.yyyy"),
                                    Saat = tarihSaat.ToString("HH:mm"),
                                    Birim = reader.GetString(2),
                                    Sikayet = reader.GetString(3),
                                    Personel = reader.IsDBNull(7) ? "-" : reader.GetString(7),
                                    Telefon = reader.IsDBNull(8) ? "-" : reader.GetString(8),
                                    Aciliyet = reader.GetString(5),
                                    Durum = reader.GetString(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Filtreleme hatası: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            dgArizalar.ItemsSource = arizaListesi;

            // İstatistikleri güncelle
            txtToplam.Text = arizaListesi.Count.ToString();
            txtBekleyen.Text = arizaListesi.FindAll(a => a.Durum == "İnceleniyor" || a.Durum == "Onarılma Esnasında").Count.ToString();
            txtTamamlanan.Text = arizaListesi.FindAll(a => a.Durum == "Tamamlandı").Count.ToString();
            
            // Son yenileme zamanını güncelle
            txtSonYenileme.Text = $"Son güncelleme: {DateTime.Now:HH:mm:ss}";
        }

        private void BaslatOtomatikYenileme()
        {
            // 5 saniyede bir otomatik yenileme
            autoRefreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            autoRefreshTimer.Tick += (s, e) => ArizalariYukle();
            autoRefreshTimer.Start();

            // Veritabanı değişikliklerini izle
            try
            {
                var dbDirectory = Path.GetDirectoryName(dbPath);
                if (dbDirectory != null && Directory.Exists(dbDirectory))
                {
                    dbWatcher = new FileSystemWatcher(dbDirectory)
                    {
                        Filter = "ArizaTakip.db",
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
                    };
                    dbWatcher.Changed += (s, e) => Dispatcher.Invoke(() => ArizalariYukle());
                    dbWatcher.EnableRaisingEvents = true;
                }
            }
            catch
            {
                // FileSystemWatcher başarısız olursa sadece timer kullan
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            autoRefreshTimer?.Stop();
            dbWatcher?.Dispose();
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgArizalar.ItemsSource is not List<ArizaKaydi> list || list.Count == 0)
            {
                MessageBox.Show("Dışa aktarılacak kayıt yok.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Arıza listesini kaydet",
                Filter = "CSV dosyası|*.csv",
                FileName = $"Arizalar_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var headers = new[] { "Fiş No", "Tarih", "Saat", "Birim", "Personel", "Telefon", "Aciliyet", "Durum", "Şikayet" };
                var rows = new List<IReadOnlyList<string>>();

                foreach (var a in list)
                {
                    rows.Add(new[]
                    {
                        a.FisNo, a.Tarih, a.Saat, a.Birim, a.Personel, a.Telefon, a.Aciliyet, a.Durum, a.Sikayet
                    });
                }

                CsvExportHelper.Export(dialog.FileName, headers, rows);

                var user = SessionInfo.Instance.CurrentUser;
                AuditHelper.Log("EXPORT", true, user?.UserId, user?.Username,
                    $"CSV: {list.Count} kayıt → {dialog.FileName}");

                MessageBox.Show($"{list.Count} kayıt dışa aktarıldı.\n\n{dialog.FileName}",
                    "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            ArizalariYukle();
            MessageBox.Show("Arıza listesi güncellendi!", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void dgArizalar_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgArizalar.SelectedItem is ArizaKaydi ariza)
            {
                DetayGoster(ariza);
            }
        }

        private void BtnDetay_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int arizaId)
            {
                var ariza = (dgArizalar.ItemsSource as List<ArizaKaydi>)?.FirstOrDefault(a => a.Id == arizaId);
                if (ariza != null)
                {
                    DetayGoster(ariza);
                }
            }
        }

        private void DetayGoster(ArizaKaydi ariza)
        {
            var detayWindow = new DetayWindow(ariza);
            detayWindow.Owner = this;
            if (detayWindow.ShowDialog() == true)
            {
                // Değişiklik yapıldıysa listeyi yenile
                ArizalariYukle();
            }
        }

        private void BtnTamamla_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int arizaId)
            {
                var result = MessageBox.Show(
                    "Bu arızayı 'Tamamlandı' olarak işaretlemek istediğinizden emin misiniz?",
                    "Onay",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    DurumGuncelle(arizaId, "Tamamlandı");
                }
            }
        }

        private void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int arizaId)
            {
                var result = MessageBox.Show(
                    "Bu arıza kaydını silmek istediğinizden emin misiniz?\n\nBu işlem geri alınamaz!",
                    "Silme Onayı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    ArizaSil(arizaId);
                }
            }
        }

        private void DurumGuncelle(int arizaId, string yeniDurum)
        {
            try
            {
                using (var con = GetConnection())
                {
                    con.Open();

                    string query = @"UPDATE Arizalar 
                                   SET Durum = @Durum, 
                                       GuncellenmeTarihi = @GuncellenmeTarihi 
                                   WHERE Id = @Id";

                    using (var cmd = new SqliteCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Durum", yeniDurum);
                        cmd.Parameters.AddWithValue("@GuncellenmeTarihi", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@Id", arizaId);

                        cmd.ExecuteNonQuery();
                    }
                }

                var user = SessionInfo.Instance.CurrentUser;
                AuditHelper.Log("FAULT_STATUS", true, user?.UserId, user?.Username,
                    $"Id={arizaId} → {yeniDurum}");

                MessageBox.Show("Arıza durumu güncellendi!", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                ArizalariYukle();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Durum güncelleme hatası:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ArizaSil(int arizaId)
        {
            try
            {
                int silinenFisNo = 0;

                using (var con = GetConnection())
                {
                    con.Open();

                    // Önce silinen kaydın FisNo'sunu al
                    string getFisNoQuery = "SELECT FisNo FROM Arizalar WHERE Id = @Id";
                    using (var cmd = new SqliteCommand(getFisNoQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Id", arizaId);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            silinenFisNo = Convert.ToInt32(result);
                        }
                    }

                    // Kaydı sil
                    string deleteQuery = "DELETE FROM Arizalar WHERE Id = @Id";
                    using (var cmd = new SqliteCommand(deleteQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Id", arizaId);
                        cmd.ExecuteNonQuery();
                    }

                    // Silinen FisNo'dan büyük olanları 1 azalt
                    if (silinenFisNo > 0)
                    {
                        string updateQuery = "UPDATE Arizalar SET FisNo = FisNo - 1 WHERE FisNo > @SilinenFisNo";
                        using (var cmd = new SqliteCommand(updateQuery, con))
                        {
                            cmd.Parameters.AddWithValue("@SilinenFisNo", silinenFisNo);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                var user = SessionInfo.Instance.CurrentUser;
                AuditHelper.Log("FAULT_DELETE", true, user?.UserId, user?.Username,
                    $"Id={arizaId} FisNo={silinenFisNo}");

                MessageBox.Show("Arıza kaydı silindi ve fiş numaraları yeniden düzenlendi!", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                ArizalariYukle();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Silme hatası:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // Veri Modeli
    public class ArizaKaydi
    {
        public int Id { get; set; }
        public string FisNo { get; set; } = string.Empty;
        public string Tarih { get; set; } = string.Empty;
        public string Saat { get; set; } = string.Empty;
        public string Birim { get; set; } = string.Empty;
        public string Personel { get; set; } = string.Empty;
        public string Aciliyet { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
        public string Sikayet { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        
        public bool Tamamlandi => Durum == "Tamamlandı";
        public string TamamlandiMetin => Tamamlandi ? "✓ TAMAMLANDI" : "✗ BEKLEMEDE";
    }
}
