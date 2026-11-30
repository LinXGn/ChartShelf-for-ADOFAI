using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ChartManager
{
    internal sealed class ChartEntry
    {
        public string FilePath;
        public string FileName;
        public string Song = "";
        public string Artist = "";
        public string Author = "";
        public string SongFilename = "";
        public string Tags = "";
        public string TitleColorHex = "";
        public int Difficulty;
        public double Bpm;
        public long FileSize;
        public DateTime Modified;
        public bool AudioExists;
        public string ParseError;

        public string DisplayTitle
        {
            get
            {
                if (!string.IsNullOrEmpty(Song))
                {
                    var cleaned = StripRichText(Song);
                    if (!string.IsNullOrEmpty(cleaned)) return cleaned;
                }

                // song 没填时，用音频文件名代替（很多老谱面元数据是空的）
                if (!string.IsNullOrEmpty(SongFilename))
                {
                    var n = Path.GetFileNameWithoutExtension(SongFilename);
                    if (!string.IsNullOrEmpty(n)) return n;
                }

                return Path.GetFileNameWithoutExtension(FileName);
            }
        }

        /// <summary>
        /// 谱面 song 字段里可能混进 HTML/富文本标签（&lt;size=...&gt;、&lt;color=...&gt; 之类），
        /// 直接显示会变成一串乱码，这里剥掉标签，只留正文。
        /// </summary>
        /// <summary>从 song 字段里提取 &lt;color=#xxxxxx&gt; 的颜色代码。</summary>
        public static string ExtractColorHex(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var m = System.Text.RegularExpressions.Regex.Match(s,
                @"<color=#([0-9a-fA-F]{6,8})>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }

        public static string StripRichText(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;

            var sb = new System.Text.StringBuilder(s.Length);
            bool inTag = false;
            foreach (var ch in s)
            {
                if (ch == '<')
                {
                    inTag = true;
                    continue;
                }
                if (ch == '>')
                {
                    inTag = false;
                    continue;
                }
                if (!inTag) sb.Append(ch);
            }

            // 处理没闭合的标签：把开头的尖括号内容截掉
            var result = sb.ToString();
            int lt = result.IndexOf('<');
            if (lt >= 0) result = result.Substring(0, lt);

            return result.Trim();
        }

        public string SearchKey
        {
            get
            {
                return (Song + "\n" + Artist + "\n" + Author + "\n" + FileName).ToLowerInvariant();
            }
        }
    }

    internal sealed class DirNode
    {
        public string Name;
        public string FullPath;
        public readonly List<DirNode> Dirs = new List<DirNode>();
        public readonly List<ChartEntry> Charts = new List<ChartEntry>();

        public int TotalChartCount
        {
            get
            {
                var n = Charts.Count;
                foreach (var d in Dirs) n += d.TotalChartCount;
                return n;
            }
        }

        public int SubDirCountTotal
        {
            get
            {
                var n = Dirs.Count;
                foreach (var d in Dirs) n += d.SubDirCountTotal;
                return n;
            }
        }
    }
}
