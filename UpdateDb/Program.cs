using System;
using ArizaTakip.Common;

namespace UpdateDb
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("Veritabani sifirlaniyor ve yeniden olusturuluyor...");
                DatabaseHelper.ResetDatabase();

                Console.WriteLine();
                Console.WriteLine("Veritabani hazir!");
                Console.WriteLine($"Konum: {DatabaseHelper.GetDatabasePath()}");
                Console.WriteLine();
                Console.WriteLine("Giris bilgileri:");
                Console.WriteLine("  admin / Admin123!");
                Console.WriteLine("  teknisyen / Teknisyen123!");
                Console.WriteLine("  personel / Personel123!");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"HATA: {ex.Message}");
                Console.ResetColor();
                Environment.Exit(1);
            }
        }
    }
}
