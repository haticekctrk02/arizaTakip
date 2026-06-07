using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;

namespace ArizaTakip.Common
{
    public static class AttachmentHelper
    {
        private static readonly string AttachmentsRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ArizaTakip",
            "Attachments");

        private static readonly string[] AllowedExtensions =
            { ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".txt", ".zip" };

        public static long MaxSizeBytes
        {
            get
            {
                if (int.TryParse(ConfigurationManager.AppSettings["MaxAttachmentSizeMB"], out int mb) && mb > 0)
                    return mb * 1024L * 1024L;
                return 10 * 1024 * 1024;
            }
        }

        public static bool SaveAttachment(int arizaId, string sourceFilePath, int? uploadedByUserId, out string? error)
        {
            error = null;

            try
            {
                if (!File.Exists(sourceFilePath))
                {
                    error = "Dosya bulunamadı.";
                    return false;
                }

                var fileInfo = new FileInfo(sourceFilePath);
                if (fileInfo.Length > MaxSizeBytes)
                {
                    error = $"Dosya boyutu {MaxSizeBytes / 1024 / 1024} MB sınırını aşıyor.";
                    return false;
                }

                string ext = fileInfo.Extension.ToLowerInvariant();
                if (Array.IndexOf(AllowedExtensions, ext) < 0)
                {
                    error = "Bu dosya türü desteklenmiyor.";
                    return false;
                }

                string targetDir = Path.Combine(AttachmentsRoot, arizaId.ToString());
                if (!Directory.Exists(targetDir))
                    Directory.CreateDirectory(targetDir);

                string safeName = $"{Guid.NewGuid():N}_{fileInfo.Name}";
                string targetPath = Path.Combine(targetDir, safeName);
                File.Copy(sourceFilePath, targetPath, overwrite: true);

                DatabaseHelper.ExecuteNonQuery(@"
                    INSERT INTO Attachments (ArizaId, FileName, FilePath, FileSize, UploadedByUserId, UploadedDate)
                    VALUES (@ArizaId, @FileName, @FilePath, @FileSize, @UserId, @Date)",
                    DatabaseHelper.CreateParameter("@ArizaId", arizaId),
                    DatabaseHelper.CreateParameter("@FileName", fileInfo.Name),
                    DatabaseHelper.CreateParameter("@FilePath", targetPath),
                    DatabaseHelper.CreateParameter("@FileSize", fileInfo.Length),
                    DatabaseHelper.CreateParameter("@UserId", uploadedByUserId ?? (object)DBNull.Value),
                    DatabaseHelper.CreateParameter("@Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

                AuditHelper.Log("ATTACHMENT_ADD", true, uploadedByUserId,
                    details: $"ArizaId={arizaId} File={fileInfo.Name}");

                return true;
            }
            catch (Exception ex)
            {
                LogHelper.Error("Dosya ekleme hatası", ex);
                error = ex.Message;
                return false;
            }
        }

        public static List<AttachmentInfo> GetAttachments(int arizaId)
        {
            var list = new List<AttachmentInfo>();
            var data = DatabaseHelper.ExecuteQuery(@"
                SELECT AttachmentId, FileName, FileSize, UploadedDate
                FROM Attachments WHERE ArizaId = @ArizaId ORDER BY UploadedDate DESC",
                DatabaseHelper.CreateParameter("@ArizaId", arizaId));

            foreach (DataRow row in data.Rows)
            {
                long size = row["FileSize"] != DBNull.Value ? Convert.ToInt64(row["FileSize"]) : 0;
                list.Add(new AttachmentInfo
                {
                    AttachmentId = Convert.ToInt32(row["AttachmentId"]),
                    ArizaId = arizaId,
                    FileName = row["FileName"].ToString()!,
                    FileSizeText = FormatSize(size),
                    UploadedDate = row["UploadedDate"]?.ToString() ?? ""
                });
            }

            return list;
        }

        public static bool OpenAttachment(int attachmentId)
        {
            try
            {
                var data = DatabaseHelper.ExecuteQuery(
                    "SELECT FilePath FROM Attachments WHERE AttachmentId = @Id",
                    DatabaseHelper.CreateParameter("@Id", attachmentId));

                if (data.Rows.Count == 0)
                    return false;

                string path = data.Rows[0]["FilePath"].ToString()!;
                if (!File.Exists(path))
                    return false;

                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                LogHelper.Error("Dosya açma hatası", ex);
                return false;
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            return $"{bytes / 1024.0 / 1024.0:F1} MB";
        }
    }

    public class AttachmentInfo
    {
        public int AttachmentId { get; set; }
        public int ArizaId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileSizeText { get; set; } = string.Empty;
        public string UploadedDate { get; set; } = string.Empty;
        public string DisplayText => $"{FileName} ({FileSizeText})";
    }
}
