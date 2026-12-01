# VogueControl 3D 控件库 — 设计

日期：2026-12-01
状态：已确认（待实施）
参考工程：`../ZenithUI V2.0`（GDI+ 控件风格、Demo/测试组织）、`../SunnyUI-master`（WinForms 控件库工程结构）

## 1. 目标与定位

VogueControl 是一个面向 WinForms、以**真 3D 渲染**为核心的控件库。它自带一套零依赖的软件 3D 引擎（自研 Z 缓冲光栅化），首版提供 3D 数据可视化控件族：

- `VogueChart3D`：折线 / 曲面 / 柱状 / 散点四种模式
- `VoguePie3D`：3D 饼图 / 环形图

视觉气质为**高级时尚黑金**：深色天鹅绒背景、香槟金高光、玻璃与雾面质感。所有控件使用同一引擎、同一主题体系。

### 非目标（本版不做）

- 不做 OBJ/GLTF 模型加载、纹理贴图、阴影贴图、骨骼动画
- 不做 GPU 渲染 / DirectX / OpenGL 依赖
- 不做多套内置主题切换（只内置黑金，颜色可由属性覆盖）
- 不做 2.5D 风格的基础控件（按钮、输入框等）
- 不做后台渲染线程；渲染在 UI 线程完成

## 2. 技术基线

| 项 | 决定 |
|---|---|
| 目标框架 | .NET Framework 4.7.2 |
| 工程格式 | SDK 风格 `Microsoft.NET.Sdk` + `UseWindowsForms` |
| 语言 | C# 8.0 |
| 外部依赖 | 无（仅 System / System.Drawing / System.Windows.Forms） |
| unsafe | 仅光栅器内部使用，库工程开启 `AllowUnsafeBlocks` |
| 构建 | `dotnet build` 或 VS2022 MSBuild |
| 命名空间 | `VogueControl`（单一命名空间，目录分层） |

## 3. 项目布局

```
VogueControl/
├─ VogueControl.sln
├─ VogueControl.Controls/
│  ├─ VogueControl.Controls.csproj
│  ├─ Engine/
│  │  ├─ VogueMath.cs
│  │  ├─ VogueCamera.cs
│  │  ├─ VogueMesh.cs
│  │  ├─ VogueScene.cs
│  │  └─ VogueRenderer.cs
│  ├─ VogueTheme.cs
│  ├─ Vogue3DControl.cs
│  ├─ VogueChart3D.cs / .Render.cs / .Overlay.cs
│  ├─ VoguePie3D.cs / .Render.cs
│  └─ Properties/AssemblyInfo.cs
├─ VogueControl.DemoApp/
│  ├─ VogueControl.DemoApp.csproj
│  ├─ Program.cs
│  ├─ MainForm.cs
│  └─ Properties/AssemblyInfo.cs
├─ VogueControl.Tests/
│  ├─ VogueControl.Tests.csproj
│  ├─ TestRunner.cs          # 断言 + 退出码
│  ├─ MathTests.cs
│  ├─ CameraTests.cs
│  ├─ RendererTests.cs
│  ├─ DataTests.cs
│  └─ RenderSamples.cs       # 离屏 PNG 出图
├─ tests/out/                # 目视回归 PNG
├─ docs/superpowers/specs/   # 设计与计划
└─ README.md
```

`Engine/` 不引用 `System.Windows.Forms`，可被测试工程直接引用并离屏运行。

## 4. 引擎设计

### 4.1 坐标与数学

- 右手坐标系，`+Y` 向上，相机默认看向 `-Z`
- 统一 `float` 精度
- `Vec2` / `Vec3` / `Vec4` 使用 `struct`
- `Mat4` 为 4x4 行主序，提供：`Identity`、`LookAt`、`PerspectiveFieldOfView`、`Translation`、`RotationX/Y/Z`、`Scale`、乘法
- 提供 `TransformPoint`、`TransformDirection`、`Normalize`、`Dot`、`Cross`
- 渲染路径内部避免装箱与数组分配；临时向量按值传递

### 4.2 轨道相机

`VogueCamera` 状态：

- `Target`（观察点）、`Yaw`（水平角）、`Pitch`（俯仰角）、`Distance`、`Fov`、`NearPlane`、`FarPlane`
- `Position` 由球坐标围绕 `Target` 计算
- `Pitch` 钳位 `[-89°, 89°]`，`Distance` 钳位 `[NearPlane * 2, 10000]`，避免穿模与除零
- `ViewMatrix`、`ProjectionMatrix` 惰性计算并缓存，任一参数变化时失效
- `Orbit(dYaw, dPitch)`、`Zoom(factor)`、`Pan(dx, dy)`、`Reset()`
- 自动俯仰/距离适配：给定包围盒，计算使包围球占视口约 60% 的 `Distance`

### 4.3 网格

`VogueMesh` 保存：

- 顶点数组：`Position`、`Normal`、`Color`（ARGB）
- 三角形索引数组（`int[]`）
- 包围盒 `Bounds`
- 可选的三角面是否参与背面剔除标志

内置构建器（静态方法）：

| 方法 | 用途 |
|---|---|
| `BuildSurfaceGrid(float[,] heights, float xMin, xMax, yMin, yMax, Color low, Color high)` | 曲面网格，逐顶点法线 + 高度渐变着色 |
| `BuildBox(center, size, color)` | 柱状图柱子，顶面/侧面不同明暗 |
| `BuildDisc(innerRadius, outerRadius, height, startAngle, sweepAngle, segments, color)` | 饼图/环形图扇区，含顶面、底面、内外侧壁 |

所有构建器输出 `VogueMesh`，不产生每帧分配；数据变化时才重建。

折线与散点不做成网格，而是场景级图元（见 §4.4）。它们由渲染器在投影后展开为屏幕空间四边形，线宽/点径以像素为单位恒定，因此相机变化时无需重建几何。

### 4.4 场景与光照

`VogueScene`：

- `List<VogueMeshInstance>`，实例包含 `Mesh`、`Transform`（`Mat4`）、`Material`
- `List<VogueLine3D>`：`Start`、`End`（世界坐标）、`WidthPixels`、`Color`、`DepthBias`
- `List<VoguePointSprite>`：`Position`（世界坐标）、`SizePixels`、`Color`、`BorderColor`
- `Material`：`BaseColor`、`Specular`、`Shininess`、`Opacity`
- 光照：
  - `AmbientColor` / `AmbientIntensity`
  - 主方向光 `LightDirection`、`LightColor`、`LightIntensity`
  - 轮廓光 `RimColor` / `RimIntensity`（强化黑金高光边缘）
- 雾：`FogColor`、`FogStart`、`FogEnd`，按视空间深度线性融合

### 4.5 渲染管线与光栅器

`VogueRenderer` 职责：

```
模型 → 世界 → 视空间 → 近平面裁剪 → 投影 → 视口
→ 背面剔除（法线朝向 + 退化面积）
→ 线段/点精灵展开为屏幕空间四边形（深度取端点/中心值）
→ 屏幕空间三角形光栅化（边函数 + 包围盒）
→ 逐像素 Z 测试（float[] 深度缓冲）
→ Gouraud 插值（顶点光照颜色）
→ 深度雾
→ 透明三角形第二遍（按深度回序 alpha 混合）
→ int[] ARGB 帧缓冲
→ LockBits 拷贝到复用 Bitmap
→ 缩放回控件尺寸（超采样时 HighQualityBilinear）
```

关键约定：

- **近平面裁剪**：对每个三角形在视空间对 `z = -NearPlane` 平面做 Sutherland-Hodgman 裁剪，输出 0~2 个三角形；完全在近平面后的三角形丢弃
- **背面剔除**：以外法线与视线夹角判断；双面材质（饼图侧壁、透明片）关闭剔除
- **深度缓冲**：视空间线性深度归一化到 `[0,1]`，`1.0` 表示远；每帧 `Array.Clear` 并填充
- **顶点光照**：在视空间计算环境光 + 方向光 + 轮廓光，颜色写入顶点，光栅化时按重心坐标插值（Gouraud）
- **雾**：按视空间深度在 `FogStart..FogEnd` 上线性混合 `FogColor`
- **超采样**：内部缓冲 = 客户区尺寸 × `Supersample`；`Supersample` 默认 1.5，范围 1.0~2.0
- **自适应质量**：连续 3 帧渲染耗时 > 33ms 时，临时降一档超采样；连续 20 帧 < 16ms 后恢复。由 `AdaptiveQuality` 属性控制，默认开启
- **透明排序**：先画不透明三角形；再按平均视深度从远到近画透明三角形，透明遍使用独立深度缓冲副本做深度测试，但不向不透明深度缓冲写入，因此透明片之间不会互相错误遮挡，也不会穿透已画好的不透明表面
- **帧缓冲复用**：颜色/深度/顶点变换结果/三角形列表均为字段或预分配数组，`Render` 内不产生 GC 压力

`VogueRenderer.Render(VogueScene scene, VogueCamera camera, VogueTheme theme, int targetWidth, int targetHeight, float supersample, Bitmap target)`；本次统计通过 `TriangleCount` 与 `LastRenderMilliseconds` 属性暴露，供 FPS 面板展示。

## 5. 控件层

### 5.1 `Vogue3DControl : Control`（基类）

职责：渲染生命周期、主题、输入、覆盖层。

属性：

- `Theme`（`VogueTheme`，默认黑金）
- `AutoRotate`（默认 `false`）、`RotationSpeed`（度/秒，默认 18）
- `Supersample`（默认 1.5）、`AdaptiveQuality`（默认 `true`）
- `TargetFps`（默认 60，仅动画启用时生效）
- `ShowFps`（默认 `false`）

`Camera` 以只读属性暴露，另提供设计器友好的 `CameraYaw` / `CameraPitch` / `CameraDistance` 包装属性。

输入：

- 左键拖拽：`Orbit`
- 滚轮：`Zoom`
- Shift + 左键拖拽 / 中键拖拽：`Pan`
- 双击：`ResetCamera()`
- 悬停：屏幕空间拾取，触发 `HoverChanged`

渲染触发：

- 数据变化、相机变化、主题变化 → 置脏 → `Invalidate`
- `AutoRotate` 或悬停动画启用时启动帧率闸门 `Timer`；否则静止时不重绘
- `OnPaint`：`Renderer.Render` 到内部 Bitmap，再 `Graphics.DrawImage`；随后 GDI+ 绘制覆盖层（轴标签、图例、悬停提示、空状态）

无头输出：`public Bitmap RenderToBitmap(int width, int height)` 复用同一条渲染路径，供测试与离屏出图调用，不依赖窗口句柄。

DPI：按 `DeviceDpi` 缩放覆盖层字体与命中半径；帧缓冲使用实际客户区像素。

`Dispose` 释放帧缓冲、内部 Bitmap、覆盖层字体/画笔/画刷、动画 Timer。

### 5.2 `VogueChart3D`

数据 API：

```csharp
public enum VogueChart3DMode { Line, Surface, Bar, Scatter }

public struct VoguePoint3D
{
    public float X, Y, Z;
    public string Label;
    public VoguePoint3D(float x, float y, float z, string label = null);
}

public sealed class VogueSeries3D
{
    public string Name { get; set; }
    public Color Color { get; set; }
    public IList<VoguePoint3D> Points { get; }
}

public sealed class VogueSurfaceData
{
    public float[,] Heights { get; set; }
    public float XMin, XMax, YMin, YMax { get; set; }
    public Color LowColor, HighColor { get; set; }
}
```

控件属性：

- `Mode`
- `Series`（`IList<VogueSeries3D>`，供 Line / Bar / Scatter 使用）
- `Surface`（供 Surface 使用）
- `XAxisTitle` / `YAxisTitle` / `ZAxisTitle`
- `ShowGrid`（默认 `true`）、`ShowLegend`（默认 `true`）、`ShowTooltip`（默认 `true`）
- `GridPlaneCount`（默认 5，每轴）
- `BarWidth`（默认 0.6，相对于最小刻度间距）、`ScatterSize`（默认 6px）、`LineWidth`（默认 3px）

行为：

- 量程：根据当前模式的数据自动计算 X/Y/Z 范围，零高度柱的基线为 `Z = 0`；范围为 0 时扩张 ±1
- 轴与网格：三个轴 + 地面网格平面 + 刻度标签；标签由投影后的 3D 点定位，GDI+ 绘制
- 图例：左上角，系列色块 + 名称；系列超过 6 个时换列
- 悬停拾取：把数据点投影到屏幕，取最近的点（阈值 10px）；命中后高亮并显示 `名称 / X / Y / Z` 提示框
- 空数据：绘制轴与网格 + 居中“无数据”文案
- `Surface` 高度数组中的 `NaN` / `Infinity` 顶点视为洞，相关三角形跳过

四种模式的网格生成：

- **Line**：每条系列按 `Points` 列表顺序连接成 `VogueLine3D` 线段，宽度 `LineWidth` 像素，带深度测试
- **Bar**：每个点生成一个从 `Z=0` 到 `Z=Point.Z` 的立方柱，柱顶色亮、侧面压暗；负值柱向下
- **Scatter**：每个点生成一个 `VoguePointSprite`，尺寸 `ScatterSize` 像素，带边框概括
- **Surface**：`BuildSurfaceGrid`，低值暗铜、高值香槟金。`Heights[row, col]` 的行对应 Y 轴、列对应 X 轴，在 `XMin..XMax` / `YMin..YMax` 上等距分布，高度数组值映射到 Z。`ShowSurfaceWireframe`（默认 `false`）开启时，用 GDI+ 在 3D 图之上叠加 35% 透明度的投影网格线；该线框不参与逐像素遮挡（见 §12）

坐标轴与柱体基准：X/Y 为平面轴，Z 为高度轴。图例与轴标签不参与 3D 遮挡。

### 5.3 `VoguePie3D`

```csharp
public sealed class VogueSlice
{
    public string Label { get; set; }
    public float Value { get; set; }
    public Color Color { get; set; }
    public bool Exploded { get; set; }
}
```

属性：

- `Slices`（`IList<VogueSlice>`）
- `DonutMode`（默认 `false`；`true` 时内半径 = 外半径 × `InnerRadiusRatio`）
- `InnerRadiusRatio`（默认 0.45，范围 0.2~0.8）
- `Thickness`（饼厚度占外半径比例，默认 0.18）
- `ShowLabels`（默认 `true`）
- `HoverGrow`（默认 `true`；悬停扇区沿角平分线外移并轻微放大，200ms 缓动）
- `StartAngle`（默认 -90°，12 点方向起）

行为：

- 值归一化；负值按 0 处理；`NaN` / `Infinity` 忽略；全零 → 空状态
- 扇区几何：顶部扇面、底部扇面、外弧侧壁、内弧侧壁（环模式）、两条径向侧壁
- 悬停：由屏幕点发射世界射线，与 `Z = 顶面` 平面求交，换算成极坐标角度与半径后命中扇区；命中的扇区进入高亮状态
- 标签：投影后沿角平分线外侧绘制 `Label + 百分比`；过近标签自动隐藏
- 可选 `AutoRotate` 继承基类

## 6. 主题

`VogueTheme` 字段（全部可在控件上覆盖）：

| 字段 | 默认值 |
|---|---|
| `BackgroundTop` | `#0B0B0F` |
| `BackgroundBottom` | `#141018` |
| `Surface` | `#1A1720` |
| `Grid` | `#2A2733` |
| `Axis` | `#3A3545` |
| `Text` | `#EDE6D6` |
| `TextMuted` | `#9A9284` |
| `Accent` | `#D4AF37`（香槟金） |
| `AccentSoft` | `#F0D58C` |
| `Highlight` | `#F7E7B4` |
| 系列色板 | 香槟金、玫瑰金 `#B76E79`、古铜 `#8C6239`、暗紫 `#5B4B8A`、酒红 `#7A2E3F`、冷银 `#C8C6C0` |

渲染器清屏时按扫描行在 `BackgroundTop` → `BackgroundBottom` 之间做线性渐变填充，作为 3D 视口背景；雾色取 `BackgroundBottom`，让远景自然融入背景。控件边缘额外绘制 1px `Surface` 色描边与轻微暗角。

## 7. 错误处理

- 数据入口统一过滤 `NaN` / `Infinity`
- 退化三角形（面积近零）跳过
- 近平面完全在后的三角形整只丢弃；部分相交走裁剪
- 相机参数、超采样、厚度、内径比例等全部钳位
- 空数据、单点、全零饼图均走空状态，不抛异常
- `Render` 遇到 `target == null` 或尺寸 <= 0 直接返回
- `Dispose` 幂等；Timer 停止并释放

## 8. 性能预算

- 目标：900×600 客户区、41×41 曲面（3200 三角形）、1.5× 超采样，交互 ≥ 30 FPS，静止时 0 CPU
- 每帧不得分配 > 1KB 托管内存（Bitmap 与缓冲复用）
- 数据变化才重建网格；仅相机变化时复用网格与顶点变换缓存
- 自适应质量按 §4.5 生效

## 9. 测试与验收

`VogueControl.Tests` 为无测试框架的控制台工程，`dotnet run` 或直接运行 exe，断言失败返回非零退出码。

单元测试覆盖：

- 数学：矩阵乘法单位元、LookAt 朝向、透视投影中心映射到视口中心
- 相机：Orbit 后距离不变、Pitch 钳位、Reset 恢复默认
- 光栅器：单三角形覆盖像素数在预期范围、两个重叠三角形的 Z 顺序、背面剔除计数、近平面裁剪不崩溃且输出顶点数正确
- 数据：自动量程、NaN 过滤、柱状基线、饼图归一化与全零空状态
- 渲染：输出 PNG 非背景像素占比在合理区间（不做逐像素 golden 对比，避免 GDI+ 平台差异）

离屏出图（`RenderSamples`）生成 6 张 PNG 到 `tests/out/`：

1. `01-surface.png` — 曲面 + 轴 + 图例
2. `02-line.png` — 三条折线
3. `03-bar.png` — 柱状
4. `04-scatter.png` — 散点
5. `05-pie.png` — 饼图
6. `06-pie-donut-hover.png` — 环形 + 悬停态

验收标准：

- `dotnet build VogueControl.sln` 零错误
- 测试工程全部断言通过
- DemoApp 可启动，四模式与饼图可交互切换、旋转、缩放
- 6 张 PNG 目视无明显破面、排序错误、黑屏
- 控件拖入 VS 设计器后属性面板可正常显示（`Category` / `DefaultValue` 完整）

## 10. 实施顺序

1. 引擎数学 + 相机 + 网格构建器 + 光栅器；测试工程与出图工具跑通
2. `VogueTheme` + `Vogue3DControl` 基类 + 输入 + 覆盖层
3. `VogueChart3D` 四模式 + 轴/网格/图例/悬停
4. `VoguePie3D` + 悬停动画
5. DemoApp Showroom
6. 离屏 PNG 回归、视觉打磨、README

## 11. 关键决策记录

| 问题 | 决定 |
|---|---|
| “3D”含义 | 真 3D 渲染（透视投影、深度、光照） |
| 渲染实现 | 自研 GDI+ 软件 3D 引擎，零依赖 |
| 首版控件 | 3D 数据可视化系列：Chart3D 四模式 + Pie3D |
| 目标框架 | net472 + SDK 风格工程 |
| 视觉风格 | 高级时尚黑金 |
| 交付物 | 控件库 + DemoApp + 离屏渲染测试 |
| 渲染路径 | Z 缓冲逐像素光栅化（非画家算法） |

## 12. 已知限制

- 无 GPU，复杂场景（> 5 万三角形）帧率会明显下降
- 透明片按三角形平均深度排序，极端相交场景仍可能出现排序瑕疵
- 轴标签用 GDI+ 覆盖层绘制，不做 3D 遮挡（标签永远可见）
- 曲面线框 `ShowSurfaceWireframe` 为 GDI+ 覆盖层，不做逐像素遮挡
- 不支持纹理与模型导入；曲面/柱/饼均由内置构建器生成
