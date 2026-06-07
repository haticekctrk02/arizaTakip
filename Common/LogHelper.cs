using System;
using System.IO;
using System.Configuration;
using System.Text;

namespace ArizaTakip.Common
{
    /// <summary>
    /// Merkezi loglama sistemi
    /// Dosyaya ve console'a log yazma işlemlerini yönetir
    /// </summary>
    public static class LogHelper
    {
        private static readonly string LogFilePath;
        private static readonly bool EnableLogging;
        private static readonly string LogLevel;
        private static readonly object lockObject = new object();

        static LogHelper()
        {
            try
            {
                EnableLogging = bool.Parse(ConfigurationManager.AppSettings["EnableLogging"] ?? "true");
                LogLevel = ConfigurationManager.AppSettings["LogLevel"] ?? "INFO";
                
                string logFolder = ConfigurationManager.AppSettings["LogFilePath"] ?? "Logs\\";
                
                // Logs klasörünü oluştur
                if (!Path.IsPathRooted(logFolder))
                {
                    logFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, logFolder);
                }
                
                if (!Directory.Exists(logFolder))
                {
                    Directory.CreateDirectory(logFolder);
                }
                
                // Günlük log dosyası
                string fileName = $"ArizaTakip_{DateTime.Now:yyyyMMdd}.log";
                LogFilePath = Path.Combine(logFolder, fileName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"LogHelper başlatma hatası: {ex.Message}");
                EnableLogging = false;
            }
        }

        /// <summary>
        /// DEBUG seviyesi log
        /// </summary>
        public static void Debug(string message, Exception ex = null)
        {
            if (ShouldLog("DEBUG"))
            {
                WriteLog("DEBUG", message, ex);
            }
        }

        /// <summary>
        /// INFO seviyesi log
        /// </summary>
        public static void Info(string message, Exception ex = null)
        {
            if (ShouldLog("INFO"))
            {
                WriteLog("INFO", message, ex);
            }
        }

        /// <summary>
        /// WARNING seviyesi log
        /// </summary>
        public static void Warning(string message, Exception ex = null)
        {
            if (ShouldLog("WARNING"))
            {
                WriteLog("WARNING", message, ex);
            }
        }

        /// <summary>
        /// ERROR seviyesi log
        /// </summary>
        public static void Error(string message, Exception ex = null)
        {
            if (ShouldLog("ERROR"))
            {
                WriteLog("ERROR", message, ex);
            }
        }

        /// <summary>
        /// CRITICAL seviyesi log
        /// </summary>
        public static void Critical(string message, Exception ex = null)
        {
            if (ShouldLog("CRITICAL"))
            {
                WriteLog("CRITICAL", message, ex);
            }
        }

        /// <summary>
        /// Log seviyesinin yazılıp yazılmayacağını kontrol eder
        /// </summary>
        private static bool ShouldLog(string level)
        {
            if (!EnableLogging) return false;

            string[] levels = { "DEBUG", "INFO", "WARNING", "ERROR", "CRITICAL" };
            int currentLevel = Array.IndexOf(levels, LogLevel);
            int messageLevel = Array.IndexOf(levels, level);

            return messageLevel >= currentLevel;
        }

        /// <summary>
        /// Log mesajını dosyaya yazar
        /// </summary>
        private static void WriteLog(string level, string message, Exception ex)
        {
            try
            {
                lock (lockObject)
                {
                    StringBuilder logMessage = new StringBuilder();
                    logMessage.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}");

                    if (ex != null)
                    {
                        logMessage.AppendLine($"Exception: {ex.GetType().Name}");
                        logMessage.AppendLine($"Message: {ex.Message}");
                        logMessage.AppendLine($"StackTrace: {ex.StackTrace}");

                        if (ex.InnerException != null)
                        {
                            logMessage.AppendLine($"Inner Exception: {ex.InnerException.Message}");
                        }
                    }

                    logMessage.AppendLine(new string('-', 80));

                    // Dosyaya yaz
                    File.AppendAllText(LogFilePath, logMessage.ToString(), Encoding.UTF8);

                    // Console'a da yaz (DEBUG modda)
                    #if DEBUG
                    Console.WriteLine(logMessage.ToString());
                    #endif

                    // Dosya boyutu kontrolü ve rotasyon
                    CheckLogRotation();
                }
            }
            catch (Exception logEx)
            {
                Console.WriteLine($"Log yazma hatası: {logEx.Message}");
            }
        }

        /// <summary>
        /// Log dosyası boyutunu kontrol eder ve gerekirse rotasyon yapar
        /// </summary>
        private static void CheckLogRotation()
        {
            try
            {
                if (File.Exists(LogFilePath))
                {
                    FileInfo fileInfo = new FileInfo(LogFilePath);
                    long maxSizeMB = long.Parse(ConfigurationManager.AppSettings["MaxLogFileSizeMB"] ?? "50");
                    long maxSizeBytes = maxSizeMB * 1024 * 1024;

                    if (fileInfo.Length > maxSizeBytes)
                    {
                        string archiveName = $"ArizaTakip_{DateTime.Now:yyyyMMdd_HHmmss}_archive.log";
                        string archivePath = Path.Combine(Path.GetDirectoryName(LogFilePath), archiveName);
                        File.Move(LogFilePath, archivePath);
                        
                        Info($"Log dosyası arşivlendi: {archiveName}");
                    }
                }

                // Eski logları temizle
                CleanOldLogs();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Log rotasyon hatası: {ex.Message}");
            }
        }

        /// <summary>
        /// Belirtilen günden eski log dosyalarını siler
        /// </summary>
        private static void CleanOldLogs()
        {
            try
            {
                int retentionDays = int.Parse(ConfigurationManager.AppSettings["LogRetentionDays"] ?? "30");
                string logFolder = Path.GetDirectoryName(LogFilePath);
                
                if (!Directory.Exists(logFolder)) return;

                DateTime cutoffDate = DateTime.Now.AddDays(-retentionDays);
                string[] logFiles = Directory.GetFiles(logFolder, "*.log");

                foreach (string logFile in logFiles)
                {
                    FileInfo fileInfo = new FileInfo(logFile);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        File.Delete(logFile);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Eski log temizleme hatası: {ex.Message}");
            }
        }

        /// <summary>
        /// Kullanıcı işlemlerini loglar (Audit log için)
        /// </summary>
        public static void LogUserAction(string username, string action, string details = "")
        {
            string message = $"USER: {username} | ACTION: {action}";
            if (!string.IsNullOrEmpty(details))
            {
                message += $" | DETAILS: {details}";
            }
            Info(message);
        }

        /// <summary>
        /// Veritabanı işlemlerini loglar
        /// </summary>
        public static void LogDatabaseOperation(string operation, string tableName, bool success)
        {
            string status = success ? "SUCCESS" : "FAILED";
            Info($"DB OPERATION: {operation} | TABLE: {tableName} | STATUS: {status}");
        }
    }
}
