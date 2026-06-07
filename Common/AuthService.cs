using System;
using System.Collections.Generic;
using System.Data;
using ArizaTakip.Common.Models;

namespace ArizaTakip.Common
{
    public static class AuthService
    {
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 30;

        public static LoginResponse Authenticate(string username, string password)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    return Fail("Kullanıcı adı ve şifre gereklidir.");
                }

                string query = @"
                    SELECT u.UserId, u.Username, u.PasswordHash, u.PasswordSalt, u.FullName,
                           u.Email, u.PhoneNumber, u.DepartmentId, d.DepartmentName,
                           u.RoleId, r.RoleName, u.IsActive,
                           u.FailedLoginAttempts, u.IsLocked, u.LockedUntil
                    FROM Users u
                    INNER JOIN Roles r ON u.RoleId = r.RoleId
                    LEFT JOIN Departments d ON u.DepartmentId = d.DepartmentId
                    WHERE u.Username = @Username AND u.IsActive = 1";

                var data = DatabaseHelper.ExecuteQuery(query,
                    DatabaseHelper.CreateParameter("@Username", username.Trim()));

                if (data.Rows.Count == 0)
                {
                    AuditHelper.Log("LOGIN", false, username: username, details: "Kullanıcı bulunamadı");
                    return Fail("Kullanıcı bulunamadı veya hesap aktif değil.");
                }

                var row = data.Rows[0];
                int userId = Convert.ToInt32(row["UserId"]);

                if (IsAccountLocked(row, out string? lockMessage))
                {
                    AuditHelper.Log("LOGIN", false, userId, username, lockMessage);
                    return Fail(lockMessage!);
                }

                string storedHash = row["PasswordHash"].ToString()!;
                string salt = row["PasswordSalt"].ToString()!;
                string inputHash = SecurityHelper.HashPassword(password, salt);

                if (storedHash != inputHash)
                {
                    RecordFailedLogin(userId, username);
                    return Fail("Kullanıcı adı veya şifre hatalı.");
                }

                ResetFailedLogin(userId);
                UpdateLastLogin(userId);

                var user = MapUser(row);
                string sessionToken = Guid.NewGuid().ToString();

                AuditHelper.Log("LOGIN", true, userId, username, $"Rol: {user.Role.RoleName}");

                return new LoginResponse
                {
                    Success = true,
                    User = user,
                    SessionToken = sessionToken,
                    Message = "Giriş başarılı."
                };
            }
            catch (Exception ex)
            {
                LogHelper.Error("Kimlik doğrulama hatası", ex);
                AuditHelper.Log("LOGIN", false, username: username, details: ex.Message);
                return Fail("Kimlik doğrulama sırasında bir hata oluştu.");
            }
        }

        public static bool ChangePassword(int userId, string currentPassword, string newPassword)
        {
            if (!ValidationHelper.IsValidPassword(newPassword))
                return false;

            var data = DatabaseHelper.ExecuteQuery(
                "SELECT PasswordHash, PasswordSalt FROM Users WHERE UserId = @UserId AND IsActive = 1",
                DatabaseHelper.CreateParameter("@UserId", userId));

            if (data.Rows.Count == 0)
                return false;

            var row = data.Rows[0];
            string hash = row["PasswordHash"].ToString()!;
            string salt = row["PasswordSalt"].ToString()!;

            if (SecurityHelper.HashPassword(currentPassword, salt) != hash)
                return false;

            string newSalt = SecurityHelper.GenerateSalt();
            string newHash = SecurityHelper.HashPassword(newPassword, newSalt);

            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Users SET PasswordHash = @Hash, PasswordSalt = @Salt WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@Hash", newHash),
                DatabaseHelper.CreateParameter("@Salt", newSalt),
                DatabaseHelper.CreateParameter("@UserId", userId));

            AuditHelper.Log("PASSWORD_CHANGE", true, userId, details: "Şifre güncellendi");
            return true;
        }

        public static List<UserListItem> GetAllUsers()
        {
            var list = new List<UserListItem>();
            var data = DatabaseHelper.ExecuteQuery(@"
                SELECT u.UserId, u.Username, u.FullName, u.Email, u.PhoneNumber, u.IsActive,
                       r.RoleName, d.DepartmentName
                FROM Users u
                INNER JOIN Roles r ON u.RoleId = r.RoleId
                LEFT JOIN Departments d ON u.DepartmentId = d.DepartmentId
                ORDER BY u.Username");

            foreach (DataRow row in data.Rows)
            {
                list.Add(new UserListItem
                {
                    UserId = Convert.ToInt32(row["UserId"]),
                    Username = row["Username"].ToString()!,
                    FullName = row["FullName"].ToString()!,
                    Email = row["Email"] != DBNull.Value ? row["Email"].ToString()! : "",
                    PhoneNumber = row["PhoneNumber"] != DBNull.Value ? row["PhoneNumber"].ToString()! : "",
                    RoleName = row["RoleName"].ToString()!,
                    DepartmentName = row["DepartmentName"] != DBNull.Value ? row["DepartmentName"].ToString()! : "-",
                    IsActive = Convert.ToInt32(row["IsActive"]) == 1
                });
            }

            return list;
        }

        public static bool SetUserActive(int userId, bool isActive, int adminUserId)
        {
            int affected = DatabaseHelper.ExecuteNonQuery(
                "UPDATE Users SET IsActive = @Active WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@Active", isActive ? 1 : 0),
                DatabaseHelper.CreateParameter("@UserId", userId));

            if (affected > 0)
            {
                AuditHelper.Log("USER_STATUS", true, adminUserId,
                    details: $"UserId={userId} Active={isActive}");
                return true;
            }

            return false;
        }

        public static bool CreateUser(string username, string password, string fullName,
            string email, int roleId, int? departmentId, int adminUserId)
        {
            if (!ValidationHelper.IsValidUsername(username) || !ValidationHelper.IsValidPassword(password))
                return false;

            var exists = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Users WHERE Username = @Username",
                DatabaseHelper.CreateParameter("@Username", username.Trim()));

            if (Convert.ToInt32(exists) > 0)
                return false;

            string salt = SecurityHelper.GenerateSalt();
            string hash = SecurityHelper.HashPassword(password, salt);

            DatabaseHelper.ExecuteNonQuery(@"
                INSERT INTO Users (Username, PasswordHash, PasswordSalt, FullName, Email, RoleId, DepartmentId, IsActive)
                VALUES (@Username, @Hash, @Salt, @FullName, @Email, @RoleId, @DeptId, 1)",
                DatabaseHelper.CreateParameter("@Username", username.Trim()),
                DatabaseHelper.CreateParameter("@Hash", hash),
                DatabaseHelper.CreateParameter("@Salt", salt),
                DatabaseHelper.CreateParameter("@FullName", fullName.Trim()),
                DatabaseHelper.CreateParameter("@Email", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email.Trim()),
                DatabaseHelper.CreateParameter("@RoleId", roleId),
                DatabaseHelper.CreateParameter("@DeptId", departmentId ?? (object)DBNull.Value));

            AuditHelper.Log("USER_CREATE", true, adminUserId, username, $"RolId={roleId}");
            return true;
        }

        public static bool ResetPasswordByAdmin(int adminUserId, int targetUserId, string newPassword)
        {
            if (adminUserId == targetUserId)
                return false;

            if (!ValidationHelper.IsValidPassword(newPassword))
                return false;

            var exists = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Users WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@UserId", targetUserId));

            if (Convert.ToInt32(exists) == 0)
                return false;

            string salt = SecurityHelper.GenerateSalt();
            string hash = SecurityHelper.HashPassword(newPassword, salt);

            int affected = DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Users SET PasswordHash = @Hash, PasswordSalt = @Salt,
                    FailedLoginAttempts = 0, IsLocked = 0, LockedUntil = NULL
                WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@Hash", hash),
                DatabaseHelper.CreateParameter("@Salt", salt),
                DatabaseHelper.CreateParameter("@UserId", targetUserId));

            if (affected > 0)
            {
                AuditHelper.Log("PASSWORD_RESET", true, adminUserId,
                    details: $"UserId={targetUserId} admin tarafından sıfırlandı");
                return true;
            }

            return false;
        }

        public static bool UnlockUser(int adminUserId, int targetUserId)
        {
            int affected = DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Users SET FailedLoginAttempts = 0, IsLocked = 0, LockedUntil = NULL
                WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@UserId", targetUserId));

            if (affected > 0)
            {
                AuditHelper.Log("USER_UNLOCK", true, adminUserId,
                    details: $"UserId={targetUserId} kilidi açıldı");
                return true;
            }

            return false;
        }

        public static List<Role> GetRoles()
        {
            var list = new List<Role>();
            var data = DatabaseHelper.ExecuteQuery(
                "SELECT RoleId, RoleName FROM Roles WHERE IsActive = 1 ORDER BY RoleId");

            foreach (DataRow row in data.Rows)
            {
                list.Add(new Role
                {
                    RoleId = Convert.ToInt32(row["RoleId"]),
                    RoleName = row["RoleName"].ToString()!
                });
            }

            return list;
        }

        public static bool IsRoleAllowed(User user, params string[] allowedRoles)
        {
            if (user?.Role == null)
                return false;

            foreach (var role in allowedRoles)
            {
                if (user.Role.RoleName.Equals(role, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsAccountLocked(DataRow row, out string? message)
        {
            message = null;

            if (row.Table.Columns.Contains("LockedUntil") &&
                row["LockedUntil"] != DBNull.Value &&
                DateTime.TryParse(row["LockedUntil"].ToString(), out DateTime lockedUntil) &&
                lockedUntil > DateTime.Now)
            {
                int minutes = (int)Math.Ceiling((lockedUntil - DateTime.Now).TotalMinutes);
                message = $"Hesap kilitli. {minutes} dakika sonra tekrar deneyin.";
                return true;
            }

            return false;
        }

        private static void RecordFailedLogin(int userId, string username)
        {
            int attempts = 0;
            var current = DatabaseHelper.ExecuteQuery(
                "SELECT FailedLoginAttempts FROM Users WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@UserId", userId));

            if (current.Rows.Count > 0 && current.Rows[0]["FailedLoginAttempts"] != DBNull.Value)
                attempts = Convert.ToInt32(current.Rows[0]["FailedLoginAttempts"]);

            attempts++;

            if (attempts >= MaxFailedAttempts)
            {
                var lockedUntil = DateTime.Now.AddMinutes(LockoutMinutes);
                DatabaseHelper.ExecuteNonQuery(@"
                    UPDATE Users SET FailedLoginAttempts = @Attempts, IsLocked = 1, LockedUntil = @LockedUntil
                    WHERE UserId = @UserId",
                    DatabaseHelper.CreateParameter("@Attempts", attempts),
                    DatabaseHelper.CreateParameter("@LockedUntil", lockedUntil.ToString("yyyy-MM-dd HH:mm:ss")),
                    DatabaseHelper.CreateParameter("@UserId", userId));

                AuditHelper.Log("LOGIN", false, userId, username,
                    $"Hesap {LockoutMinutes} dakika kilitlendi ({attempts} başarısız deneme)");
            }
            else
            {
                DatabaseHelper.ExecuteNonQuery(@"
                    UPDATE Users SET FailedLoginAttempts = @Attempts WHERE UserId = @UserId",
                    DatabaseHelper.CreateParameter("@Attempts", attempts),
                    DatabaseHelper.CreateParameter("@UserId", userId));

                AuditHelper.Log("LOGIN", false, userId, username,
                    $"Başarısız deneme {attempts}/{MaxFailedAttempts}");
            }
        }

        private static void ResetFailedLogin(int userId)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Users SET FailedLoginAttempts = 0, IsLocked = 0, LockedUntil = NULL
                WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@UserId", userId));
        }

        private static void UpdateLastLogin(int userId)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Users SET LastLoginDate = @LoginDate WHERE UserId = @UserId",
                DatabaseHelper.CreateParameter("@LoginDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                DatabaseHelper.CreateParameter("@UserId", userId));
        }

        private static User MapUser(DataRow row)
        {
            var user = new User
            {
                UserId = Convert.ToInt32(row["UserId"]),
                Username = row["Username"].ToString()!,
                FullName = row["FullName"].ToString()!,
                Email = row["Email"] != DBNull.Value ? row["Email"].ToString()! : string.Empty,
                PhoneNumber = row.Table.Columns.Contains("PhoneNumber") && row["PhoneNumber"] != DBNull.Value
                    ? row["PhoneNumber"].ToString()!
                    : string.Empty,
                DepartmentId = row["DepartmentId"] != DBNull.Value ? Convert.ToInt32(row["DepartmentId"]) : (int?)null,
                RoleId = Convert.ToInt32(row["RoleId"]),
                IsActive = true,
                Role = new Role
                {
                    RoleId = Convert.ToInt32(row["RoleId"]),
                    RoleName = row["RoleName"].ToString()!
                }
            };

            if (row["DepartmentName"] != DBNull.Value && user.DepartmentId.HasValue)
            {
                user.Department = new Department
                {
                    DepartmentId = user.DepartmentId.Value,
                    DepartmentName = row["DepartmentName"].ToString()!
                };
            }

            return user;
        }

        private static LoginResponse Fail(string message) =>
            new LoginResponse { Success = false, Message = message };
    }
}
