using System;
using System.Windows;
using System.Windows.Media;
using ArizaTakip.Common;
using ArizaTakip.Common.Models;
using Microsoft.Data.Sqlite;

namespace TeknikPanel
{
    public partial class DetayWindow : Window
    {
        private readonly ArizaKaydi ariza;
        private readonly string connectionString = DatabaseHelper.GetConnectionString();

        public DetayWindow(ArizaKaydi ariza)
        {
            InitializeComponent();
            this.ariza = ariza;
            
            VerileriYukle();
            EkleriYukle();
        }

        private void EkleriYukle()
        {
            lstEkler.ItemsSource = AttachmentHelper.GetAttachments(ariza.Id);
            lstEkler.DisplayMemberPath = "DisplayText";
        }

        private void BtnEkEkle_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Dosya ekle",
                Filter = "Desteklenen|*.jpg;*.jpeg;*.png;*.gif;*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.txt;*.zip|*.*|Tüm dosyalar|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            int? userId = SessionInfo.Instance.CurrentUser?.UserId;
            if (!AttachmentHelper.SaveAttachment(ariza.Id, dialog.FileName, userId, out string? error))
            {
                MessageBox.Show(error ?? "Dosya eklenemedi.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            EkleriYukle();
        }

        private void BtnEkAc_Click(object sender, RoutedEventArgs e)
        {
            if (lstEkler.SelectedItem is not AttachmentInfo info)
            {
                MessageBox.Show("Lütfen bir dosya seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!AttachmentHelper.OpenAttachment(info.AttachmentId))
                MessageBox.Show("Dosya açılamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void VerileriYukle()
        {
            // Başlık
            txtFisNo.Text = $"Fiş #{ariza.FisNo}";

            // Bilgiler
            txtBirim.Text = ariza.Birim;
            txtTarih.Text = ariza.Tarih;
            txtSaat.Text = ariza.Saat;
            txtSikayet.Text = ariza.Sikayet;
            txtPersonel.Text = ariza.Personel;
            txtTelefon.Text = ariza.Telefon;
            txtAciliyet.Text = ariza.Aciliyet;

            // Mevcut durumu seç
            foreach (var item in cmbDurum.Items)
            {
                if (item is System.Windows.Controls.ComboBoxItem comboItem && 
                    comboItem.Content.ToString() == ariza.Durum)
                {
                    cmbDurum.SelectedItem = item;
                    break;
                }
            }

            // Mevcut notu yükle
            try
            {
                using (var con = new SqliteConnection(connectionString))
                {
                    con.Open();
                    var cmd = new SqliteCommand("SELECT TeknikNot FROM Arizalar WHERE Id = @Id", con);
                    cmd.Parameters.AddWithValue("@Id", ariza.Id);
                    
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        txtNot.Text = result.ToString();
                    }
                }
            }
            catch { }
        }

        private void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (cmbDurum.SelectedItem == null)
            {
                MessageBox.Show("Lütfen durum seçin!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string yeniDurum = (cmbDurum.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "";
                string teknikNot = txtNot.Text.Trim();

                using (var con = new SqliteConnection(connectionString))
                {
                    con.Open();

                    string query = @"UPDATE Arizalar 
                                   SET Durum = @Durum, 
                                       TeknikNot = @TeknikNot,
                                       GuncellenmeTarihi = @GuncellenmeTarihi 
                                   WHERE Id = @Id";

                    using (var cmd = new SqliteCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Durum", yeniDurum);
                        cmd.Parameters.AddWithValue("@TeknikNot", string.IsNullOrEmpty(teknikNot) ? (object)DBNull.Value : teknikNot);
                        cmd.Parameters.AddWithValue("@GuncellenmeTarihi", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@Id", ariza.Id);

                        cmd.ExecuteNonQuery();
                    }
                }

                var user = SessionInfo.Instance.CurrentUser;
                AuditHelper.Log("FAULT_UPDATE", true, user?.UserId, user?.Username,
                    $"Fiş #{ariza.FisNo} → {yeniDurum}");

                MessageBox.Show("Durum ve notlar başarıyla kaydedildi!",
                    "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Güncelleme hatası:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Label_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBlock textBlock)
            {
                // TextBlock'un parent'ını bul (StackPanel içinde)
                var parent = VisualTreeHelper.GetParent(textBlock) as FrameworkElement;
                if (parent != null)
                {
                    // StackPanel içindeki ilk focusable kontrolü bul
                    var focusableControl = FindFirstFocusableControl(parent);
                    if (focusableControl != null)
                    {
                        focusableControl.Focus();
                    }
                }
            }
        }

        private UIElement? FindFirstFocusableControl(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is UIElement element && element.Focusable)
                {
                    return element;
                }
                
                // Recursive olarak alt kontrolleri kontrol et
                var found = FindFirstFocusableControl(child);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}
