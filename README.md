# Arıza Takip Sistemi

Hastane ve kurumlar için arıza bildirim ve takip uygulaması. İki ayrı WPF masaüstü programından oluşur:

| Uygulama | Amaç |
|----------|------|
| **PersonelApp** | Personelin arıza bildirmesi |
| **TeknikPanel** | Teknik ekibin arızaları görüntülemesi ve takibi |

---

## Gereksinimler

- Windows 10/11
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

SQL Server gerekmez; veritabanı SQLite kullanır.

---

## Hızlı Başlangıç

Proje kökündeki `Baslat.bat` dosyasını çift tıklayın veya:

```bat
Baslat.bat
```

### Menü seçenekleri

| Seçenek | Açıklama |
|---------|----------|
| **1 – Hızlı Başlat** | Derler, hangi uygulamayı açacağınızı sorar (Debug) |
| **2 – Test Başlat** | Her iki uygulamayı birden açar (Debug) |
| **3 – Release Başlat** | Release derler ve her iki uygulamayı açar |
| **4 – Yeniden Başlat** | Çalışan uygulamaları kapatır, derler ve tekrar açar |
| **5 – Veritabanı Oluştur** | `UpdateDb` aracıyla örnek veritabanı oluşturur |

### Manuel çalıştırma

```bash
dotnet build ArizaTakip.sln
```

```bash
# TeknikPanel
TeknikPanel\bin\Debug\net8.0-windows\TeknikPanel.exe

# PersonelApp
PersonelApp\bin\Debug\net8.0-windows\PersonelApp.exe
```

---

## Giriş Bilgileri

| Uygulama | Kullanıcı | Şifre | Rol |
|----------|-----------|-------|-----|
| TeknikPanel | `admin` | `Admin123!` | Admin |
| TeknikPanel | `teknisyen` | `Teknisyen123!` | Teknisyen |
| PersonelApp | `personel` | `Personel123!` | Personel |

İlk girişten sonra admin şifresini değiştirmeniz önerilir.

---

## Veritabanı

Uygulama çalışırken veriler şu merkezi konumda tutulur:

```
%APPDATA%\ArizaTakip\ArizaTakip.db
```

Örnek: `C:\Users\Kullanici\AppData\Roaming\ArizaTakip\ArizaTakip.db`

İlk açılışta veritabanı otomatik oluşturulur. Manuel kurulum için:

```bash
dotnet run --project UpdateDb\UpdateDb.csproj
```

veya `Baslat.bat` → **5 – Veritabanı Oluştur**

Veritabanı sıfırlama: `dotnet run --project UpdateDb\UpdateDb.csproj`

---

## Kullanım

### PersonelApp

1. `personel` hesabıyla giriş yapın
2. Birim, şikayet ve aciliyet bilgilerini doldurun
3. **Arıza Bildir** ile kaydedin

### TeknikPanel

1. `admin` veya `teknisyen` hesabıyla giriş yapın
2. Listeden arızaları görüntüleyin ve filtreleyin
3. **Yenile** ile güncel kayıtları alın
4. Detay penceresinden durum güncelleyin
5. **Şifre** butonu ile şifrenizi değiştirin
6. Admin olarak **Kullanıcılar** butonu ile kullanıcı ekleyin / aktif-pasif yapın

**Test akışı:** PersonelApp'te arıza bildirin → TeknikPanel'de Yenile'ye basın → kayıt listede görünmeli.

---

## Proje Yapısı

```
ArizaTakipProjesi/
├── Baslat.bat              # Tek başlatıcı (tüm işlemler)
├── ArizaTakip.sln
├── Common/                 # Ortak kütüphane
│   ├── DatabaseHelper.cs
│   ├── AuthService.cs
│   ├── AuditHelper.cs
│   ├── RememberMeHelper.cs
│   ├── LogHelper.cs
│   ├── SecurityHelper.cs
│   ├── ValidationHelper.cs
│   └── Models.cs
├── PersonelApp/            # Personel uygulaması (WPF)
├── TeknikPanel/            # Teknik panel (WPF)
└── UpdateDb/               # Veritabanı oluşturma aracı
    ├── Program.cs
    └── CreateDatabase_SQLite.sql
```

---

## Teknik Bilgiler

- **Framework:** .NET 8, WPF
- **Veritabanı:** SQLite (`Microsoft.Data.Sqlite`)
- **Güvenlik:** SHA256 + salt şifre hash, SQL injection koruması, oturum yönetimi
- **Hesap kilitleme:** 5 başarısız girişte 30 dakika kilit (veritabanında)
- **Audit log:** Giriş/çıkış ve arıza işlemleri `AuditLogs` tablosuna kaydedilir (Admin: **Kayıtlar** butonu)
- **Dosya eki:** Arıza bildiriminde ve detay penceresinde dosya eklenebilir (max 10 MB)
- **Loglar:** Uygulama klasöründe `Logs\ArizaTakip_YYYYMMDD.log`

### Aciliyet seviyeleri

- **Acil** – kırmızı
- **Normal** – sarı
- **Düşük** – yeşil

---

## Sorun Giderme

### Derleme hatası

```bash
dotnet restore ArizaTakip.sln
dotnet build ArizaTakip.sln
```

### Uygulama açılmıyor

- .NET 8 SDK kurulu olduğundan emin olun: `dotnet --version`
- Önce `Baslat.bat` ile derleyin

### Giriş yapılamıyor

- Kullanıcı adı ve şifreyi tablodaki değerlerle karşılaştırın
- Veritabanını sıfırlamak için `%APPDATA%\ArizaTakip\ArizaTakip.db` dosyasını silin ve uygulamayı yeniden başlatın

### PersonelApp'teki arıza TeknikPanel'de görünmüyor

- Her iki uygulama aynı veritabanını kullanır; TeknikPanel'de **Yenile**'ye basın
- Veritabanı dosyasını kontrol edin: `%APPDATA%\ArizaTakip\`

### Log dosyaları

```
PersonelApp\bin\Debug\net8.0-windows\Logs\
TeknikPanel\bin\Debug\net8.0-windows\Logs\
```

---

## Yedekleme

Veritabanını yedeklemek için dosyayı kopyalayın:

```bat
copy "%APPDATA%\ArizaTakip\ArizaTakip.db" "yedek_ArizaTakip.db"
```
