# ChartShelf

> A Dance of Fire and Ice 的谱面库管理器 · A chart library manager for ADOFAI

[中文](#中文) · [English](#english)

---

## 中文

ChartShelf 是给《A Dance of Fire and Ice》做的谱面管理器。它不替换游戏原本的选关界面，而是在旁边挂一个可以随时唤出的面板。

### 特性

- **多目录扫描** — 可以添加任意多个根目录，按文件夹树浏览
- **树形导航** — 左侧目录树，展开/折叠，显示每个目录的谱面数量
- **列表视图** — 曲名、作者、谱师、难度、BPM、大小、音频状态
- **同名区分** — 同名谱面自动附加文件名或序号
- **悬停详情** — 鼠标停在行上，弹出谱面完整信息（圆角卡片 + 淡入淡出）
- **一键进编辑器** — 「打开」按钮直接加载到关卡编辑器
- **视频背景** — 支持 mp4，自动提取均色做主题色调
- **玻璃拟态 UI** — 毛玻璃面板、圆角、自定义滚动条

### 安装

1. 安装 UnityModManager（0.33+）
2. 把 `ChartShelf` 文件夹放进 `Mods\`
3. 启动游戏

### 使用

- 按 `F8` 呼出/隐藏面板
- 或点关卡选择界面右下角的「谱面管理 F8」

### 配置

`Mods\ChartShelf\settings.json`：

| 字段 | 说明 |
|---|---|
| `Roots` | 谱面根目录列表 |
| `SortMode` | 排序方式 |
| `ShowOnlyWithAudio` | 只显示有音频的谱面 |
| `StartVisible` | 启动时自动打开面板 |
| `VideoPath` | 视频背景路径 |
| `VideoAlpha` | 面板玻璃不透明度 |

### 构建

```powershell
.\build.ps1
```

依赖：.NET SDK 8+、游戏目录（默认 Steam 路径，可用 `-GameDir` 覆盖）。

### 已知限制

- 滚动裁剪依赖 stencil Mask，部分 Canvas 配置下需要 `showMaskGraphic = true`
- 详情卡片用 IMGUI 绘制（UGUI 定位在这个 Canvas 下不稳定）

### License

MIT

---

## English

ChartShelf is a chart library manager for *A Dance of Fire and Ice*. It doesn't replace the game's level select screen — it adds a panel you can summon at any time.

### Features

- **Multi-root scanning** — add any number of folders, browse as a tree
- **Tree navigation** — expand/collapse, chart counts per folder
- **List view** — title, artist, charter, difficulty, BPM, size, audio status
- **Duplicate handling** — same-name charts get a filename or index suffix
- **Hover details** — rounded card with full chart info, fade in/out
- **Open in editor** — one click loads the chart into the level editor
- **Video background** — mp4 with auto-extracted average color for theming
- **Glassmorphism UI** — frosted panel, rounded corners, custom scrollbar

### Install

1. Install UnityModManager (0.33+)
2. Drop the `ChartShelf` folder into `Mods\`
3. Launch the game

### Usage

- Press `F8` to toggle the panel
- Or click "谱面管理 F8" at the bottom-right of the level select screen

### Configuration

`Mods\ChartShelf\settings.json`:

| Field | Description |
|---|---|
| `Roots` | chart root folders |
| `SortMode` | sort order |
| `ShowOnlyWithAudio` | hide charts without audio |
| `StartVisible` | open panel on launch |
| `VideoPath` | video background path |
| `VideoAlpha` | glass opacity |

### Build

```powershell
.\build.ps1
```

Requires .NET SDK 8+ and the game directory (defaults to Steam path, override with `-GameDir`).

### Known limitations

- Scroll clipping relies on stencil Mask; `showMaskGraphic = true` may be required in some Canvas setups
- Detail card is drawn via IMGUI (UGUI positioning isn't stable in this Canvas)

### License

MIT