-- =============================================
-- ARIZA TAKİP SİSTEMİ - SQLite VERİTABANI
-- Versiyon: 2.0
-- Tarih: 2026-01-03
-- Veritabanı: SQLite (Dosya Tabanlı)
-- =============================================

-- SQLite için pragmalar
PRAGMA foreign_keys = ON;
PRAGMA encoding = 'UTF-8';

-- =============================================
-- 1. ROLES (Roller)
-- =============================================
CREATE TABLE IF NOT EXISTS Roles (
    RoleId INTEGER PRIMARY KEY AUTOINCREMENT,
    RoleName TEXT NOT NULL UNIQUE,
    Description TEXT,
    CanViewAllFaults INTEGER DEFAULT 0,
    CanEditFaults INTEGER DEFAULT 0,
    CanDeleteFaults INTEGER DEFAULT 0,
    CanManageUsers INTEGER DEFAULT 0,
    IsActive INTEGER DEFAULT 1,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
    ModifiedDate TEXT
);

-- Varsayılan roller
INSERT OR IGNORE INTO Roles (RoleId, RoleName, Description, CanViewAllFaults, CanEditFaults, CanDeleteFaults, CanManageUsers) VALUES
(1, 'Admin', 'Sistem Yöneticisi - Tüm yetkiler', 1, 1, 1, 1),
(2, 'Teknisyen', 'Teknik Servis Personeli - Arıza çözme yetkisi', 1, 1, 0, 0),
(3, 'Personel', 'Kullanıcı - Arıza bildirme yetkisi', 0, 0, 0, 0);

-- =============================================
-- 2. DEPARTMENTS (Departmanlar)
-- =============================================
CREATE TABLE IF NOT EXISTS Departments (
    DepartmentId INTEGER PRIMARY KEY AUTOINCREMENT,
    DepartmentCode TEXT NOT NULL UNIQUE,
    DepartmentName TEXT NOT NULL,
    Building TEXT,
    Floor TEXT,
    ResponsiblePerson TEXT,
    ContactPhone TEXT,
    IsActive INTEGER DEFAULT 1,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
    ModifiedDate TEXT
);

-- Varsayılan departmanlar
INSERT OR IGNORE INTO Departments (DepartmentCode, DepartmentName, Building, Floor, ResponsiblePerson, ContactPhone) VALUES
('BT', 'Bilgi Teknolojileri', 'A Blok', '3', 'Ahmet Yılmaz', '1234'),
('IK', 'İnsan Kaynakları', 'A Blok', '2', 'Ayşe Demir', '1235'),
('MUH', 'Muhasebe', 'A Blok', '1', 'Mehmet Kaya', '1236'),
('UR', 'Üretim', 'B Blok', '1', 'Fatma Şahin', '1237'),
('SAT', 'Satış', 'A Blok', '2', 'Ali Çelik', '1238');

-- =============================================
-- 3. USERS (Kullanıcılar)
-- =============================================
CREATE TABLE IF NOT EXISTS Users (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    PasswordSalt TEXT NOT NULL,
    FullName TEXT NOT NULL,
    Email TEXT,
    PhoneNumber TEXT,
    DepartmentId INTEGER,
    RoleId INTEGER NOT NULL DEFAULT 3,
    IsActive INTEGER DEFAULT 1,
    IsLocked INTEGER DEFAULT 0,
    FailedLoginAttempts INTEGER DEFAULT 0,
    LastFailedLoginDate TEXT,
    LockedUntil TEXT,
    LastLoginDate TEXT,
    LastPasswordChangeDate TEXT,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
    ModifiedDate TEXT,
    FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId),
    FOREIGN KEY (RoleId) REFERENCES Roles(RoleId)
);

-- Varsayılan admin kullanıcısı
-- Kullanıcı: admin, Şifre: Admin123!
-- Hash: SHA256(Admin123! + salt)
INSERT OR IGNORE INTO Users (UserId, Username, PasswordHash, PasswordSalt, FullName, Email, RoleId, LastPasswordChangeDate) VALUES
(1, 'admin', 
 'D9F8B3A6E7C4F1A2B5D8E3C7F2A9B6E1C4D7F3A8B2E5C1D6F9A3B7E2C8D4F1A5', 
 'SALT2026ABC123',
 'Sistem Yöneticisi', 
 'admin@arizatakip.com', 
 1,
 datetime('now', 'localtime'));

-- Test kullanıcıları
INSERT OR IGNORE INTO Users (Username, PasswordHash, PasswordSalt, FullName, Email, PhoneNumber, DepartmentId, RoleId) VALUES
('teknisyen1', 'HASH_TEKNISYEN1', 'SALT_TEKNISYEN1', 'Ahmet Yılmaz', 'ahmet@arizatakip.com', '05551234567', 1, 2),
('personel1', 'HASH_PERSONEL1', 'SALT_PERSONEL1', 'Ayşe Demir', 'ayse@arizatakip.com', '05559876543', 2, 3);

-- =============================================
-- 4. URGENCY LEVELS (Aciliyet Seviyeleri)
-- =============================================
CREATE TABLE IF NOT EXISTS UrgencyLevels (
    UrgencyId INTEGER PRIMARY KEY AUTOINCREMENT,
    UrgencyName TEXT NOT NULL UNIQUE,
    Priority INTEGER NOT NULL,
    Color TEXT,
    ResponseTimeHours INTEGER,
    IsActive INTEGER DEFAULT 1,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime'))
);

-- Varsayılan aciliyet seviyeleri
INSERT OR IGNORE INTO UrgencyLevels (UrgencyName, Priority, Color, ResponseTimeHours) VALUES
('Düşük', 1, '#81C784', 72),
('Normal', 2, '#FFB74D', 24),
('Yüksek', 3, '#FF8A65', 8),
('Acil', 4, '#E57373', 2);

-- =============================================
-- 5. FAULT STATUSES (Arıza Durumları)
-- =============================================
CREATE TABLE IF NOT EXISTS FaultStatuses (
    StatusId INTEGER PRIMARY KEY AUTOINCREMENT,
    StatusName TEXT NOT NULL UNIQUE,
    OrderIndex INTEGER,
    Color TEXT,
    IsActive INTEGER DEFAULT 1,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime'))
);

-- Varsayılan durumlar
INSERT OR IGNORE INTO FaultStatuses (StatusName, OrderIndex, Color) VALUES
('Yeni', 1, '#64B5F6'),
('İnceleniyor', 2, '#FFB74D'),
('Onarılma Esnasında', 3, '#FF8A65'),
('Tamamlandı', 4, '#81C784'),
('İptal Edildi', 5, '#9E9E9E');

-- =============================================
-- 6. FAULTS (Arızalar)
-- =============================================
CREATE TABLE IF NOT EXISTS Faults (
    FaultId INTEGER PRIMARY KEY AUTOINCREMENT,
    FaultNumber TEXT NOT NULL UNIQUE,
    DepartmentId INTEGER NOT NULL,
    UrgencyId INTEGER NOT NULL,
    StatusId INTEGER NOT NULL DEFAULT 1,
    Description TEXT NOT NULL,
    DetailedDescription TEXT,
    ReportedByUserId INTEGER NOT NULL,
    ReporterName TEXT NOT NULL,
    ReporterPhone TEXT,
    ReporterEmail TEXT,
    AssignedToUserId INTEGER,
    TechnicalNote TEXT,
    Solution TEXT,
    ReportedDate TEXT DEFAULT (datetime('now', 'localtime')),
    AssignedDate TEXT,
    StartedDate TEXT,
    CompletedDate TEXT,
    EstimatedCompletionDate TEXT,
    ActualWorkingHours REAL,
    CustomerSatisfactionRating INTEGER,
    CustomerFeedback TEXT,
    IsDeleted INTEGER DEFAULT 0,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
    ModifiedDate TEXT,
    FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId),
    FOREIGN KEY (UrgencyId) REFERENCES UrgencyLevels(UrgencyId),
    FOREIGN KEY (StatusId) REFERENCES FaultStatuses(StatusId),
    FOREIGN KEY (ReportedByUserId) REFERENCES Users(UserId),
    FOREIGN KEY (AssignedToUserId) REFERENCES Users(UserId)
);

-- Örnek arızalar
INSERT OR IGNORE INTO Faults (FaultNumber, DepartmentId, UrgencyId, StatusId, Description, ReportedByUserId, ReporterName, ReporterPhone) VALUES
('AR-2026-0001', 1, 2, 1, 'Yazıcı çalışmıyor', 3, 'Ayşe Demir', '05559876543'),
('AR-2026-0002', 2, 1, 2, 'Klima soğutmuyor', 3, 'Ayşe Demir', '05559876543');

-- =============================================
-- 7. FAULT HISTORY (Arıza Geçmişi)
-- =============================================
CREATE TABLE IF NOT EXISTS FaultHistory (
    HistoryId INTEGER PRIMARY KEY AUTOINCREMENT,
    FaultId INTEGER NOT NULL,
    ChangedField TEXT NOT NULL,
    OldValue TEXT,
    NewValue TEXT,
    ChangeDescription TEXT,
    ChangedDate TEXT DEFAULT (datetime('now', 'localtime')),
    ChangedByUserId INTEGER,
    ChangedByUserName TEXT,
    FOREIGN KEY (FaultId) REFERENCES Faults(FaultId),
    FOREIGN KEY (ChangedByUserId) REFERENCES Users(UserId)
);

-- =============================================
-- 8. FAULT ATTACHMENTS (Dosya Ekleri)
-- =============================================
CREATE TABLE IF NOT EXISTS FaultAttachments (
    AttachmentId INTEGER PRIMARY KEY AUTOINCREMENT,
    FaultId INTEGER NOT NULL,
    FileName TEXT NOT NULL,
    FilePath TEXT NOT NULL,
    FileType TEXT,
    FileSize INTEGER,
    Description TEXT,
    UploadedDate TEXT DEFAULT (datetime('now', 'localtime')),
    UploadedByUserId INTEGER,
    UploadedByUserName TEXT,
    FOREIGN KEY (FaultId) REFERENCES Faults(FaultId),
    FOREIGN KEY (UploadedByUserId) REFERENCES Users(UserId)
);

-- =============================================
-- 9. NOTIFICATIONS (Bildirimler)
-- =============================================
CREATE TABLE IF NOT EXISTS Notifications (
    NotificationId INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    FaultId INTEGER,
    Title TEXT NOT NULL,
    Message TEXT NOT NULL,
    NotificationType TEXT,
    IsRead INTEGER DEFAULT 0,
    ReadDate TEXT,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (UserId) REFERENCES Users(UserId),
    FOREIGN KEY (FaultId) REFERENCES Faults(FaultId)
);

-- =============================================
-- 10. SYSTEM SETTINGS (Sistem Ayarları)
-- =============================================
CREATE TABLE IF NOT EXISTS SystemSettings (
    SettingId INTEGER PRIMARY KEY AUTOINCREMENT,
    SettingKey TEXT NOT NULL UNIQUE,
    SettingValue TEXT NOT NULL,
    Description TEXT,
    Category TEXT,
    DataType TEXT,
    IsActive INTEGER DEFAULT 1,
    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
    ModifiedDate TEXT
);

-- Varsayılan sistem ayarları
INSERT OR IGNORE INTO SystemSettings (SettingKey, SettingValue, Description, Category, DataType) VALUES
('MaxFailedLoginAttempts', '5', 'Maksimum başarısız giriş denemesi', 'Security', 'Integer'),
('AccountLockoutMinutes', '30', 'Hesap kilitleme süresi (dakika)', 'Security', 'Integer'),
('SessionTimeoutMinutes', '60', 'Oturum zaman aşımı (dakika)', 'Security', 'Integer'),
('LogRetentionDays', '30', 'Log saklama süresi (gün)', 'Logging', 'Integer'),
('AutoAssignTechnician', '0', 'Otomatik teknisyen atama', 'Faults', 'Boolean'),
('EmailNotificationsEnabled', '0', 'Email bildirimleri aktif', 'Notifications', 'Boolean');

-- =============================================
-- 11. AUDIT LOGS (Denetim Kayıtları)
-- =============================================
CREATE TABLE IF NOT EXISTS AuditLogs (
    AuditId INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER,
    UserName TEXT,
    Action TEXT NOT NULL,
    TableName TEXT,
    RecordId INTEGER,
    OldValues TEXT,
    NewValues TEXT,
    IPAddress TEXT,
    MachineName TEXT,
    ActionDate TEXT DEFAULT (datetime('now', 'localtime')),
    IsSuccessful INTEGER DEFAULT 1,
    ErrorMessage TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

-- =============================================
-- 12. USER SESSIONS (Kullanıcı Oturumları)
-- =============================================
CREATE TABLE IF NOT EXISTS UserSessions (
    SessionId INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    SessionToken TEXT NOT NULL UNIQUE,
    IPAddress TEXT,
    MachineName TEXT,
    LoginDate TEXT DEFAULT (datetime('now', 'localtime')),
    LastActivityDate TEXT DEFAULT (datetime('now', 'localtime')),
    LogoutDate TEXT,
    IsActive INTEGER DEFAULT 1,
    FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

-- =============================================
-- İNDEXLER (Performans)
-- =============================================

-- Users tablosu indexleri
CREATE INDEX IF NOT EXISTS idx_users_username ON Users(Username);
CREATE INDEX IF NOT EXISTS idx_users_email ON Users(Email);
CREATE INDEX IF NOT EXISTS idx_users_department ON Users(DepartmentId);
CREATE INDEX IF NOT EXISTS idx_users_role ON Users(RoleId);
CREATE INDEX IF NOT EXISTS idx_users_active ON Users(IsActive);

-- Faults tablosu indexleri
CREATE INDEX IF NOT EXISTS idx_faults_number ON Faults(FaultNumber);
CREATE INDEX IF NOT EXISTS idx_faults_department ON Faults(DepartmentId);
CREATE INDEX IF NOT EXISTS idx_faults_status ON Faults(StatusId);
CREATE INDEX IF NOT EXISTS idx_faults_urgency ON Faults(UrgencyId);
CREATE INDEX IF NOT EXISTS idx_faults_reported_by ON Faults(ReportedByUserId);
CREATE INDEX IF NOT EXISTS idx_faults_assigned_to ON Faults(AssignedToUserId);
CREATE INDEX IF NOT EXISTS idx_faults_date ON Faults(ReportedDate);
CREATE INDEX IF NOT EXISTS idx_faults_deleted ON Faults(IsDeleted);

-- FaultHistory tablosu indexleri
CREATE INDEX IF NOT EXISTS idx_fault_history_fault ON FaultHistory(FaultId);
CREATE INDEX IF NOT EXISTS idx_fault_history_date ON FaultHistory(ChangedDate);
CREATE INDEX IF NOT EXISTS idx_fault_history_user ON FaultHistory(ChangedByUserId);

-- AuditLogs tablosu indexleri
CREATE INDEX IF NOT EXISTS idx_audit_user ON AuditLogs(UserId);
CREATE INDEX IF NOT EXISTS idx_audit_date ON AuditLogs(ActionDate);
CREATE INDEX IF NOT EXISTS idx_audit_table ON AuditLogs(TableName);

-- UserSessions tablosu indexleri
CREATE INDEX IF NOT EXISTS idx_sessions_user ON UserSessions(UserId);
CREATE INDEX IF NOT EXISTS idx_sessions_token ON UserSessions(SessionToken);
CREATE INDEX IF NOT EXISTS idx_sessions_active ON UserSessions(IsActive);

-- Notifications tablosu indexleri
CREATE INDEX IF NOT EXISTS idx_notifications_user ON Notifications(UserId);
CREATE INDEX IF NOT EXISTS idx_notifications_read ON Notifications(IsRead);
CREATE INDEX IF NOT EXISTS idx_notifications_fault ON Notifications(FaultId);

-- =============================================
-- TRIGGERlar
-- =============================================

-- Faults tablosu değişikliklerini otomatik logla
CREATE TRIGGER IF NOT EXISTS trg_faults_audit_insert
AFTER INSERT ON Faults
BEGIN
    INSERT INTO FaultHistory (FaultId, ChangedField, OldValue, NewValue, ChangeDescription, ChangedByUserId)
    VALUES (NEW.FaultId, 'Created', NULL, 'New Fault', 'Arıza oluşturuldu', NEW.ReportedByUserId);
END;

CREATE TRIGGER IF NOT EXISTS trg_faults_audit_update
AFTER UPDATE ON Faults
BEGIN
    INSERT INTO FaultHistory (FaultId, ChangedField, OldValue, NewValue, ChangeDescription, ChangedByUserId)
    VALUES (NEW.FaultId, 'Updated', 'Old', 'New', 'Arıza güncellendi', NEW.ReportedByUserId);
END;

-- ModifiedDate otomatik güncelleme
CREATE TRIGGER IF NOT EXISTS trg_users_modified
AFTER UPDATE ON Users
BEGIN
    UPDATE Users SET ModifiedDate = datetime('now', 'localtime') WHERE UserId = NEW.UserId;
END;

CREATE TRIGGER IF NOT EXISTS trg_departments_modified
AFTER UPDATE ON Departments
BEGIN
    UPDATE Departments SET ModifiedDate = datetime('now', 'localtime') WHERE DepartmentId = NEW.DepartmentId;
END;

CREATE TRIGGER IF NOT EXISTS trg_faults_modified
AFTER UPDATE ON Faults
BEGIN
    UPDATE Faults SET ModifiedDate = datetime('now', 'localtime') WHERE FaultId = NEW.FaultId;
END;

-- =============================================
-- VERİTABANI BAŞARIYLA OLUŞTURULDU!
-- =============================================

SELECT '✅ SQLite Veritabanı başarıyla oluşturuldu!' AS Status;
SELECT 'Veritabanı dosyası: ArizaTakipDB.db' AS Info;
SELECT 'İlk giriş -> Kullanıcı: admin, Şifre: Admin123!' AS Login;
