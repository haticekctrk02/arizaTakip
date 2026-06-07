using System;

namespace ArizaTakip.Common.Models
{
    /// <summary>
    /// Kullanıcı modeli
    /// </summary>
    public class User
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordSalt { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastLogin { get; set; }
        public int FailedLoginAttempts { get; set; }
        public bool IsLocked { get; set; }
        public DateTime? LockedUntil { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int? ModifiedBy { get; set; }

        // Navigation properties
        public Department Department { get; set; }
        public Role Role { get; set; }

        // Yetki kontrol özellikleri
        public bool CanViewFaults { get; set; }
        public bool CanEditFaults { get; set; }
        public bool CanDeleteFaults { get; set; }
        public bool CanManageUsers { get; set; }
        public bool CanViewReports { get; set; }
    }

    /// <summary>
    /// Rol modeli
    /// </summary>
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public string Description { get; set; }
        public bool CanViewFaults { get; set; }
        public bool CanEditFaults { get; set; }
        public bool CanDeleteFaults { get; set; }
        public bool CanManageUsers { get; set; }
        public bool CanViewReports { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Bölüm/Departman modeli
    /// </summary>
    public class Department
    {
        public int DepartmentId { get; set; }
        public string DepartmentCode { get; set; }
        public string DepartmentName { get; set; }
        public string Building { get; set; }
        public string Floor { get; set; }
        public string ResponsiblePerson { get; set; }
        public string ContactPhone { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    /// <summary>
    /// Arıza modeli
    /// </summary>
    public class Fault
    {
        public int FaultId { get; set; }
        public string FaultNumber { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public int UrgencyId { get; set; }
        public string UrgencyName { get; set; }
        public int Priority { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; }
        public string Description { get; set; }
        public string DetailedDescription { get; set; }
        public string ReporterName { get; set; }
        public string ReporterPhone { get; set; }
        public string ReporterEmail { get; set; }
        public int? AssignedToUserId { get; set; }
        public string AssignedToUserName { get; set; }
        public string TechnicalNote { get; set; }
        public string Solution { get; set; }
        public DateTime ReportedDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public DateTime? EstimatedCompletionDate { get; set; }
        public decimal? EstimatedCost { get; set; }
        public decimal? ActualCost { get; set; }
        public int? EstimatedDuration { get; set; }
        public int? ActualDuration { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsClosed { get; set; }
        public int? CustomerSatisfaction { get; set; }
        public string CustomerFeedback { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int? ModifiedBy { get; set; }

        // UI için hesaplanmış özellikler
        public string FormattedReportedDate => ReportedDate.ToString("dd.MM.yyyy HH:mm");
        public string FormattedCompletedDate => CompletedDate?.ToString("dd.MM.yyyy HH:mm") ?? "-";
        public string ElapsedTime
        {
            get
            {
                if (IsCompleted && CompletedDate.HasValue)
                {
                    TimeSpan elapsed = CompletedDate.Value - ReportedDate;
                    return $"{(int)elapsed.TotalHours}s {elapsed.Minutes}d";
                }
                else
                {
                    TimeSpan elapsed = DateTime.Now - ReportedDate;
                    return $"{(int)elapsed.TotalHours}s {elapsed.Minutes}d";
                }
            }
        }
        public string StatusColor
        {
            get
            {
                switch (StatusName)
                {
                    case "Yeni": return "#9E9E9E";
                    case "İnceleniyor": return "#FFB74D";
                    case "Onarılma Esnasında": return "#64B5F6";
                    case "Tamamlandı": return "#81C784";
                    case "İptal Edildi": return "#E57373";
                    default: return "#BDBDBD";
                }
            }
        }
    }

    /// <summary>
    /// Aciliyet seviyesi modeli
    /// </summary>
    public class UrgencyLevel
    {
        public int UrgencyId { get; set; }
        public string UrgencyName { get; set; }
        public int Priority { get; set; }
        public int? ResponseTimeMinutes { get; set; }
        public string Color { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Arıza durumu modeli
    /// </summary>
    public class FaultStatus
    {
        public int StatusId { get; set; }
        public string StatusName { get; set; }
        public int StatusOrder { get; set; }
        public string Color { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Arıza geçmişi modeli
    /// </summary>
    public class FaultHistory
    {
        public int HistoryId { get; set; }
        public int FaultId { get; set; }
        public string ChangedField { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string ChangeDescription { get; set; }
        public DateTime ChangedDate { get; set; }
        public int? ChangedBy { get; set; }
        public string ChangedByUserName { get; set; }
    }

    /// <summary>
    /// Dosya eki modeli
    /// </summary>
    public class FaultAttachment
    {
        public int AttachmentId { get; set; }
        public int FaultId { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string FileType { get; set; }
        public long? FileSize { get; set; }
        public string Description { get; set; }
        public DateTime UploadedDate { get; set; }
        public int? UploadedBy { get; set; }
        public string UploadedByUserName { get; set; }

        public string FileSizeFormatted
        {
            get
            {
                if (!FileSize.HasValue || FileSize.Value == 0)
                    return "0 KB";

                string[] sizes = { "B", "KB", "MB", "GB" };
                double len = FileSize.Value;
                int order = 0;
                
                while (len >= 1024 && order < sizes.Length - 1)
                {
                    order++;
                    len = len / 1024;
                }

                return $"{len:0.##} {sizes[order]}";
            }
        }
    }

    /// <summary>
    /// Bildirim modeli
    /// </summary>
    public class Notification
    {
        public int NotificationId { get; set; }
        public int UserId { get; set; }
        public int? FaultId { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public string NotificationType { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadDate { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    /// <summary>
    /// Sistem ayarı modeli
    /// </summary>
    public class SystemSetting
    {
        public int SettingId { get; set; }
        public string SettingKey { get; set; }
        public string SettingValue { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string DataType { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int? ModifiedBy { get; set; }
    }

    /// <summary>
    /// Denetim kaydı modeli
    /// </summary>
    public class AuditLog
    {
        public int AuditId { get; set; }
        public int? UserId { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string TableName { get; set; }
        public int? RecordId { get; set; }
        public string OldValues { get; set; }
        public string NewValues { get; set; }
        public string IPAddress { get; set; }
        public string MachineName { get; set; }
        public DateTime ActionDate { get; set; }
        public bool IsSuccessful { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// İstatistik modeli
    /// </summary>
    public class FaultStatistics
    {
        public int TotalFaults { get; set; }
        public int CompletedFaults { get; set; }
        public int PendingFaults { get; set; }
        public int CancelledFaults { get; set; }
        public double AvgCompletionTimeHours { get; set; }
        public double AvgCustomerSatisfaction { get; set; }
        public int UrgentFaults { get; set; }
        public int NormalFaults { get; set; }
        public int LowPriorityFaults { get; set; }
    }

    /// <summary>
    /// Kullanıcı listesi (yönetim paneli)
    /// </summary>
    public class UserListItem
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string StatusText => IsActive ? "Aktif" : "Pasif";
    }

    /// <summary>
    /// Login yanıtı modeli
    /// </summary>
    public class LoginResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public User User { get; set; }
        public string SessionToken { get; set; }
    }

    /// <summary>
    /// Session bilgisi modeli
    /// </summary>
    public class SessionInfo
    {
        private static SessionInfo _instance;
        public static SessionInfo Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new SessionInfo();
                return _instance;
            }
        }

        public User CurrentUser { get; set; }
        public string SessionToken { get; set; }
        public DateTime LoginTime { get; set; }
        public DateTime LastActivityTime { get; set; }

        public bool IsLoggedIn => CurrentUser != null;
        
        public void Login(User user, string token)
        {
            CurrentUser = user;
            SessionToken = token;
            LoginTime = DateTime.Now;
            LastActivityTime = DateTime.Now;
            LogHelper.LogUserAction(user.Username, "LOGIN", "Başarılı giriş");
        }

        public void Logout()
        {
            if (CurrentUser != null)
            {
                AuditHelper.Log("LOGOUT", true, CurrentUser.UserId, CurrentUser.Username, "Oturum kapatıldı");
            }
            CurrentUser = null;
            SessionToken = null;
        }

        public void UpdateActivity()
        {
            LastActivityTime = DateTime.Now;
        }

        public bool IsSessionExpired(int timeoutMinutes = 60)
        {
            if (!IsLoggedIn) return true;
            return (DateTime.Now - LastActivityTime).TotalMinutes > timeoutMinutes;
        }
    }
}
