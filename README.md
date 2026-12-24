# VogueControl

零依赖的 WinForms 3D 数据可视化控件库：目标框架 `net472`，使用自研 GDI+ 软件 3D 渲染器（Z 缓冲光栅化），不依赖 DirectX、OpenGL、SkiaSharp 或任何第三方包。

![曲面图](docs/images/chart-surface.png)

## 特性

- **真 3D 渲染**：透视投影、近平面裁剪、背面剔除、逐像素 Z 测试、Gouraud 光照、深度雾、透明排序。
- **`VogueChart3D`**：曲面 / 折线 / 柱状 / 散点四种模式，自动量程与自动取景，坐标轴、网格、图例、悬停提示。
- **`VoguePie3D`**：饼图 / 环形图，悬停外扩动画、切片标签、射线拾取、高亮提示框。
- **`VogueHeatmap3D`**：平铺 3D 热图，适合频谱图 / 时频瀑布 / 相关性矩阵，内置色带（黑金 / Viridis / Inferno / Ice）、色条、单元格悬停读数与超量抽稀。
- **黑金主题**：`VogueTheme` 集中管理背景、网格、文本、强调色与系列调色板，可在设计器中整体替换。
- **自适应超采样**：内部缓冲为控件尺寸的 1.0–2.0 倍，按帧耗时自动降级 / 恢复，低配机器不卡、高分屏不糊。
- **离屏渲染**：`RenderToBitmap(width, height)` 无需窗口即可出图，适合单元测试、报表和缩略图。
- **设计器友好**：公共属性带 `Category` / `DefaultValue` / `Description`，Visual Studio 属性面板可直接调。
- **零外部依赖**：仅使用 .NET Framework 与 GDI+。

## 截图

| 曲面 | 柱状 | 饼图 |
| --- | --- | --- |
| ![曲面](docs/images/chart-surface.png) | ![柱状](docs/images/chart-bar.png) | ![饼图](docs/images/pie.png) |

| 3D 热图（时频图） |
| --- |
| ![热图](docs/images/chart-heatmap.png) |

## 系统要求

- Windows 10 / 11（GDI+ 渲染，不跨平台）
- .NET Framework 4.7.2 或更高
- 编译需要 .NET SDK 6.0+（用于 `dotnet build`）
- Visual Studio 2022（可选，用于设计器预览）

## 快速开始

### 1. 编译

```powershell
git clone <repo-url> VogueControl
cd VogueControl
dotnet build VogueControl.sln -c Release
```

产物：

- `VogueControl.Controls/bin/Release/net472/VogueControl.dll` —— 控件库
- `VogueControl.DemoApp/bin/Release/net472/VogueControl.DemoApp.exe` —— 黑金 Showroom

### 2. 在项目里引用

把 `VogueControl.dll` 加入引用，或将 `VogueControl.Controls.csproj` 作为项目引用。WinForms 工具箱可通过“选择项 → 浏览 …”导入该 DLL，也可以纯代码创建。

### 3. 曲面图

```csharp
using System.Drawing;
using VogueControl;

var chart = new VogueChart3D
{
    Dock = DockStyle.Fill,
    Mode = VogueChart3DMode.Surface,
    XAxisTitle = "频率",
    YAxisTitle = "通道",
    ZAxisTitle = "幅值",
    AutoRotate = false,
};

float[,] heights = new float[65, 65];
for (int r = 0; r < 65; r++)
{
    for (int c = 0; c < 65; c++)
    {
        float x = -2f + 4f * c / 64f;
        float y = -2f + 4f * r / 64f;
        heights[r, c] = (float)(Math.Sin(x * 2.3f) * Math.Cos(y * 2.1f));
    }
}

chart.Surface = new VogueSurfaceData
{
    Heights = heights,
    XMin = -2f, XMax = 2f, YMin = -2f, YMax = 2f,
    LowColor = Color.FromArgb(58, 44, 22),
    HighColor = Color.FromArgb(240, 213, 140),
};
chart.RefreshData();       // 重新计算量程并自动取景
Controls.Add(chart);
```

### 4. 折线 / 柱状 / 散点

```csharp
var chart = new VogueChart3D { Mode = VogueChart3DMode.Line, Dock = DockStyle.Fill };

var series = new VogueSeries3D { Name = "Champagne", Color = Color.FromArgb(240, 205, 96) };
for (int i = 0; i <= 120; i++)
{
    float x = -2f + 4f * i / 120f;
    series.Points.Add(new VoguePoint3D(x, 0f, (float)Math.Sin(x * 3f), "样本 " + i));
}
chart.Series.Add(series);
chart.RefreshData();
```

切换 `Mode` 为 `Bar` / `Scatter` 时使用同一份数据；柱体宽度由 `BarWidth` 控制，散点直径由 `ScatterSize` 控制。

### 5. 饼图 / 环形图

```csharp
var pie = new VoguePie3D { Dock = DockStyle.Fill, DonutMode = true };

pie.Slices.Add(new VogueSlice { Label = "Haute Couture", Value = 32f });
pie.Slices.Add(new VogueSlice { Label = "Pret-a-Porter", Value = 24f });
pie.Slices.Add(new VogueSlice { Label = "Accessories", Value = 18f });
pie.Slices.Add(new VogueSlice { Label = "Beauty", Value = 14f });
pie.Slices.Add(new VogueSlice { Label = "Jewelry", Value = 8f, Exploded = true });
```

### 6. 3D 热图（时频图）

```csharp
var heatmap = new VogueHeatmap3D
{
    Dock = DockStyle.Fill,
    XAxisTitle = "TIME (s)",
    YAxisTitle = "FREQ (kHz)",
    ColorbarTitle = "dB",
    ValueMin = -80f,
    ValueMax = -10f,
    Palette = VogueHeatmapPalette.BlackGold,   // 或 Viridis / Inferno / Ice
    ShowGrid = false,
};

// 行沿 Y（频率），列沿 X（时间）
float[,] db = new float[120, 160];
heatmap.SetData(db, 0f, 6f, 0f, 8f);   // xMin, xMax, yMin, yMax
heatmap.RefreshData();
```

`SetData` 之后控件自动量程、自动取景；`ValueMin` / `ValueMax` 留空则按数据最小 / 最大值。数据超过 `MaxCells`（默认 96）时按块平均抽稀，保证帧率。悬停拾取返回 `VogueHeatmapHit`（行、列、X、Y、数值）。

### 7. 离屏出图

```csharp
using (Bitmap bmp = chart.RenderToBitmap(1600, 900))
{
    bmp.Save("chart.png", System.Drawing.Imaging.ImageFormat.Png);
}
```

## 交互

| 操作 | 效果 |
| --- | --- |
| 左键拖拽 | 旋转视角（水平角 / 俯仰角） |
| 滚轮 | 拉近 / 推远相机 |
| 中键拖拽、`Shift` + 左键拖拽 | 平移目标点 |
| 双击 | 复位机位并重新自动取景 |
| 悬停 | 数据点 / 切片拾取，显示提示框，触发 `HoverChanged` |

## 主要属性

`Vogue3DControl`（基类）

| 属性 | 默认值 | 说明 |
| --- | --- | --- |
| `Theme` | 黑金主题 | 背景、网格、文本、强调色与调色板 |
| `AutoRotate` | `false` | 自动旋转 |
| `RotationSpeed` | `18` | 自动旋转速度（度 / 秒） |
| `Supersample` | `1.5` | 内部超采样倍率，1.0–2.0 |
| `AdaptiveQuality` | `true` | 按帧耗时自动降级 / 恢复超采样 |
| `TargetFps` | `60` | 动画目标帧率 |
| `ShowFps` | `false` | 叠加 FPS 与渲染耗时 |
| `CameraYaw` / `CameraPitch` / `CameraDistance` | `-35` / `25` / `10` | 相机姿态 |
| `LastRenderMilliseconds` | — | 最近一帧渲染耗时（只读） |
| `HoverTag` / `HoverPoint` | — | 当前拾取对象与鼠标位置（只读） |

`VogueChart3D` 额外提供 `Mode`、`Series`、`Surface`、`XAxisTitle` / `YAxisTitle` / `ZAxisTitle`、`ShowGrid`、`ShowLegend`、`ShowTooltip`、`ShowSurfaceWireframe`、`GridPlaneCount`、`BarWidth`、`ScatterSize`、`LineWidth`。

`VoguePie3D` 额外提供 `Slices`、`DonutMode`、`InnerRadiusRatio`、`Thickness`、`ShowLabels`、`HoverGrow`、`StartAngle`。

`VogueHeatmap3D` 额外提供 `Values`（或 `SetData`）、`XMin` / `XMax` / `YMin` / `YMax`、`ValueMin` / `ValueMax`、`Palette` / `ColorMap`、`XAxisTitle` / `YAxisTitle` / `ColorbarTitle`、`ShowGrid`、`ShowColorbar`、`ShowTooltip`、`GridPlaneCount`、`MaxCells`。`VogueColorMap` 可自定义任意停靠色色带：`new VogueColorMap("Mine", Color.Black, Color.Gold)`。

## 主题定制

`VogueTheme` 是一组公开字段，构造后整体替换即可：

```csharp
var theme = new VogueTheme
{
    BackgroundTop = Color.FromArgb(245, 243, 238),
    BackgroundBottom = Color.FromArgb(228, 224, 214),
    Grid = Color.FromArgb(212, 206, 194),
    Axis = Color.FromArgb(120, 112, 100),
    Text = Color.FromArgb(48, 44, 40),
    TextMuted = Color.FromArgb(120, 112, 100),
    Accent = Color.FromArgb(176, 108, 32),
    AccentSoft = Color.FromArgb(198, 140, 66),
    Highlight = Color.FromArgb(255, 214, 140),
};
chart.Theme = theme;
```

系列颜色优先取 `VogueSeries3D.Color` / `VogueSlice.Color`，未指定时按 `SeriesColor(index)` 的调色板分配。

## 高 DPI

控件按 `DeviceDpi` 换算命中测试与字体，Demo 通过 `app.manifest` 声明 PerMonitorV2。宿主程序请自行声明 DPI 感知（manifest 或 `SetProcessDpiAwareness`），否则 Windows 会对 GDI+ 输出做位图拉伸导致发虚。

## 测试与样张

```powershell
dotnet build VogueControl.sln
.\VogueControl.Tests\bin\Debug\net472\VogueControl.Tests.exe            # 单元测试，失败返回 1
.\VogueControl.Tests\bin\Debug\net472\VogueControl.Tests.exe --samples   # 额外输出 7 张样张到 tests/out
```

测试覆盖数学库、相机投影、网格生成、渲染器像素输出、控件拾取、图表 / 饼图 / 热图数据层、设计器元数据。

## 目录

```text
VogueControl/
├─ VogueControl.Controls/     # 控件库（输出 VogueControl.dll）
│  ├─ Engine/                 # 数学、相机、网格、场景、渲染器（无 WinForms 依赖）
│  ├─ VogueTheme.cs
│  ├─ Vogue3DControl.cs
│  ├─ VogueChart3D.cs / .Render.cs / .Overlay.cs
│  ├─ VoguePie3D.cs / .Render.cs
│  ├─ VogueHeatmap3D.cs / .Render.cs / .Overlay.cs
│  └─ VogueColorMap.cs
├─ VogueControl.DemoApp/      # 黑金 Showroom（app.manifest 声明 PerMonitorV2）
├─ VogueControl.Tests/        # 控制台测试 + 离屏出图
├─ docs/images/               # README 截图
├─ docs/superpowers/          # 设计与实施计划
└─ tests/out/                 # 生成的样张 PNG（.gitignore 忽略）
```

## 已知限制

- 仅 Windows + .NET Framework；GDI+ 为软件光栅化，单帧数十万三角形会明显掉帧，建议曲面网格不超过 128×128，热图超过 `MaxCells` 会自动抽稀。
- 文字标签为屏幕空间排版，极端相机角度下会按避让规则隐藏个别刻度，避免压字。
- 半透明物体按对象排序，不做逐像素混合。
- 无坐标轴缩放 / 平移控件，交互限于旋转、缩放、平移视角。

## 贡献

1. 改动前先跑 `dotnet build` 与测试程序，保持 0 警告。
2. 新增可视逻辑请同时补 `VogueControl.Tests` 中的断言或样张。
3. 提交信息用一句话说明改动意图。

## 许可证

[MIT](LICENSE) © 2026 Eric Peng (彭輝輝)

这是一个面向 .NET Framework 4.7.2 的 WinForms 3D 控件库，欢迎 Issue 与 PR。

