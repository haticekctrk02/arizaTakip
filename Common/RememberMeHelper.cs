using System;
using System.IO;

namespace ArizaTakip.Common
{
    public static class RememberMeHelper
    {
        private static string GetFilePath(string appKey) =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ArizaTakip",
                $"remember_{appKey}.txt");

        public static string? Load(string appKey)
        {
            try
            {
                string path = GetFilePath(appKey);
                if (!File.Exists(path))
                    return null;

                string username = File.ReadAllText(path).Trim();
                return string.IsNullOrWhiteSpace(username) ? null : username;
            }
            catch (Exception ex)
            {
                LogHelper.Error("Hatırlanan kullanıcı yükleme hatası", ex);
                return null;
            }
        }

        public static void Save(string appKey, string username)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ArizaTakip");
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(GetFilePath(appKey), username);
            }
            catch (Exception ex)
            {
                LogHelper.Error("Kullanıcı adı kaydetme hatası", ex);
            }
        }

        public static void Clear(string appKey)
        {
            try
            {
                string path = GetFilePath(appKey);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                LogHelper.Error("Hatırlanan kullanıcı silme hatası", ex);
            }
        }
    }
}
