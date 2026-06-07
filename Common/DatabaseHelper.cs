using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

namespace ArizaTakip.Common
{
    /// <summary>
    /// Merkezi SQLite veritabanı erişimi. Tüm uygulamalar aynı dosyayı kullanır.
    /// </summary>
    public static class DatabaseHelper
    {
        private static readonly string ConnectionString;
        private static readonly string DatabasePath;

        static DatabaseHelper()
        {
            try
            {
                DatabasePath = ResolveDatabasePath();
                ConnectionString = $"Data Source={DatabasePath};";
                InitializeDatabase();
            }
            catch (Exception ex)
            {
                LogHelper.Error("DatabaseHelper başlatma hatası", ex);
                throw;
            }
        }

        private static string ResolveDatabasePath()
        {
            string? configured = ConfigurationManager.ConnectionStrings["ArizaTakipDB"]?.ConnectionString;

            if (!string.IsNullOrEmpty(configured))
            {
                var builder = new SqliteConnectionStringBuilder(configured);
                if (Path.IsPathRooted(builder.DataSource))
                    return builder.DataSource;
            }

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ArizaTakip",
                "ArizaTakip.db");
        }

        public static SqliteConnection GetConnection() => new SqliteConnection(ConnectionString);

        public static string GetConnectionString() => ConnectionString;

        public static string GetDatabasePath() => DatabasePath;

        private static void InitializeDatabase()
        {
            try
            {
                string? dbDir = Path.GetDirectoryName(DatabasePath);
                if (!string.IsNullOrEmpty(dbDir) && !Directory.Exists(dbDir))
                    Directory.CreateDirectory(dbDir);

                using var connection = GetConnection();
                connection.Open();

                EnsureAuthSchema(connection);
                EnsureUserColumns(connection);
                EnsureAuditLogs(connection);
                EnsureAttachmentsTable(connection);
                SeedDefaultUsers(connection);
                EnsureArizalarTable(connection);

                LogHelper.Info($"Veritabanı hazır: {DatabasePath}");
            }
            catch (Exception ex)
            {
                LogHelper.Error("Veritabanı başlatma hatası", ex);
                throw;
            }
        }

        private static void EnsureAuthSchema(SqliteConnection connection)
        {
            ExecuteCommand(connection, @"
                CREATE TABLE IF NOT EXISTS Roles (
                    RoleId INTEGER PRIMARY KEY AUTOINCREMENT,
                    RoleName TEXT NOT NULL UNIQUE,
                    Description TEXT,
                    IsActive INTEGER DEFAULT 1,
                    CreatedDate TEXT DEFAULT (datetime('now', 'localtime'))
                );

                CREATE TABLE IF NOT EXISTS Departments (
                    DepartmentId INTEGER PRIMARY KEY AUTOINCREMENT,
                    DepartmentName TEXT NOT NULL UNIQUE,
                    Description TEXT,
                    IsActive INTEGER DEFAULT 1,
                    CreatedDate TEXT DEFAULT (datetime('now', 'localtime'))
                );

                CREATE TABLE IF NOT EXISTS Users (
                    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT NOT NULL UNIQUE,
                    PasswordHash TEXT NOT NULL,
                    PasswordSalt TEXT NOT NULL,
                    FullName TEXT NOT NULL,
                    Email TEXT,
                    RoleId INTEGER NOT NULL,
                    DepartmentId INTEGER,
                    IsActive INTEGER DEFAULT 1,
                    LastLoginDate TEXT,
                    CreatedDate TEXT DEFAULT (datetime('now', 'localtime')),
                    FOREIGN KEY (RoleId) REFERENCES Roles(RoleId),
                    FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
                );
            ");

            ExecuteCommand(connection, @"
                INSERT OR IGNORE INTO Roles (RoleId, RoleName, Description) VALUES
                (1, 'Admin', 'Sistem yöneticisi'),
                (2, 'Teknisyen', 'Teknik servis personeli'),
                (3, 'Personel', 'Arıza bildiren personel');
            ");

            ExecuteCommand(connection, @"
                INSERT OR IGNORE INTO Departments (DepartmentName, Description) VALUES
                ('Poliklinik', 'Poliklinik birimi'),
                ('Acil Servis', 'Acil servis birimi'),
                ('Röntgen', 'Röntgen birimi'),
                ('Ameliyathane', 'Ameliyathane birimi'),
                ('Laboratuvar', 'Laboratuvar birimi'),
                ('Yoğun Bakım', 'Yoğun bakım birimi');
            ");
        }

        private static void EnsureUserColumns(SqliteConnection connection)
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info(Users)";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    columns.Add(reader.GetString(1));
            }

            if (!columns.Contains("PhoneNumber"))
                ExecuteCommand(connection, "ALTER TABLE Users ADD COLUMN PhoneNumber TEXT");
            if (!columns.Contains("FailedLoginAttempts"))
                ExecuteCommand(connection, "ALTER TABLE Users ADD COLUMN FailedLoginAttempts INTEGER DEFAULT 0");
            if (!columns.Contains("IsLocked"))
                ExecuteCommand(connection, "ALTER TABLE Users ADD COLUMN IsLocked INTEGER DEFAULT 0");
            if (!columns.Contains("LockedUntil"))
                ExecuteCommand(connection, "ALTER TABLE Users ADD COLUMN LockedUntil TEXT");

            ExecuteCommand(connection, @"
                UPDATE Users SET PhoneNumber = '5551234567'
                WHERE Username = 'personel' AND (PhoneNumber IS NULL OR PhoneNumber = '');
            ");
        }

        private static void EnsureAuditLogs(SqliteConnection connection)
        {
            ExecuteCommand(connection, @"
                CREATE TABLE IF NOT EXISTS AuditLogs (
                    AuditId INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER,
                    UserName TEXT,
                    Action TEXT NOT NULL,
                    Details TEXT,
                    MachineName TEXT,
                    ActionDate TEXT NOT NULL,
                    IsSuccessful INTEGER DEFAULT 1
                );
                CREATE INDEX IF NOT EXISTS idx_audit_date ON AuditLogs(ActionDate DESC);
            ");
        }

        private static void EnsureAttachmentsTable(SqliteConnection connection)
        {
            ExecuteCommand(connection, @"
                CREATE TABLE IF NOT EXISTS Attachments (
                    AttachmentId INTEGER PRIMARY KEY AUTOINCREMENT,
                    ArizaId INTEGER NOT NULL,
                    FileName TEXT NOT NULL,
                    FilePath TEXT NOT NULL,
                    FileSize INTEGER,
                    UploadedByUserId INTEGER,
                    UploadedDate TEXT DEFAULT (datetime('now', 'localtime')),
                    FOREIGN KEY (ArizaId) REFERENCES Arizalar(Id)
                );
                CREATE INDEX IF NOT EXISTS idx_attachments_ariza ON Attachments(ArizaId);
            ");
        }

        private static void SeedDefaultUsers(SqliteConnection connection)
        {
            using var countCmd = connection.CreateCommand();
            countCmd.CommandText = "SELECT COUNT(*) FROM Users";
            if (Convert.ToInt32(countCmd.ExecuteScalar()) > 0)
                return;

            var users = new[]
            {
                ("admin", "Admin123!", "SALT2026ABC123", "Sistem Yöneticisi", "admin@hastane.com", "5550000001", 1, (int?)null),
                ("teknisyen", "Teknisyen123!", "7b3e8f1c9a2d5e4b8c6f9a3e2d7b1c5f", "Teknisyen Kullanıcı", "teknisyen@hastane.com", "5550000002", 2, (int?)null),
                ("personel", "Personel123!", "4a8f5c7e2b9d3a1f6e8c5d2b9a4e7f3c", "Personel Kullanıcı", "personel@hastane.com", "5551234567", 3, (int?)1)
            };

            foreach (var (username, password, salt, fullName, email, phone, roleId, deptId) in users)
            {
                string hash = SecurityHelper.HashPassword(password, salt);
                using var cmd = connection.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO Users (Username, PasswordHash, PasswordSalt, FullName, Email, PhoneNumber, RoleId, DepartmentId)
                    VALUES (@Username, @Hash, @Salt, @FullName, @Email, @Phone, @RoleId, @DeptId)";
                cmd.Parameters.AddWithValue("@Username", username);
                cmd.Parameters.AddWithValue("@Hash", hash);
                cmd.Parameters.AddWithValue("@Salt", salt);
                cmd.Parameters.AddWithValue("@FullName", fullName);
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@Phone", phone);
                cmd.Parameters.AddWithValue("@RoleId", roleId);
                cmd.Parameters.AddWithValue("@DeptId", deptId ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }

            LogHelper.Info("Varsayılan kullanıcılar oluşturuldu.");
        }

        public static void EnsureArizalarTable(SqliteConnection? existingConnection = null)
        {
            bool ownsConnection = existingConnection == null;
            var connection = existingConnection ?? GetConnection();

            try
            {
                if (ownsConnection)
                    connection.Open();

                ExecuteCommand(connection, @"
                    CREATE TABLE IF NOT EXISTS Arizalar (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        FisNo INTEGER,
                        Birim TEXT NOT NULL,
                        Sikayet TEXT NOT NULL,
                        Tarih TEXT NOT NULL,
                        Aciliyet TEXT NOT NULL,
                        Durum TEXT NOT NULL,
                        PersonelAdi TEXT,
                        PersonelTelefon TEXT,
                        TeknikNot TEXT,
                        EklenmeTarihi TEXT NOT NULL,
                        GuncellenmeTarihi TEXT
                    );
                    CREATE INDEX IF NOT EXISTS idx_arizalar_tarih ON Arizalar(Tarih DESC);
                    CREATE INDEX IF NOT EXISTS idx_arizalar_durum ON Arizalar(Durum);
                    CREATE INDEX IF NOT EXISTS idx_arizalar_aciliyet ON Arizalar(Aciliyet);
                ");

                bool fisNoExists = false;
                using (var checkCmd = connection.CreateCommand())
                {
                    checkCmd.CommandText = "PRAGMA table_info(Arizalar)";
                    using var reader = checkCmd.ExecuteReader();
                    while (reader.Read())
                    {
                        if (reader.GetString(1) == "FisNo")
                        {
                            fisNoExists = true;
                            break;
                        }
                    }
                }

                if (!fisNoExists)
                {
                    ExecuteCommand(connection, "ALTER TABLE Arizalar ADD COLUMN FisNo INTEGER");
                    ExecuteCommand(connection, "UPDATE Arizalar SET FisNo = Id WHERE FisNo IS NULL");
                }
            }
            finally
            {
                if (ownsConnection)
                    connection.Dispose();
            }
        }

        private static void ExecuteCommand(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        public static DataTable ExecuteQuery(string query, params SqliteParameter[] parameters)
        {
            var dataTable = new DataTable();

            try
            {
                using var connection = GetConnection();
                using var command = new SqliteCommand(query, connection);
                command.CommandTimeout = 30;

                if (parameters?.Length > 0)
                    command.Parameters.AddRange(parameters);

                connection.Open();

                using var reader = command.ExecuteReader();
                for (int i = 0; i < reader.FieldCount; i++)
                    dataTable.Columns.Add(reader.GetName(i), reader.GetFieldType(i));

                while (reader.Read())
                {
                    var row = dataTable.NewRow();
                    for (int i = 0; i < reader.FieldCount; i++)
                        row[i] = reader.IsDBNull(i) ? DBNull.Value : reader.GetValue(i);
                    dataTable.Rows.Add(row);
                }
            }
            catch (SqliteException sqlEx)
            {
                LogHelper.Error($"SQLite Hatası - Query: {query}", sqlEx);
                throw new Exception($"Veritabanı hatası: {sqlEx.Message}", sqlEx);
            }

            return dataTable;
        }

        public static int ExecuteNonQuery(string query, params SqliteParameter[] parameters)
        {
            try
            {
                using var connection = GetConnection();
                using var command = new SqliteCommand(query, connection);
                command.CommandTimeout = 30;

                if (parameters?.Length > 0)
                    command.Parameters.AddRange(parameters);

                connection.Open();
                return command.ExecuteNonQuery();
            }
            catch (SqliteException sqlEx)
            {
                LogHelper.Error($"SQLite Hatası - Query: {query}", sqlEx);
                throw new Exception($"Veritabanı hatası: {sqlEx.Message}", sqlEx);
            }
        }

        public static object? ExecuteScalar(string query, params SqliteParameter[] parameters)
        {
            try
            {
                using var connection = GetConnection();
                using var command = new SqliteCommand(query, connection);
                command.CommandTimeout = 30;

                if (parameters?.Length > 0)
                    command.Parameters.AddRange(parameters);

                connection.Open();
                return command.ExecuteScalar();
            }
            catch (SqliteException sqlEx)
            {
                LogHelper.Error($"SQLite Hatası - Query: {query}", sqlEx);
                throw new Exception($"Veritabanı hatası: {sqlEx.Message}", sqlEx);
            }
        }

        public static bool ExecuteTransaction(Action<SqliteConnection, SqliteTransaction> transactionAction)
        {
            try
            {
                using var connection = GetConnection();
                connection.Open();

                using var transaction = connection.BeginTransaction();
                try
                {
                    transactionAction(connection, transaction);
                    transaction.Commit();
                    return true;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error("Transaction hatası", ex);
                return false;
            }
        }

        public static bool TestConnection()
        {
            try
            {
                using var connection = GetConnection();
                connection.Open();
                return true;
            }
            catch (Exception ex)
            {
                LogHelper.Error("Veritabanı bağlantı testi başarısız", ex);
                return false;
            }
        }

        public static SqliteParameter CreateParameter(string name, object? value)
            => new SqliteParameter(name, value ?? DBNull.Value);

        public static long GetLastInsertedId()
        {
            var result = ExecuteScalar("SELECT last_insert_rowid()");
            return result != null ? Convert.ToInt64(result) : 0;
        }

        public static double GetDatabaseSize()
        {
            try
            {
                if (File.Exists(DatabasePath))
                    return Math.Round(new FileInfo(DatabasePath).Length / 1024.0 / 1024.0, 2);
                return 0;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Veritabanını sıfırlar ve yeniden oluşturur (UpdateDb aracı için).
        /// </summary>
        public static void ResetDatabase()
        {
            SqliteConnection.ClearAllPools();

            if (File.Exists(DatabasePath))
            {
                try
                {
                    File.Delete(DatabasePath);
                }
                catch (IOException)
                {
                    // WAL dosyalarını da temizle
                    foreach (var extra in new[] { "-wal", "-shm" })
                    {
                        var path = DatabasePath + extra;
                        if (File.Exists(path))
                            File.Delete(path);
                    }
                    File.Delete(DatabasePath);
                }
            }

            InitializeDatabase();
        }
    }
}
