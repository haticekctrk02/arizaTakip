using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ArizaTakip.Common
{
    /// <summary>
    /// Güvenlik ve şifreleme işlemleri için yardımcı sınıf
    /// </summary>
    public static class SecurityHelper
    {
        /// <summary>
        /// SHA256 ile şifre hashleme
        /// </summary>
        public static string HashPassword(string password, string salt)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentNullException(nameof(password));

            string combined = password + salt;

            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combined));
                StringBuilder builder = new StringBuilder();
                
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("X2"));
                }
                
                return builder.ToString();
            }
        }

        /// <summary>
        /// Rastgele salt oluşturur
        /// </summary>
        public static string GenerateSalt(int length = 32)
        {
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                byte[] saltBytes = new byte[length];
                rng.GetBytes(saltBytes);
                return Convert.ToBase64String(saltBytes);
            }
        }

        /// <summary>
        /// Şifre ve hash eşleşmesini kontrol eder
        /// </summary>
        public static bool VerifyPassword(string password, string salt, string hash)
        {
            string computedHash = HashPassword(password, salt);
            return computedHash.Equals(hash, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Rastgele güvenli şifre oluşturur
        /// </summary>
        public static string GenerateRandomPassword(int length = 12)
        {
            const string validChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890!@#$%^&*";
            StringBuilder password = new StringBuilder();
            
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                byte[] randomBytes = new byte[length];
                rng.GetBytes(randomBytes);
                
                foreach (byte b in randomBytes)
                {
                    password.Append(validChars[b % validChars.Length]);
                }
            }

            return password.ToString();
        }

        /// <summary>
        /// String'i encrypt eder (AES)
        /// </summary>
        public static string Encrypt(string plainText, string key)
        {
            if (string.IsNullOrEmpty(plainText))
                throw new ArgumentNullException(nameof(plainText));

            byte[] keyBytes = DeriveKeyFromPassword(key);

            using (Aes aes = Aes.Create())
            {
                aes.Key = keyBytes;
                aes.GenerateIV();

                using (ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                {
                    byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                    byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

                    // IV + Encrypted Data
                    byte[] result = new byte[aes.IV.Length + encryptedBytes.Length];
                    Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
                    Buffer.BlockCopy(encryptedBytes, 0, result, aes.IV.Length, encryptedBytes.Length);

                    return Convert.ToBase64String(result);
                }
            }
        }

        /// <summary>
        /// String'i decrypt eder (AES)
        /// </summary>
        public static string Decrypt(string cipherText, string key)
        {
            if (string.IsNullOrEmpty(cipherText))
                throw new ArgumentNullException(nameof(cipherText));

            byte[] keyBytes = DeriveKeyFromPassword(key);
            byte[] fullCipher = Convert.FromBase64String(cipherText);

            using (Aes aes = Aes.Create())
            {
                aes.Key = keyBytes;

                // IV'yi ayır
                byte[] iv = new byte[aes.IV.Length];
                byte[] cipher = new byte[fullCipher.Length - iv.Length];

                Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
                Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);

                aes.IV = iv;

                using (ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                {
                    byte[] decryptedBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
                    return Encoding.UTF8.GetString(decryptedBytes);
                }
            }
        }

        /// <summary>
        /// Şifreden key türetir (PBKDF2)
        /// </summary>
        private static byte[] DeriveKeyFromPassword(string password)
        {
            byte[] salt = Encoding.UTF8.GetBytes("ArizaTakipSalt2026"); // Production'da değiştirilmeli
            
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000))
            {
                return pbkdf2.GetBytes(32); // 256-bit key
            }
        }

        /// <summary>
        /// Session token oluşturur
        /// </summary>
        public static string GenerateSessionToken()
        {
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                byte[] tokenBytes = new byte[32];
                rng.GetBytes(tokenBytes);
                return Convert.ToBase64String(tokenBytes);
            }
        }

        /// <summary>
        /// API Key oluşturur
        /// </summary>
        public static string GenerateApiKey()
        {
            return Guid.NewGuid().ToString("N") + GenerateSessionToken().Substring(0, 16);
        }

        /// <summary>
        /// Email adresi gizler (maskeleme)
        /// ornek@example.com -> o****@example.com
        /// </summary>
        public static string MaskEmail(string email)
        {
            if (string.IsNullOrEmpty(email) || !email.Contains("@"))
                return email;

            string[] parts = email.Split('@');
            if (parts[0].Length <= 2)
                return email;

            string masked = parts[0][0] + new string('*', parts[0].Length - 1) + "@" + parts[1];
            return masked;
        }

        /// <summary>
        /// Telefon numarası gizler (maskeleme)
        /// 5551234567 -> 555***4567
        /// </summary>
        public static string MaskPhoneNumber(string phone)
        {
            if (string.IsNullOrEmpty(phone) || phone.Length < 7)
                return phone;

            int visibleDigits = 3;
            int maskedLength = phone.Length - (visibleDigits * 2);
            
            if (maskedLength <= 0)
                return phone;

            string masked = phone.Substring(0, visibleDigits) + 
                          new string('*', maskedLength) + 
                          phone.Substring(phone.Length - visibleDigits);
            
            return masked;
        }

        /// <summary>
        /// Kart numarası gizler (maskeleme)
        /// 1234567890123456 -> 1234 **** **** 3456
        /// </summary>
        public static string MaskCreditCard(string cardNumber)
        {
            if (string.IsNullOrEmpty(cardNumber))
                return cardNumber;

            string digits = new string(cardNumber.Where(char.IsDigit).ToArray());
            
            if (digits.Length < 8)
                return cardNumber;

            string masked = digits.Substring(0, 4) + " **** **** " + digits.Substring(digits.Length - 4);
            return masked;
        }

        /// <summary>
        /// SQL Injection koruması için parametre kontrolü
        /// </summary>
        public static bool ContainsSqlInjection(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            string[] sqlKeywords = { 
                "SELECT", "INSERT", "UPDATE", "DELETE", "DROP", "CREATE", "ALTER",
                "EXEC", "EXECUTE", "UNION", "DECLARE", "CAST", "CONVERT",
                "xp_", "sp_", "--|", "/*", "*/", "@@", "@"
            };

            string upperInput = input.ToUpper();
            return sqlKeywords.Any(keyword => upperInput.Contains(keyword));
        }

        /// <summary>
        /// XSS koruması için script kontrolü
        /// </summary>
        public static bool ContainsXSS(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            string[] xssPatterns = { 
                "<script", "</script>", "javascript:", "onerror=", "onclick=",
                "onload=", "eval(", "expression(", "vbscript:", "<iframe"
            };

            string lowerInput = input.ToLower();
            return xssPatterns.Any(pattern => lowerInput.Contains(pattern));
        }

        /// <summary>
        /// IP Adresi alır
        /// </summary>
        public static string GetClientIPAddress()
        {
            try
            {
                string hostName = System.Net.Dns.GetHostName();
                System.Net.IPAddress[] addresses = System.Net.Dns.GetHostAddresses(hostName);
                
                foreach (System.Net.IPAddress address in addresses)
                {
                    if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return address.ToString();
                    }
                }
            }
            catch
            {
                return "Unknown";
            }

            return "Unknown";
        }

        /// <summary>
        /// Makine adı alır
        /// </summary>
        public static string GetMachineName()
        {
            try
            {
                return Environment.MachineName;
            }
            catch
            {
                return "Unknown";
            }
        }
    }
}
