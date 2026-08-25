using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EasierTartube
{
    public class HistoryItem
    {
        public string Id { get; set; }
        public string Url { get; set; }
        public string Title { get; set; }
        public string Format { get; set; }
        public string OutputPath { get; set; }
        public string Status { get; set; } // "Completed", "Failed", "Cancelled"
        public string ErrorMessage { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public static class HistoryManager
    {
        private static readonly string HistoryFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EasierTartube",
            "history.csv"
        );

        private static readonly object FileLock = new object();

        static HistoryManager()
        {
            string dir = Path.GetDirectoryName(HistoryFilePath);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        public static List<HistoryItem> LoadHistory()
        {
            var items = new List<HistoryItem>();
            lock (FileLock)
            {
                if (!File.Exists(HistoryFilePath))
                {
                    return items;
                }

                try
                {
                    string[] lines = File.ReadAllLines(HistoryFilePath, Encoding.UTF8);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        string[] parts = ParseCsvLine(line);
                        if (parts.Length >= 6)
                        {
                            DateTime dt;
                            DateTime.TryParse(parts[0], out dt);
                            items.Add(new HistoryItem
                            {
                                Timestamp = dt == DateTime.MinValue ? DateTime.Now : dt,
                                Status = parts[1],
                                Url = parts[2],
                                Format = parts[3],
                                Title = parts[4],
                                OutputPath = parts[5],
                                ErrorMessage = parts.Length > 6 ? parts[6] : string.Empty
                            });
                        }
                    }
                }
                catch { }
            }
            return items;
        }

        public static void AddHistoryItem(HistoryItem item)
        {
            lock (FileLock)
            {
                try
                {
                    string line = string.Format("{0},{1},{2},{3},{4},{5},{6}\n",
                        EscapeCsv(item.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")),
                        EscapeCsv(item.Status ?? "Unknown"),
                        EscapeCsv(item.Url ?? ""),
                        EscapeCsv(item.Format ?? ""),
                        EscapeCsv(item.Title ?? ""),
                        EscapeCsv(item.OutputPath ?? ""),
                        EscapeCsv(item.ErrorMessage ?? "")
                    );
                    File.AppendAllText(HistoryFilePath, line, Encoding.UTF8);
                }
                catch { }
            }
        }

        public static void ClearHistory()
        {
            lock (FileLock)
            {
                try
                {
                    if (File.Exists(HistoryFilePath))
                    {
                        File.Delete(HistoryFilePath);
                    }
                }
                catch { }
            }
        }

        private static string EscapeCsv(string val)
        {
            if (val == null) return "\"\"";
            val = val.Replace("\"", "\"\"");
            return "\"" + val + "\"";
        }

        private static string[] ParseCsvLine(string line)
        {
            var list = new List<string>();
            bool inQuotes = false;
            var sb = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '\"')
                    {
                        sb.Append('\"');
                        i++; // skip escaped quote
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    list.Add(sb.ToString());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }
            list.Add(sb.ToString());
            return list.ToArray();
        }
    }
}
