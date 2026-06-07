using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ArizaTakip.Common
{
    public static class CsvExportHelper
    {
        public static void Export(string filePath, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", headers));

            foreach (var row in rows)
            {
                var cells = new List<string>(row.Count);
                foreach (var cell in row)
                    cells.Add(Escape(cell));
                sb.AppendLine(string.Join(";", cells));
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Escape(string? value)
        {
            string text = value ?? string.Empty;
            if (text.Contains('"') || text.Contains(';') || text.Contains('\n') || text.Contains('\r'))
                return $"\"{text.Replace("\"", "\"\"")}\"";
            return text;
        }
    }
}
