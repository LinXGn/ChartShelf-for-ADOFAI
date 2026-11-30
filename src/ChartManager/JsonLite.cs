using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ChartManager
{
    /// <summary>
    /// 极简 JSON 解析器。只支持 object / array / string / number / bool / null。
    /// 谱面的 angleData 是几千个浮点的大数组，解析器支持跳过某个 key 的值，
    /// 避免为它建对象。
    /// </summary>
    internal sealed class JsonLite
    {
        private readonly string _s;
        private int _i;

        private JsonLite(string s)
        {
            _s = s;
            _i = 0;
        }

        public static object Parse(string text)
        {
            var p = new JsonLite(text);
            p.SkipWs();
            return p.ParseValue();
        }

        /// <summary>
        /// 解析文本，但跳过顶层 key 为 skipKey 的值（不构建对象）。
        /// </summary>
        public static Dictionary<string, object> ParseObjectSkipping(string text, string skipKey)
        {
            var p = new JsonLite(text);
            p.SkipWs();
            return p.ParseObjectInternal(skipKey);
        }

        private Dictionary<string, object> ParseObjectInternal(string skipKey)
        {
            var map = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            Expect('{');
            SkipWs();
            if (Peek() == '}') { _i++; return map; }

            while (true)
            {
                SkipWs();
                var key = ParseString();
                SkipWs();
                Expect(':');
                SkipWs();

                if (skipKey != null && key == skipKey)
                {
                    SkipValue();
                }
                else
                {
                    map[key] = ParseValue();
                }

                SkipWs();
                var c = Peek();
                if (c == ',') { _i++; continue; }
                if (c == '}') { _i++; break; }
                throw new FormatException("JSON object 语法错误，位置 " + _i);
            }

            return map;
        }

        private object ParseValue()
        {
            SkipWs();
            var c = Peek();
            switch (c)
            {
                case '{': return ParseObjectInternal(null);
                case '[': return ParseArray();
                case '"': return ParseString();
                case 't': ExpectWord("true"); return true;
                case 'f': ExpectWord("false"); return false;
                case 'n': ExpectWord("null"); return null;
                default:
                    if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                    throw new FormatException("JSON 非法字符 '" + c + "'，位置 " + _i);
            }
        }

        private List<object> ParseArray()
        {
            var list = new List<object>();
            Expect('[');
            SkipWs();
            if (Peek() == ']') { _i++; return list; }

            while (true)
            {
                list.Add(ParseValue());
                SkipWs();
                var c = Peek();
                if (c == ',') { _i++; continue; }
                if (c == ']') { _i++; break; }
                throw new FormatException("JSON array 语法错误，位置 " + _i);
            }
            return list;
        }

        private string ParseString()
        {
            Expect('"');
            var sb = new StringBuilder();
            while (true)
            {
                if (_i >= _s.Length) throw new FormatException("字符串未闭合");
                var c = _s[_i++];
                if (c == '"') break;
                if (c != '\\') { sb.Append(c); continue; }

                if (_i >= _s.Length) throw new FormatException("转义未闭合");
                var e = _s[_i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (_i + 4 > _s.Length) throw new FormatException("\\u 转义不完整");
                        var hex = _s.Substring(_i, 4);
                        sb.Append((char)Convert.ToInt32(hex, 16));
                        _i += 4;
                        break;
                    default: throw new FormatException("未知转义 \\" + e);
                }
            }
            return sb.ToString();
        }

        private double ParseNumber()
        {
            var start = _i;
            if (Peek() == '-') _i++;
            while (_i < _s.Length)
            {
                var c = _s[_i];
                if ((c >= '0' && c <= '9') || c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-') _i++;
                else break;
            }
            var raw = _s.Substring(start, _i - start);
            return double.Parse(raw, CultureInfo.InvariantCulture);
        }

        private void SkipValue()
        {
            SkipWs();
            var c = Peek();
            if (c == '{' || c == '[')
            {
                var open = c;
                var close = c == '{' ? '}' : ']';
                var depth = 0;
                while (_i < _s.Length)
                {
                    var ch = _s[_i++];
                    if (ch == '"')
                    {
                        // 跳过字符串，避免里面出现花括号干扰
                        while (_i < _s.Length)
                        {
                            var q = _s[_i++];
                            if (q == '\\') { _i++; continue; }
                            if (q == '"') break;
                        }
                        continue;
                    }
                    if (ch == open) depth++;
                    else if (ch == close)
                    {
                        depth--;
                        if (depth == 0) return;
                    }
                }
                throw new FormatException("跳过值失败：括号未闭合");
            }

            if (c == '"') { ParseString(); return; }
            if (c == 't') { ExpectWord("true"); return; }
            if (c == 'f') { ExpectWord("false"); return; }
            if (c == 'n') { ExpectWord("null"); return; }
            ParseNumber();
        }

        private void SkipWs()
        {
            while (_i < _s.Length)
            {
                var c = _s[_i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') _i++;
                else break;
            }
        }

        private char Peek()
        {
            if (_i >= _s.Length) throw new FormatException("JSON 意外结束");
            return _s[_i];
        }

        private void Expect(char c)
        {
            if (Peek() != c) throw new FormatException("期望 '" + c + "'，位置 " + _i);
            _i++;
        }

        private void ExpectWord(string w)
        {
            if (_i + w.Length > _s.Length || _s.Substring(_i, w.Length) != w)
                throw new FormatException("期望 " + w + "，位置 " + _i);
            _i += w.Length;
        }

        // ---------- 便捷取值 ----------

        public static string GetString(Dictionary<string, object> map, string key)
        {
            object v;
            if (map == null || !map.TryGetValue(key, out v) || v == null) return string.Empty;
            return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        public static double GetDouble(Dictionary<string, object> map, string key, double fallback = 0)
        {
            object v;
            if (map == null || !map.TryGetValue(key, out v) || v == null) return fallback;
            if (v is double) return (double)v;
            double d;
            if (double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            return fallback;
        }

        public static int GetInt(Dictionary<string, object> map, string key, int fallback = 0)
        {
            return (int)Math.Round(GetDouble(map, key, fallback));
        }

        public static List<object> GetArray(Dictionary<string, object> map, string key)
        {
            object v;
            if (map != null && map.TryGetValue(key, out v)) return v as List<object>;
            return null;
        }
    }
}
