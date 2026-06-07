using System;

namespace ArizaTakip.Common
{
    public static class AuditHelper
    {
        public static void Log(string action, bool success, int? userId = null, string? username = null, string? details = null)
        {
            try
            {
                DatabaseHelper.ExecuteNonQuery(@"
                    INSERT INTO AuditLogs (UserId, UserName, Action, Details, MachineName, ActionDate, IsSuccessful)
                    VALUES (@UserId, @UserName, @Action, @Details, @Machine, @Date, @Success)",
                    DatabaseHelper.CreateParameter("@UserId", userId ?? (object)DBNull.Value),
                    DatabaseHelper.CreateParameter("@UserName", username ?? (object)DBNull.Value),
                    DatabaseHelper.CreateParameter("@Action", action),
                    DatabaseHelper.CreateParameter("@Details", details ?? (object)DBNull.Value),
                    DatabaseHelper.CreateParameter("@Machine", Environment.MachineName),
                    DatabaseHelper.CreateParameter("@Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                    DatabaseHelper.CreateParameter("@Success", success ? 1 : 0));
            }
            catch (Exception ex)
            {
                LogHelper.Error("Audit log yazma hatası", ex);
            }

            if (!string.IsNullOrEmpty(username))
                LogHelper.LogUserAction(username, action, details ?? (success ? "Başarılı" : "Başarısız"));
        }
    }
}
