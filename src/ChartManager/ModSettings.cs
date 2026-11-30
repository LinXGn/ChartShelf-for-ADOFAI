using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ChartManager
{
    [Serializable]
    internal sealed class ModSettings
    {
        public List<string> Roots = new List<string>();
        public int SortMode;              // 0=曲名 1=难度 2=BPM 3=修改时间
        public bool ShowOnlyWithAudio;
        public bool ShowEntryButton = true;   // 关卡选择界面右下角入口
        public bool StartVisible;             // 启动即展开面板（调试/截图用）
        public string VideoPath = "";        // 半透明动态背景视频（mp4）
        public float VideoAlpha = 0.55f;     // 遮罩强度：越大视频越暗
        public List<string> Expanded = new List<string>();

        public static ModSettings Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var text = File.ReadAllText(path, Encoding.UTF8);
                    var map = JsonLite.ParseObjectSkipping(text, null);
                    var s = new ModSettings();
                    var roots = JsonLite.GetArray(map, "Roots");
                    if (roots != null)
                        foreach (var r in roots)
                            if (r is string && !string.IsNullOrEmpty((string)r)) s.Roots.Add((string)r);
                    s.SortMode = JsonLite.GetInt(map, "SortMode");
                    object b;
                    if (map.TryGetValue("ShowOnlyWithAudio", out b) && b is bool) s.ShowOnlyWithAudio = (bool)b;
                    if (map.TryGetValue("ShowEntryButton", out b) && b is bool) s.ShowEntryButton = (bool)b;
                    if (map.TryGetValue("StartVisible", out b) && b is bool) s.StartVisible = (bool)b;
                    s.VideoPath = JsonLite.GetString(map, "VideoPath");
                    s.VideoAlpha = (float)JsonLite.GetDouble(map, "VideoAlpha", 0.55);
                    var ex = JsonLite.GetArray(map, "Expanded");
                    if (ex != null)
                        foreach (var e in ex)
                            if (e is string) s.Expanded.Add((string)e);
                    return s;
                }
            }
            catch (Exception)
            {
                // 配置损坏时回退默认，不阻断启动
            }
            return new ModSettings();
        }

        public void Save(string path)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                var sb = new StringBuilder();
                sb.Append("{\n");
                sb.Append("  \"Roots\": [");
                for (int i = 0; i < Roots.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(Escape(Roots[i]));
                }
                sb.Append("],\n");
                sb.Append("  \"SortMode\": ").Append(SortMode).Append(",\n");
                sb.Append("  \"ShowOnlyWithAudio\": ").Append(ShowOnlyWithAudio ? "true" : "false").Append(",\n");
                sb.Append("  \"ShowEntryButton\": ").Append(ShowEntryButton ? "true" : "false").Append(",\n");
                sb.Append("  \"StartVisible\": ").Append(StartVisible ? "true" : "false").Append(",\n");
                sb.Append("  \"VideoPath\": ").Append(Escape(VideoPath ?? "")).Append(",\n");
                sb.Append("  \"VideoAlpha\": ").Append(VideoAlpha.ToString("0.##", CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"Expanded\": [");
                for (int i = 0; i < Expanded.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(Escape(Expanded[i]));
                }
                sb.Append("]\n");
                sb.Append("}\n");

                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // 保存失败不崩游戏
            }
        }

        private static string Escape(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder("\"");
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append("\"");
            return sb.ToString();
        }
    }
}
