using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ChartManager
{
    internal sealed class ChartScanner
    {
        private const int MaxDepth = 8;
        private const long MaxFileBytes = 12L * 1024 * 1024; // 超过 12MB 的谱面跳过解析，防止卡死

        public static DirNode Scan(IEnumerable<string> roots, Action<string> log, out int chartTotal, out int errorTotal)
        {
            var result = new DirNode { Name = "全部", FullPath = "" };
            chartTotal = 0;
            errorTotal = 0;

            foreach (var root in roots)
            {
                if (string.IsNullOrEmpty(root)) continue;
                try
                {
                    var di = new DirectoryInfo(root);
                    if (!di.Exists) continue;
                    var node = ScanDir(di, 0, log, ref chartTotal, ref errorTotal);
                    if (node != null) result.Dirs.Add(node);
                }
                catch (Exception e)
                {
                    log?.Invoke("扫描失败 " + root + ": " + e.Message);
                    errorTotal++;
                }
            }

            SortNode(result, 0);
            return result;
        }

        private static DirNode ScanDir(DirectoryInfo dir, int depth, Action<string> log, ref int chartTotal, ref int errorTotal)
        {
            if (depth > MaxDepth) return null;

            var node = new DirNode { Name = dir.Name, FullPath = dir.FullName };

            FileInfo[] files;
            try { files = dir.GetFiles("*.adofai", SearchOption.TopDirectoryOnly); }
            catch { files = new FileInfo[0]; }

            foreach (var f in files)
            {
                try
                {
                    var entry = ParseChart(f);
                    if (entry != null)
                    {
                        node.Charts.Add(entry);
                        chartTotal++;
                        if (!string.IsNullOrEmpty(entry.ParseError)) errorTotal++;
                    }
                }
                catch (Exception e)
                {
                    log?.Invoke("解析失败 " + f.FullName + ": " + e.Message);
                    errorTotal++;
                }
            }

            DirectoryInfo[] subs;
            try { subs = dir.GetDirectories(); }
            catch { subs = new DirectoryInfo[0]; }

            foreach (var d in subs)
            {
                try
                {
                    if ((d.Attributes & FileAttributes.Hidden) != 0) continue;
                    if ((d.Attributes & FileAttributes.System) != 0) continue;
                    var child = ScanDir(d, depth + 1, log, ref chartTotal, ref errorTotal);
                    if (child != null) node.Dirs.Add(child);
                }
                catch { /* 单个目录无权限不影响整体 */ }
            }

            return node;
        }

        public static void SortNode(DirNode node, int sortMode)
        {
            node.Dirs.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            node.Charts.Sort((a, b) => CompareChart(a, b, sortMode));
            foreach (var d in node.Dirs) SortNode(d, sortMode);
        }

        public static int CompareChart(ChartEntry a, ChartEntry b, int sortMode)
        {
            switch (sortMode)
            {
                case 1:
                    var c = b.Difficulty.CompareTo(a.Difficulty);
                    return c != 0 ? c : string.Compare(a.DisplayTitle, b.DisplayTitle, StringComparison.OrdinalIgnoreCase);
                case 2:
                    var c2 = b.Bpm.CompareTo(a.Bpm);
                    return c2 != 0 ? c2 : string.Compare(a.DisplayTitle, b.DisplayTitle, StringComparison.OrdinalIgnoreCase);
                case 3:
                    var c3 = b.Modified.CompareTo(a.Modified);
                    return c3 != 0 ? c3 : string.Compare(a.DisplayTitle, b.DisplayTitle, StringComparison.OrdinalIgnoreCase);
                default:
                    return string.Compare(a.DisplayTitle, b.DisplayTitle, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static ChartEntry ParseChart(FileInfo f)
        {
            var e = new ChartEntry
            {
                FilePath = f.FullName,
                FileName = f.Name,
                FileSize = f.Length,
                Modified = f.LastWriteTime
            };

            if (f.Length > MaxFileBytes)
            {
                e.ParseError = "文件过大，未解析";
                return e;
            }

            string text;
            try { text = File.ReadAllText(f.FullName); }
            catch (Exception ex)
            {
                e.ParseError = "读取失败: " + ex.Message;
                return e;
            }

            // settings 块在 angleData 之后、actions 之前。直接定位它，避开大数组。
            var idx = text.IndexOf("\"settings\"", StringComparison.Ordinal);
            if (idx < 0)
            {
                e.ParseError = "找不到 settings 块";
                return e;
            }

            var brace = text.IndexOf('{', idx);
            if (brace < 0)
            {
                e.ParseError = "settings 块格式异常";
                return e;
            }

            Dictionary<string, object> settings;
            try
            {
                // 从 settings 的 '{' 开始解析，遇到它的 '}' 自动停止。
                settings = JsonLite.ParseObjectSkipping(text.Substring(brace), null);
            }
            catch (Exception ex)
            {
                e.ParseError = "settings 解析失败: " + ex.Message;
                return e;
            }

            e.Song = JsonLite.GetString(settings, "song");
            e.Artist = ChartEntry.StripRichText(JsonLite.GetString(settings, "artist"));
            e.Author = ChartEntry.StripRichText(JsonLite.GetString(settings, "author"));
            e.SongFilename = JsonLite.GetString(settings, "songFilename");
            e.Tags = JsonLite.GetString(settings, "levelTags");
            e.TitleColorHex = ChartEntry.ExtractColorHex(JsonLite.GetString(settings, "song"));

            e.Difficulty = JsonLite.GetInt(settings, "difficulty", 0);
            e.Bpm = JsonLite.GetDouble(settings, "bpm", 0);

            var dir = Path.GetDirectoryName(f.FullName) ?? string.Empty;
            if (!string.IsNullOrEmpty(e.SongFilename))
            {
                try { e.AudioExists = File.Exists(Path.Combine(dir, e.SongFilename)); }
                catch { e.AudioExists = false; }
            }

            return e;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024L) return (bytes / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            if (bytes >= 1024L) return (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
            return bytes + " B";
        }
    }
}
