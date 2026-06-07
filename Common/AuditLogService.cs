using System;
using System.Collections.Generic;
using System.Data;

namespace ArizaTakip.Common
{
    public static class AuditLogService
    {
        public static List<AuditLogItem> GetRecentLogs(int limit = 200, string? actionFilter = null)
        {
            var list = new List<AuditLogItem>();
            string query = @"
                SELECT AuditId, UserId, UserName, Action, Details, MachineName, ActionDate, IsSuccessful
                FROM AuditLogs";

            if (!string.IsNullOrWhiteSpace(actionFilter))
                query += " WHERE Action = @Action";

            query += " ORDER BY ActionDate DESC LIMIT @Limit";

            var parameters = new List<Microsoft.Data.Sqlite.SqliteParameter>
            {
                DatabaseHelper.CreateParameter("@Limit", limit)
            };

            if (!string.IsNullOrWhiteSpace(actionFilter))
                parameters.Add(DatabaseHelper.CreateParameter("@Action", actionFilter));

            var data = DatabaseHelper.ExecuteQuery(query, parameters.ToArray());

            foreach (DataRow row in data.Rows)
            {
                list.Add(new AuditLogItem
                {
                    AuditId = Convert.ToInt32(row["AuditId"]),
                    UserName = row["UserName"] != DBNull.Value ? row["UserName"].ToString()! : "-",
                    Action = row["Action"].ToString()!,
                    Details = row["Details"] != DBNull.Value ? row["Details"].ToString()! : "",
                    MachineName = row["MachineName"] != DBNull.Value ? row["MachineName"].ToString()! : "",
                    ActionDate = row["ActionDate"].ToString()!,
                    IsSuccessful = Convert.ToInt32(row["IsSuccessful"]) == 1
                });
            }

            return list;
        }
    }

    public class AuditLogItem
    {
        public int AuditId { get; set; }
        public string ActionDate { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public bool IsSuccessful { get; set; }
        public string StatusText => IsSuccessful ? "Başarılı" : "Başarısız";
    }
}
