using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ChartManager
{
    /// <summary>
    /// UGUI 版谱面管理器。素材来自 TUFHelper 的 AssetBundle（贴图），布局自己搭。
    /// 默认隐藏，F8 或关卡选择界面右下角按钮呼出。
    /// </summary>
    internal sealed class ChartUi : MonoBehaviour
    {
        private const float PanelW = 1080f;
        private const float PanelH = 720f;

        private GameObject _canvasGo;
        private GameObject _panel;
        private RectTransform _panelRt;
        private Text _statusText;
        private RectTransform _treeContent;
        private RectTransform _listContent;
        private InputField _pathInput;
        private Text _listTitle;
        private Text _titleStat;
        private int _listGen;
        private Coroutine _listRoutine;
        private readonly List<ButtonTag> _rowTags = new List<ButtonTag>();
        private Text _detailText;
        private string _detailCache = "";
        private ChartEntry _hoverChart;
        private ChartEntry _lastDetailChart;
        private float _detailAlpha;
        private Font _guiFont;
        private GUIStyle _detailStyle;
        private int _guiLog;
        private Texture2D _detailBgTex;
        private GUIStyle _detailBgStyle;
        private RectTransform _detailRt;
        private RectTransform _listRt;
        private ScrollRect _treeScroll;
        private ScrollRect _listScroll;
        private float _cullTimer;
        private int _detailLog;

        private bool _visible;
        private bool _built;
        private Font _font;
        private GraphicRaycaster _raycaster;
        private RawImage _videoImage;
        private RawImage _blurImage;
        private VideoBackground _videoBg;
        private Image _glassImage;
        private Image _accentBarImg;
        private Color _targetAccent = Color.white;
        private Color _currentAccent = Color.white;
        private float _glassAlpha = 0.97f;
        private Color _targetTint = new Color(0.10f, 0.11f, 0.16f, 1f);
        private Color _currentTint = new Color(0.10f, 0.11f, 0.16f, 1f);
        private Sprite _btnSprite, _closeSprite, _addFolderSprite, _bgSprite;

        private DirNode _tree;
        private DirNode _selected;
        private ChartEntry _selectedChart;
        private readonly HashSet<string> _expanded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _lastClickPath;
        private float _lastClickTime;
        private string _search = string.Empty;
        private bool _needRescan = true;
        private bool _dragging;
        private Vector2 _dragOffset;

        private static readonly Color BgColor = new Color32(16, 16, 16, 240);
        private static readonly Color PanelColor = new Color32(22, 22, 22, 250);
        private static readonly Color TextColor = new Color32(200, 210, 245, 255);
        private static readonly Color DimColor = new Color32(120, 130, 170, 255);
        private static readonly Color AccentColor = new Color32(122, 162, 247, 255);
        private static readonly Color RowColor = new Color32(34, 34, 34, 255);
        private static readonly Color RowSelColor = new Color32(255, 255, 255, 26);
        private static readonly Color RowAlt = new Color32(30, 30, 30, 255);
        private static readonly Color RowAltDim = new Color32(31, 33, 48, 200);
        private static readonly Color ErrorColor = new Color32(247, 118, 142, 255);
        private static readonly Color SuccessColor = new Color32(158, 206, 106, 255);

        // ---------------- 生命周期 ----------------

        private void Awake()
        {
            try
            {
                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Microsoft JhengHei", "SimHei", "Arial" }, 16);
            }
            catch (Exception e)
            {
                Main.Log("字体创建失败: " + e.Message);
            }

            if (Main.Settings != null)
            {
                if (Main.Settings.StartVisible)
                {
                    // 延迟一帧构建，避免 Awake 阶段 Canvas 未准备好
                    _pendingShow = true;
                }
            }
        }

        private bool _pendingShow;

        private void Start()
        {
            if (_pendingShow)
            {
                _pendingShow = false;
                SetVisible(true);
            }
        }

        private void DrawDetailIMGUI()
        {
            if (!_visible || _detailAlpha <= 0.01f || string.IsNullOrEmpty(_detailCache)) return;
            GUI.depth = -1000;

            if (_guiFont == null)
            {
                _guiFont = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 14);
                if (_guiFont == null) _guiFont = Font.CreateDynamicFontFromOSFont("Arial", 14);

                _detailStyle = new GUIStyle(GUI.skin.label)
                {
                    font = _guiFont,
                    fontSize = 13,
                    wordWrap = true,
                    richText = false,
                    alignment = TextAnchor.UpperLeft
                };
                _detailStyle.normal.textColor = new Color(0.93f, 0.95f, 1.00f, 1f);

                _detailBgTex = MakeRoundedTex(64, 14, new Color(0.04f, 0.05f, 0.07f, 0.78f));
                _detailBgStyle = new GUIStyle();
                _detailBgStyle.normal.background = _detailBgTex;
                _detailBgStyle.border = new RectOffset(14, 14, 14, 14);
            }

            // GUI 坐标是逻辑像素，Screen.height 给的是物理像素，先按 DPI 换算
            float dpiScale = Screen.height >= 1400 ? 1.5f : 1f;
            float lw = Screen.width / dpiScale;
            float lh = Screen.height / dpiScale;

            // 卡片宽度固定，高度按文字实际高度自适应
            float cardW = lw * 0.195f;
            float innerW = cardW - 32f;
            var content = new GUIContent(_detailCache);
            float textH = _detailStyle.CalcHeight(content, innerW);
            float cardH = Mathf.Max(textH + 22f, 60f);

            var rect = new Rect(lw * 0.785f, lh * 0.20f, cardW, cardH);
            GUI.color = new Color(1f, 1f, 1f, _detailAlpha);
            if (_detailBgStyle != null) GUI.Box(rect, GUIContent.none, _detailBgStyle);

            var inner = new Rect(rect.x + 16f, rect.y + 11f, innerW, cardH - 22f);
            GUI.Label(inner, _detailCache, _detailStyle);
            GUI.color = Color.white;
        }

        private void Update()
        {
            EditorLauncher.Tick();
            ApplyScanResultIfReady();
            UpdateThemeTint();
            SyncBlurTexture();

            // 悬停详情：只有鼠标停在谱面行上才显示
            if (_hoverChart != null && _hoverChart != _lastDetailChart)
            {
                _lastDetailChart = _hoverChart;
                _detailCache = BuildDetailText(_hoverChart);
            }
            float targetAlpha = _hoverChart != null ? 1f : 0f;
            _detailAlpha = Mathf.MoveTowards(_detailAlpha, targetAlpha, Time.unscaledDeltaTime * 9f);

            // 定时 cull：布局变化（展开/重建）时 anchoredPosition 不一定变，所以要定期刷新
            _cullTimer += Time.unscaledDeltaTime;
            if (_cullTimer >= 0.25f)
            {
                _cullTimer = 0f;
                CullScroll(_treeScroll);
                CullScroll(_listScroll);
            }

            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor) return;
            try
            {
                if (Input.GetKeyDown(KeyCode.F8))
                {
                    SetVisible(!_visible);
                }

                if (_visible && _raycaster != null)
                {
                    UpdateHover();

                    if (Input.GetMouseButtonDown(0))
                        HandleClick(Input.mousePosition);

                    var scroll = Input.mouseScrollDelta.y;
                    if (Mathf.Abs(scroll) > 0.01f)
                        HandleScroll(scroll, Input.mousePosition);
                }
            }
            catch (Exception e)
            {
                Main.Log("Input 异常: " + e.Message);
            }
        }

        /// <summary>
        /// 不依赖 EventSystem，自己做射线点击。避免抢全局事件把 TUF 等 mod 的按钮弄废。
        /// </summary>
        private float _lastClickDispatch;
        private void HandleClick(Vector2 screenPos)
        {
            // 一次物理点击会被派发两次（间隔约 0.08s），这里吞掉第二次
            var now = Time.unscaledTime;
            if (now - _lastClickDispatch < 0.1f) return;
            _lastClickDispatch = now;

            var ev = new PointerEventData(null) { position = screenPos };
            var results = new List<RaycastResult>();
            _raycaster.Raycast(ev, results);

            foreach (var r in results)
            {
                var btn = r.gameObject.GetComponentInParent<Button>();
                if (btn != null && btn.interactable)
                {
                    btn.onClick.Invoke();
                    return;
                }
            }
        }

        private void HandleScroll(float delta, Vector2 screenPos)
        {
            var ev = new PointerEventData(null) { position = screenPos };
            var results = new List<RaycastResult>();
            _raycaster.Raycast(ev, results);

            foreach (var r in results)
            {
                var sr = r.gameObject.GetComponentInParent<ScrollRect>();
                if (sr != null)
                {
                    sr.verticalNormalizedPosition = Mathf.Clamp01(
                        sr.verticalNormalizedPosition + delta * 0.08f);
                    return;
                }
            }
        }

        // ---------------- 构建 ----------------

        private void BuildIfNeeded()
        {
            if (_built) return;
            _built = true;

            // 全部自绘，不依赖任何外部资源包
            _btnSprite = UiSprites.Button;
            _closeSprite = null;
            _addFolderSprite = null;
            _bgSprite = null;

            CreateCanvas();
            BuildPanel();
            _panel.SetActive(false);
        }

        private void CreateCanvas()
        {
            // 注意：不创建 EventSystem / InputModule。
            // 游戏和 TUFHelper 都有自己的 UGUI 事件系统，谁先创建谁接管全局，
            // 抢了会导致其他 mod 的按钮点不动。这里只挂自己的 Canvas。
            _canvasGo = new GameObject("ChartManagerCanvas");
            DontDestroyOnLoad(_canvasGo);

            var canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            // RectMask2D 通过 UV1 传裁剪矩形，必须保留默认通道再加 TexCoord1
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;

            var scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGo.AddComponent<GraphicRaycaster>();
            _raycaster = _canvasGo.GetComponent<GraphicRaycaster>();
        }

        private void BuildPanel()
        {
            _panel = NewRect("Panel", _canvasGo.transform);
            _panelRt = _panel.GetComponent<RectTransform>();

            // 阴影层：作为面板子物体，跟随拖动
            var shadow = NewRect("Shadow", _panel.transform);
            _shadowGo = shadow;
            var shadowRt = shadow.GetComponent<RectTransform>();
            shadowRt.anchorMin = Vector2.zero;
            shadowRt.anchorMax = Vector2.one;
            shadowRt.pivot = new Vector2(0.5f, 0.5f);
            shadowRt.offsetMin = new Vector2(-8f, -16f);
            shadowRt.offsetMax = new Vector2(8f, 4f);
            var shadowImg = shadow.AddComponent<Image>();
            shadowImg.sprite = UiSprites.Shadow;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(0f, 0f, 0f, 0.22f);
            shadowImg.raycastTarget = false;
            // 用相对比例，避免不同分辨率/DPI 下固定像素溢出屏幕
            _panelRt.anchorMin = new Vector2(0.08f, 0.08f);
            _panelRt.anchorMax = new Vector2(0.92f, 0.92f);
            _panelRt.pivot = new Vector2(0.5f, 0.5f);
            _panelRt.offsetMin = Vector2.zero;
            _panelRt.offsetMax = Vector2.zero;

            // 圆角裁剪容器 + 视频层 + 半透明玻璃层
            var clip = NewRect("Clip", _panel.transform);
            var clipRt = clip.GetComponent<RectTransform>();
            clipRt.anchorMin = Vector2.zero;
            clipRt.anchorMax = Vector2.one;
            clipRt.offsetMin = Vector2.zero;
            clipRt.offsetMax = Vector2.zero;

            var clipImg = clip.AddComponent<Image>();
            clipImg.sprite = UiSprites.Panel;
            clipImg.type = Image.Type.Sliced;
            clipImg.color = Color.white;
            var clipMask = clip.AddComponent<Mask>();
            clipMask.showMaskGraphic = false;

            // 动态视频背景
            var vgo = NewRect("VideoBg", clip.transform);
            var vrt = vgo.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            _videoImage = vgo.AddComponent<RawImage>();
            _videoImage.color = Color.white;
            _videoImage.raycastTarget = false;

            // 毛玻璃模糊层：叠在清晰视频上，只影响观感，不动视频本身
            var blurGo = NewRect("Blur", clip.transform);
            var blurRt2 = blurGo.GetComponent<RectTransform>();
            blurRt2.anchorMin = Vector2.zero;
            blurRt2.anchorMax = Vector2.one;
            blurRt2.offsetMin = Vector2.zero;
            blurRt2.offsetMax = Vector2.zero;
            _blurImage = blurGo.AddComponent<RawImage>();
            _blurImage.color = new Color(1f, 1f, 1f, 0.35f);
            _blurImage.raycastTarget = false;

            // 半透明玻璃层：视频透出来，文字保持可读
            bool hasVideo = !string.IsNullOrEmpty(Main.Settings.VideoPath)
                            && System.IO.File.Exists(Main.Settings.VideoPath);
            float glassAlpha = hasVideo ? Mathf.Clamp(Main.Settings.VideoAlpha, 0.1f, 0.95f) : 0.97f;

            var glass = NewRect("Glass", clip.transform);
            var glassRt = glass.GetComponent<RectTransform>();
            glassRt.anchorMin = Vector2.zero;
            glassRt.anchorMax = Vector2.one;
            glassRt.offsetMin = Vector2.zero;
            glassRt.offsetMax = Vector2.zero;
            var glassImg = glass.AddComponent<Image>();
            glassImg.sprite = UiSprites.Panel;
            glassImg.type = Image.Type.Sliced;
            glassImg.color = new Color(0.10f, 0.11f, 0.16f, glassAlpha);
            glassImg.raycastTarget = true;
            _glassImage = glassImg;
            _glassAlpha = glassAlpha;

            // 顶部玻璃高光
            var hl = NewRect("Highlight", clip.transform);
            var hlRt = hl.GetComponent<RectTransform>();
            hlRt.anchorMin = new Vector2(0f, 0.5f);
            hlRt.anchorMax = Vector2.one;
            hlRt.offsetMin = Vector2.zero;
            hlRt.offsetMax = Vector2.zero;
            var hlImg = hl.AddComponent<Image>();
            hlImg.sprite = UiSprites.Highlight;
            hlImg.type = Image.Type.Simple;
            hlImg.color = Color.white;
            hlImg.raycastTarget = false;

            // 标题栏
            var title = NewRect("TitleBar", _panel.transform);
            var titleRt = title.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 1);
            titleRt.anchorMax = new Vector2(1, 1);
            titleRt.pivot = new Vector2(0.5f, 1);
            titleRt.offsetMin = new Vector2(0, -48);
            titleRt.offsetMax = Vector2.zero;
            var titleImg = title.AddComponent<Image>();
            titleImg.sprite = UiSprites.Title;
            titleImg.type = Image.Type.Sliced;
            titleImg.color = Color.white;



            var titleText = NewText("Title", title.transform, "谱面管理器", 24, TextColor, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-48, 0), 0.5f);
            titleText.fontStyle = FontStyle.Bold;

            _titleStat = NewText("TitleStat", title.transform, "", 14, DimColor, TextAnchor.MiddleRight,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-56, 0), 0.5f);

            var close = NewRect("Close", title.transform);
            var closeRt = close.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1, 0.5f);
            closeRt.anchorMax = new Vector2(1, 0.5f);
            closeRt.pivot = new Vector2(1, 0.5f);
            closeRt.sizeDelta = new Vector2(34, 34);
            closeRt.anchoredPosition = new Vector2(-10, 0);
            var closeImg = close.AddComponent<Image>();
            closeImg.sprite = UiSprites.Button;
            closeImg.type = Image.Type.Sliced;
            closeImg.color = new Color(1f, 1f, 1f, 0.45f);
            var closeBtn = close.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            closeBtn.onClick.AddListener(() => SetVisible(false));
            NewText("X", close.transform, "×", 20, TextColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 0.5f);

            // 拖动
            var drag = title.AddComponent<DragHandle>();
            drag.Owner = this;

            // 工具栏
            var bar = NewRect("Toolbar", _panel.transform);
            var barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0, 1);
            barRt.anchorMax = new Vector2(1, 1);
            barRt.pivot = new Vector2(0.5f, 1);
            barRt.offsetMin = new Vector2(0, -104);
            barRt.offsetMax = new Vector2(0, -54);

            float x = 16f;
            MakeButton(bar.transform, "＋ 添加文件夹", 128, ref x, () => PickFolder());
            MakeInput(bar.transform, ref x, 300);
            MakeButton(bar.transform, "＋ 添加路径", 96, ref x, () => AddRoot(_pathInput != null ? _pathInput.text : ""));
            MakeButton(bar.transform, "↻ 刷新", 78, ref x, () => { _needRescan = true; SetStatus("正在刷新..."); });
            MakeButton(bar.transform, "✕ 清空搜索", 96, ref x, () => { _search = string.Empty; RefreshLists(); });
            MakeButton(bar.transform, "▶ 视频背景", 96, ref x, PickVideo);

            // 主体
            var body = NewRect("Body", _panel.transform);
            var bodyRt = body.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0, 0);
            bodyRt.anchorMax = new Vector2(1, 1);
            bodyRt.offsetMin = new Vector2(16, 36);
            bodyRt.offsetMax = new Vector2(-16, -112);

            // 左：目录
            var tree = NewRect("Tree", body.transform);
            var treeRt = tree.GetComponent<RectTransform>();
            treeRt.anchorMin = new Vector2(0, 0);
            treeRt.anchorMax = new Vector2(0, 1);
            treeRt.pivot = new Vector2(0, 0.5f);
            treeRt.sizeDelta = new Vector2(280, 0);
            treeRt.anchoredPosition = Vector2.zero;



            var treeScroll = NewScroll(tree.transform, out _treeContent);
            _treeScroll = treeScroll;
            var treeScrollRt = treeScroll.GetComponent<RectTransform>();
            treeScrollRt.anchorMin = new Vector2(0, 0);
            treeScrollRt.anchorMax = new Vector2(1, 1);
            treeScrollRt.offsetMin = new Vector2(4, 4);
            treeScrollRt.offsetMax = new Vector2(-4, -4);

            // 右：谱面
            var list = NewRect("List", body.transform);
            var listRt = list.GetComponent<RectTransform>();
            _listRt = listRt;
            listRt.anchorMin = new Vector2(0, 0);
            listRt.anchorMax = new Vector2(1, 1);
            listRt.offsetMin = new Vector2(300, 0);
            listRt.offsetMax = new Vector2(-420, -28);
            listRt.offsetMax = new Vector2(-420, -28);



            var listScroll = NewScroll(list.transform, out _listContent);
            _listScroll = listScroll;
            var listScrollRt = listScroll.GetComponent<RectTransform>();
            listScrollRt.anchorMin = new Vector2(0, 0);
            listScrollRt.anchorMax = new Vector2(1, 1);
            listScrollRt.offsetMin = new Vector2(4, 4);
            listScrollRt.offsetMax = new Vector2(-4, -4);

            // 右下：详情
            var detail = NewRect("Detail", body.transform);
            var detailRt = detail.GetComponent<RectTransform>();
            detailRt.anchorMin = new Vector2(0.755f, 0.03f);
            detailRt.anchorMax = new Vector2(0.995f, 0.97f);
            detailRt.pivot = new Vector2(0.5f, 0.5f);
            detailRt.offsetMin = Vector2.zero;
            detailRt.offsetMax = Vector2.zero;

            _detailRt = detailRt;

            var detailBg = detail.AddComponent<Image>();
            detailBg.sprite = UiSprites.Sunken; detailBg.type = Image.Type.Sliced; detailBg.color = Color.white;
            detailBg.raycastTarget = false;
            detail.transform.SetAsLastSibling();
            detail.SetActive(false);

            var detailTextGo = NewRect("DetailText", detail.transform);
            var detailTextRt = detailTextGo.GetComponent<RectTransform>();
            detailTextRt.anchorMin = Vector2.zero;
            detailTextRt.anchorMax = Vector2.one;
            detailTextRt.offsetMin = new Vector2(10, 8);
            detailTextRt.offsetMax = new Vector2(-10, -8);

            _detailText = detailTextGo.AddComponent<Text>();
            _detailText.font = _font;
            _detailText.fontSize = 13;
            _detailText.color = TextColor;
            _detailText.alignment = TextAnchor.UpperLeft;
            _detailText.supportRichText = false;
            _detailText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _detailText.verticalOverflow = VerticalWrapMode.Overflow;
            _detailText.lineSpacing = 1.25f;

            // 列表标题（悬浮在列表上方）
            var listTitleGo = NewRect("ListTitle", body.transform);
            var listTitleRt = listTitleGo.GetComponent<RectTransform>();
            listTitleRt.anchorMin = new Vector2(0, 1);
            listTitleRt.anchorMax = new Vector2(1, 1);
            listTitleRt.pivot = new Vector2(0.5f, 1);
            listTitleRt.offsetMin = new Vector2(300, -28);
            listTitleRt.offsetMax = new Vector2(0, 0);
            _listTitle = listTitleGo.AddComponent<Text>();
            _listTitle.font = _font;
            _listTitle.fontSize = 14;
            _listTitle.color = AccentColor;
            _listTitle.alignment = TextAnchor.MiddleLeft;

            // 状态栏
            var status = NewRect("Status", _panel.transform);
            var statusRt = status.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0, 0);
            statusRt.anchorMax = new Vector2(1, 0);
            statusRt.pivot = new Vector2(0.5f, 0);
            statusRt.offsetMin = new Vector2(16, 6);
            statusRt.offsetMax = new Vector2(-16, 32);
            _statusText = status.AddComponent<Text>();
            _statusText.font = _font;
            _statusText.fontSize = 14;
            _statusText.color = DimColor;
            _statusText.alignment = TextAnchor.MiddleLeft;

            if (_videoImage != null && !string.IsNullOrEmpty(Main.Settings.VideoPath))
            {
                _videoBg = _canvasGo.GetComponent<VideoBackground>();
                if (_videoBg == null) _videoBg = _canvasGo.AddComponent<VideoBackground>();
                _videoBg.Setup(Main.Settings.VideoPath, _videoImage);
                _videoBg.OnAverageColor = avg =>
                {
                    _targetTint = ComputeGlassColor(avg);
                    _targetAccent = ComputeAccentColor(avg);
                };
            }
        }

        /// <summary>
        /// 从视频平均色推导主题强调色：灰调推白，彩调提亮保饱和。
        /// </summary>
        private static Color ComputeAccentColor(Color avg)
        {
            float max = Mathf.Max(avg.r, Mathf.Max(avg.g, avg.b));
            float min = Mathf.Min(avg.r, Mathf.Min(avg.g, avg.b));
            float sat = max - min;

            Color c = sat < 0.12f
                ? Color.Lerp(avg, Color.white, 0.55f)
                : Color.Lerp(avg, Color.white, 0.30f);

            float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            if (lum < 0.45f && lum > 0.001f) c *= 0.45f / lum;

            c.a = 1f;
            return c;
        }

        /// <summary>
        /// 用视频平均色算玻璃色：压暗保证文字对比，再往深色里混一点。
        /// </summary>
        private static Color ComputeGlassColor(Color avg)
        {
            float lum = 0.299f * avg.r + 0.587f * avg.g + 0.114f * avg.b;
            Color tint = avg;
            if (lum > 0.35f && lum > 0.001f)
                tint *= 0.35f / lum;

            var dark = new Color(0.06f, 0.07f, 0.11f, 1f);
            return Color.Lerp(tint, dark, 0.45f);
        }

        // ---------------- UI 辅助 ----------------

        private GameObject NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private Text NewText(string name, Transform parent, string content, int size, Color color,
            TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float pivotY)
        {
            var go = NewRect(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.color = color;
            t.text = content;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private void MakeButton(Transform parent, string label, float width, ref float x, Action onClick)
        {
            var go = NewRect("Btn_" + label, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = new Vector2(width, 30);
            rt.anchoredPosition = new Vector2(x, 0);
            x += width + 8;

            var img = go.AddComponent<Image>();
            img.sprite = UiSprites.Button;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var tag = go.AddComponent<ButtonTag>();
            tag.Img = img;
            tag.Normal = UiSprites.Button;
            tag.Hover = UiSprites.ButtonHover;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());

            var t = NewText("Label", go.transform, label, 14, TextColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 0.5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void MakeInput(Transform parent, ref float x, float width)
        {
            var go = NewRect("PathInput", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = new Vector2(width, 30);
            rt.anchoredPosition = new Vector2(x, 0);
            x += width + 8;

            var bg = go.AddComponent<Image>();
            bg.sprite = UiSprites.Input; bg.type = Image.Type.Sliced; bg.color = Color.white;

            var textGo = NewRect("Text", go.transform);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(8, 4);
            textRt.offsetMax = new Vector2(-8, -4);
            var text = textGo.AddComponent<Text>();
            text.font = _font;
            text.fontSize = 13;
            text.color = TextColor;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;

            var input = go.AddComponent<InputField>();
            input.textComponent = text;
            input.targetGraphic = bg;
            _pathInput = input;
        }

        private ScrollRect NewScroll(Transform parent, out RectTransform content)
        {
            var go = NewRect("Scroll", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var scroll = go.AddComponent<ScrollRect>();

            var viewport = NewRect("Viewport", go.transform);
            var vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            // 用 Mask（stencil）裁剪：遮罩 Image 用 Sunken，alpha 足够才能写入 stencil
            var vpImg = viewport.AddComponent<Image>();
            vpImg.sprite = UiSprites.Sunken;
            vpImg.type = Image.Type.Sliced;
            vpImg.color = Color.white;
            vpImg.raycastTarget = false;
            var vpMask = viewport.AddComponent<Mask>();
            vpMask.showMaskGraphic = true;

            var contentGo = NewRect("Content", viewport.transform);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = new Vector2(0, 0);
            content.offsetMax = new Vector2(0, 0);

            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.childForceExpandHeight = false;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.spacing = 2;
            vlg.padding = new RectOffset(4, 4, 4, 4);

            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // viewport 占满，滚动条浮在右侧（不再挤压内容）

            // 自定义滚动条
            var sbGo = NewRect("Scrollbar", go.transform);
            var sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.sizeDelta = new Vector2(10f, 0f);
            sbRt.anchoredPosition = Vector2.zero;

            var sbBg = sbGo.AddComponent<Image>();
            sbBg.sprite = UiSprites.ScrollTrack;
            sbBg.type = Image.Type.Sliced;
            sbBg.color = Color.white;
            sbBg.raycastTarget = false;

            var sb = sbGo.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;

            var area = NewRect("SlidingArea", sbGo.transform);
            var areaRt = area.GetComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = Vector2.zero;
            areaRt.offsetMax = Vector2.zero;

            var handle = NewRect("Handle", area.transform);
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(8f, 40f);
            var handleImg = handle.AddComponent<Image>();
            handleImg.sprite = UiSprites.ScrollThumb;
            handleImg.type = Image.Type.Sliced;
            handleImg.color = Color.white;

            sb.handleRect = handleRt;
            sb.targetGraphic = handleImg;

            scroll.viewport = vpRt;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 40;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            return scroll;
        }

        private Button MakeRowButton(Transform parent, string label, Action onClick, Sprite bg)
        {
            var go = NewRect("Row", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 28);

            var img = go.AddComponent<Image>();
            img.sprite = bg;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var tag = go.AddComponent<ButtonTag>();
            tag.Img = img;
            tag.Normal = bg;
            tag.Hover = UiSprites.RowSel;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());

            var t = NewText("Label", go.transform, TruncateToWidth(label, 274f, 14), 14, TextColor, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0), 0.5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 30;
            le.preferredHeight = 30;

            return btn;
        }

        // ---------------- 显隐 ----------------

        public void SetVisible(bool visible)
        {
            try
            {
                BuildIfNeeded();
                _visible = visible;
                if (_panel == null) return;

                if (_animRoutine != null)
                {
                    StopCoroutine(_animRoutine);
                    _animRoutine = null;
                }

                if (_videoBg != null) _videoBg.SetPlaying(visible);

                if (visible)
                {
                    _panel.SetActive(true);
                    if (_panelGroup != null) _panelGroup.alpha = 0f;
                    _needRescan = true;
                    RefreshAll();
                    _animRoutine = StartCoroutine(AnimPanel(true));
                }
                else
                {
                    _animRoutine = StartCoroutine(AnimPanel(false));
                }
            }
            catch (Exception e)
            {
                Main.Log("SetVisible failed: " + e);
            }
        }

        private CanvasGroup _panelGroup;
        private Coroutine _animRoutine;
        private GameObject _shadowGo;

        private System.Collections.IEnumerator AnimPanel(bool show)
        {
            if (_panelGroup == null) _panelGroup = _panel.GetComponent<CanvasGroup>();
            if (_panelGroup == null) _panelGroup = _panel.AddComponent<CanvasGroup>();

            const float dur = 0.14f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float v = show ? k : 1f - k;
                _panelGroup.alpha = v;
                _panelRt.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, v);
                yield return null;
            }

            _panelGroup.alpha = show ? 1f : 0f;
            _panelRt.localScale = Vector3.one;
            if (!show)
            {
                _panel.SetActive(false);
            }
            _animRoutine = null;
        }

        public void ShowFromMenu()
        {
            SetVisible(true);
        }

        private void OnGUI()
        {
            DrawDetailIMGUI();

            // 入口按钮：只在关卡选择场景
            if (_visible) return;
            if (!LevelSelectHook.InLevelSelect) return;
            if (Main.Settings == null || !Main.Settings.ShowEntryButton) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "scnLevelSelect") return;

            var r = new Rect(Screen.width - 156f, Screen.height - 50f, 142f, 36f);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.92f);
            if (GUI.Button(r, "谱面管理  F8"))
                SetVisible(true);
            GUI.color = old;
        }

        // ---------------- 数据刷新 ----------------

        private void RefreshAll()
        {
            if (_needRescan)
            {
                _needRescan = false;
                Rescan();
            }
            RebuildTree();
            if (_selected != null) RebuildList();
            RefreshDetail();
        }

        private void RefreshLists()
        {
            if (_selected != null) RebuildList();
        }

        private void Rescan()
        {
            if (Main.Settings.Roots.Count == 0)
            {
                _tree = new DirNode { Name = "全部", FullPath = "" };
                SetStatus("还没有添加谱面文件夹");
                RebuildTree();
                return;
            }

            if (_scanRunning) return;
            _scanRunning = true;
            SetStatus("扫描中...");

            var roots = new List<string>(Main.Settings.Roots);
            var sw = System.Diagnostics.Stopwatch.StartNew();

            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    int total, errors;
                    var tree = ChartScanner.Scan(roots, null, out total, out errors);
                    _scanTotal = total;
                    _scanErrors = errors;
                    _scanResult = tree;
                }
                catch (Exception e)
                {
                    _scanError = e.Message;
                }
                finally
                {
                    _scanMs = sw.ElapsedMilliseconds;
                    _scanRunning = false;
                }
            });
        }

        private DirNode _scanResult;
        private volatile bool _scanRunning;
        private volatile int _scanTotal;
        private volatile int _scanErrors;
        
        private long _scanMs;
        private volatile string _scanError;

        private void ApplyScanResultIfReady()
        {
            if (_scanError != null)
            {
                var err = _scanError;
                _scanError = null;
                SetStatus("扫描失败: " + err);
                return;
            }

            var tree = _scanResult;
            if (tree == null) return;
            _scanResult = null;

            _tree = tree;
            SetStatus("扫描完成 " + _scanTotal + " 个谱面 / " + _scanErrors + " 个问题 / " + _scanMs + " ms");
            RebuildTree();

        }

        private void RebuildTree()
        {
            if (_treeContent == null) return;
            ClearChildren(_treeContent);

            if (_tree == null) return;

            foreach (var d in _tree.Dirs)
                AddTreeNode(d, 0);

            if (_titleStat != null && _tree != null)
            {
                int total = 0;
                foreach (var d in _tree.Dirs) total += d.TotalChartCount;
                _titleStat.text = total + " 个谱面    " + _tree.Dirs.Count + " 个根目录";
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_treeContent);
        }

        private void AddTreeNode(DirNode node, int depth)
        {
            bool expanded = _expanded.Contains(node.FullPath);
            bool hasChild = node.Dirs.Count > 0;
            string indent = new string(' ', depth * 2);
            string arrow = hasChild ? (expanded ? "▾ " : "▸ ") : "· ";
            var label = indent + arrow + node.Name + "  (" + node.TotalChartCount + ")";

            var captured = node;
            MakeRowButton(_treeContent, label, () =>
            {
                _selected = captured;
                _selectedChart = null;

                if (hasChild)
                {
                    if (!_expanded.Add(captured.FullPath)) _expanded.Remove(captured.FullPath);
                    RebuildTree();
                }

                RebuildList();
                RefreshDetail();
            }, _selected == node ? UiSprites.RowSel : UiSprites.Row);

            if (expanded)
                foreach (var d in node.Dirs)
                    AddTreeNode(d, depth + 1);
        }

        private void RebuildList()
        {
            if (_listContent == null) return;
            _listGen++;
            if (_listRoutine != null)
            {
                StopCoroutine(_listRoutine);
                _listRoutine = null;
            }
            _listRoutine = StartCoroutine(RebuildListRoutine(_listGen));
        }

        private System.Collections.IEnumerator RebuildListRoutine(int gen)
        {
            ClearChildren(_listContent);
            _rowTags.Clear();

            if (_selected == null)
            {
                MakeEmptyHint("左边选一个文件夹，这里显示它的谱面");
                _listRoutine = null;
                yield break;
            }

            var charts = FilterCharts(_selected);
            if (_listTitle != null)
                _listTitle.text = TruncateToWidth(_selected.FullPath, 560f, 14) + "    " + charts.Count + " 个谱面";

            if (charts.Count == 0)
            {
                MakeEmptyHint("这个文件夹本身没有 .adofai，展开左侧子目录看看");
                _listRoutine = null;
                yield break;
            }

            MakeHeaderRow(_listContent);

            // 同名谱面用所在文件夹区分，避免列表里看起来一模一样
            var nameCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var ch in charts)
            {
                var key = ch.DisplayTitle;
                int n;
                nameCount[key] = nameCount.TryGetValue(key, out n) ? n + 1 : 1;
            }
            var usedDisplay = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            // 分帧创建，避免一次生成几百行卡住主线程
            for (int i = 0; i < charts.Count; i++)
            {
                if (gen != _listGen) yield break;

                var rawTitle = charts[i].DisplayTitle;
                var title = rawTitle;
                if (title.Length > 14) title = title.Substring(0, 14) + "…";

                if (nameCount[rawTitle] > 1 || rawTitle.Length > 14)
                {
                    try
                    {
                        var fname = Path.GetFileNameWithoutExtension(charts[i].FileName);
                        if (!string.IsNullOrEmpty(fname))
                            title = title + " · " + fname;
                    }
                    catch { }
                }

                // 兜底：显示串仍重复就加序号
                int usedN;
                if (usedDisplay.TryGetValue(title, out usedN))
                {
                    usedDisplay[title] = usedN + 1;
                    title = title + " (" + (usedN + 1) + ")";
                }
                else
                {
                    usedDisplay[title] = 1;
                }

                MakeListRow(charts[i], i, title);
                if ((i & 31) == 31) yield return null;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_listContent);
            _listRoutine = null;
        }

        private void MakeEmptyHint(string text)
        {
            var go = NewRect("EmptyHint", _listContent);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 120;
            le.preferredHeight = 120;

            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = 16;
            t.color = DimColor;
            t.text = text;
            t.supportRichText = false;
            t.alignment = TextAnchor.MiddleCenter;
        }

        private void MakeHeaderRow(Transform parent)
        {
            var go = NewRect("Header", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 28);

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 30;
            le.preferredHeight = 30;

            var bg = go.AddComponent<Image>();
            bg.sprite = UiSprites.HeaderBg;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            var hg = go.AddComponent<HorizontalLayoutGroup>();
            hg.childForceExpandHeight = false;
            hg.childControlHeight = true;
            hg.childControlWidth = true;
            hg.spacing = 4;
            hg.padding = new RectOffset(8, 12, 0, 0);

            AddCell(go.transform, "曲名", 200, new Color32(148, 156, 182, 255), 12, 3.2f);
            AddCell(go.transform, "作者", 90, new Color32(148, 156, 182, 255), 12, 1.4f);
            AddCell(go.transform, "谱师", 90, new Color32(148, 156, 182, 255), 12, 1.4f);
            AddCell(go.transform, "难度", 50, new Color32(148, 156, 182, 255), 12, 0.6f);
            AddCell(go.transform, "BPM", 70, new Color32(148, 156, 182, 255), 12, 0.7f);
            AddCell(go.transform, "大小", 80, new Color32(148, 156, 182, 255), 12, 0.7f);
            AddCell(go.transform, "音频", 40, new Color32(148, 156, 182, 255), 12, 0.4f);
            AddCell(go.transform, "操作", 70, new Color32(148, 156, 182, 255), 12, 0.7f);
        }

        private void AddCell(Transform parent, string text, float width, Color color, int size, float flexible = 0f)
        {
            var go = NewRect("Cell", parent);
            var le = go.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = flexible;
            le.minHeight = 26;
            le.preferredHeight = 26;

            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.color = color;
            var shown = TruncateToWidth(text, width, size);
            t.text = shown;
            t.supportRichText = false;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>按像素宽度粗估截断，超出加省略号，避免长名字挤进下一列。</summary>
        private static string TruncateToWidth(string s, float pixelWidth, int fontSize)
        {
            if (string.IsNullOrEmpty(s)) return s;

            float limit = pixelWidth - 8f;
            float w = 0f;
            int i = 0;
            for (; i < s.Length; i++)
            {
                char ch = s[i];
                float cw = ch > 127 ? fontSize : fontSize * 0.55f;
                if (w + cw > limit) break;
                w += cw;
            }

            if (i >= s.Length) return s;
            if (i <= 1) return s.Substring(0, 1) + "…";
            return s.Substring(0, i - 1) + "…";
        }

        private GameObject MakeListRow(ChartEntry captured, int index, string displayTitle)
        {
            var go = NewRect("Row", _listContent);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 30;
            le.preferredHeight = 30;

            var normalSprite = captured == _selectedChart
                ? UiSprites.RowSel
                : (index % 2 == 0 ? UiSprites.Row : UiSprites.RowAlt);

            var img = go.AddComponent<Image>();
            img.sprite = normalSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            // 选中行左侧强调条（绝对定位，不参与布局）
            var bar = NewRect("SelBar", go.transform);
            var barLe = bar.AddComponent<LayoutElement>();
            barLe.ignoreLayout = true;
            var barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0.18f);
            barRt.anchorMax = new Vector2(0f, 0.82f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.sizeDelta = new Vector2(3f, 0f);
            barRt.anchoredPosition = new Vector2(5f, 0f);
            var barImg = bar.AddComponent<Image>();
            barImg.sprite = UiSprites.Accent;
            barImg.color = Color.white;
            barImg.raycastTarget = false;
            bar.SetActive(false);

            var tag = go.AddComponent<ButtonTag>();
            tag.Img = img;
            tag.Normal = normalSprite;
            tag.Base = normalSprite;
            tag.Hover = UiSprites.RowSel;
            tag.Entry = captured;
            tag.SelBar = bar;
            _rowTags.Add(tag);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                _selectedChart = captured;
                RefreshRowSelection();
                RefreshDetail();
            });

            var hg = go.AddComponent<HorizontalLayoutGroup>();
            hg.childForceExpandHeight = false;
            hg.childControlHeight = true;
            hg.childControlWidth = true;
            hg.spacing = 4;
            hg.padding = new RectOffset(8, 12, 0, 0);

            var titleColor = string.IsNullOrEmpty(captured.ParseError) ? TextColor : ErrorColor;
            if (!string.IsNullOrEmpty(captured.TitleColorHex))
            {
                Color custom;
                if (ColorUtility.TryParseHtmlString("#" + captured.TitleColorHex, out custom))
                    titleColor = Color.Lerp(custom, Color.white, 0.35f); // 提亮，保证深色底上可读
            }
            AddCell(go.transform, displayTitle, 200, titleColor, 15, 3.2f);
            AddCell(go.transform, captured.Artist, 90, TextColor, 14, 1.4f);
            AddCell(go.transform, captured.Author, 90, TextColor, 14, 1.4f);
            AddCell(go.transform, captured.Difficulty.ToString(), 50, TextColor, 14, 0.6f);
            AddCell(go.transform, captured.Bpm.ToString("0.##"), 70, TextColor, 14, 0.7f);
            AddCell(go.transform, ChartScanner.FormatSize(captured.FileSize), 80, TextColor, 14, 0.7f);
            AddCell(go.transform, captured.AudioExists ? "✔" : "✘", 40,
                captured.AudioExists ? SuccessColor : ErrorColor, 13);

            // 编辑器中打开按钮
            // 操作列：固定宽度容器，按钮在容器内水平垂直居中
            var opCell = NewRect("OpCell", go.transform);
            var opLe = opCell.AddComponent<LayoutElement>();
            opLe.minWidth = 84f;
            opLe.preferredWidth = 84f;
            opLe.flexibleWidth = 0.7f;
            opLe.minHeight = 30f;
            opLe.preferredHeight = 30f;

            var openGo = NewRect("Open", opCell.transform);
            var openRt = openGo.GetComponent<RectTransform>();
            openRt.anchorMin = new Vector2(0.5f, 0.5f);
            openRt.anchorMax = new Vector2(0.5f, 0.5f);
            openRt.pivot = new Vector2(0.5f, 0.5f);
            openRt.sizeDelta = new Vector2(70f, 24f);
            openRt.anchoredPosition = Vector2.zero;

            var openImg = openGo.AddComponent<Image>();
            openImg.sprite = UiSprites.OpenButton;
            openImg.type = Image.Type.Sliced;
            openImg.color = _currentAccent;

            var openBtn = openGo.AddComponent<Button>();
            openBtn.targetGraphic = openImg;

            var openCapture = captured;
            openBtn.onClick.AddListener(() =>
            {
                SetVisible(false);
                if (!EditorLauncher.Open(openCapture.FilePath))
                    SetStatus("打开编辑器失败: " + openCapture.FileName);
            });

            var openTag = openGo.AddComponent<ButtonTag>();
            openTag.Img = openImg;
            openTag.Normal = UiSprites.OpenButton;
            openTag.Hover = UiSprites.OpenButtonHover;

            var openText = NewText("Label", openGo.transform, "打开", 12, new Color32(215, 228, 255, 255), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 0.5f);
            openText.horizontalOverflow = HorizontalWrapMode.Overflow;

            return go;
        }

        private void RefreshDetail()
        {
            if (_detailText == null) return;

            var c = _selectedChart;
            if (c == null)
            {
                _detailText.color = DimColor;
                _detailText.text = "点上面一行看谱面详情";
                _detailCache = "";
                return;
            }

            _detailText.color = TextColor;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("文件　" + c.FilePath);
            sb.AppendLine("曲名　" + c.DisplayTitle);
            sb.AppendLine("作者　" + (string.IsNullOrEmpty(c.Artist) ? "(未指定)" : c.Artist));
            sb.AppendLine("谱师　" + (string.IsNullOrEmpty(c.Author) ? "(未指定)" : c.Author));
            sb.AppendLine("难度　" + c.Difficulty + "　　BPM　" + c.Bpm.ToString("0.##"));
            sb.AppendLine("音频　" + (string.IsNullOrEmpty(c.SongFilename) ? "(未指定)" : c.SongFilename) +
                          (c.AudioExists ? "  ✔" : "  ✘ 缺失"));
            sb.AppendLine("标签　" + (string.IsNullOrEmpty(c.Tags) ? "(无)" : c.Tags));
            sb.AppendLine("大小　" + ChartScanner.FormatSize(c.FileSize));
            sb.AppendLine("修改　" + c.Modified.ToString("yyyy-MM-dd HH:mm"));
            if (!string.IsNullOrEmpty(c.ParseError)) sb.AppendLine("问题　" + c.ParseError);
            _detailCache = sb.ToString();
            _detailText.text = _detailCache;
        }


        private void RefreshRowSelection()
        {
            foreach (var tag in _rowTags)
            {
                if (tag == null) continue;
                bool sel = tag.Entry == _selectedChart;
                tag.Normal = sel ? UiSprites.RowSel : tag.Base;
                tag.Img.sprite = tag.Normal;
                tag.Img.color = sel ? _currentAccent : Color.white;
                if (tag.SelBar != null) tag.SelBar.SetActive(sel);
            }
        }

        private bool IsDoubleClick(string path)
        {
            var now = Time.unscaledTime;
            float dt = now - _lastClickTime;

            bool dbl = !string.IsNullOrEmpty(_lastClickPath)
                       && string.Equals(_lastClickPath, path, StringComparison.OrdinalIgnoreCase)
                       && dt < 0.4f;

            if (dbl) Main.Log("double click -> open editor: " + path);

            _lastClickPath = path;
            _lastClickTime = now;
            return dbl;
        }

        private void LayoutDetailRightUnused()
        {
            if (_detailRt == null) return;
            var parent = _detailRt.parent as RectTransform;
            if (parent == null) return;

            float w = parent.rect.width;
            if (w <= 0f) return;

            float target = Mathf.Max(0f, w - 264f - 8f);
            if (Mathf.Abs(_detailRt.anchoredPosition.x - target) > 0.5f)
                _detailRt.anchoredPosition = new Vector2(target, 0f);

            if (_detailLog++ < 3)
            {
                var dc = new Vector3[4];
                _detailRt.GetWorldCorners(dc);
                Main.Log("LayoutDetail parentW=" + w + " target=" + target + " detailW=" + dc[0] + "-" + dc[2]);
                if (_listRt != null)
                {
                    var lc = new Vector3[4];
                    _listRt.GetWorldCorners(lc);
                    Main.Log("List world=" + lc[0] + "-" + lc[2] + " size=" + _listRt.rect.size);
                }
            }
        }

        /// <summary>
        /// 按局部坐标把视口外的行透明掉，替代不生效的 Mask 裁剪。
        /// content 是 top-pivot，行 y 向下递减；anchoredPosition.y 就是滚动量。
        /// </summary>
        private static void CullScroll(ScrollRect scroll)
        {
            if (scroll == null || scroll.viewport == null || scroll.content == null) return;

            var content = scroll.content;
            float vpHeight = scroll.viewport.rect.height;
            if (vpHeight <= 1f) return;

            float scrollY = content.anchoredPosition.y;

            for (int i = 0; i < content.childCount; i++)
            {
                var child = content.GetChild(i) as RectTransform;
                if (child == null) continue;

                float childTop = -child.anchoredPosition.y;
                float childBottom = childTop + child.rect.height;

                bool visible = childBottom > scrollY - 4f && childTop < scrollY + vpHeight + 4f;

                var cg = child.GetComponent<CanvasGroup>();
                if (cg == null) cg = child.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = visible ? 1f : 0f;
            }
        }

        private static Texture2D MakeRoundedTex(int size, int radius, Color color)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;

            var px = new Color[size * size];
            int edge = size - radius - 1;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = 1f;
                    float dx = 0f, dy = 0f;
                    bool corner = false;

                    if (x < radius && y < radius) { dx = radius - x; dy = radius - y; corner = true; }
                    else if (x > edge && y < radius) { dx = x - edge; dy = radius - y; corner = true; }
                    else if (x < radius && y > edge) { dx = radius - x; dy = y - edge; corner = true; }
                    else if (x > edge && y > edge) { dx = x - edge; dy = y - edge; corner = true; }

                    if (corner)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        a = Mathf.Clamp01(radius - d + 0.5f);
                    }

                    px[y * size + x] = new Color(color.r, color.g, color.b, color.a * a);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static string BuildDetailText(ChartEntry c)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("文件　" + c.FilePath);
            sb.AppendLine("曲名　" + c.DisplayTitle);
            sb.AppendLine("作者　" + (string.IsNullOrEmpty(c.Artist) ? "(未指定)" : c.Artist));
            sb.AppendLine("谱师　" + (string.IsNullOrEmpty(c.Author) ? "(未指定)" : c.Author));
            sb.AppendLine("难度　" + c.Difficulty + "　　BPM　" + c.Bpm.ToString("0.##"));
            sb.AppendLine("音频　" + (string.IsNullOrEmpty(c.SongFilename) ? "(未指定)" : c.SongFilename) +
                          (c.AudioExists ? "  ✔" : "  ✘ 缺失"));
            sb.AppendLine("标签　" + (string.IsNullOrEmpty(c.Tags) ? "(无)" : c.Tags));
            sb.AppendLine("大小　" + ChartScanner.FormatSize(c.FileSize));
            sb.AppendLine("修改　" + c.Modified.ToString("yyyy-MM-dd HH:mm"));
            if (!string.IsNullOrEmpty(c.ParseError)) sb.AppendLine("问题　" + c.ParseError);
            return sb.ToString();
        }

        private void SyncBlurTexture()
        {
            if (_blurImage == null || _videoBg == null) return;
            if (_blurImage.texture != null) return;

            var blur = _videoBg.BlurTexture;
            if (blur == null) return;

            _blurImage.texture = blur;
            if (_videoImage != null) _blurImage.uvRect = _videoImage.uvRect;
        }

        private void UpdateThemeTint()
        {
            if (_glassImage == null) return;
            _currentTint = Color.Lerp(_currentTint, _targetTint, Time.unscaledDeltaTime * 1.6f);
            _glassImage.color = new Color(_currentTint.r, _currentTint.g, _currentTint.b, _glassAlpha);

            _currentAccent = Color.Lerp(_currentAccent, _targetAccent, Time.unscaledDeltaTime * 1.6f);
            if (_accentBarImg != null) _accentBarImg.color = _currentAccent;
        }

        private void UpdateHover()
        {
            if (!_visible || _raycaster == null) return;
            var pos = Input.mousePosition;
            if (pos == _lastMousePos) return;
            _lastMousePos = pos;

            var ev = new PointerEventData(null) { position = pos };
            var results = new List<RaycastResult>();
            _raycaster.Raycast(ev, results);

            Button hit = null;
            foreach (var r in results)
            {
                var b = r.gameObject.GetComponentInParent<Button>();
                if (b != null)
                {
                    hit = b;
                    break;
                }
            }

            if (hit == _hoveredButton) return;

            RestoreHover();
            _hoveredButton = hit;
            _hoverChart = null;
            if (hit != null)
            {
                var tag = hit.GetComponent<ButtonTag>();
                if (tag != null)
                {
                    if (tag.Hover != null)
                    {
                        tag.Img.sprite = tag.Hover;
                        tag.Img.type = Image.Type.Sliced;
                    }
                    _hoverChart = tag.Entry;
                }
            }
        }

        private void RestoreHover()
        {
            if (_hoveredButton == null) return;
            var tag = _hoveredButton.GetComponent<ButtonTag>();
            if (tag != null && tag.Normal != null)
            {
                tag.Img.sprite = tag.Normal;
                tag.Img.type = Image.Type.Sliced;
            }
            _hoveredButton = null;
        }

        /// <summary>按钮记住正常/悬停两张图，供手动 hover 切换。</summary>
        internal sealed class ButtonTag : MonoBehaviour
        {
            public Image Img;
            public Sprite Normal;
            public Sprite Hover;
            public Sprite Base;
            public ChartEntry Entry;
            public GameObject SelBar;
        }

        private Button _hoveredButton;
        private Vector3 _lastMousePos;

        private List<ChartEntry> FilterCharts(DirNode node)
        {
            IEnumerable<ChartEntry> src = node.Charts;
            if (Main.Settings.ShowOnlyWithAudio) src = src.Where(c => c.AudioExists);
            if (!string.IsNullOrEmpty(_search))
            {
                var q = _search.ToLowerInvariant();
                src = src.Where(c => c.SearchKey.Contains(q));
            }
            var list = src.ToList();
            list.Sort((a, b) => ChartScanner.CompareChart(a, b, Main.Settings.SortMode));
            return list;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                DestroyImmediate(t.GetChild(i).gameObject);
        }

        private void SetStatus(string s)
        {
            if (_statusText != null) _statusText.text = s;
        }

        // ---------------- 操作 ----------------

        private void PickVideo()
        {
            var path = Win32Dialog.PickFile(
                "选择动态背景视频",
                "视频文件\0*.mp4;*.webm;*.mov;*.avi\0所有文件\0*.*\0\0");

            if (string.IsNullOrEmpty(path)) return;

            Main.Settings.VideoPath = path;
            Main.SaveSettings();
            ReloadVideo();
        }

        private void ReloadVideo()
        {
            if (_videoBg != null)
            {
                Destroy(_videoBg);
                _videoBg = null;
            }
            if (_videoImage != null)
            {
                _videoImage.texture = null;
            }
            if (_videoImage == null) return;

            _videoBg = _canvasGo.AddComponent<VideoBackground>();
            _videoBg.Setup(Main.Settings.VideoPath, _videoImage);
            SetStatus("视频背景已设置，重新打开面板生效");
        }

        private void PickFolder()
        {
            // Unity 的 Mono 运行时没有 System.Windows.Forms，文件夹选择改用输入框
            SetStatus("把文件夹路径粘贴到输入框，点「添加路径」");
        }

        private void AddRoot(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            path = path.Trim().Trim('"');
            if (!Directory.Exists(path)) { SetStatus("目录不存在: " + path); return; }
            if (Main.Settings.Roots.Any(r => string.Equals(r, path, StringComparison.OrdinalIgnoreCase)))
            { SetStatus("已在列表中: " + path); return; }

            Main.Settings.Roots.Add(path);
            Main.SaveSettings();
            if (_pathInput != null) _pathInput.text = string.Empty;
            _needRescan = true;
            RefreshAll();
            SetStatus("已添加: " + path);
        }

        // ---------------- 拖动 ----------------

        private void BeginDrag(PointerEventData e)
        {
            _dragging = true;
            _dragOffset = e.position - (Vector2)_panelRt.anchoredPosition;
        }

        private void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _panelRt.anchoredPosition = e.position - _dragOffset;
        }

        private void EndDrag(PointerEventData e)
        {
            _dragging = false;
        }

        // ---------------- 内部组件 ----------------

        private sealed class DragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public ChartUi Owner;
            public void OnBeginDrag(PointerEventData e) { if (Owner != null) Owner.BeginDrag(e); }
            public void OnDrag(PointerEventData e) { if (Owner != null) Owner.OnDrag(e); }
            public void OnEndDrag(PointerEventData e) { if (Owner != null) Owner.EndDrag(e); }
        }
    }
}
