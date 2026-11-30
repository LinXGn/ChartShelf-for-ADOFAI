using UnityEngine;

namespace ChartManager
{
    /// <summary>
    /// 自绘贴图：圆角面板、按钮、行背景。不依赖任何外部资源。
    /// </summary>
    internal static class UiSprites
    {
        private static readonly Color PanelFill = new Color32(18, 18, 18, 228);
        private static readonly Color PanelBorder = new Color32(255, 255, 255, 48);
        private static readonly Color TitleFill = new Color32(38, 38, 38, 215);
        private static readonly Color ButtonFill = new Color32(255, 255, 255, 22);
        private static readonly Color ButtonHoverFill = new Color32(255, 255, 255, 42);
        private static readonly Color AccentColor = new Color32(110, 170, 255, 255);
        private static readonly Color RowFill = new Color32(32, 32, 32, 232);
        private static readonly Color RowAltFill = new Color32(28, 28, 28, 222);
        private static readonly Color RowSelFill = new Color32(255, 255, 255, 20);
        private static readonly Color InputFill = new Color32(0, 0, 0, 80);
        private static readonly Color HeaderFill = new Color32(42, 42, 42, 200);
        private static readonly Color SunkenFill = new Color32(14, 14, 14, 110);

        private static Sprite _panel, _title, _button, _buttonHover, _row, _rowAlt, _rowSel, _input, _divider, _accent, _headerBg, _sunken, _shadow, _scrollTrack, _scrollThumb, _highlight, _openBtn, _openBtnHover;

        public static Sprite Panel { get { if (_panel == null) _panel = Make(32, 12, PanelFill, PanelBorder, 1); return _panel; } }
        public static Sprite Title { get { if (_title == null) _title = Make(40, 18, TitleFill, PanelBorder, 1); return _title; } }
        public static Sprite Button { get { if (_button == null) _button = Make(32, 8, ButtonFill, PanelBorder, 1); return _button; } }
        public static Sprite ButtonHover { get { if (_buttonHover == null) _buttonHover = Make(32, 8, new Color32(0, 0, 0, 90), new Color32(255, 255, 255, 110), 1); return _buttonHover; } }
        public static Sprite Row { get { if (_row == null) _row = Make(24, 8, RowFill, RowFill, 0); return _row; } }
        public static Sprite RowAlt { get { if (_rowAlt == null) _rowAlt = Make(24, 8, RowAltFill, RowAltFill, 0); return _rowAlt; } }
        public static Sprite RowSel { get { if (_rowSel == null) _rowSel = Make(24, 8, new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.18f), 1); return _rowSel; } }
        public static Sprite Input { get { if (_input == null) _input = Make(32, 8, InputFill, PanelBorder, 1); return _input; } }
        public static Sprite Divider { get { if (_divider == null) _divider = Make(4, 0, PanelBorder, PanelBorder, 0); return _divider; } }
        public static Sprite Accent { get { if (_accent == null) _accent = Make(4, 0, Color.white, Color.white, 0); return _accent; } }
        public static Sprite HeaderBg { get { if (_headerBg == null) _headerBg = Make(8, 2, HeaderFill, HeaderFill, 0); return _headerBg; } }
        public static Sprite Sunken { get { if (_sunken == null) _sunken = Make(32, 10, SunkenFill, PanelBorder, 1); return _sunken; } }
        public static Sprite Shadow { get { if (_shadow == null) _shadow = Make(64, 20, new Color(0,0,0,1), new Color(0,0,0,1), 0); return _shadow; } }
        public static Sprite ScrollTrack { get { if (_scrollTrack == null) _scrollTrack = Make(8, 4, new Color(0.10f, 0.11f, 0.15f, 0.55f), new Color(0,0,0,0), 0); return _scrollTrack; } }
        public static Sprite ScrollThumb { get { if (_scrollThumb == null) _scrollThumb = Make(16, 8, new Color(0.55f, 0.62f, 0.85f, 0.75f), new Color(0,0,0,0), 0); return _scrollThumb; } }

        /// <summary>顶部玻璃高光：白色从上到下淡出。</summary>
        public static Sprite OpenButton
        {
            get
            {
                if (_openBtn == null)
                    _openBtn = Make(20, 6, new Color32(0, 0, 0, 46), new Color32(255, 255, 255, 60), 1);
                return _openBtn;
            }
        }

        public static Sprite OpenButtonHover
        {
            get
            {
                if (_openBtnHover == null)
                    _openBtnHover = Make(20, 6, new Color32(0, 0, 0, 80), new Color32(255, 255, 255, 140), 1);
                return _openBtnHover;
            }
        }

        public static Sprite Highlight
        {
            get
            {
                if (_highlight == null)
                {
                    var tex = VerticalGradient(4, 64, new Color(1f, 1f, 1f, 0.10f), new Color(1f, 1f, 1f, 0f));
                    _highlight = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100f);
                }
                return _highlight;
            }
        }

        private static Sprite Make(int size, int radius, Color fill, Color border, int borderWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;

            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = radius <= 1 || InsideRounded(x + 0.5f, y + 0.5f, size, size, radius);
                    bool inner = borderWidth <= 0 || InsideRounded(x + 0.5f, y + 0.5f,
                        size - borderWidth * 2, size - borderWidth * 2, Mathf.Max(1, radius - borderWidth));
                    px[y * size + x] = !inside ? new Color(0, 0, 0, 0)
                        : (borderWidth > 0 && !inner ? border : fill);
                }
            }
            tex.SetPixels(px);
            tex.Apply();

            int b = Mathf.Max(radius, 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Texture2D VerticalGradient(int w, int h, Color top, Color bottom)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, h <= 1 ? 1f : y / (float)(h - 1));
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static bool InsideRounded(float px, float py, float w, float h, float r)
        {
            float cx = Mathf.Clamp(px, r, w - r);
            float cy = Mathf.Clamp(py, r, h - r);
            float dx = px - cx, dy = py - cy;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
