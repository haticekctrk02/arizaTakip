using System;
using System.Text.RegularExpressions;
using System.Linq;

namespace ArizaTakip.Common
{
    /// <summary>
    /// Form validation ve input kontrolü için yardımcı sınıf
    /// </summary>
    public static class ValidationHelper
    {
        /// <summary>
        /// String boş mu kontrol eder
        /// </summary>
        public static bool IsNullOrEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        /// <summary>
        /// String minimum uzunluk kontrolü
        /// </summary>
        public static bool HasMinLength(string value, int minLength)
        {
            return !IsNullOrEmpty(value) && value.Trim().Length >= minLength;
        }

        /// <summary>
        /// String maksimum uzunluk kontrolü
        /// </summary>
        public static bool HasMaxLength(string value, int maxLength)
        {
            return IsNullOrEmpty(value) || value.Trim().Length <= maxLength;
        }

        /// <summary>
        /// Email formatı kontrolü
        /// </summary>
        public static bool IsValidEmail(string email)
        {
            if (IsNullOrEmpty(email))
                return false;

            try
            {
                string pattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
                return Regex.IsMatch(email.Trim(), pattern);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Türkiye telefon numarası formatı kontrolü
        /// Format: 5XXXXXXXXX (10 haneli) veya 05XXXXXXXXX (11 haneli)
        /// </summary>
        public static bool IsValidPhoneNumber(string phone)
        {
            if (IsNullOrEmpty(phone))
                return false;

            // Sadece rakamları al
            string digits = new string(phone.Where(char.IsDigit).ToArray());

            // 10 haneli (5XX XXX XX XX) veya 11 haneli (0 5XX XXX XX XX)
            if (digits.Length == 10 && digits.StartsWith("5"))
                return true;

            if (digits.Length == 11 && digits.StartsWith("05"))
                return true;

            return false;
        }

        /// <summary>
        /// Telefon numarasını standart formata çevirir: 5XXXXXXXXX
        /// </summary>
        public static string NormalizePhoneNumber(string phone)
        {
            if (IsNullOrEmpty(phone))
                return string.Empty;

            // Sadece rakamları al
            string digits = new string(phone.Where(char.IsDigit).ToArray());

            // 0 ile başlıyorsa kaldır
            if (digits.StartsWith("0"))
                digits = digits.Substring(1);

            // +90 ile başlıyorsa kaldır
            if (digits.StartsWith("90") && digits.Length == 12)
                digits = digits.Substring(2);

            return digits;
        }

        /// <summary>
        /// Şifre güvenlik kontrolü
        /// En az minLength karakter, büyük-küçük harf, rakam ve özel karakter içermeli
        /// </summary>
        public static bool IsValidPassword(string password, int minLength = 8, bool requireSpecialChar = true)
        {
            if (IsNullOrEmpty(password) || password.Length < minLength)
                return false;

            bool hasUpperCase = password.Any(char.IsUpper);
            bool hasLowerCase = password.Any(char.IsLower);
            bool hasDigit = password.Any(char.IsDigit);
            bool hasSpecialChar = password.Any(ch => !char.IsLetterOrDigit(ch));

            if (requireSpecialChar)
                return hasUpperCase && hasLowerCase && hasDigit && hasSpecialChar;
            else
                return hasUpperCase && hasLowerCase && hasDigit;
        }

        /// <summary>
        /// Şifre güvenlik seviyesini değerlendirir (0-4)
        /// </summary>
        public static int GetPasswordStrength(string password)
        {
            if (IsNullOrEmpty(password))
                return 0;

            int strength = 0;

            if (password.Length >= 8) strength++;
            if (password.Length >= 12) strength++;
            if (password.Any(char.IsUpper) && password.Any(char.IsLower)) strength++;
            if (password.Any(char.IsDigit)) strength++;
            if (password.Any(ch => !char.IsLetterOrDigit(ch))) strength++;

            return Math.Min(strength, 4);
        }

        /// <summary>
        /// Sayısal değer kontrolü
        /// </summary>
        public static bool IsValidNumber(string value, out decimal result)
        {
            return decimal.TryParse(value, out result);
        }

        /// <summary>
        /// Pozitif sayı kontrolü
        /// </summary>
        public static bool IsPositiveNumber(string value)
        {
            if (decimal.TryParse(value, out decimal result))
            {
                return result > 0;
            }
            return false;
        }

        /// <summary>
        /// Tarih formatı kontrolü
        /// </summary>
        public static bool IsValidDate(string date, out DateTime result)
        {
            return DateTime.TryParse(date, out result);
        }

        /// <summary>
        /// Gelecek tarih mi kontrolü
        /// </summary>
        public static bool IsFutureDate(DateTime date)
        {
            return date > DateTime.Now;
        }

        /// <summary>
        /// Geçmiş tarih mi kontrolü
        /// </summary>
        public static bool IsPastDate(DateTime date)
        {
            return date < DateTime.Now;
        }

        /// <summary>
        /// SQL Injection koruması - tehlikeli karakterleri temizler
        /// </summary>
        public static string SanitizeInput(string input)
        {
            if (IsNullOrEmpty(input))
                return string.Empty;

            // Tehlikeli karakterleri kaldır
            string sanitized = input.Trim();
            sanitized = sanitized.Replace("'", "''"); // SQL escape
            sanitized = sanitized.Replace("--", "");
            sanitized = sanitized.Replace(";", "");
            sanitized = sanitized.Replace("/*", "");
            sanitized = sanitized.Replace("*/", "");
            sanitized = sanitized.Replace("xp_", "");
            sanitized = sanitized.Replace("sp_", "");

            return sanitized;
        }

        /// <summary>
        /// XSS koruması - HTML etiketlerini temizler
        /// </summary>
        public static string RemoveHtmlTags(string input)
        {
            if (IsNullOrEmpty(input))
                return string.Empty;

            return Regex.Replace(input, "<.*?>", string.Empty);
        }

        /// <summary>
        /// Kullanıcı adı formatı kontrolü
        /// Sadece harf, rakam ve alt çizgi içermeli, minimum 3 karakter
        /// </summary>
        public static bool IsValidUsername(string username)
        {
            if (IsNullOrEmpty(username))
                return false;

            if (username.Length < 3 || username.Length > 50)
                return false;

            string pattern = @"^[a-zA-Z0-9_]+$";
            return Regex.IsMatch(username, pattern);
        }

        /// <summary>
        /// TC Kimlik Numarası kontrolü (Algoritma)
        /// </summary>
        public static bool IsValidTCKN(string tckn)
        {
            if (IsNullOrEmpty(tckn))
                return false;

            // 11 haneli olmalı
            if (tckn.Length != 11)
                return false;

            // Sadece rakam olmalı
            if (!tckn.All(char.IsDigit))
                return false;

            // İlk hane 0 olamaz
            if (tckn[0] == '0')
                return false;

            // TC Kimlik numarası algoritması
            int[] digits = tckn.Select(c => int.Parse(c.ToString())).ToArray();

            int sum1 = 0, sum2 = 0;
            for (int i = 0; i < 9; i++)
            {
                if (i % 2 == 0)
                    sum1 += digits[i];
                else
                    sum2 += digits[i];
            }

            int digit10 = ((sum1 * 7) - sum2) % 10;
            int digit11 = (sum1 + sum2 + digits[9]) % 10;

            return digits[9] == digit10 && digits[10] == digit11;
        }

        /// <summary>
        /// Dosya uzantısı kontrolü
        /// </summary>
        public static bool IsValidFileExtension(string fileName, string[] allowedExtensions)
        {
            if (IsNullOrEmpty(fileName) || allowedExtensions == null || allowedExtensions.Length == 0)
                return false;

            string extension = System.IO.Path.GetExtension(fileName).ToLower();
            return allowedExtensions.Any(ext => ext.ToLower() == extension);
        }

        /// <summary>
        /// URL formatı kontrolü
        /// </summary>
        public static bool IsValidUrl(string url)
        {
            if (IsNullOrEmpty(url))
                return false;

            return Uri.TryCreate(url, UriKind.Absolute, out Uri uriResult)
                && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
        }

        /// <summary>
        /// Kart numarası (credit card) formatı kontrolü (Luhn algoritması)
        /// </summary>
        public static bool IsValidCreditCard(string cardNumber)
        {
            if (IsNullOrEmpty(cardNumber))
                return false;

            string digits = new string(cardNumber.Where(char.IsDigit).ToArray());

            if (digits.Length < 13 || digits.Length > 19)
                return false;

            int sum = 0;
            bool alternate = false;

            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int digit = int.Parse(digits[i].ToString());

                if (alternate)
                {
                    digit *= 2;
                    if (digit > 9)
                        digit -= 9;
                }

                sum += digit;
                alternate = !alternate;
            }

            return (sum % 10) == 0;
        }

        /// <summary>
        /// Genel validation mesajı oluşturur
        /// </summary>
        public static string GetValidationMessage(string fieldName, string validationType)
        {
            switch (validationType.ToLower())
            {
                case "required":
                    return $"{fieldName} alanı boş bırakılamaz.";
                case "email":
                    return $"{fieldName} geçerli bir e-posta adresi olmalıdır.";
                case "phone":
                    return $"{fieldName} geçerli bir telefon numarası olmalıdır.";
                case "minlength":
                    return $"{fieldName} çok kısa.";
                case "maxlength":
                    return $"{fieldName} çok uzun.";
                case "number":
                    return $"{fieldName} sayısal bir değer olmalıdır.";
                case "positive":
                    return $"{fieldName} pozitif bir sayı olmalıdır.";
                case "date":
                    return $"{fieldName} geçerli bir tarih olmalıdır.";
                case "password":
                    return $"{fieldName} güvenli bir şifre olmalıdır (En az 8 karakter, büyük-küçük harf, rakam ve özel karakter içermeli).";
                default:
                    return $"{fieldName} geçersiz.";
            }
        }
    }
}
