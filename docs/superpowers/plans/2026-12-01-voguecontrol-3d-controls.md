# VogueControl 3D 控件库 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在 `D:/Eric/work/mycontrol/VogueControl` 交付零依赖的 WinForms 3D 控件库：自研 Z 缓冲软件渲染器 + `VogueChart3D`（折线/曲面/柱状/散点）+ `VoguePie3D`，附黑金主题、DemoApp 与离屏 PNG 回归测试。

**Architecture:** 纯 C# 软件渲染：`Mat4` 变换 → 视空间近平面裁剪 → 透视投影 → 屏幕空间三角形光栅化（逐像素 Z 测试 + Gouraud）→ ARGB 缓冲 → Bitmap。折线/散点是场景级屏幕空间图元，由渲染器在投影后展开，避免相机变化时重建网格。控件基类统一管理相机交互、帧率闸门与 GDI+ 覆盖层。

**Tech Stack:** C# 8.0、.NET Framework 4.7.2、WinForms、System.Drawing、零外部包、`AllowUnsafeBlocks`。

**Spec:** `docs/superpowers/specs/2026-12-01-voguecontrol-3d-controls-design.md`

---

## 文件地图

| 文件 | 责任 |
|---|---|
| `VogueControl.Controls/Engine/VogueMath.cs` | `Vec3` / `Vec4` / `Mat4`，行向量约定 |
| `VogueControl.Controls/Engine/VogueCamera.cs` | 轨道相机、视图/投影矩阵、拾取射线 |
| `VogueControl.Controls/Engine/VogueMesh.cs` | 三角网格 + 曲面/立方/圆盘构建器 |
| `VogueControl.Controls/Engine/VogueScene.cs` | 场景、材质、光照、线/点图元 |
| `VogueControl.Controls/Engine/VogueRenderer.cs` | 裁剪、投影、Z 缓冲光栅化、混合、输出 |
| `VogueControl.Controls/VogueTheme.cs` | 黑金主题与系列色板 |
| `VogueControl.Controls/Vogue3DControl.cs` | 控件基类：渲染循环、输入、动画、覆盖层钩子 |
| `VogueControl.Controls/VogueChart3D.cs` | 图表数据、属性、量程、拾取 |
| `VogueControl.Controls/VogueChart3D.Render.cs` | 图表四模式场景构建 |
| `VogueControl.Controls/VogueChart3D.Overlay.cs` | 图表轴标签、图例、悬停、空状态 |
| `VogueControl.Controls/VoguePie3D.cs` | 饼图数据、角度、悬停动画 |
| `VogueControl.Controls/VoguePie3D.Render.cs` | 饼/环图场景、拾取、标签 |
| `VogueControl.Tests/*` | 无框架控制台测试 + 离屏出图 |
| `VogueControl.DemoApp/*` | 黑金 Showroom |

**约定：** 行向量 `p' = p * M`；视空间相机看向 `-Z`，可见深度满足 `z <= -NearPlane`；NDC 深度 `0` 最近、`1` 最远。

---

### Task 0: 仓库与工程骨架

**Files:**
- Create: `.gitignore`
- Create: `VogueControl.Controls/VogueControl.Controls.csproj`
- Create: `VogueControl.DemoApp/VogueControl.DemoApp.csproj`
- Create: `VogueControl.DemoApp/Program.cs`
- Create: `VogueControl.DemoApp/MainForm.cs`
- Create: `VogueControl.Tests/VogueControl.Tests.csproj`
- Create: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 初始化仓库并写忽略文件**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
git init -b main
```
Create `.gitignore`:
```text
bin/
obj/
.vs/
*.user
*.suo
tests/out/*.png
```

- [ ] **Step 2: 创建库工程**

Create `VogueControl.Controls/VogueControl.Controls.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <LangVersion>8.0</LangVersion>
    <UseWindowsForms>true</UseWindowsForms>
    <RootNamespace>VogueControl</RootNamespace>
    <AssemblyName>VogueControl</AssemblyName>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
  </PropertyGroup>
</Project>
```

- [ ] **Step 3: 创建测试工程**

Create `VogueControl.Tests/VogueControl.Tests.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net472</TargetFramework>
    <LangVersion>8.0</LangVersion>
    <UseWindowsForms>true</UseWindowsForms>
    <AssemblyName>VogueControl.Tests</AssemblyName>
    <RootNamespace>VogueControl.Tests</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../VogueControl.Controls/VogueControl.Controls.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: 创建演示工程与最小代码**

Create `VogueControl.DemoApp/VogueControl.DemoApp.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net472</TargetFramework>
    <LangVersion>8.0</LangVersion>
    <UseWindowsForms>true</UseWindowsForms>
    <AssemblyName>VogueControl.DemoApp</AssemblyName>
    <RootNamespace>VogueControl.DemoApp</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../VogueControl.Controls/VogueControl.Controls.csproj" />
  </ItemGroup>
</Project>
```

Create `VogueControl.DemoApp/Program.cs`:
```csharp
using System;
using System.Windows.Forms;

namespace VogueControl.DemoApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
```

Create `VogueControl.DemoApp/MainForm.cs`:
```csharp
using System.Drawing;
using System.Windows.Forms;

namespace VogueControl.DemoApp
{
    public sealed class MainForm : Form
    {
        public MainForm()
        {
            Text = "VogueControl Showroom";
            Size = new Size(1200, 760);
            BackColor = Color.FromArgb(11, 11, 15);
        }
    }
}
```

Create `VogueControl.Tests/TestRunner.cs`:
```csharp
using System;

namespace VogueControl.Tests
{
    internal static class TestRunner
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.WriteLine("VogueControl tests");
            return 0;
        }
    }
}
```

- [ ] **Step 5: 建解决方案并验证构建**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet new sln -n VogueControl
dotnet sln add VogueControl.Controls/VogueControl.Controls.csproj
dotnet sln add VogueControl.DemoApp/VogueControl.DemoApp.csproj
dotnet sln add VogueControl.Tests/VogueControl.Tests.csproj
dotnet build VogueControl.sln -v q
```
Expected: `Build succeeded.` 0 Errors.

- [ ] **Step 6: 首次提交**

Run:
```bash
git add -A
git commit -m "chore: scaffold VogueControl solution" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 1: 数学库（Vec3 / Vec4 / Mat4）

**Files:**
- Create: `VogueControl.Controls/Engine/VogueMath.cs`
- Create: `VogueControl.Tests/Assert.cs`
- Create: `VogueControl.Tests/MathTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/Assert.cs`:
```csharp
using System;

namespace VogueControl.Tests
{
    internal static class Assert
    {
        public static int Failures;

        public static void True(bool condition, string message)
        {
            if (!condition)
            {
                Console.Error.WriteLine("FAIL: " + message);
                Failures++;
            }
        }

        public static void Near(float expected, float actual, float tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                Console.Error.WriteLine("FAIL: " + message + " expected=" + expected + " actual=" + actual);
                Failures++;
            }
        }

        public static void Equal(int expected, int actual, string message)
        {
            if (expected != actual)
            {
                Console.Error.WriteLine("FAIL: " + message + " expected=" + expected + " actual=" + actual);
                Failures++;
            }
        }
    }
}
```

Create `VogueControl.Tests/MathTests.cs`:
```csharp
using System;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class MathTests
    {
        public static void Run()
        {
            Vec3 a = new Vec3(1, 0, 0);
            Vec3 b = new Vec3(0, 1, 0);
            Assert.Near(0f, Vec3.Dot(a, b), 1e-5f, "dot orthogonal");
            Vec3 c = Vec3.Cross(a, b);
            Assert.Near(0f, c.X, 1e-5f, "cross.x");
            Assert.Near(0f, c.Y, 1e-5f, "cross.y");
            Assert.Near(1f, c.Z, 1e-5f, "cross.z");

            Mat4 t = Mat4.Translation(2, 3, 4);
            Vec3 p = t.TransformPoint(new Vec3(1, 1, 1));
            Assert.Near(3f, p.X, 1e-5f, "translation.x");
            Assert.Near(4f, p.Y, 1e-5f, "translation.y");
            Assert.Near(5f, p.Z, 1e-5f, "translation.z");

            Vec3 q = Mat4.Identity.TransformPoint(new Vec3(2, -1, 0.5f));
            Assert.Near(2f, q.X, 1e-5f, "identity.x");
            Assert.Near(-1f, q.Y, 1e-5f, "identity.y");
            Assert.Near(0.5f, q.Z, 1e-5f, "identity.z");

            Mat4 view = Mat4.LookAt(new Vec3(0, 0, 3), Vec3.Zero, Vec3.Up);
            Vec3 eye = view.TransformPoint(new Vec3(0, 0, 3));
            Assert.Near(0f, eye.X, 1e-4f, "lookat eye.x");
            Assert.Near(0f, eye.Y, 1e-4f, "lookat eye.y");
            Assert.Near(0f, eye.Z, 1e-4f, "lookat eye.z");
            Vec3 target = view.TransformPoint(Vec3.Zero);
            Assert.Near(-3f, target.Z, 1e-4f, "lookat target.z");

            Mat4 proj = Mat4.PerspectiveFieldOfView(45f, 1.5f, 0.1f, 100f);
            Vec3 nearPoint = proj.TransformPoint(new Vec3(0, 0, -0.1f));
            Assert.Near(0f, nearPoint.Z, 1e-4f, "projection near z");
            Vec3 farPoint = proj.TransformPoint(new Vec3(0, 0, -100f));
            Assert.Near(1f, farPoint.Z / 100f, 1e-3f, "projection far ndc z");
        }
    }
}
```

Modify `VogueControl.Tests/TestRunner.cs`:
```csharp
using System;

namespace VogueControl.Tests
{
    internal static class TestRunner
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.WriteLine("VogueControl tests");
            MathTests.Run();
            if (Assert.Failures == 0)
            {
                Console.WriteLine("All tests passed.");
                return 0;
            }
            Console.Error.WriteLine(Assert.Failures + " failure(s).");
            return 1;
        }
    }
}
```

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `Vec3` / `Mat4`。

- [ ] **Step 3: 实现数学库**

Create `VogueControl.Controls/Engine/VogueMath.cs`:
```csharp
using System;

namespace VogueControl
{
    public struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 One = new Vec3(1, 1, 1);
        public static readonly Vec3 UnitX = new Vec3(1, 0, 0);
        public static readonly Vec3 UnitY = new Vec3(0, 1, 0);
        public static readonly Vec3 UnitZ = new Vec3(0, 0, 1);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);

        public float LengthSquared { get { return X * X + Y * Y + Z * Z; } }
        public float Length() { return (float)Math.Sqrt(LengthSquared); }

        public Vec3 Normalize()
        {
            float len = Length();
            return len > 1e-6f ? new Vec3(X / len, Y / len, Z / len) : Zero;
        }

        public static float Dot(Vec3 a, Vec3 b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        }

        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X);
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }
        public static Vec3 operator *(Vec3 a, float s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator *(float s, Vec3 a) { return a * s; }
    }

    public struct Vec4
    {
        public float X, Y, Z, W;

        public Vec4(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }
    }

    public struct Mat4
    {
        public float M11, M12, M13, M14;
        public float M21, M22, M23, M24;
        public float M31, M32, M33, M34;
        public float M41, M42, M43, M44;

        public static Mat4 Identity
        {
            get
            {
                Mat4 m = new Mat4();
                m.M11 = 1f; m.M22 = 1f; m.M33 = 1f; m.M44 = 1f;
                return m;
            }
        }

        public static Mat4 Translation(float x, float y, float z)
        {
            Mat4 m = Identity;
            m.M41 = x; m.M42 = y; m.M43 = z;
            return m;
        }

        public static Mat4 Scale(float x, float y, float z)
        {
            Mat4 m = new Mat4();
            m.M11 = x; m.M22 = y; m.M33 = z; m.M44 = 1f;
            return m;
        }

        public static Mat4 RotationX(float radians)
        {
            float c = (float)Math.Cos(radians);
            float s = (float)Math.Sin(radians);
            Mat4 m = Identity;
            m.M22 = c; m.M23 = s; m.M32 = -s; m.M33 = c;
            return m;
        }

        public static Mat4 RotationY(float radians)
        {
            float c = (float)Math.Cos(radians);
            float s = (float)Math.Sin(radians);
            Mat4 m = Identity;
            m.M11 = c; m.M13 = -s; m.M31 = s; m.M33 = c;
            return m;
        }

        public static Mat4 RotationZ(float radians)
        {
            float c = (float)Math.Cos(radians);
            float s = (float)Math.Sin(radians);
            Mat4 m = Identity;
            m.M11 = c; m.M12 = s; m.M21 = -s; m.M22 = c;
            return m;
        }

        public static Mat4 Multiply(Mat4 a, Mat4 b)
        {
            Mat4 m = new Mat4();
            m.M11 = a.M11 * b.M11 + a.M12 * b.M21 + a.M13 * b.M31 + a.M14 * b.M41;
            m.M12 = a.M11 * b.M12 + a.M12 * b.M22 + a.M13 * b.M32 + a.M14 * b.M42;
            m.M13 = a.M11 * b.M13 + a.M12 * b.M23 + a.M13 * b.M33 + a.M14 * b.M43;
            m.M14 = a.M11 * b.M14 + a.M12 * b.M24 + a.M13 * b.M34 + a.M14 * b.M44;
            m.M21 = a.M21 * b.M11 + a.M22 * b.M21 + a.M23 * b.M31 + a.M24 * b.M41;
            m.M22 = a.M21 * b.M12 + a.M22 * b.M22 + a.M23 * b.M32 + a.M24 * b.M42;
            m.M23 = a.M21 * b.M13 + a.M22 * b.M23 + a.M23 * b.M33 + a.M24 * b.M43;
            m.M24 = a.M21 * b.M14 + a.M22 * b.M24 + a.M23 * b.M34 + a.M24 * b.M44;
            m.M31 = a.M31 * b.M11 + a.M32 * b.M21 + a.M33 * b.M31 + a.M34 * b.M41;
            m.M32 = a.M31 * b.M12 + a.M32 * b.M22 + a.M33 * b.M32 + a.M34 * b.M42;
            m.M33 = a.M31 * b.M13 + a.M32 * b.M23 + a.M33 * b.M33 + a.M34 * b.M43;
            m.M34 = a.M31 * b.M14 + a.M32 * b.M24 + a.M33 * b.M34 + a.M34 * b.M44;
            m.M41 = a.M41 * b.M11 + a.M42 * b.M21 + a.M43 * b.M31 + a.M44 * b.M41;
            m.M42 = a.M41 * b.M12 + a.M42 * b.M22 + a.M43 * b.M32 + a.M44 * b.M42;
            m.M43 = a.M41 * b.M13 + a.M42 * b.M23 + a.M43 * b.M33 + a.M44 * b.M43;
            m.M44 = a.M41 * b.M14 + a.M42 * b.M24 + a.M43 * b.M34 + a.M44 * b.M44;
            return m;
        }

        public static Mat4 LookAt(Vec3 eye, Vec3 target, Vec3 up)
        {
            Vec3 zaxis = (eye - target).Normalize();
            Vec3 xaxis = Vec3.Cross(up, zaxis).Normalize();
            Vec3 yaxis = Vec3.Cross(zaxis, xaxis);
            Mat4 m = new Mat4();
            m.M11 = xaxis.X; m.M12 = yaxis.X; m.M13 = zaxis.X; m.M14 = 0f;
            m.M21 = xaxis.Y; m.M22 = yaxis.Y; m.M23 = zaxis.Y; m.M24 = 0f;
            m.M31 = xaxis.Z; m.M32 = yaxis.Z; m.M33 = zaxis.Z; m.M34 = 0f;
            m.M41 = -Vec3.Dot(xaxis, eye);
            m.M42 = -Vec3.Dot(yaxis, eye);
            m.M43 = -Vec3.Dot(zaxis, eye);
            m.M44 = 1f;
            return m;
        }

        public static Mat4 PerspectiveFieldOfView(float fovYDegrees, float aspect, float near, float far)
        {
            float fov = fovYDegrees * (float)Math.PI / 180f;
            float h = 1f / (float)Math.Tan(fov * 0.5f);
            float w = h / aspect;
            Mat4 m = new Mat4();
            m.M11 = w;
            m.M22 = h;
            m.M33 = far / (near - far);
            m.M34 = -1f;
            m.M43 = near * far / (near - far);
            return m;
        }

        public Vec3 TransformPoint(Vec3 p)
        {
            return new Vec3(
                p.X * M11 + p.Y * M21 + p.Z * M31 + M41,
                p.X * M12 + p.Y * M22 + p.Z * M32 + M42,
                p.X * M13 + p.Y * M23 + p.Z * M33 + M43);
        }

        public Vec3 TransformDirection(Vec3 d)
        {
            return new Vec3(
                d.X * M11 + d.Y * M21 + d.Z * M31,
                d.X * M12 + d.Y * M22 + d.Z * M32,
                d.X * M13 + d.Y * M23 + d.Z * M33);
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`，退出码 0。

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add vector and matrix math" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 2: 轨道相机

**Files:**
- Create: `VogueControl.Controls/Engine/VogueCamera.cs`
- Create: `VogueControl.Tests/CameraTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/CameraTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class CameraTests
    {
        public static void Run()
        {
            VogueCamera cam = new VogueCamera();
            Assert.Near(10f, cam.Position.Length(), 0.001f, "camera distance");

            cam.Pitch = 120f;
            Assert.Near(89f, cam.Pitch, 0.001f, "pitch upper clamp");
            cam.Pitch = -120f;
            Assert.Near(-89f, cam.Pitch, 0.001f, "pitch lower clamp");

            cam.Pitch = 20f;
            cam.Orbit(45f, 0f);
            Assert.Near(10f, (cam.Position - cam.Target).Length(), 0.001f, "orbit preserves distance");

            cam.Yaw = 0f;
            cam.Pitch = 0f;
            cam.Distance = 10f;
            Assert.True(cam.WorldToScreen(Vec3.Zero, 400, 300, out float sx, out float sy, out float d), "world to screen");
            Assert.Near(200f, sx, 0.5f, "target screen x");
            Assert.Near(150f, sy, 0.5f, "target screen y");

            Assert.True(cam.WorldToScreen(new Vec3(0, 1, 0), 400, 300, out float ux, out float uy, out float ud), "above world to screen");
            Assert.True(uy < 150f, "above point projects above center");

            cam.Reset();
            Assert.Near(-35f, cam.Yaw, 0.001f, "reset yaw");
            Assert.Near(25f, cam.Pitch, 0.001f, "reset pitch");
            Assert.Near(10f, cam.Distance, 0.001f, "reset distance");
            Assert.Near(0f, cam.Target.X, 0.001f, "reset target x");

            cam.Yaw = 0f;
            cam.Pitch = 30f;
            cam.GetWorldRay(new Point(200, 150), 400, 300, out Vec3 origin, out Vec3 dir);
            Assert.Near(0f, dir.X, 1e-3f, "center ray.x");
            Assert.True(dir.Z < 0f, "center ray points into scene");
        }
    }
}
```

Modify `TestRunner.cs` to add `CameraTests.Run();` after `MathTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `VogueCamera`。

- [ ] **Step 3: 实现相机**

Create `VogueControl.Controls/Engine/VogueCamera.cs`:
```csharp
using System;
using System.Drawing;

namespace VogueControl
{
    public sealed class VogueCamera
    {
        public const float DefaultYaw = -35f;
        public const float DefaultPitch = 25f;
        public const float DefaultDistance = 10f;

        private Vec3 _target = Vec3.Zero;
        private float _yaw = DefaultYaw;
        private float _pitch = DefaultPitch;
        private float _distance = DefaultDistance;
        private float _fov = 45f;
        private float _nearPlane = 0.1f;
        private float _farPlane = 1000f;
        private Mat4 _view;
        private bool _viewDirty = true;

        public Vec3 Target
        {
            get { return _target; }
            set { _target = value; _viewDirty = true; }
        }

        public float Yaw
        {
            get { return _yaw; }
            set { _yaw = value; _viewDirty = true; }
        }

        public float Pitch
        {
            get { return _pitch; }
            set { _pitch = Clamp(value, -89f, 89f); _viewDirty = true; }
        }

        public float Distance
        {
            get { return _distance; }
            set { _distance = Clamp(value, NearPlane * 2f, 10000f); _viewDirty = true; }
        }

        public float Fov
        {
            get { return _fov; }
            set { _fov = Clamp(value, 10f, 120f); }
        }

        public float NearPlane
        {
            get { return _nearPlane; }
            set { _nearPlane = Math.Max(0.001f, value); }
        }

        public float FarPlane
        {
            get { return _farPlane; }
            set { _farPlane = Math.Max(NearPlane + 1f, value); }
        }

        public Vec3 Position
        {
            get
            {
                float yaw = _yaw * (float)Math.PI / 180f;
                float pitch = _pitch * (float)Math.PI / 180f;
                float cp = (float)Math.Cos(pitch);
                return _target + new Vec3(
                    _distance * cp * (float)Math.Sin(yaw),
                    _distance * (float)Math.Sin(pitch),
                    _distance * cp * (float)Math.Cos(yaw));
            }
        }

        public Vec3 Forward { get { return (_target - Position).Normalize(); } }
        public Vec3 Right { get { return Vec3.Cross(Forward, Vec3.Up).Normalize(); } }
        public Vec3 Up { get { return Vec3.Cross(Right, Forward).Normalize(); } }

        public Mat4 ViewMatrix
        {
            get
            {
                if (_viewDirty)
                {
                    _view = Mat4.LookAt(Position, _target, Vec3.Up);
                    _viewDirty = false;
                }
                return _view;
            }
        }

        public Mat4 GetProjectionMatrix(int width, int height)
        {
            float aspect = height <= 0 ? 1f : width / (float)height;
            return Mat4.PerspectiveFieldOfView(_fov, aspect, _nearPlane, _farPlane);
        }

        public void Orbit(float deltaYaw, float deltaPitch)
        {
            Yaw = _yaw + deltaYaw;
            Pitch = _pitch + deltaPitch;
        }

        public void Zoom(float factor)
        {
            Distance = _distance * factor;
        }

        public void Pan(float deltaXPixels, float deltaYPixels)
        {
            float scale = _distance * 0.0016f;
            Target = _target + Right * (-deltaXPixels * scale) + Up * (deltaYPixels * scale);
        }

        public void Reset()
        {
            _target = Vec3.Zero;
            _yaw = DefaultYaw;
            _pitch = DefaultPitch;
            _distance = DefaultDistance;
            _fov = 45f;
            _nearPlane = 0.1f;
            _farPlane = 1000f;
            _viewDirty = true;
        }

        public void Frame(Vec3 center, float radius)
        {
            _target = center;
            float r = Math.Max(0.5f, radius);
            _distance = r / (float)Math.Tan(_fov * (float)Math.PI / 360f) * 1.35f;
            _viewDirty = true;
        }

        public bool WorldToScreen(Vec3 world, int width, int height, out float screenX, out float screenY, out float depth)
        {
            screenX = 0f;
            screenY = 0f;
            depth = 0f;
            Vec3 view = ViewMatrix.TransformPoint(world);
            if (view.Z > -_nearPlane)
            {
                return false;
            }
            float w = -view.Z;
            if (w <= 1e-5f)
            {
                return false;
            }
            Vec3 clip = GetProjectionMatrix(width, height).TransformPoint(view);
            float nx = clip.X / w;
            float ny = clip.Y / w;
            float nz = clip.Z / w;
            screenX = (nx + 1f) * 0.5f * width;
            screenY = (1f - ny) * 0.5f * height;
            depth = nz;
            return true;
        }

        public void GetWorldRay(int pixelX, int pixelY, int width, int height, out Vec3 origin, out Vec3 direction)
        {
            float nx = 2f * pixelX / width - 1f;
            float ny = 1f - 2f * pixelY / height;
            float aspect = height <= 0 ? 1f : width / (float)height;
            float tanHalf = (float)Math.Tan(_fov * (float)Math.PI / 360f);
            origin = Position;
            direction = (Right * (nx * tanHalf * aspect) + Up * (ny * tanHalf) + Forward).Normalize();
        }

        private static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add orbit camera with projection and picking ray" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 3: 网格与几何构建器

**Files:**
- Create: `VogueControl.Controls/Engine/VogueMesh.cs`
- Create: `VogueControl.Tests/MeshTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/MeshTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class MeshTests
    {
        public static void Run()
        {
            VogueMesh box = VogueMesh.BuildBox(Vec3.Zero, new Vec3(2, 4, 6), Color.White);
            Assert.Equal(12, box.TriangleCount, "box triangle count");
            Assert.Equal(24, box.Positions.Length, "box vertex count");
            Assert.Near(1f, box.BoundsMax.X, 1e-5f, "box bounds max x");
            Assert.Near(2f, box.BoundsMax.Y, 1e-5f, "box bounds max y");
            Assert.Near(3f, box.BoundsMax.Z, 1e-5f, "box bounds max z");
            Assert.Near(-1f, box.BoundsMin.X, 1e-5f, "box bounds min x");

            float[,] heights = new float[3, 3]
            {
                { 0f, 0f, 0f },
                { 0f, 1f, 0f },
                { 0f, 0f, 0f }
            };
            VogueMesh grid = VogueMesh.BuildSurfaceGrid(heights, -1f, 1f, -1f, 1f, Color.Black, Color.White);
            Assert.Equal(16, grid.TriangleCount, "surface triangle count");
            Assert.Equal(9, grid.Positions.Length, "surface vertex count");
            Assert.Near(1f, grid.BoundsMax.Z, 1e-5f, "surface max height");

            float[,] holed = new float[3, 3]
            {
                { 0f, 0f, 0f },
                { 0f, float.NaN, 0f },
                { 0f, 0f, 0f }
            };
            VogueMesh holeMesh = VogueMesh.BuildSurfaceGrid(holed, -1f, 1f, -1f, 1f, Color.Black, Color.White);
            Assert.Equal(8, holeMesh.TriangleCount, "surface skips triangles touching NaN");

            VogueMesh disc = VogueMesh.BuildDisc(0f, 1f, 0f, -0.2f, 0f, (float)Math.PI * 2f, 16, Color.Gold);
            Assert.True(disc.TriangleCount > 50, "disc triangle count");
            for (int i = 0; i < disc.Normals.Length; i++)
            {
                Assert.Near(1f, disc.Normals[i].Length(), 1e-4f, "disc normal unit length " + i);
            }

            VogueMesh donut = VogueMesh.BuildDisc(0.45f, 1f, 0f, -0.2f, 0f, (float)Math.PI * 2f, 16, Color.Gold);
            Assert.True(donut.TriangleCount > disc.TriangleCount, "donut has inner wall");
        }
    }
}
```

Modify `TestRunner.cs` to add `MeshTests.Run();` after `CameraTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `VogueMesh`。

- [ ] **Step 3: 实现网格与构建器**

Create `VogueControl.Controls/Engine/VogueMesh.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Drawing;

namespace VogueControl
{
    public sealed class VogueMesh
    {
        public Vec3[] Positions = Array.Empty<Vec3>();
        public Vec3[] Normals = Array.Empty<Vec3>();
        public int[] Colors = Array.Empty<int>();
        public int[] Indices = Array.Empty<int>();
        public Vec3 BoundsMin;
        public Vec3 BoundsMax;

        public int TriangleCount { get { return Indices.Length / 3; } }

        public static VogueMesh BuildBox(Vec3 center, Vec3 size, Color color)
        {
            MeshBuilder b = new MeshBuilder();
            float hx = Math.Abs(size.X) * 0.5f;
            float hy = Math.Abs(size.Y) * 0.5f;
            float hz = Math.Abs(size.Z) * 0.5f;
            int top = color.ToArgb();
            int side = Shade(top, 0.78f);
            int bottom = Shade(top, 0.55f);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z + hz),
                Vec3.UnitZ, top);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z - hz),
                -Vec3.UnitZ, bottom);

            b.Quad(
                new Vec3(center.X + hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z + hz),
                Vec3.UnitX, side);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X - hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z - hz),
                -Vec3.UnitX, side);

            b.Quad(
                new Vec3(center.X - hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z - hz),
                Vec3.UnitY, side);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y - hy, center.Z + hz),
                -Vec3.UnitY, side);

            return b.Build();
        }

        public static VogueMesh BuildSurfaceGrid(
            float[,] heights, float xMin, float xMax, float yMin, float yMax,
            Color lowColor, Color highColor)
        {
            if (heights == null)
            {
                return new VogueMesh();
            }
            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            if (rows < 2 || cols < 2)
            {
                return new VogueMesh();
            }

            float zMin = float.MaxValue;
            float zMax = float.MinValue;
            bool anyValid = false;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float v = heights[r, c];
                    if (IsFinite(v))
                    {
                        anyValid = true;
                        if (v < zMin) zMin = v;
                        if (v > zMax) zMax = v;
                    }
                }
            }
            if (!anyValid)
            {
                return new VogueMesh();
            }

            int vertexCount = rows * cols;
            Vec3[] positions = new Vec3[vertexCount];
            Vec3[] normals = new Vec3[vertexCount];
            int[] colors = new int[vertexCount];
            float dx = (xMax - xMin) / (cols - 1);
            float dy = (yMax - yMin) / (rows - 1);
            int lowArgb = lowColor.ToArgb();
            int highArgb = highColor.ToArgb();

            for (int r = 0; r < rows; r++)
            {
                float y = yMin + dy * r;
                for (int c = 0; c < cols; c++)
                {
                    int i = r * cols + c;
                    float raw = heights[r, c];
                    float z = IsFinite(raw) ? raw : 0f;
                    float x = xMin + dx * c;
                    positions[i] = new Vec3(x, y, z);

                    int c0 = Math.Max(0, c - 1);
                    int c1 = Math.Min(cols - 1, c + 1);
                    int r0 = Math.Max(0, r - 1);
                    int r1 = Math.Min(rows - 1, r + 1);
                    float hl = SafeHeight(heights, r, c0, z);
                    float hr = SafeHeight(heights, r, c1, z);
                    float hd = SafeHeight(heights, r0, c, z);
                    float hu = SafeHeight(heights, r1, c, z);
                    float dzdx = dx > 1e-6f && c1 != c0 ? (hr - hl) / ((c1 - c0) * dx) : 0f;
                    float dzdy = dy > 1e-6f && r1 != r0 ? (hu - hd) / ((r1 - r0) * dy) : 0f;
                    normals[i] = new Vec3(-dzdx, -dzdy, 1f).Normalize();

                    float t = zMax > zMin ? (z - zMin) / (zMax - zMin) : 0.5f;
                    colors[i] = LerpArgb(lowArgb, highArgb, t);
                }
            }

            int maxIndices = (rows - 1) * (cols - 1) * 6;
            int[] indices = new int[maxIndices];
            int k = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    if (!IsFinite(heights[r, c]) || !IsFinite(heights[r, c + 1]) ||
                        !IsFinite(heights[r + 1, c]) || !IsFinite(heights[r + 1, c + 1]))
                    {
                        continue;
                    }
                    int v00 = r * cols + c;
                    int v01 = v00 + 1;
                    int v10 = v00 + cols;
                    int v11 = v10 + 1;
                    indices[k++] = v00;
                    indices[k++] = v01;
                    indices[k++] = v11;
                    indices[k++] = v00;
                    indices[k++] = v11;
                    indices[k++] = v10;
                }
            }

            if (k == 0)
            {
                return new VogueMesh();
            }
            if (k < indices.Length)
            {
                Array.Resize(ref indices, k);
            }

            return new VogueMesh
            {
                Positions = positions,
                Normals = normals,
                Colors = colors,
                Indices = indices,
                BoundsMin = new Vec3(xMin, yMin, zMin),
                BoundsMax = new Vec3(xMax, yMax, zMax)
            };
        }

        public static VogueMesh BuildDisc(
            float innerRadius, float outerRadius,
            float topZ, float bottomZ,
            float startAngle, float sweepAngle,
            int segments, Color topColor)
        {
            MeshBuilder b = new MeshBuilder();
            if (outerRadius <= 0f || segments < 3 || Math.Abs(sweepAngle) < 1e-4f)
            {
                return b.Build();
            }

            innerRadius = Math.Max(0f, Math.Min(innerRadius, outerRadius * 0.95f));
            int top = topColor.ToArgb();
            int bottom = Shade(top, 0.45f);
            int wall = Shade(top, 0.68f);
            int count = Math.Max(3, segments);

            Vec3[] outerTop = new Vec3[count + 1];
            Vec3[] outerBottom = new Vec3[count + 1];
            Vec3[] innerTop = new Vec3[count + 1];
            Vec3[] innerBottom = new Vec3[count + 1];
            for (int i = 0; i <= count; i++)
            {
                float a = startAngle + sweepAngle * i / count;
                float ca = (float)Math.Cos(a);
                float sa = (float)Math.Sin(a);
                outerTop[i] = new Vec3(outerRadius * ca, outerRadius * sa, topZ);
                outerBottom[i] = new Vec3(outerRadius * ca, outerRadius * sa, bottomZ);
                innerTop[i] = new Vec3(innerRadius * ca, innerRadius * sa, topZ);
                innerBottom[i] = new Vec3(innerRadius * ca, innerRadius * sa, bottomZ);
            }

            Vec3 centerTop = new Vec3(0f, 0f, topZ);
            Vec3 centerBottom = new Vec3(0f, 0f, bottomZ);

            for (int i = 0; i < count; i++)
            {
                if (innerRadius > 1e-4f)
                {
                    b.Quad(outerTop[i], outerTop[i + 1], innerTop[i + 1], innerTop[i], Vec3.UnitZ, top);
                    b.Quad(outerBottom[i], innerBottom[i], innerBottom[i + 1], outerBottom[i + 1], -Vec3.UnitZ, bottom);
                }
                else
                {
                    b.Triangle(outerTop[i], outerTop[i + 1], centerTop, Vec3.UnitZ, top);
                    b.Triangle(outerBottom[i], centerBottom, outerBottom[i + 1], -Vec3.UnitZ, bottom);
                }

                float mid = startAngle + sweepAngle * (i + 0.5f) / count;
                Vec3 radial = new Vec3((float)Math.Cos(mid), (float)Math.Sin(mid), 0f);
                b.Quad(outerBottom[i], outerBottom[i + 1], outerTop[i + 1], outerTop[i], radial, wall);

                if (innerRadius > 1e-4f)
                {
                    b.Quad(innerBottom[i], innerTop[i], innerTop[i + 1], innerBottom[i + 1], -radial, wall);
                }
            }

            if (Math.Abs(sweepAngle) < (float)Math.PI * 2f - 0.01f)
            {
                float dir = sweepAngle >= 0f ? 1f : -1f;
                float a0 = startAngle;
                float a1 = startAngle + sweepAngle;
                Vec3 t0 = new Vec3(-(float)Math.Sin(a0), (float)Math.Cos(a0), 0f) * dir;
                Vec3 t1 = new Vec3(-(float)Math.Sin(a1), (float)Math.Cos(a1), 0f) * dir;

                Vec3 s0 = innerRadius > 1e-4f
                    ? new Vec3(innerRadius * (float)Math.Cos(a0), innerRadius * (float)Math.Sin(a0), 0f)
                    : new Vec3(0f, 0f, 0f);
                Vec3 e0 = new Vec3(outerRadius * (float)Math.Cos(a0), outerRadius * (float)Math.Sin(a0), 0f);
                Vec3 s1 = innerRadius > 1e-4f
                    ? new Vec3(innerRadius * (float)Math.Cos(a1), innerRadius * (float)Math.Sin(a1), 0f)
                    : new Vec3(0f, 0f, 0f);
                Vec3 e1 = new Vec3(outerRadius * (float)Math.Cos(a1), outerRadius * (float)Math.Sin(a1), 0f);

                b.Quad(
                    s0 + new Vec3(0f, 0f, bottomZ), e0 + new Vec3(0f, 0f, bottomZ),
                    e0 + new Vec3(0f, 0f, topZ), s0 + new Vec3(0f, 0f, topZ),
                    -t0, wall);
                b.Quad(
                    e1 + new Vec3(0f, 0f, bottomZ), s1 + new Vec3(0f, 0f, bottomZ),
                    s1 + new Vec3(0f, 0f, topZ), e1 + new Vec3(0f, 0f, topZ),
                    t1, wall);
            }

            return b.Build();
        }

        internal static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float SafeHeight(float[,] heights, int row, int col, float fallback)
        {
            float v = heights[row, col];
            return IsFinite(v) ? v : fallback;
        }

        internal static int LerpArgb(int a, int b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            int rr = (int)(((a >> 16) & 0xFF) * (1f - t) + ((b >> 16) & 0xFF) * t);
            int gg = (int)(((a >> 8) & 0xFF) * (1f - t) + ((b >> 8) & 0xFF) * t);
            int bb = (int)((a & 0xFF) * (1f - t) + (b & 0xFF) * t);
            return unchecked((int)0xFF000000) | (rr << 16) | (gg << 8) | bb;
        }

        internal static int Shade(int argb, float factor)
        {
            int r = ClampByte((int)(((argb >> 16) & 0xFF) * factor));
            int g = ClampByte((int)(((argb >> 8) & 0xFF) * factor));
            int b = ClampByte((int)((argb & 0xFF) * factor));
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private static int ClampByte(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }
    }

    internal sealed class MeshBuilder
    {
        private readonly List<Vec3> _positions = new List<Vec3>();
        private readonly List<Vec3> _normals = new List<Vec3>();
        private readonly List<int> _colors = new List<int>();
        private readonly List<int> _indices = new List<int>();

        public void Triangle(Vec3 a, Vec3 b, Vec3 c, Vec3 normal, int color)
        {
            int start = _positions.Count;
            Add(a, normal, color);
            Add(b, normal, color);
            Add(c, normal, color);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
        }

        public void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 normal, int color)
        {
            int start = _positions.Count;
            Add(a, normal, color);
            Add(b, normal, color);
            Add(c, normal, color);
            Add(d, normal, color);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 3);
        }

        private void Add(Vec3 position, Vec3 normal, int color)
        {
            _positions.Add(position);
            _normals.Add(normal);
            _colors.Add(color);
        }

        public VogueMesh Build()
        {
            if (_positions.Count == 0)
            {
                return new VogueMesh();
            }

            Vec3 min = _positions[0];
            Vec3 max = _positions[0];
            for (int i = 1; i < _positions.Count; i++)
            {
                Vec3 p = _positions[i];
                if (p.X < min.X) min.X = p.X;
                if (p.Y < min.Y) min.Y = p.Y;
                if (p.Z < min.Z) min.Z = p.Z;
                if (p.X > max.X) max.X = p.X;
                if (p.Y > max.Y) max.Y = p.Y;
                if (p.Z > max.Z) max.Z = p.Z;
            }

            return new VogueMesh
            {
                Positions = _positions.ToArray(),
                Normals = _normals.ToArray(),
                Colors = _colors.ToArray(),
                Indices = _indices.ToArray(),
                BoundsMin = min,
                BoundsMax = max
            };
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add mesh builders for surface, box and disc" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 4: 主题、场景与图元

**Files:**
- Create: `VogueControl.Controls/VogueTheme.cs`
- Create: `VogueControl.Controls/Engine/VogueScene.cs`

- [ ] **Step 1: 实现主题**

Create `VogueControl.Controls/VogueTheme.cs`:
```csharp
using System.Drawing;

namespace VogueControl
{
    public sealed class VogueTheme
    {
        public Color BackgroundTop = Color.FromArgb(11, 11, 15);
        public Color BackgroundBottom = Color.FromArgb(20, 16, 24);
        public Color Surface = Color.FromArgb(26, 23, 32);
        public Color Grid = Color.FromArgb(42, 39, 51);
        public Color Axis = Color.FromArgb(58, 53, 69);
        public Color Text = Color.FromArgb(237, 230, 214);
        public Color TextMuted = Color.FromArgb(154, 146, 132);
        public Color Accent = Color.FromArgb(212, 175, 55);
        public Color AccentSoft = Color.FromArgb(240, 213, 140);
        public Color Highlight = Color.FromArgb(247, 231, 180);

        public Color[] SeriesPalette =
        {
            Color.FromArgb(212, 175, 55),
            Color.FromArgb(183, 110, 121),
            Color.FromArgb(140, 98, 57),
            Color.FromArgb(91, 75, 138),
            Color.FromArgb(122, 46, 63),
            Color.FromArgb(200, 198, 192)
        };

        public Color SeriesColor(int index)
        {
            if (SeriesPalette == null || SeriesPalette.Length == 0)
            {
                return Accent;
            }
            int i = index % SeriesPalette.Length;
            if (i < 0) i += SeriesPalette.Length;
            return SeriesPalette[i];
        }
    }
}
```

- [ ] **Step 2: 实现场景与图元**

Create `VogueControl.Controls/Engine/VogueScene.cs`:
```csharp
using System.Collections.Generic;

namespace VogueControl
{
    public sealed class VogueScene
    {
        public List<VogueMeshInstance> Meshes { get; } = new List<VogueMeshInstance>();
        public List<VogueLine3D> Lines { get; } = new List<VogueLine3D>();
        public List<VoguePointSprite> Points { get; } = new List<VoguePointSprite>();

        public Vec3 AmbientColor = new Vec3(0.45f, 0.42f, 0.36f);
        public float AmbientIntensity = 0.55f;
        public Vec3 LightDirection = new Vec3(-0.35f, -0.85f, -0.4f).Normalize();
        public Vec3 LightColor = new Vec3(1f, 0.92f, 0.75f);
        public float LightIntensity = 0.95f;
        public Vec3 RimColor = new Vec3(1f, 0.82f, 0.35f);
        public float RimIntensity = 0.5f;

        public int FogColor = unchecked((int)0xFF141018);
        public float FogStart = 6f;
        public float FogEnd = 80f;

        public void Clear()
        {
            Meshes.Clear();
            Lines.Clear();
            Points.Clear();
        }
    }

    public sealed class VogueMeshInstance
    {
        public VogueMesh Mesh;
        public Mat4 Transform = Mat4.Identity;
        public VogueMaterial Material = new VogueMaterial();
    }

    public sealed class VogueMaterial
    {
        public int BaseColor = unchecked((int)0xFFFFFFFF);
        public float Specular = 0.12f;
        public float Shininess = 24f;
        public float Opacity = 1f;
        public bool DoubleSided;
    }

    public struct VogueLine3D
    {
        public Vec3 Start;
        public Vec3 End;
        public float WidthPixels;
        public int Color;
        public float DepthBias;
    }

    public struct VoguePointSprite
    {
        public Vec3 Position;
        public float SizePixels;
        public int Color;
        public int BorderColor;
        public float DepthBias;
    }
}
```

- [ ] **Step 3: 验证构建**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: `Build succeeded.`

- [ ] **Step 4: 提交**

Run:
```bash
git add -A
git commit -m "feat: add black-gold theme and 3d scene primitives" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 5: Z 缓冲软件渲染器

**Files:**
- Create: `VogueControl.Controls/Engine/VogueRenderer.cs`
- Create: `VogueControl.Tests/RendererTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/RendererTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class RendererTests
    {
        private const int White = unchecked((int)0xFFFFFFFF);
        private const int Red = unchecked((int)0xFFFF3030);
        private const int Green = unchecked((int)0xFF30FF60);

        public static void Run()
        {
            VogueCamera camera = new VogueCamera
            {
                Yaw = 0f,
                Pitch = 0f,
                Distance = 5f,
                Target = Vec3.Zero
            };

            using (Bitmap bmp = Render(Scene(Triangle(0f, false, White), White), camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > 200 && center.G > 200 && center.B > 200, "triangle center is lit");
                int covered = CountBright(bmp);
                Assert.True(covered > 1000, "triangle covers pixels, got " + covered);
            }

            VogueScene layers = new VogueScene();
            ApplyFlatLighting(layers);
            layers.Meshes.Add(new VogueMeshInstance { Mesh = Triangle(-0.2f, false, Green), Material = new VogueMaterial { BaseColor = Green } });
            layers.Meshes.Add(new VogueMeshInstance { Mesh = Triangle(0.2f, false, Red), Material = new VogueMaterial { BaseColor = Red } });
            using (Bitmap bmp = Render(layers, camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > center.G, "z buffer keeps nearer red on top");
            }

            using (Bitmap bmp = Render(Scene(Triangle(0f, true, White), White), camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R < 60 && center.G < 60 && center.B < 60, "back face is culled");
            }

            using (Bitmap bmp = Render(Scene(Triangle(10f, false, White), White), camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R < 60 && center.G < 60 && center.B < 60, "triangle behind camera is clipped");
            }

            VogueScene lineScene = new VogueScene();
            ApplyFlatLighting(lineScene);
            lineScene.Lines.Add(new VogueLine3D
            {
                Start = new Vec3(-1f, 0f, 0f),
                End = new Vec3(1f, 0f, 0f),
                WidthPixels = 6f,
                Color = White
            });
            using (Bitmap bmp = Render(lineScene, camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > 150, "3d line renders at center");
            }

            VogueScene pointScene = new VogueScene();
            ApplyFlatLighting(pointScene);
            pointScene.Points.Add(new VoguePointSprite
            {
                Position = Vec3.Zero,
                SizePixels = 12f,
                Color = White,
                BorderColor = Red
            });
            using (Bitmap bmp = Render(pointScene, camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > 150 && center.G > 150, "point sprite renders at center");
            }
        }

        private static VogueScene Scene(VogueMesh mesh, int color)
        {
            VogueScene scene = new VogueScene();
            ApplyFlatLighting(scene);
            scene.Meshes.Add(new VogueMeshInstance { Mesh = mesh, Material = new VogueMaterial { BaseColor = color } });
            return scene;
        }

        private static void ApplyFlatLighting(VogueScene scene)
        {
            scene.AmbientColor = Vec3.One;
            scene.AmbientIntensity = 1f;
            scene.LightIntensity = 0f;
            scene.RimIntensity = 0f;
            scene.FogStart = 1000f;
            scene.FogEnd = 1001f;
        }

        private static VogueMesh Triangle(float z, bool reverse, int color)
        {
            Vec3[] points =
            {
                new Vec3(-1f, -1f, z),
                new Vec3(1f, -1f, z),
                new Vec3(0f, 1f, z)
            };
            if (reverse)
            {
                Vec3 tmp = points[1];
                points[1] = points[2];
                points[2] = tmp;
            }
            Vec3 normal = reverse ? -Vec3.UnitZ : Vec3.UnitZ;
            return new VogueMesh
            {
                Positions = points,
                Normals = new[] { normal, normal, normal },
                Colors = new[] { color, color, color },
                Indices = new[] { 0, 1, 2 },
                BoundsMin = new Vec3(-1f, -1f, z),
                BoundsMax = new Vec3(1f, 1f, z)
            };
        }

        private static Bitmap Render(VogueScene scene, VogueCamera camera)
        {
            Bitmap bmp = new Bitmap(200, 200);
            VogueRenderer renderer = new VogueRenderer();
            try
            {
                renderer.Render(scene, camera, new VogueTheme(), 200, 200, 1f, bmp);
            }
            finally
            {
                renderer.Dispose();
            }
            return bmp;
        }

        private static int CountBright(Bitmap bmp)
        {
            int count = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.R > 100 && c.G > 100 && c.B > 100)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
```

Modify `TestRunner.cs` to add `RendererTests.Run();` after `MeshTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `VogueRenderer`。

- [ ] **Step 3: 实现渲染器**

Create `VogueControl.Controls/Engine/VogueRenderer.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace VogueControl
{
    public sealed class VogueRenderer : IDisposable
    {
        private int _width;
        private int _height;
        private int[] _color = Array.Empty<int>();
        private float[] _depth = Array.Empty<float>();
        private Bitmap _buffer;
        private readonly List<ProjectedTriangle> _opaque = new List<ProjectedTriangle>(8192);
        private readonly List<ProjectedTriangle> _transparent = new List<ProjectedTriangle>(2048);
        private Vec3[] _scratchPosition = Array.Empty<Vec3>();
        private Vec3[] _scratchNormal = Array.Empty<Vec3>();
        private int[] _scratchColor = Array.Empty<int>();
        private readonly ClipVertex[] _clipInput = new ClipVertex[3];
        private readonly ClipVertex[] _clipOutput = new ClipVertex[8];
        private readonly VogueMaterial _fallbackMaterial = new VogueMaterial();

        public int Width { get { return _width; } }
        public int Height { get { return _height; } }
        public int TriangleCount { get; private set; }
        public double LastRenderMilliseconds { get; private set; }

        private struct ClipVertex
        {
            public Vec3 View;
            public int Color;
        }

        private struct ProjectedVertex
        {
            public float X;
            public float Y;
            public float Depth;
            public int Color;
        }

        private struct ProjectedTriangle
        {
            public ProjectedVertex A;
            public ProjectedVertex B;
            public ProjectedVertex C;
            public bool Transparent;
            public float SortDepth;
        }

        public void Render(
            VogueScene scene, VogueCamera camera, VogueTheme theme,
            int targetWidth, int targetHeight, float supersample, Bitmap target)
        {
            if (scene == null || camera == null || target == null || targetWidth <= 0 || targetHeight <= 0)
            {
                return;
            }

            Stopwatch watch = Stopwatch.StartNew();
            float scale = supersample;
            if (scale < 1f) scale = 1f;
            if (scale > 2f) scale = 2f;
            int w = Math.Max(1, (int)(targetWidth * scale));
            int h = Math.Max(1, (int)(targetHeight * scale));
            EnsureSize(w, h);

            VogueTheme effectiveTheme = theme ?? new VogueTheme();
            Clear(effectiveTheme);
            _opaque.Clear();
            _transparent.Clear();

            Mat4 view = camera.ViewMatrix;
            Mat4 projection = camera.GetProjectionMatrix(w, h);
            Vec3 light = scene.LightDirection.Normalize();

            for (int i = 0; i < scene.Meshes.Count; i++)
            {
                VogueMeshInstance instance = scene.Meshes[i];
                if (instance != null && instance.Mesh != null)
                {
                    EmitMesh(scene, camera, instance, view, projection, w, h, light);
                }
            }
            for (int i = 0; i < scene.Lines.Count; i++)
            {
                EmitLine(camera, scene.Lines[i], view, projection, w, h);
            }
            for (int i = 0; i < scene.Points.Count; i++)
            {
                EmitPoint(camera, scene.Points[i], view, projection, w, h);
            }

            for (int i = 0; i < _opaque.Count; i++)
            {
                Rasterize(_opaque[i]);
            }
            _transparent.Sort(CompareTransparent);
            for (int i = 0; i < _transparent.Count; i++)
            {
                Rasterize(_transparent[i]);
            }

            TriangleCount = _opaque.Count + _transparent.Count;
            Blit(target, targetWidth, targetHeight);
            watch.Stop();
            LastRenderMilliseconds = watch.Elapsed.TotalMilliseconds;
        }

        private static int CompareTransparent(ProjectedTriangle a, ProjectedTriangle b)
        {
            return b.SortDepth.CompareTo(a.SortDepth);
        }

        private void EnsureSize(int width, int height)
        {
            if (_width == width && _height == height && _buffer != null)
            {
                return;
            }
            _width = width;
            _height = height;
            _color = new int[width * height];
            _depth = new float[width * height];
            if (_buffer != null)
            {
                _buffer.Dispose();
            }
            _buffer = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        }

        private void EnsureScratch(int count)
        {
            if (_scratchPosition.Length >= count)
            {
                return;
            }
            _scratchPosition = new Vec3[count];
            _scratchNormal = new Vec3[count];
            _scratchColor = new int[count];
        }

        private void Clear(VogueTheme theme)
        {
            int top = theme.BackgroundTop.ToArgb();
            int bottom = theme.BackgroundBottom.ToArgb();
            for (int y = 0; y < _height; y++)
            {
                float t = _height > 1 ? y / (float)(_height - 1) : 0f;
                int color = VogueMesh.LerpArgb(top, bottom, t);
                int offset = y * _width;
                for (int x = 0; x < _width; x++)
                {
                    _color[offset + x] = color;
                    _depth[offset + x] = 1f;
                }
            }
        }

        private void EmitMesh(
            VogueScene scene, VogueCamera camera, VogueMeshInstance instance,
            Mat4 view, Mat4 projection, int width, int height, Vec3 light)
        {
            VogueMesh mesh = instance.Mesh;
            Mat4 transform = instance.Transform;
            VogueMaterial material = instance.Material ?? _fallbackMaterial;
            Vec3 cameraPosition = camera.Position;
            int vertexCount = mesh.Positions.Length;
            EnsureScratch(vertexCount);
            bool hasNormals = mesh.Normals != null && mesh.Normals.Length == vertexCount;
            bool hasColors = mesh.Colors != null && mesh.Colors.Length == vertexCount;

            for (int i = 0; i < vertexCount; i++)
            {
                Vec3 world = transform.TransformPoint(mesh.Positions[i]);
                Vec3 normal = hasNormals
                    ? transform.TransformDirection(mesh.Normals[i]).Normalize()
                    : Vec3.UnitZ;
                Vec3 toCamera = (cameraPosition - world).Normalize();
                if (material.DoubleSided && Vec3.Dot(normal, toCamera) < 0f)
                {
                    normal = -normal;
                }
                int meshColor = hasColors ? mesh.Colors[i] : unchecked((int)0xFFFFFFFF);
                _scratchPosition[i] = world;
                _scratchNormal[i] = normal;
                _scratchColor[i] = LitColor(scene, material, normal, toCamera, meshColor, world, cameraPosition, light);
            }

            int[] indices = mesh.Indices;
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                int i0 = indices[i];
                int i1 = indices[i + 1];
                int i2 = indices[i + 2];
                if (i0 >= vertexCount || i1 >= vertexCount || i2 >= vertexCount)
                {
                    continue;
                }

                Vec3 p0 = _scratchPosition[i0];
                Vec3 p1 = _scratchPosition[i1];
                Vec3 p2 = _scratchPosition[i2];
                Vec3 faceNormal = Vec3.Cross(p1 - p0, p2 - p0);
                if (faceNormal.LengthSquared < 1e-12f)
                {
                    continue;
                }
                faceNormal = faceNormal.Normalize();
                Vec3 centroid = (p0 + p1 + p2) * 0.3333333f;
                Vec3 toCamera = (cameraPosition - centroid).Normalize();
                if (!material.DoubleSided && Vec3.Dot(faceNormal, toCamera) < 0f)
                {
                    continue;
                }

                _clipInput[0] = new ClipVertex { View = view.TransformPoint(p0), Color = _scratchColor[i0] };
                _clipInput[1] = new ClipVertex { View = view.TransformPoint(p1), Color = _scratchColor[i1] };
                _clipInput[2] = new ClipVertex { View = view.TransformPoint(p2), Color = _scratchColor[i2] };
                int clipped = ClipPolygon(_clipInput, 3, camera.NearPlane, _clipOutput);
                if (clipped < 3)
                {
                    continue;
                }

                bool transparent = material.Opacity < 0.999f;
                for (int j = 1; j < clipped - 1; j++)
                {
                    AddProjected(_clipOutput[0], _clipOutput[j], _clipOutput[j + 1], projection, width, height, transparent);
                }
            }
        }

        private static int LitColor(
            VogueScene scene, VogueMaterial material, Vec3 normal, Vec3 toCamera,
            int meshColor, Vec3 worldPosition, Vec3 cameraPosition, Vec3 light)
        {
            Vec3 baseColor = ColorToVec(material.BaseColor);
            Vec3 tint = ColorToVec(meshColor == 0 ? unchecked((int)0xFFFFFFFF) : meshColor);
            baseColor = new Vec3(baseColor.X * tint.X, baseColor.Y * tint.Y, baseColor.Z * tint.Z);

            float ndl = Math.Max(0f, Vec3.Dot(normal, -light));
            Vec3 ambient = scene.AmbientColor * scene.AmbientIntensity;
            Vec3 diffuse = scene.LightColor * (ndl * scene.LightIntensity);
            Vec3 lit = new Vec3(
                baseColor.X * (ambient.X + diffuse.X),
                baseColor.Y * (ambient.Y + diffuse.Y),
                baseColor.Z * (ambient.Z + diffuse.Z));

            float rim = (float)Math.Pow(1f - Math.Max(0f, Vec3.Dot(normal, toCamera)), 2f);
            lit = lit + scene.RimColor * (rim * scene.RimIntensity);

            if (material.Specular > 0f)
            {
                Vec3 halfVector = (toCamera + (-light)).Normalize();
                float spec = (float)Math.Pow(Math.Max(0f, Vec3.Dot(normal, halfVector)), Math.Max(1f, material.Shininess));
                lit = lit + new Vec3(spec * material.Specular, spec * material.Specular, spec * material.Specular);
            }

            float distance = (worldPosition - cameraPosition).Length();
            float fog = scene.FogEnd > scene.FogStart
                ? (distance - scene.FogStart) / (scene.FogEnd - scene.FogStart)
                : 0f;
            if (fog < 0f) fog = 0f;
            if (fog > 1f) fog = 1f;
            Vec3 fogColor = ColorToVec(scene.FogColor);
            lit = new Vec3(
                lit.X * (1f - fog) + fogColor.X * fog,
                lit.Y * (1f - fog) + fogColor.Y * fog,
                lit.Z * (1f - fog) + fogColor.Z * fog);

            return PackColor(lit, material.Opacity);
        }

        private static Vec3 ColorToVec(int argb)
        {
            return new Vec3(
                ((argb >> 16) & 0xFF) / 255f,
                ((argb >> 8) & 0xFF) / 255f,
                (argb & 0xFF) / 255f);
        }

        private static int PackColor(Vec3 color, float alpha)
        {
            int r = ClampByte((int)(Clamp01(color.X) * 255f));
            int g = ClampByte((int)(Clamp01(color.Y) * 255f));
            int b = ClampByte((int)(Clamp01(color.Z) * 255f));
            int a = ClampByte((int)(Clamp01(alpha) * 255f));
            return unchecked((int)((uint)a << 24 | (uint)r << 16 | (uint)g << 8 | (uint)b));
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        private static int ClampByte(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }

        private static int ClipPolygon(ClipVertex[] input, int count, float near, ClipVertex[] output)
        {
            int outCount = 0;
            ClipVertex previous = input[count - 1];
            bool previousInside = previous.View.Z <= -near;
            for (int i = 0; i < count; i++)
            {
                ClipVertex current = input[i];
                bool currentInside = current.View.Z <= -near;
                if (currentInside != previousInside)
                {
                    float denominator = current.View.Z - previous.View.Z;
                    float t = Math.Abs(denominator) > 1e-9f
                        ? (-near - previous.View.Z) / denominator
                        : 0f;
                    Vec3 point = previous.View + (current.View - previous.View) * t;
                    output[outCount++] = new ClipVertex
                    {
                        View = point,
                        Color = LerpColor(previous.Color, current.Color, t)
                    };
                }
                if (currentInside)
                {
                    output[outCount++] = current;
                }
                previous = current;
                previousInside = currentInside;
            }
            return outCount;
        }

        private void AddProjected(
            ClipVertex a, ClipVertex b, ClipVertex c,
            Mat4 projection, int width, int height, bool transparent)
        {
            if (!Project(a, projection, width, height, out ProjectedVertex pa)) return;
            if (!Project(b, projection, width, height, out ProjectedVertex pb)) return;
            if (!Project(c, projection, width, height, out ProjectedVertex pc)) return;
            Enqueue(pa, pb, pc, transparent);
        }

        private static bool Project(
            ClipVertex vertex, Mat4 projection, int width, int height, out ProjectedVertex projected)
        {
            projected = new ProjectedVertex();
            float clipW = -vertex.View.Z;
            if (clipW <= 1e-5f)
            {
                return false;
            }
            Vec3 clip = projection.TransformPoint(vertex.View);
            float nx = clip.X / clipW;
            float ny = clip.Y / clipW;
            float nz = clip.Z / clipW;
            projected.X = (nx + 1f) * 0.5f * width;
            projected.Y = (1f - ny) * 0.5f * height;
            projected.Depth = nz;
            projected.Color = vertex.Color;
            return true;
        }

        private static bool ProjectView(
            Vec3 viewPosition, Mat4 projection, int width, int height, out ProjectedVertex projected)
        {
            projected = new ProjectedVertex();
            float clipW = -viewPosition.Z;
            if (clipW <= 1e-5f)
            {
                return false;
            }
            Vec3 clip = projection.TransformPoint(viewPosition);
            float nx = clip.X / clipW;
            float ny = clip.Y / clipW;
            float nz = clip.Z / clipW;
            projected.X = (nx + 1f) * 0.5f * width;
            projected.Y = (1f - ny) * 0.5f * height;
            projected.Depth = nz;
            return true;
        }

        private void Enqueue(ProjectedVertex a, ProjectedVertex b, ProjectedVertex c, bool transparent)
        {
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (Math.Abs(area) < 0.01f)
            {
                return;
            }
            ProjectedTriangle triangle = new ProjectedTriangle
            {
                A = a,
                B = b,
                C = c,
                Transparent = transparent,
                SortDepth = (a.Depth + b.Depth + c.Depth) / 3f
            };
            if (transparent)
            {
                _transparent.Add(triangle);
            }
            else
            {
                _opaque.Add(triangle);
            }
        }

        private void EmitLine(
            VogueCamera camera, VogueLine3D line,
            Mat4 view, Mat4 projection, int width, int height)
        {
            Vec3 a = view.TransformPoint(line.Start);
            Vec3 b = view.TransformPoint(line.End);
            float near = camera.NearPlane;
            if (a.Z > -near && b.Z > -near)
            {
                return;
            }
            if (a.Z > -near)
            {
                float t = (-near - a.Z) / (b.Z - a.Z);
                a = a + (b - a) * t;
            }
            else if (b.Z > -near)
            {
                float t = (-near - b.Z) / (a.Z - b.Z);
                b = b + (a - b) * t;
            }
            if (!ProjectView(a, projection, width, height, out ProjectedVertex pa)) return;
            if (!ProjectView(b, projection, width, height, out ProjectedVertex pb)) return;

            float dx = pb.X - pa.X;
            float dy = pb.Y - pa.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.01f)
            {
                return;
            }
            float half = Math.Max(0.5f, line.WidthPixels * 0.5f);
            float px = -dy / length * half;
            float py = dx / length * half;
            float da = Math.Max(0f, pa.Depth - line.DepthBias);
            float db = Math.Max(0f, pb.Depth - line.DepthBias);
            int color = line.Color;
            ProjectedVertex a0 = new ProjectedVertex { X = pa.X - px, Y = pa.Y - py, Depth = da, Color = color };
            ProjectedVertex a1 = new ProjectedVertex { X = pa.X + px, Y = pa.Y + py, Depth = da, Color = color };
            ProjectedVertex b0 = new ProjectedVertex { X = pb.X - px, Y = pb.Y - py, Depth = db, Color = color };
            ProjectedVertex b1 = new ProjectedVertex { X = pb.X + px, Y = pb.Y + py, Depth = db, Color = color };
            bool transparent = ((color >> 24) & 0xFF) < 250;
            Enqueue(a0, a1, b1, transparent);
            Enqueue(a0, b1, b0, transparent);
        }

        private void EmitPoint(
            VogueCamera camera, VoguePointSprite sprite,
            Mat4 view, Mat4 projection, int width, int height)
        {
            Vec3 viewPosition = view.TransformPoint(sprite.Position);
            if (viewPosition.Z > -camera.NearPlane)
            {
                return;
            }
            if (!ProjectView(viewPosition, projection, width, height, out ProjectedVertex center))
            {
                return;
            }
            float half = Math.Max(1f, sprite.SizePixels * 0.5f);
            float depth = Math.Max(0f, center.Depth - sprite.DepthBias);
            int border = sprite.BorderColor;
            if (((border >> 24) & 0xFF) > 0)
            {
                EnqueueQuad(center.X, center.Y, half + 1.5f, Math.Min(1f, depth + 0.0008f), border);
            }
            EnqueueQuad(center.X, center.Y, half, depth, sprite.Color);
        }

        private void EnqueueQuad(float centerX, float centerY, float half, float depth, int color)
        {
            ProjectedVertex a = new ProjectedVertex { X = centerX - half, Y = centerY - half, Depth = depth, Color = color };
            ProjectedVertex b = new ProjectedVertex { X = centerX + half, Y = centerY - half, Depth = depth, Color = color };
            ProjectedVertex c = new ProjectedVertex { X = centerX + half, Y = centerY + half, Depth = depth, Color = color };
            ProjectedVertex d = new ProjectedVertex { X = centerX - half, Y = centerY + half, Depth = depth, Color = color };
            bool transparent = ((color >> 24) & 0xFF) < 250;
            Enqueue(a, b, c, transparent);
            Enqueue(a, c, d, transparent);
        }

        private void Rasterize(ProjectedTriangle triangle)
        {
            ProjectedVertex a = triangle.A;
            ProjectedVertex b = triangle.B;
            ProjectedVertex c = triangle.C;

            float area = Edge(a, b, c.X, c.Y);
            if (area < 0f)
            {
                ProjectedVertex tmp = b;
                b = c;
                c = tmp;
                area = -area;
            }
            if (area < 1e-4f)
            {
                return;
            }

            float minXf = Math.Min(a.X, Math.Min(b.X, c.X));
            float maxXf = Math.Max(a.X, Math.Max(b.X, c.X));
            float minYf = Math.Min(a.Y, Math.Min(b.Y, c.Y));
            float maxYf = Math.Max(a.Y, Math.Max(b.Y, c.Y));
            int minX = Math.Max(0, (int)Math.Floor(minXf));
            int maxX = Math.Min(_width - 1, (int)Math.Ceiling(maxXf));
            int minY = Math.Max(0, (int)Math.Floor(minYf));
            int maxY = Math.Min(_height - 1, (int)Math.Ceiling(maxYf));

            for (int y = minY; y <= maxY; y++)
            {
                int rowOffset = y * _width;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float w0 = Edge(b, c, px, py) / area;
                    float w1 = Edge(c, a, px, py) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < 0f || w1 < 0f || w2 < 0f)
                    {
                        continue;
                    }

                    float depth = a.Depth * w0 + b.Depth * w1 + c.Depth * w2;
                    int index = rowOffset + x;
                    if (depth > _depth[index] + 1e-6f)
                    {
                        continue;
                    }

                    int color = LerpColor3(a.Color, b.Color, c.Color, w0, w1, w2);
                    if (triangle.Transparent)
                    {
                        int alpha = (color >> 24) & 0xFF;
                        if (alpha == 0)
                        {
                            continue;
                        }
                        _color[index] = Blend(color, _color[index], alpha);
                    }
                    else
                    {
                        _color[index] = color;
                        _depth[index] = depth;
                    }
                }
            }
        }

        private static float Edge(ProjectedVertex a, ProjectedVertex b, float px, float py)
        {
            return (b.X - a.X) * (py - a.Y) - (b.Y - a.Y) * (px - a.X);
        }

        private static int LerpColor(int a, int b, float t)
        {
            int aa = (int)(((a >> 24) & 0xFF) * (1f - t) + ((b >> 24) & 0xFF) * t);
            int rr = (int)(((a >> 16) & 0xFF) * (1f - t) + ((b >> 16) & 0xFF) * t);
            int gg = (int)(((a >> 8) & 0xFF) * (1f - t) + ((b >> 8) & 0xFF) * t);
            int bb = (int)((a & 0xFF) * (1f - t) + (b & 0xFF) * t);
            return (aa << 24) | (rr << 16) | (gg << 8) | bb;
        }

        private static int LerpColor3(int c0, int c1, int c2, float w0, float w1, float w2)
        {
            int aa = ClampByte((int)(((c0 >> 24) & 0xFF) * w0 + ((c1 >> 24) & 0xFF) * w1 + ((c2 >> 24) & 0xFF) * w2));
            int rr = ClampByte((int)(((c0 >> 16) & 0xFF) * w0 + ((c1 >> 16) & 0xFF) * w1 + ((c2 >> 16) & 0xFF) * w2));
            int gg = ClampByte((int)(((c0 >> 8) & 0xFF) * w0 + ((c1 >> 8) & 0xFF) * w1 + ((c2 >> 8) & 0xFF) * w2));
            int bb = ClampByte((int)((c0 & 0xFF) * w0 + (c1 & 0xFF) * w1 + (c2 & 0xFF) * w2));
            return (aa << 24) | (rr << 16) | (gg << 8) | bb;
        }

        private static int Blend(int source, int destination, int alpha)
        {
            int sr = (source >> 16) & 0xFF;
            int sg = (source >> 8) & 0xFF;
            int sb = source & 0xFF;
            int dr = (destination >> 16) & 0xFF;
            int dg = (destination >> 8) & 0xFF;
            int db = destination & 0xFF;
            int r = (sr * alpha + dr * (255 - alpha)) / 255;
            int g = (sg * alpha + dg * (255 - alpha)) / 255;
            int b = (sb * alpha + db * (255 - alpha)) / 255;
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private void Blit(Bitmap target, int targetWidth, int targetHeight)
        {
            CopyBuffer(_buffer);
            if (target.Width == _width && target.Height == _height)
            {
                if (target != _buffer)
                {
                    CopyBuffer(target);
                }
                return;
            }
            using (Graphics g = Graphics.FromImage(target))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(_buffer, new Rectangle(0, 0, targetWidth, targetHeight));
            }
        }

        private void CopyBuffer(Bitmap target)
        {
            BitmapData data = target.LockBits(
                new Rectangle(0, 0, _width, _height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < _height; y++)
                {
                    IntPtr destination = IntPtr.Add(data.Scan0, y * data.Stride);
                    Marshal.Copy(_color, y * _width, destination, _width);
                }
            }
            finally
            {
                target.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            if (_buffer != null)
            {
                _buffer.Dispose();
                _buffer = null;
            }
            _color = Array.Empty<int>();
            _depth = Array.Empty<float>();
            _opaque.Clear();
            _transparent.Clear();
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add z-buffered software 3d renderer" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 6: 控件基类与输入/动画

**Files:**
- Create: `VogueControl.Controls/Vogue3DControl.cs`
- Create: `VogueControl.Controls/Properties/AssemblyInfo.cs`
- Create: `VogueControl.Tests/ControlTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Controls/Properties/AssemblyInfo.cs`:
```csharp
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("VogueControl.Tests")]
```

Create `VogueControl.Tests/ControlTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class ControlTests
    {
        private sealed class TestControl : Vogue3DControl
        {
            protected override void BuildScene()
            {
                Scene.Clear();
                Scene.AmbientColor = Vec3.One;
                Scene.AmbientIntensity = 1f;
                Scene.LightIntensity = 0f;
                Scene.RimIntensity = 0f;
                Scene.FogStart = 1000f;
                Scene.FogEnd = 1001f;
                VogueMesh mesh = new VogueMesh
                {
                    Positions = new[]
                    {
                        new Vec3(-1f, -1f, 0f),
                        new Vec3(1f, -1f, 0f),
                        new Vec3(0f, 1f, 0f)
                    },
                    Normals = new[] { Vec3.UnitZ, Vec3.UnitZ, Vec3.UnitZ },
                    Colors = new[]
                    {
                        unchecked((int)0xFFFFFFFF),
                        unchecked((int)0xFFFFFFFF),
                        unchecked((int)0xFFFFFFFF)
                    },
                    Indices = new[] { 0, 1, 2 },
                    BoundsMin = new Vec3(-1f, -1f, 0f),
                    BoundsMax = new Vec3(1f, 1f, 0f)
                };
                Scene.Meshes.Add(new VogueMeshInstance
                {
                    Mesh = mesh,
                    Material = new VogueMaterial { BaseColor = unchecked((int)0xFFFFFFFF) }
                });
            }
        }

        public static void Run()
        {
            using (TestControl control = new TestControl())
            {
                control.CameraYaw = 0f;
                control.CameraPitch = 0f;
                control.CameraDistance = 5f;
                using (Bitmap bmp = control.RenderToBitmap(200, 200))
                {
                    Assert.Equal(200, bmp.Width, "offscreen width");
                    Assert.Equal(200, bmp.Height, "offscreen height");
                    Color center = bmp.GetPixel(100, 100);
                    Assert.True(center.R > 200 && center.G > 200 && center.B > 200, "control renders dense geometry");
                }

                control.AutoRotate = true;
                control.RotationSpeed = 20f;
                Assert.True(control.AutoRotate, "auto rotate enabled");
                control.AutoRotate = false;
            }
        }
    }
}
```

Modify `TestRunner.cs` to add `ControlTests.Run();` after `RendererTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `Vogue3DControl`。

- [ ] **Step 3: 实现控件基类**

Create `VogueControl.Controls/Vogue3DControl.cs`:
```csharp
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace VogueControl
{
    public class Vogue3DControl : Control
    {
        protected readonly VogueScene Scene = new VogueScene();
        private readonly VogueCamera _camera = new VogueCamera();
        protected readonly VogueRenderer Renderer = new VogueRenderer();

        [Browsable(false)]
        public VogueCamera Camera
        {
            get { return _camera; }
        }

        private VogueTheme _theme = new VogueTheme();
        private Bitmap _frame;
        private readonly Timer _animationTimer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private bool _sceneDirty = true;
        private bool _dragging;
        private bool _panMode;
        private Point _lastMouse;
        private bool _autoRotate;
        private float _rotationSpeed = 18f;
        private float _supersample = 1.5f;
        private float _effectiveScale = 1.5f;
        private bool _adaptiveQuality = true;
        private int _slowFrames;
        private int _fastFrames;
        private bool _showFps;
        private int _targetFps = 60;
        private object _hoverTag;
        private Point _hoverPoint;
        private Font _fpsFont;
        private Brush _fpsBrush;
        private bool _animationRequested;

        public Vogue3DControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Color.FromArgb(11, 11, 15);
            Size = new Size(640, 420);
            TabStop = true;
            _animationTimer = new Timer { Interval = 16 };
            _animationTimer.Tick += OnAnimationTimerTick;
        }

        public VogueTheme Theme
        {
            get { return _theme; }
            set
            {
                _theme = value ?? new VogueTheme();
                OnThemeChanged();
                Invalidate();
            }
        }

        public bool AutoRotate
        {
            get { return _autoRotate; }
            set
            {
                _autoRotate = value;
                UpdateAnimationTimer();
            }
        }

        public float RotationSpeed
        {
            get { return _rotationSpeed; }
            set { _rotationSpeed = value < 0f ? 0f : value; }
        }

        public float Supersample
        {
            get { return _supersample; }
            set
            {
                _supersample = value < 1f ? 1f : (value > 2f ? 2f : value);
                _effectiveScale = _supersample;
                Invalidate();
            }
        }

        public bool AdaptiveQuality
        {
            get { return _adaptiveQuality; }
            set { _adaptiveQuality = value; }
        }

        public int TargetFps
        {
            get { return _targetFps; }
            set
            {
                _targetFps = value < 10 ? 10 : (value > 120 ? 120 : value);
                _animationTimer.Interval = Math.Max(1, 1000 / _targetFps);
            }
        }

        public bool ShowFps
        {
            get { return _showFps; }
            set { _showFps = value; Invalidate(); }
        }

        public float CameraYaw
        {
            get { return Camera.Yaw; }
            set { Camera.Yaw = value; Invalidate(); }
        }

        public float CameraPitch
        {
            get { return Camera.Pitch; }
            set { Camera.Pitch = value; Invalidate(); }
        }

        public float CameraDistance
        {
            get { return Camera.Distance; }
            set { Camera.Distance = value; Invalidate(); }
        }

        public double LastRenderMilliseconds { get { return Renderer.LastRenderMilliseconds; } }
        public object HoverTag { get { return _hoverTag; } }
        public Point HoverPoint { get { return _hoverPoint; } }

        public event EventHandler HoverChanged;

        public void MarkSceneDirty()
        {
            _sceneDirty = true;
            Invalidate();
        }

        protected void RequestAnimation()
        {
            _animationRequested = true;
            UpdateAnimationTimer();
        }

        protected void EndAnimation()
        {
            _animationRequested = false;
            UpdateAnimationTimer();
        }

        public virtual void ResetCamera()
        {
            Camera.Reset();
            Invalidate();
        }

        public Bitmap RenderToBitmap(int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                RenderFrame(g, width, height);
            }
            return bitmap;
        }

        protected virtual void BuildScene()
        {
        }

        protected virtual void DrawOverlay(Graphics g, int width, int height)
        {
        }

        protected virtual void OnThemeChanged()
        {
        }

        protected virtual void OnAnimationTick(float deltaSeconds)
        {
        }

        protected virtual bool HitTest(Point location, out object tag)
        {
            tag = null;
            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            RenderFrame(e.Graphics, ClientSize.Width, ClientSize.Height);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected void RenderFrame(Graphics g, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }
            if (_sceneDirty)
            {
                BuildScene();
                _sceneDirty = false;
            }
            EnsureFrame(width, height);
            float scale = _adaptiveQuality ? _effectiveScale : _supersample;
            Renderer.Render(Scene, Camera, _theme, width, height, scale, _frame);
            g.DrawImageUnscaled(_frame, 0, 0);
            DrawOverlay(g, width, height);
            DrawVignette(g, width, height);
            if (_showFps)
            {
                DrawFps(g, height);
            }
            if (_adaptiveQuality)
            {
                AdaptQuality();
            }
        }

        private void DrawVignette(Graphics g, int width, int height)
        {
            if (width < 16 || height < 16)
            {
                return;
            }
            int edge = Math.Max(8, Math.Min(width, height) / 14);
            Color dark = Color.FromArgb(45, 0, 0, 0);
            Color clear = Color.FromArgb(0, 0, 0, 0);
            using (LinearGradientBrush top = new LinearGradientBrush(
                new Rectangle(0, 0, width, edge), dark, clear, 90f))
            using (LinearGradientBrush bottom = new LinearGradientBrush(
                new Rectangle(0, height - edge, width, edge), clear, dark, 90f))
            using (LinearGradientBrush left = new LinearGradientBrush(
                new Rectangle(0, 0, edge, height), dark, clear, 0f))
            using (LinearGradientBrush right = new LinearGradientBrush(
                new Rectangle(width - edge, 0, edge, height), clear, dark, 0f))
            {
                g.FillRectangle(top, 0, 0, width, edge);
                g.FillRectangle(bottom, 0, height - edge, width, edge);
                g.FillRectangle(left, 0, 0, edge, height);
                g.FillRectangle(right, width - edge, 0, edge, height);
            }
        }

        private void EnsureFrame(int width, int height)
        {
            if (_frame != null && _frame.Width == width && _frame.Height == height)
            {
                return;
            }
            if (_frame != null)
            {
                _frame.Dispose();
            }
            _frame = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        }

        private void AdaptQuality()
        {
            double ms = Renderer.LastRenderMilliseconds;
            if (ms > 33.0)
            {
                _slowFrames++;
                _fastFrames = 0;
            }
            else if (ms < 16.0)
            {
                _fastFrames++;
                _slowFrames = 0;
            }
            else
            {
                _slowFrames = 0;
                _fastFrames = 0;
            }

            if (_slowFrames >= 3 && _effectiveScale > 1.0f)
            {
                _effectiveScale = Math.Max(1f, _effectiveScale - 0.25f);
                _slowFrames = 0;
            }
            else if (_fastFrames >= 20 && _effectiveScale < _supersample)
            {
                _effectiveScale = Math.Min(_supersample, _effectiveScale + 0.25f);
                _fastFrames = 0;
            }
        }

        private void DrawFps(Graphics g, int height)
        {
            if (_fpsFont == null)
            {
                _fpsFont = new Font("Consolas", 8.5f);
                _fpsBrush = new SolidBrush(Color.FromArgb(190, _theme.Text));
            }
            double ms = Renderer.LastRenderMilliseconds;
            string text = "render " + ms.ToString("0.0") + " ms  " + Renderer.Width + "x" + Renderer.Height;
            g.DrawString(text, _fpsFont, _fpsBrush, 8f, height - 20f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            _dragging = true;
            _lastMouse = e.Location;
            _panMode = e.Button == MouseButtons.Middle ||
                       (e.Button == MouseButtons.Left && (ModifierKeys & Keys.Shift) == Keys.Shift);
            Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                int dx = e.X - _lastMouse.X;
                int dy = e.Y - _lastMouse.Y;
                _lastMouse = e.Location;
                if (dx == 0 && dy == 0)
                {
                    return;
                }
                if (_panMode)
                {
                    Camera.Pan(dx, dy);
                }
                else
                {
                    Camera.Orbit(-dx * 0.45f, dy * 0.45f);
                }
                Invalidate();
                return;
            }

            if (HitTest(e.Location, out object tag))
            {
                _hoverPoint = e.Location;
                if (!Equals(tag, _hoverTag))
                {
                    _hoverTag = tag;
                    OnHoverChanged();
                    Invalidate();
                }
            }
            else if (_hoverTag != null)
            {
                _hoverTag = null;
                OnHoverChanged();
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverTag != null)
            {
                _hoverTag = null;
                OnHoverChanged();
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Camera.Zoom(e.Delta > 0 ? 0.9f : 1.1f);
            Invalidate();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            ResetCamera();
        }

        private void OnHoverChanged()
        {
            EventHandler handler = HoverChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void UpdateAnimationTimer()
        {
            if (_autoRotate || _animationRequested)
            {
                if (!_animationTimer.Enabled)
                {
                    _clock.Restart();
                    _animationTimer.Start();
                }
            }
            else
            {
                _animationTimer.Stop();
            }
        }

        private void OnAnimationTimerTick(object sender, EventArgs e)
        {
            float dt = (float)_clock.Elapsed.TotalSeconds;
            _clock.Restart();
            if (dt > 0.1f)
            {
                dt = 0.1f;
            }
            if (_autoRotate)
            {
                Camera.Orbit(_rotationSpeed * dt, 0f);
                Invalidate();
            }
            OnAnimationTick(dt);
            if (!_autoRotate && !_animationRequested)
            {
                _animationTimer.Stop();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animationTimer.Stop();
                _animationTimer.Dispose();
                if (_frame != null)
                {
                    _frame.Dispose();
                }
                if (_fpsFont != null)
                {
                    _fpsFont.Dispose();
                }
                if (_fpsBrush != null)
                {
                    _fpsBrush.Dispose();
                }
                Renderer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add 3d control base with camera input and animation" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 7: 图表数据模型与自动量程

**Files:**
- Create: `VogueControl.Controls/VogueChart3D.cs`
- Create: `VogueControl.Tests/ChartDataTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

本任务把图表拆成两个 partial 文件：`VogueChart3D.cs`（数据/属性/量程）与 `VogueChart3D.Render.cs`（场景与覆盖层，Task 8-9 创建）。

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/ChartDataTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class ChartDataTests
    {
        public static void Run()
        {
            VogueChart3D chart = new VogueChart3D();
            chart.ComputeRanges(out float x0, out float x1, out float y0, out float y1, out float z0, out float z1);
            Assert.Near(-1f, x0, 1e-4f, "empty xmin");
            Assert.Near(1f, x1, 1e-4f, "empty xmax");
            Assert.Near(-1f, z0, 1e-4f, "empty zmin");

            chart.Mode = VogueChart3DMode.Line;
            VogueSeries3D series = new VogueSeries3D { Name = "s" };
            series.Points.Add(new VoguePoint3D(1f, 2f, 3f, "a"));
            series.Points.Add(new VoguePoint3D(3f, 4f, 5f, "b"));
            series.Points.Add(new VoguePoint3D(float.NaN, 0f, 0f, "bad"));
            chart.Series.Add(series);
            chart.ComputeRanges(out x0, out x1, out y0, out y1, out z0, out z1);
            Assert.True(x0 < 1f && x1 > 3f, "line x range padded");
            Assert.True(y0 < 2f && y1 > 4f, "line y range padded");
            Assert.True(z0 < 3f && z1 > 5f, "line z range padded");
            Assert.True(!float.IsNaN(x0), "nan point ignored");

            chart.Mode = VogueChart3DMode.Bar;
            chart.ComputeRanges(out x0, out x1, out y0, out y1, out z0, out z1);
            Assert.True(z0 < 0f, "bar range includes zero baseline");
            Assert.True(z1 > 5f, "bar range keeps top");

            chart.Series.Clear();
            chart.Surface = new VogueSurfaceData
            {
                Heights = new float[2, 2]
                {
                    { -1f, 0f },
                    { 1f, 3f }
                },
                XMin = 0f,
                XMax = 2f,
                YMin = -1f,
                YMax = 1f
            };
            chart.Mode = VogueChart3DMode.Surface;
            chart.ComputeRanges(out x0, out x1, out y0, out y1, out z0, out z1);
            Assert.True(x0 < 0f && x1 > 2f, "surface x range padded");
            Assert.True(y0 < -1f && y1 > 1f, "surface y range padded");
            Assert.True(z0 < -1f && z1 > 3f, "surface z range padded");
        }
    }
}
```

Modify `TestRunner.cs` to add `ChartDataTests.Run();` after `ControlTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `VogueChart3D`。

- [ ] **Step 3: 实现数据模型**

Create `VogueControl.Controls/VogueChart3D.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace VogueControl
{
    public enum VogueChart3DMode
    {
        Line,
        Surface,
        Bar,
        Scatter
    }

    public struct VoguePoint3D
    {
        public float X;
        public float Y;
        public float Z;
        public string Label;

        public VoguePoint3D(float x, float y, float z, string label = null)
        {
            X = x;
            Y = y;
            Z = z;
            Label = label;
        }

        public bool IsFinite
        {
            get
            {
                return VogueMesh.IsFinite(X) && VogueMesh.IsFinite(Y) && VogueMesh.IsFinite(Z);
            }
        }
    }

    public sealed class VogueSeries3D
    {
        public string Name { get; set; }
        public Color Color { get; set; } = Color.Empty;
        public IList<VoguePoint3D> Points { get; } = new List<VoguePoint3D>();
    }

    public sealed class VogueSurfaceData
    {
        public float[,] Heights { get; set; }
        public float XMin { get; set; } = 0f;
        public float XMax { get; set; } = 1f;
        public float YMin { get; set; } = 0f;
        public float YMax { get; set; } = 1f;
        public Color LowColor { get; set; } = Color.Empty;
        public Color HighColor { get; set; } = Color.Empty;
    }

    internal sealed class VogueChartHit
    {
        public VogueSeries3D Series;
        public VoguePoint3D Point;
    }

    public sealed partial class VogueChart3D : Vogue3DControl
    {
        private readonly List<VogueSeries3D> _series = new List<VogueSeries3D>();
        private VogueChart3DMode _mode = VogueChart3DMode.Surface;
        private VogueSurfaceData _surface;
        private bool _showGrid = true;
        private bool _showLegend = true;
        private bool _showTooltip = true;
        private bool _showSurfaceWireframe;
        private int _gridPlaneCount = 5;
        private float _barWidth = 0.6f;
        private float _scatterSize = 6f;
        private float _lineWidth = 3f;
        private bool _autoFramePending = true;
        private float _xMin;
        private float _xMax;
        private float _yMin;
        private float _yMax;
        private float _zMin;
        private float _zMax;
        private float _groundZ;

        public IList<VogueSeries3D> Series
        {
            get { return _series; }
        }

        public VogueChart3DMode Mode
        {
            get { return _mode; }
            set
            {
                if (_mode == value)
                {
                    return;
                }
                _mode = value;
                DataChanged();
            }
        }

        public VogueSurfaceData Surface
        {
            get { return _surface; }
            set
            {
                _surface = value;
                DataChanged();
            }
        }

        public string XAxisTitle { get; set; } = "X";
        public string YAxisTitle { get; set; } = "Y";
        public string ZAxisTitle { get; set; } = "Z";

        public bool ShowGrid
        {
            get { return _showGrid; }
            set { _showGrid = value; MarkSceneDirty(); }
        }

        public bool ShowLegend
        {
            get { return _showLegend; }
            set { _showLegend = value; Invalidate(); }
        }

        public bool ShowTooltip
        {
            get { return _showTooltip; }
            set { _showTooltip = value; Invalidate(); }
        }

        public bool ShowSurfaceWireframe
        {
            get { return _showSurfaceWireframe; }
            set { _showSurfaceWireframe = value; Invalidate(); }
        }

        public int GridPlaneCount
        {
            get { return _gridPlaneCount; }
            set
            {
                _gridPlaneCount = value < 1 ? 1 : (value > 12 ? 12 : value);
                MarkSceneDirty();
            }
        }

        public float BarWidth
        {
            get { return _barWidth; }
            set
            {
                _barWidth = Math.Max(0.05f, value);
                MarkSceneDirty();
            }
        }

        public float ScatterSize
        {
            get { return _scatterSize; }
            set
            {
                _scatterSize = Math.Max(1f, value);
                MarkSceneDirty();
            }
        }

        public float LineWidth
        {
            get { return _lineWidth; }
            set
            {
                _lineWidth = Math.Max(1f, value);
                MarkSceneDirty();
            }
        }

        public void RefreshData()
        {
            DataChanged();
        }

        public override void ResetCamera()
        {
            Camera.Reset();
            _autoFramePending = true;
            MarkSceneDirty();
        }

        private void DataChanged()
        {
            _autoFramePending = true;
            MarkSceneDirty();
        }

        protected override bool HitTest(Point location, out object tag)
        {
            tag = null;
            float dpiScale = DeviceDpi / 96f;
            if (dpiScale < 1f) dpiScale = 1f;
            float hitRadius = 10f * dpiScale;
            float best = hitRadius * hitRadius;
            VogueChartHit bestHit = null;
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                for (int i = 0; i < series.Points.Count; i++)
                {
                    VoguePoint3D point = series.Points[i];
                    if (!point.IsFinite)
                    {
                        continue;
                    }
                    if (!Camera.WorldToScreen(DataToWorld(point.X, point.Y, point.Z), width, height, out float sx, out float sy, out float depth))
                    {
                        continue;
                    }
                    float dx = sx - location.X;
                    float dy = sy - location.Y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < best)
                    {
                        best = d2;
                        bestHit = new VogueChartHit { Series = series, Point = point };
                    }
                }
            }

            if (bestHit == null)
            {
                return false;
            }
            tag = bestHit;
            return true;
        }

        internal bool HasData()
        {
            if (_mode == VogueChart3DMode.Surface)
            {
                if (_surface == null || _surface.Heights == null)
                {
                    return false;
                }
                float[,] heights = _surface.Heights;
                if (heights.GetLength(0) < 2 || heights.GetLength(1) < 2)
                {
                    return false;
                }
                for (int r = 0; r < heights.GetLength(0); r++)
                {
                    for (int c = 0; c < heights.GetLength(1); c++)
                    {
                        if (VogueMesh.IsFinite(heights[r, c]))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }

            for (int s = 0; s < _series.Count; s++)
            {
                for (int i = 0; i < _series[s].Points.Count; i++)
                {
                    if (_series[s].Points[i].IsFinite)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        internal void ComputeRanges(
            out float xMin, out float xMax,
            out float yMin, out float yMax,
            out float zMin, out float zMax)
        {
            bool hasData = false;
            xMin = float.MaxValue;
            xMax = float.MinValue;
            yMin = float.MaxValue;
            yMax = float.MinValue;
            zMin = float.MaxValue;
            zMax = float.MinValue;

            if (_mode == VogueChart3DMode.Surface && _surface != null &&
                _surface.Heights != null && _surface.Heights.Length > 0)
            {
                xMin = _surface.XMin;
                xMax = _surface.XMax;
                yMin = _surface.YMin;
                yMax = _surface.YMax;
                hasData = true;

                float hMin = float.MaxValue;
                float hMax = float.MinValue;
                bool hasHeight = false;
                float[,] heights = _surface.Heights;
                for (int r = 0; r < heights.GetLength(0); r++)
                {
                    for (int c = 0; c < heights.GetLength(1); c++)
                    {
                        float v = heights[r, c];
                        if (!VogueMesh.IsFinite(v))
                        {
                            continue;
                        }
                        hasHeight = true;
                        if (v < hMin) hMin = v;
                        if (v > hMax) hMax = v;
                    }
                }
                zMin = hasHeight ? hMin : 0f;
                zMax = hasHeight ? hMax : 1f;
            }
            else
            {
                for (int s = 0; s < _series.Count; s++)
                {
                    VogueSeries3D series = _series[s];
                    for (int i = 0; i < series.Points.Count; i++)
                    {
                        VoguePoint3D p = series.Points[i];
                        if (!p.IsFinite)
                        {
                            continue;
                        }
                        hasData = true;
                        if (p.X < xMin) xMin = p.X;
                        if (p.X > xMax) xMax = p.X;
                        if (p.Y < yMin) yMin = p.Y;
                        if (p.Y > yMax) yMax = p.Y;
                        if (p.Z < zMin) zMin = p.Z;
                        if (p.Z > zMax) zMax = p.Z;
                    }
                }
            }

            if (!hasData)
            {
                xMin = -1f; xMax = 1f;
                yMin = -1f; yMax = 1f;
                zMin = -1f; zMax = 1f;
                return;
            }

            if (_mode == VogueChart3DMode.Bar)
            {
                zMin = Math.Min(0f, zMin);
                zMax = Math.Max(0f, zMax);
            }

            NormalizeRange(ref xMin, ref xMax);
            NormalizeRange(ref yMin, ref yMax);
            NormalizeRange(ref zMin, ref zMax);
        }

        private static void NormalizeRange(ref float min, ref float max)
        {
            if (!VogueMesh.IsFinite(min) || !VogueMesh.IsFinite(max) || max <= min)
            {
                float center = VogueMesh.IsFinite(min) && VogueMesh.IsFinite(max)
                    ? (min + max) * 0.5f
                    : 0f;
                min = center - 1f;
                max = center + 1f;
                return;
            }
            float padding = (max - min) * 0.06f;
            min -= padding;
            max += padding;
        }

        private void FrameData()
        {
            float cx = (_xMin + _xMax) * 0.5f;
            float cy = (_yMin + _yMax) * 0.5f;
            float cz = (_zMin + _zMax) * 0.5f;
            float rx = (_xMax - _xMin) * 0.5f;
            float ry = (_yMax - _yMin) * 0.5f;
            float rz = (_zMax - _zMin) * 0.5f;
            float radius = (float)Math.Sqrt(rx * rx + ry * ry + rz * rz);
            Camera.Frame(DataToWorld(cx, cy, cz), radius);
        }

        /// <summary>
        /// 图表数据坐标（X/Y 为平面，Z 为高度）映射到渲染世界坐标（+Y 为高度）。
        /// (x, y, z) -> (x, z, -y)，等价于绕 X 轴旋转 -90°。
        /// </summary>
        internal static Vec3 DataToWorld(float x, float y, float z)
        {
            return new Vec3(x, z, -y);
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add chart data model and auto range" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 8: 图表场景构建（轴/网格 + 四模式）

**Files:**
- Create: `VogueControl.Controls/VogueChart3D.Render.cs`
- Create: `VogueControl.Tests/ChartRenderTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/ChartRenderTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class ChartRenderTests
    {
        public static void Run()
        {
            using (VogueChart3D chart = new VogueChart3D())
            {
                chart.Surface = new VogueSurfaceData
                {
                    Heights = BuildHeights(9, 9),
                    XMin = -1f,
                    XMax = 1f,
                    YMin = -1f,
                    YMax = 1f
                };
                chart.Mode = VogueChart3DMode.Surface;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 2500, "surface chart renders pixels, got " + CountForeground(bmp));
                }

                chart.Surface = null;
                chart.Series.Clear();
                VogueSeries3D line = new VogueSeries3D { Name = "line" };
                for (int i = 0; i < 20; i++)
                {
                    line.Points.Add(new VoguePoint3D(i, (float)Math.Sin(i * 0.5f), i * 0.3f));
                }
                chart.Series.Add(line);
                chart.Mode = VogueChart3DMode.Line;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 600, "line chart renders pixels");
                }

                chart.Mode = VogueChart3DMode.Bar;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 600, "bar chart renders pixels");
                }

                chart.Mode = VogueChart3DMode.Scatter;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 300, "scatter chart renders pixels");
                }
            }
        }

        private static float[,] BuildHeights(int rows, int cols)
        {
            float[,] heights = new float[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float x = -1f + 2f * c / (cols - 1);
                    float y = -1f + 2f * r / (rows - 1);
                    heights[r, c] = (float)(Math.Sin(x * 3f) * Math.Cos(y * 3f));
                }
            }
            return heights;
        }

        private static int CountForeground(Bitmap bmp)
        {
            Color background = bmp.GetPixel(2, 2);
            int count = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    int diff = Math.Abs(c.R - background.R) + Math.Abs(c.G - background.G) + Math.Abs(c.B - background.B);
                    if (diff > 24)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
```

Modify `TestRunner.cs` to add `ChartRenderTests.Run();` after `ChartDataTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0115`：`VogueChart3D` 没有 `BuildScene` 重写（或渲染为空导致测试失败）。

- [ ] **Step 3: 实现场景构建**

Create `VogueControl.Controls/VogueChart3D.Render.cs`:
```csharp
using System;
using System.Drawing;

namespace VogueControl
{
    public sealed partial class VogueChart3D
    {
        private static readonly Mat4 DataTransform = Mat4.RotationX(-(float)Math.PI * 0.5f);

        protected override void OnThemeChanged()
        {
            MarkSceneDirty();
        }

        protected override void BuildScene()
        {
            Scene.Clear();
            ApplyThemeToScene();
            ComputeRanges(out _xMin, out _xMax, out _yMin, out _yMax, out _zMin, out _zMax);
            _groundZ = _zMin <= 0f && _zMax >= 0f ? 0f : _zMin;
            if (_autoFramePending)
            {
                FrameData();
                _autoFramePending = false;
            }

            BuildAxesAndGrid();
            switch (_mode)
            {
                case VogueChart3DMode.Surface:
                    BuildSurface();
                    break;
                case VogueChart3DMode.Line:
                    BuildLines();
                    break;
                case VogueChart3DMode.Bar:
                    BuildBars();
                    break;
                case VogueChart3DMode.Scatter:
                    BuildScatter();
                    break;
            }
        }

        private void ApplyThemeToScene()
        {
            Scene.FogColor = Theme.BackgroundBottom.ToArgb();
            Scene.RimColor = new Vec3(
                Theme.Accent.R / 255f,
                Theme.Accent.G / 255f,
                Theme.Accent.B / 255f);
            Scene.RimIntensity = 0.55f;
            Scene.LightIntensity = 0.95f;
            Scene.AmbientIntensity = 0.55f;
        }

        private void BuildAxesAndGrid()
        {
            int axisColor = Theme.Axis.ToArgb();
            int gridColor = Theme.Grid.ToArgb();
            float xSpan = _xMax - _xMin;
            float ySpan = _yMax - _yMin;
            float zSpan = _zMax - _zMin;

            AddLine(new Vec3(_xMin, _yMin, _groundZ), new Vec3(_xMax, _yMin, _groundZ), 2f, axisColor, 0.0006f);
            AddLine(new Vec3(_xMin, _yMin, _groundZ), new Vec3(_xMin, _yMax, _groundZ), 2f, axisColor, 0.0006f);
            AddLine(new Vec3(_xMin, _yMin, _groundZ), new Vec3(_xMin, _yMin, _zMax), 2f, axisColor, 0.0006f);

            if (_showGrid)
            {
                int steps = Math.Max(1, _gridPlaneCount);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float x = _xMin + xSpan * t;
                    float y = _yMin + ySpan * t;
                    AddLine(new Vec3(x, _yMin, _groundZ), new Vec3(x, _yMax, _groundZ), 1f, gridColor, 0.0004f);
                    AddLine(new Vec3(_xMin, y, _groundZ), new Vec3(_xMax, y, _groundZ), 1f, gridColor, 0.0004f);

                    float z = _zMin + zSpan * t;
                    AddLine(new Vec3(_xMin, _yMin, z), new Vec3(_xMin + xSpan * 0.012f, _yMin, z), 1f, gridColor, 0.0004f);
                }
            }
        }

        private void BuildSurface()
        {
            if (_surface == null || _surface.Heights == null)
            {
                return;
            }

            Color low = _surface.LowColor.IsEmpty ? Theme.SeriesColor(2) : _surface.LowColor;
            Color high = _surface.HighColor.IsEmpty ? Theme.AccentSoft : _surface.HighColor;
            VogueMesh mesh = VogueMesh.BuildSurfaceGrid(
                _surface.Heights, _surface.XMin, _surface.XMax, _surface.YMin, _surface.YMax, low, high);
            if (mesh.TriangleCount == 0)
            {
                return;
            }

            Scene.Meshes.Add(new VogueMeshInstance
            {
                Mesh = mesh,
                Transform = DataTransform,
                Material = new VogueMaterial
                {
                    BaseColor = unchecked((int)0xFFFFFFFF),
                    Specular = 0.18f,
                    Shininess = 32f
                }
            });
        }

        private void BuildLines()
        {
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                int color = ResolveSeriesColor(series, s).ToArgb();
                for (int i = 0; i + 1 < series.Points.Count; i++)
                {
                    VoguePoint3D a = series.Points[i];
                    VoguePoint3D b = series.Points[i + 1];
                    if (!a.IsFinite || !b.IsFinite)
                    {
                        continue;
                    }
                    AddLine(new Vec3(a.X, a.Y, a.Z), new Vec3(b.X, b.Y, b.Z), _lineWidth, color, 0.0006f);
                }
            }
        }

        private void BuildBars()
        {
            float spacing = ComputeBarSpacing();
            float width = Math.Max(0.005f, _barWidth * spacing);
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                Color color = ResolveSeriesColor(series, s);
                for (int i = 0; i < series.Points.Count; i++)
                {
                    VoguePoint3D p = series.Points[i];
                    if (!p.IsFinite || Math.Abs(p.Z) < 1e-4f)
                    {
                        continue;
                    }
                    float bottom = Math.Min(0f, p.Z);
                    float top = Math.Max(0f, p.Z);
                    VogueMesh mesh = VogueMesh.BuildBox(
                        new Vec3(p.X, p.Y, (bottom + top) * 0.5f),
                        new Vec3(width, width, top - bottom),
                        color);
                    if (mesh.TriangleCount == 0)
                    {
                        continue;
                    }
                    Scene.Meshes.Add(new VogueMeshInstance
                    {
                        Mesh = mesh,
                        Transform = DataTransform,
                        Material = new VogueMaterial { BaseColor = unchecked((int)0xFFFFFFFF), Specular = 0.1f }
                    });
                }
            }
        }

        private void BuildScatter()
        {
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                Color color = ResolveSeriesColor(series, s);
                for (int i = 0; i < series.Points.Count; i++)
                {
                    VoguePoint3D p = series.Points[i];
                    if (!p.IsFinite)
                    {
                        continue;
                    }
                    Scene.Points.Add(new VoguePointSprite
                    {
                        Position = DataToWorld(p.X, p.Y, p.Z),
                        SizePixels = _scatterSize,
                        Color = color.ToArgb(),
                        BorderColor = Theme.Highlight.ToArgb()
                    });
                }
            }
        }

        private float ComputeBarSpacing()
        {
            float best = float.MaxValue;
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                for (int i = 1; i < series.Points.Count; i++)
                {
                    VoguePoint3D a = series.Points[i - 1];
                    VoguePoint3D b = series.Points[i];
                    if (!a.IsFinite || !b.IsFinite)
                    {
                        continue;
                    }
                    float dx = Math.Abs(b.X - a.X);
                    float dy = Math.Abs(b.Y - a.Y);
                    if (dx > 1e-4f && dx < best) best = dx;
                    if (dy > 1e-4f && dy < best) best = dy;
                }
            }
            return best == float.MaxValue ? 1f : best;
        }

        private Color ResolveSeriesColor(VogueSeries3D series, int index)
        {
            return series.Color.IsEmpty ? Theme.SeriesColor(index) : series.Color;
        }

        private void AddLine(Vec3 start, Vec3 end, float width, int color, float bias)
        {
            Scene.Lines.Add(new VogueLine3D
            {
                Start = DataToWorld(start.X, start.Y, start.Z),
                End = DataToWorld(end.X, end.Y, end.Z),
                WidthPixels = width,
                Color = color,
                DepthBias = bias
            });
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: build chart scene for surface line bar scatter" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 9: 图表覆盖层（刻度/标题/图例/悬停/空状态）

**Files:**
- Create: `VogueControl.Controls/VogueChart3D.Overlay.cs`
- Modify: `VogueControl.Tests/ChartRenderTests.cs`（新增空状态与图例渲染断言）

- [ ] **Step 1: 写失败测试**

在 `ChartRenderTests.cs` 的 `Run()` 末尾追加：
```csharp
            using (VogueChart3D empty = new VogueChart3D())
            {
                empty.Mode = VogueChart3DMode.Surface;
                empty.RefreshData();
                using (Bitmap bmp = empty.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 40, "empty state draws axis and text");
                }
            }
```

- [ ] **Step 2: 运行，确认测试失败**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: 空状态断言 FAIL（覆盖层尚未绘制）。

- [ ] **Step 3: 实现覆盖层**

Create `VogueControl.Controls/VogueChart3D.Overlay.cs`:
```csharp
using System;
using System.Drawing;
using System.Globalization;

namespace VogueControl
{
    public sealed partial class VogueChart3D
    {
        private readonly Font _labelFont = new Font("Segoe UI", 8.5f);
        private readonly Font _titleFont = new Font("Segoe UI Semibold", 10.5f);
        private readonly Font _tooltipFont = new Font("Segoe UI", 9f);

        protected override void DrawOverlay(Graphics g, int width, int height)
        {
            if (!HasData())
            {
                DrawEmptyState(g, width, height);
            }
            else
            {
                if (_showSurfaceWireframe && _mode == VogueChart3DMode.Surface)
                {
                    DrawSurfaceWireframe(g, width, height);
                }
                DrawAxisLabels(g, width, height);
                DrawAxisTitles(g, width, height);
                if (_showLegend)
                {
                    DrawLegend(g, width, height);
                }
                if (HoverTag is VogueChartHit hit)
                {
                    DrawHoverMarker(g, width, height, hit);
                    if (_showTooltip)
                    {
                        DrawTooltip(g, width, height, hit);
                    }
                }
            }
            DrawBorder(g, width, height);
        }

        private void DrawHoverMarker(Graphics g, int width, int height, VogueChartHit hit)
        {
            if (!Camera.WorldToScreen(
                DataToWorld(hit.Point.X, hit.Point.Y, hit.Point.Z),
                width, height, out float sx, out float sy, out float depth))
            {
                return;
            }
            using (Pen glow = new Pen(Color.FromArgb(90, Theme.Accent), 5f))
            using (Pen ring = new Pen(Theme.Highlight, 1.6f))
            {
                g.DrawEllipse(glow, sx - 7f, sy - 7f, 14f, 14f);
                g.DrawEllipse(ring, sx - 5f, sy - 5f, 10f, 10f);
            }
        }

        private void DrawEmptyState(Graphics g, int width, int height)
        {
            string text = "无数据";
            using (Brush brush = new SolidBrush(Theme.TextMuted))
            {
                SizeF size = g.MeasureString(text, _titleFont);
                g.DrawString(text, _titleFont, brush, (width - size.Width) * 0.5f, (height - size.Height) * 0.5f);
            }
        }

        private void DrawAxisLabels(Graphics g, int width, int height)
        {
            using (Brush brush = new SolidBrush(Theme.TextMuted))
            {
                int steps = Math.Max(1, _gridPlaneCount);
                float xSpan = _xMax - _xMin;
                float ySpan = _yMax - _yMin;
                float zSpan = _zMax - _zMin;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;

                    float x = _xMin + xSpan * t;
                    if (Camera.WorldToScreen(DataToWorld(x, _yMin, _groundZ), width, height, out float sx, out float sy, out float sd))
                    {
                        DrawValue(g, brush, x.ToString("0.##", CultureInfo.InvariantCulture), sx, sy + 5f, true, height);
                    }

                    float y = _yMin + ySpan * t;
                    if (Camera.WorldToScreen(DataToWorld(_xMin, y, _groundZ), width, height, out float ux, out float uy, out float ud))
                    {
                        DrawValue(g, brush, y.ToString("0.##", CultureInfo.InvariantCulture), ux - 6f, uy, false, height);
                    }

                    float z = _zMin + zSpan * t;
                    if (Camera.WorldToScreen(DataToWorld(_xMin, _yMin, z), width, height, out float vx, out float vy, out float vd))
                    {
                        DrawValue(g, brush, z.ToString("0.##", CultureInfo.InvariantCulture), vx - 8f, vy, false, height);
                    }
                }
            }
        }

        private void DrawValue(Graphics g, Brush brush, string text, float x, float y, bool centered, int height)
        {
            SizeF size = g.MeasureString(text, _labelFont);
            if (centered)
            {
                x -= size.Width * 0.5f;
            }
            else
            {
                x -= size.Width;
            }
            if (x < 2f) x = 2f;
            if (y < 2f) y = 2f;
            if (y + size.Height > height - 2f) y = height - size.Height - 2f;
            g.DrawString(text, _labelFont, brush, x, y);
        }

        private void DrawAxisTitles(Graphics g, int width, int height)
        {
            using (Brush brush = new SolidBrush(Theme.AccentSoft))
            {
                float groundMidX = (_xMin + _xMax) * 0.5f;
                float groundMidY = (_yMin + _yMax) * 0.5f;
                float midZ = (_zMin + _zMax) * 0.5f;

                if (Camera.WorldToScreen(DataToWorld(groundMidX, _yMin, _groundZ), width, height, out float x, out float y, out float d))
                {
                    g.DrawString(XAxisTitle, _titleFont, brush, x - 8f, y + 24f);
                }
                if (Camera.WorldToScreen(DataToWorld(_xMin, groundMidY, _groundZ), width, height, out float ux, out float uy, out float ud))
                {
                    g.DrawString(YAxisTitle, _titleFont, brush, ux - 36f, uy - 8f);
                }
                if (Camera.WorldToScreen(DataToWorld(_xMin, _yMin, midZ), width, height, out float vx, out float vy, out float vd))
                {
                    g.DrawString(ZAxisTitle, _titleFont, brush, vx - 42f, vy - 8f);
                }
            }
        }

        private void DrawLegend(Graphics g, int width, int height)
        {
            float x = 12f;
            float y = 12f;
            int row = 0;

            if (_mode == VogueChart3DMode.Surface)
            {
                Color c = _surface != null && !_surface.HighColor.IsEmpty ? _surface.HighColor : Theme.AccentSoft;
                DrawLegendItem(g, "Surface", c, ref x, ref y, ref row, height);
            }
            else
            {
                for (int i = 0; i < _series.Count; i++)
                {
                    VogueSeries3D series = _series[i];
                    string name = string.IsNullOrEmpty(series.Name) ? "Series " + (i + 1) : series.Name;
                    DrawLegendItem(g, name, ResolveSeriesColor(series, i), ref x, ref y, ref row, height);
                }
            }

        }

        private void DrawLegendItem(Graphics g, string name, Color color, ref float x, ref float y, ref int row, int height)
        {
            if (row >= 6)
            {
                row = 0;
                x += 150f;
                y = 12f;
            }
            using (Brush swatch = new SolidBrush(color))
            using (Brush text = new SolidBrush(Theme.Text))
            {
                g.FillRectangle(swatch, x, y + 2f, 10f, 10f);
                g.DrawString(name, _labelFont, text, x + 15f, y);
            }
            y += 18f;
            row++;
        }

        private void DrawTooltip(Graphics g, int width, int height, VogueChartHit hit)
        {
            string title = hit.Series != null && !string.IsNullOrEmpty(hit.Series.Name)
                ? hit.Series.Name
                : "Point";
            string body = "X " + hit.Point.X.ToString("0.##", CultureInfo.InvariantCulture) +
                          "   Y " + hit.Point.Y.ToString("0.##", CultureInfo.InvariantCulture) +
                          "   Z " + hit.Point.Z.ToString("0.##", CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(hit.Point.Label))
            {
                title = title + " · " + hit.Point.Label;
            }

            SizeF titleSize = g.MeasureString(title, _tooltipFont);
            SizeF bodySize = g.MeasureString(body, _tooltipFont);
            float boxWidth = Math.Max(titleSize.Width, bodySize.Width) + 18f;
            float boxHeight = titleSize.Height + bodySize.Height + 16f;
            float x = HoverPoint.X + 16f;
            float y = HoverPoint.Y + 16f;
            if (x + boxWidth > width - 4f) x = width - boxWidth - 4f;
            if (y + boxHeight > height - 4f) y = height - boxHeight - 4f;
            if (x < 4f) x = 4f;
            if (y < 4f) y = 4f;

            using (Brush background = new SolidBrush(Color.FromArgb(235, Theme.Surface)))
            using (Pen border = new Pen(Color.FromArgb(120, Theme.Accent)))
            using (Brush titleBrush = new SolidBrush(Theme.AccentSoft))
            using (Brush bodyBrush = new SolidBrush(Theme.Text))
            {
                g.FillRectangle(background, x, y, boxWidth, boxHeight);
                g.DrawRectangle(border, x, y, boxWidth, boxHeight);
                g.DrawString(title, _tooltipFont, titleBrush, x + 9f, y + 6f);
                g.DrawString(body, _tooltipFont, bodyBrush, x + 9f, y + 8f + titleSize.Height);
            }
        }

        private void DrawSurfaceWireframe(Graphics g, int width, int height)
        {
            if (_surface == null || _surface.Heights == null)
            {
                return;
            }
            float[,] heights = _surface.Heights;
            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            float dx = ( _surface.XMax - _surface.XMin) / (cols - 1);
            float dy = ( _surface.YMax - _surface.YMin) / (rows - 1);
            using (Pen pen = new Pen(Color.FromArgb(90, Theme.AccentSoft), 1f))
            {
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c + 1 < cols; c++)
                    {
                        DrawWireSegment(g, pen, heights, r, c, r, c + 1, dx, dy, width, height);
                    }
                }
                for (int c = 0; c < cols; c++)
                {
                    for (int r = 0; r + 1 < rows; r++)
                    {
                        DrawWireSegment(g, pen, heights, r, c, r + 1, c, dx, dy, width, height);
                    }
                }
            }
        }

        private void DrawWireSegment(
            Graphics g, Pen pen, float[,] heights,
            int r0, int c0, int r1, int c1,
            float dx, float dy, int width, int height)
        {
            float h0 = heights[r0, c0];
            float h1 = heights[r1, c1];
            if (!VogueMesh.IsFinite(h0) || !VogueMesh.IsFinite(h1))
            {
                return;
            }
            Vec3 a = DataToWorld(_surface.XMin + dx * c0, _surface.YMin + dy * r0, h0);
            Vec3 b = DataToWorld(_surface.XMin + dx * c1, _surface.YMin + dy * r1, h1);
            if (!Camera.WorldToScreen(a, width, height, out float ax, out float ay, out float ad)) return;
            if (!Camera.WorldToScreen(b, width, height, out float bx, out float by, out float bd)) return;
            g.DrawLine(pen, ax, ay, bx, by);
        }

        private void DrawBorder(Graphics g, int width, int height)
        {
            using (Pen pen = new Pen(Theme.Surface))
            {
                g.DrawRectangle(pen, 0, 0, width - 1, height - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _titleFont.Dispose();
                _tooltipFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add chart overlay with axis labels legend and tooltip" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 10: 饼图数据规范化与角度计算

**Files:**
- Create: `VogueControl.Controls/VoguePie3D.cs`
- Create: `VogueControl.Tests/PieDataTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

饼图同样拆为两个 partial：`VoguePie3D.cs`（数据/角度/悬浮动画）与 `VoguePie3D.Render.cs`（场景与覆盖层，Task 11 创建）。

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/PieDataTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class PieDataTests
    {
        private const float TwoPi = (float)(Math.PI * 2.0);

        public static void Run()
        {
            VoguePie3D pie = new VoguePie3D();
            pie.StartAngle = 0f;
            pie.Slices.Add(new VogueSlice { Label = "a", Value = 1f });
            pie.Slices.Add(new VogueSlice { Label = "b", Value = 1f });
            pie.Slices.Add(new VogueSlice { Label = "bad", Value = float.NaN });
            pie.Slices.Add(new VogueSlice { Label = "zero", Value = 0f });
            pie.Slices.Add(new VogueSlice { Label = "neg", Value = -2f });
            pie.ComputeSlices();

            Assert.Near(0.5f, pie.GetSlicePercent(0), 1e-4f, "percent a");
            Assert.Near(0.5f, pie.GetSlicePercent(1), 1e-4f, "percent b");
            Assert.Near(0f, pie.GetSliceSweep(2), 1e-4f, "nan sweep zero");
            Assert.Near(0f, pie.GetSliceSweep(3), 1e-4f, "zero sweep zero");
            Assert.Near(0f, pie.GetSliceSweep(4), 1e-4f, "negative sweep zero");

            float sum = 0f;
            for (int i = 0; i < pie.Slices.Count; i++)
            {
                Assert.True(pie.GetSliceSweep(i) >= 0f, "non-negative sweep");
                sum += pie.GetSliceSweep(i);
            }
            Assert.Near(TwoPi, sum, 1e-3f, "sweeps fill circle");

            Assert.Equal(0, pie.FindSliceAtAngle((float)(Math.PI * 0.25)), "first quadrant");
            Assert.Equal(0, pie.FindSliceAtAngle((float)(Math.PI * 0.75)), "second quadrant still a");
            Assert.Equal(1, pie.FindSliceAtAngle((float)(Math.PI * 1.25)), "third quadrant");
            Assert.Equal(1, pie.FindSliceAtAngle((float)(-Math.PI * 0.25)), "negative angle wraps");

            pie.StartAngle = 90f;
            pie.ComputeSlices();
            float firstStart = VoguePie3D.NormalizeAngle(pie.GetSliceStart(0));
            Assert.Near((float)(Math.PI * 0.5), firstStart, 1e-4f, "start angle offset");
            Assert.Equal(0, pie.FindSliceAtAngle((float)(Math.PI * 0.5 + 0.1)), "slice after offset start");
            Assert.Equal(1, pie.FindSliceAtAngle((float)(Math.PI * 0.5 + Math.PI + 0.1)), "second slice after offset start");
        }
    }
}
```

Modify `TestRunner.cs` to add `PieDataTests.Run();` after `ChartRenderTests.Run();`.

- [ ] **Step 2: 运行，确认编译失败**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: FAIL，`CS0246` 找不到 `VoguePie3D`。

- [ ] **Step 3: 实现饼图数据与角度**

Create `VogueControl.Controls/VoguePie3D.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace VogueControl
{
    public sealed class VogueSlice
    {
        public string Label { get; set; }
        public float Value { get; set; }
        public Color Color { get; set; } = Color.Empty;
        public bool Exploded { get; set; }
    }

    public sealed partial class VoguePie3D : Vogue3DControl
    {
        public const float Radius = 1f;
        public const float ExplodeDistance = 0.12f;
        public const float HoverDistance = 0.08f;
        public const float HoverScale = 0.04f;

        private readonly List<VogueSlice> _slices = new List<VogueSlice>();
        private float[] _sliceStart = new float[0];
        private float[] _sliceSweep = new float[0];
        private float[] _slicePercent = new float[0];
        private float[] _grow = new float[0];
        private int _hoverIndex = -1;
        private float _totalValue;
        private bool _autoFramePending = true;
        private bool _donutMode;
        private float _innerRadiusRatio = 0.45f;
        private float _thickness = 0.18f;
        private bool _showLabels = true;
        private bool _hoverGrow = true;
        private float _startAngle = -90f;

        public VoguePie3D()
        {
            HoverChanged += OnPieHoverChanged;
        }

        public IList<VogueSlice> Slices
        {
            get { return _slices; }
        }

        public bool DonutMode
        {
            get { return _donutMode; }
            set
            {
                if (_donutMode == value)
                {
                    return;
                }
                _donutMode = value;
                MarkSceneDirty();
            }
        }

        public float InnerRadiusRatio
        {
            get { return _innerRadiusRatio; }
            set
            {
                _innerRadiusRatio = value < 0.2f ? 0.2f : (value > 0.8f ? 0.8f : value);
                MarkSceneDirty();
            }
        }

        public float Thickness
        {
            get { return _thickness; }
            set
            {
                _thickness = value < 0.01f ? 0.01f : value;
                _autoFramePending = true;
                MarkSceneDirty();
            }
        }

        public bool ShowLabels
        {
            get { return _showLabels; }
            set
            {
                _showLabels = value;
                Invalidate();
            }
        }

        public bool HoverGrow
        {
            get { return _hoverGrow; }
            set
            {
                _hoverGrow = value;
                MarkSceneDirty();
            }
        }

        public float StartAngle
        {
            get { return _startAngle; }
            set
            {
                _startAngle = value;
                ComputeSlices();
                MarkSceneDirty();
            }
        }

        internal float TotalValue
        {
            get { return _totalValue; }
        }

        public void RefreshData()
        {
            _grow = new float[_slices.Count];
            _hoverIndex = -1;
            _autoFramePending = true;
            ComputeSlices();
            MarkSceneDirty();
        }

        public override void ResetCamera()
        {
            Camera.Reset();
            _autoFramePending = true;
            MarkSceneDirty();
        }

        internal float GetSliceStartAngle(int index)
        {
            return index >= 0 && index < _sliceStart.Length ? _sliceStart[index] : 0f;
        }

        internal float GetSliceSweep(int index)
        {
            return index >= 0 && index < _sliceSweep.Length ? _sliceSweep[index] : 0f;
        }

        internal float GetSlicePercent(int index)
        {
            return index >= 0 && index < _slicePercent.Length ? _slicePercent[index] : 0f;
        }

        internal void EnsureGrowArray(int count)
        {
            if (_grow.Length == count)
            {
                return;
            }
            float[] old = _grow;
            _grow = new float[count];
            int copy = Math.Min(old.Length, count);
            for (int i = 0; i < copy; i++)
            {
                _grow[i] = old[i];
            }
        }

        internal void ComputeSlices()
        {
            int count = _slices.Count;
            if (_sliceStart.Length != count)
            {
                _sliceStart = new float[count];
                _sliceSweep = new float[count];
                _slicePercent = new float[count];
            }

            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                float value = _slices[i].Value;
                if (VogueMesh.IsFinite(value) && value > 0f)
                {
                    total += value;
                }
            }
            _totalValue = total;

            float angle = (float)(_startAngle * Math.PI / 180.0);
            for (int i = 0; i < count; i++)
            {
                _sliceStart[i] = angle;
                float value = _slices[i].Value;
                if (total <= 0f || !VogueMesh.IsFinite(value) || value <= 0f)
                {
                    _sliceSweep[i] = 0f;
                    _slicePercent[i] = 0f;
                    continue;
                }
                float sweep = value / total * (float)(Math.PI * 2.0);
                _sliceSweep[i] = sweep;
                _slicePercent[i] = value / total;
                angle += sweep;
            }
        }

        private void EnsureSlices()
        {
            if (_sliceStart.Length != _slices.Count)
            {
                ComputeSlices();
            }
        }

        internal bool HasData()
        {
            EnsureSlices();
            return _totalValue > 0f;
        }

        internal int FindSliceAtAngle(float radians)
        {
            EnsureSlices();
            float angle = NormalizeAngle(radians);
            for (int i = 0; i < _sliceStart.Length; i++)
            {
                float sweep = _sliceSweep[i];
                if (sweep <= 1e-5f)
                {
                    continue;
                }
                float start = NormalizeAngle(_sliceStart[i]);
                float delta = NormalizeAngle(angle - start);
                if (delta <= sweep)
                {
                    return i;
                }
            }
            return -1;
        }

        internal static float NormalizeAngle(float radians)
        {
            float twoPi = (float)(Math.PI * 2.0);
            radians = radians % twoPi;
            if (radians < 0f)
            {
                radians += twoPi;
            }
            return radians;
        }

        private void OnPieHoverChanged(object sender, EventArgs e)
        {
            int index = HoverTag is int ? (int)HoverTag : -1;
            if (index == _hoverIndex)
            {
                return;
            }
            _hoverIndex = index;
            RequestAnimation();
        }

        protected override void OnAnimationTick(float deltaSeconds)
        {
            EnsureGrowArray(_slices.Count);
            if (_hoverIndex >= _grow.Length)
            {
                _hoverIndex = -1;
            }
            bool changed = false;
            float speed = Math.Min(1f, deltaSeconds / 0.2f);
            for (int i = 0; i < _grow.Length; i++)
            {
                float target = i == _hoverIndex ? 1f : 0f;
                float delta = (target - _grow[i]) * speed;
                if (Math.Abs(delta) > 1e-4f)
                {
                    _grow[i] += delta;
                    changed = true;
                }
                else if (_grow[i] != target)
                {
                    _grow[i] = target;
                    changed = true;
                }
            }
            if (changed)
            {
                MarkSceneDirty();
            }
            else
            {
                EndAnimation();
            }
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add pie data normalization and slice angles" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 11: 饼图 3D 场景、拾取、标签与悬浮动画

**Files:**
- Create: `VogueControl.Controls/VoguePie3D.Render.cs`
- Create: `VogueControl.Tests/PieRenderTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/PieRenderTests.cs`:
```csharp
using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class PieRenderTests
    {
        public static void Run()
        {
            using (VoguePie3D pie = new VoguePie3D())
            {
                pie.Slices.Add(new VogueSlice { Label = "A", Value = 3f, Color = Color.Gold });
                pie.Slices.Add(new VogueSlice { Label = "B", Value = 2f, Color = Color.IndianRed });
                pie.Slices.Add(new VogueSlice { Label = "C", Value = 1f, Color = Color.MediumPurple });
                pie.RefreshData();
                using (Bitmap bmp = pie.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 2000, "pie renders pixels, got " + CountForeground(bmp));
                }

                pie.DonutMode = true;
                pie.RefreshData();
                using (Bitmap bmp = pie.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 1500, "donut renders pixels");
                }

                pie.Slices[0].Exploded = true;
                pie.RefreshData();
                using (Bitmap bmp = pie.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 1500, "exploded slice renders");
                }

                Assert.Equal(0, pie.FindSliceAtAngle(0.1f), "hit angle still resolves");
            }
        }

        private static int CountForeground(Bitmap bmp)
        {
            Color background = bmp.GetPixel(2, 2);
            int count = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    int diff = Math.Abs(c.R - background.R) + Math.Abs(c.G - background.G) + Math.Abs(c.B - background.B);
                    if (diff > 24)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
```

Modify `TestRunner.cs` to add `PieRenderTests.Run();` after `PieDataTests.Run();`.

- [ ] **Step 2: 运行，确认测试失败**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: FAIL，饼图像素断言失败（尚未构建 3D 场景）。

- [ ] **Step 3: 实现饼图场景与拾取**

Create `VogueControl.Controls/VoguePie3D.Render.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace VogueControl
{
    public sealed partial class VoguePie3D
    {
        private static readonly Mat4 DataTransform = Mat4.RotationX(-(float)Math.PI * 0.5f);
        private readonly Font _labelFont = new Font("Segoe UI", 8.5f);
        private readonly Font _titleFont = new Font("Segoe UI Semibold", 10.5f);
        private readonly Font _tooltipFont = new Font("Segoe UI", 9f);

        protected override void OnThemeChanged()
        {
            MarkSceneDirty();
        }

        protected override void BuildScene()
        {
            Scene.Clear();
            ApplyThemeToScene();
            ComputeSlices();
            EnsureGrowArray(_slices.Count);
            if (_autoFramePending)
            {
                FrameData();
                _autoFramePending = false;
            }
            BuildSlices();
        }

        private void ApplyThemeToScene()
        {
            Scene.FogColor = Theme.BackgroundBottom.ToArgb();
            Scene.RimColor = new Vec3(
                Theme.Accent.R / 255f,
                Theme.Accent.G / 255f,
                Theme.Accent.B / 255f);
            Scene.RimIntensity = 0.6f;
            Scene.LightIntensity = 1f;
            Scene.AmbientIntensity = 0.55f;
        }

        private void FrameData()
        {
            float radius = Radius + ExplodeDistance + HoverDistance;
            Camera.Frame(DataToWorld(0f, 0f, _thickness * 0.5f), radius);
        }

        private void BuildSlices()
        {
            float inner = _donutMode ? Radius * _innerRadiusRatio : 0f;
            for (int i = 0; i < _slices.Count; i++)
            {
                float sweep = _sliceSweep[i];
                if (sweep <= 1e-5f)
                {
                    continue;
                }

                VogueSlice slice = _slices[i];
                float grow = i < _grow.Length ? _grow[i] : 0f;
                float growDistance = _hoverGrow ? grow * HoverDistance : 0f;
                float growScale = _hoverGrow ? 1f + grow * HoverScale : 1f;
                float offsetDistance = (slice.Exploded ? ExplodeDistance : 0f) + growDistance;
                float mid = _sliceStart[i] + sweep * 0.5f;
                Vec3 offset = new Vec3(
                    (float)Math.Cos(mid) * offsetDistance,
                    (float)Math.Sin(mid) * offsetDistance,
                    0f);

                int segments = Math.Max(3, (int)Math.Round(48f * sweep / (float)(Math.PI * 2.0)));
                if (Math.Abs(sweep) >= (float)(Math.PI * 2.0) - 0.001f)
                {
                    segments = 48;
                }

                VogueMesh mesh = VogueMesh.BuildDisc(
                    inner, Radius, _thickness, 0f, _sliceStart[i], sweep, segments, ResolveSliceColor(i));
                if (mesh.TriangleCount == 0)
                {
                    continue;
                }

                Scene.Meshes.Add(new VogueMeshInstance
                {
                    Mesh = mesh,
                    Transform = Mat4.Multiply(
                        Mat4.Multiply(Mat4.Scale(growScale, growScale, 1f), Mat4.Translation(offset)),
                        DataTransform),
                    Material = new VogueMaterial
                    {
                        BaseColor = unchecked((int)0xFFFFFFFF),
                        Specular = 0.12f,
                        Shininess = 24f,
                        DoubleSided = true
                    }
                });
            }
        }

        private Color ResolveSliceColor(int index)
        {
            Color color = _slices[index].Color;
            return color.IsEmpty ? Theme.SeriesColor(index) : color;
        }

        private static Vec3 DataToWorld(float x, float y, float z)
        {
            return new Vec3(x, z, -y);
        }

        protected override bool HitTest(Point location, out object tag)
        {
            tag = null;
            if (!HasData())
            {
                return false;
            }
            Camera.GetWorldRay(location.X, location.Y, ClientSize.Width, ClientSize.Height, out Vec3 origin, out Vec3 direction);
            if (Math.Abs(direction.Y) < 1e-5f)
            {
                return false;
            }
            float t = (_thickness - origin.Y) / direction.Y;
            if (t <= 0f)
            {
                return false;
            }

            Vec3 world = origin + direction * t;
            float dataX = world.X;
            float dataY = -world.Z;
            float radius = (float)Math.Sqrt(dataX * dataX + dataY * dataY);
            float inner = _donutMode ? Radius * _innerRadiusRatio : 0f;
            float outer = Radius + ExplodeDistance + HoverDistance;
            if (radius < inner * 0.98f || radius > outer * 1.02f)
            {
                return false;
            }

            int index = FindSliceAtAngle((float)Math.Atan2(dataY, dataX));
            if (index < 0)
            {
                return false;
            }
            tag = index;
            return true;
        }

        protected override void DrawOverlay(Graphics g, int width, int height)
        {
            if (!HasData())
            {
                DrawEmptyState(g, width, height);
            }
            else
            {
                if (_showLabels)
                {
                    DrawSliceLabels(g, width, height);
                }
                if (HoverTag is int hover && hover >= 0 && hover < _slices.Count)
                {
                    DrawTooltip(g, width, height, hover);
                }
            }
            DrawBorder(g, width, height);
        }

        private void DrawEmptyState(Graphics g, int width, int height)
        {
            string text = "无数据";
            using (Brush brush = new SolidBrush(Theme.TextMuted))
            {
                SizeF size = g.MeasureString(text, _titleFont);
                g.DrawString(text, _titleFont, brush, (width - size.Width) * 0.5f, (height - size.Height) * 0.5f);
            }
        }

        private void DrawSliceLabels(Graphics g, int width, int height)
        {
            float inner = _donutMode ? Radius * _innerRadiusRatio : 0f;
            List<RectangleF> placed = new List<RectangleF>();
            for (int i = 0; i < _slices.Count; i++)
            {
                float sweep = _sliceSweep[i];
                if (sweep <= 1e-5f)
                {
                    continue;
                }
                float grow = i < _grow.Length ? _grow[i] : 0f;
                float growDistance = _hoverGrow ? grow * HoverDistance : 0f;
                float growScale = _hoverGrow ? 1f + grow * HoverScale : 1f;
                float offset = (_slices[i].Exploded ? ExplodeDistance : 0f) + growDistance;
                float mid = _sliceStart[i] + sweep * 0.5f;
                float radius = (inner + (Radius - inner) * 0.62f) * growScale + offset;
                float dataX = (float)Math.Cos(mid) * radius;
                float dataY = (float)Math.Sin(mid) * radius;
                Vec3 world = DataToWorld(dataX, dataY, _thickness * 1.01f);
                if (!Camera.WorldToScreen(world, width, height, out float sx, out float sy, out float depth))
                {
                    continue;
                }

                string label = _slices[i].Label;
                if (string.IsNullOrEmpty(label))
                {
                    label = "Slice " + (i + 1);
                }
                string percent = (_slicePercent[i] * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                string text = label + "  " + percent;
                SizeF size = g.MeasureString(text, _labelFont);
                RectangleF bounds = new RectangleF(
                    sx - size.Width * 0.5f,
                    sy + 4f,
                    size.Width,
                    size.Height);

                bool overlaps = false;
                for (int p = 0; p < placed.Count; p++)
                {
                    RectangleF other = placed[p];
                    other.Inflate(6f, 2f);
                    if (other.IntersectsWith(bounds))
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps)
                {
                    continue;
                }
                placed.Add(bounds);

                using (Brush brush = new SolidBrush(Theme.Text))
                using (Brush shadow = new SolidBrush(Color.FromArgb(160, Theme.BackgroundBottom)))
                {
                    g.DrawString(text, _labelFont, shadow, bounds.X + 1f, bounds.Y + 1f);
                    g.DrawString(text, _labelFont, brush, bounds.X, bounds.Y);
                }
            }
        }

        private void DrawTooltip(Graphics g, int width, int height, int index)
        {
            VogueSlice slice = _slices[index];
            string label = string.IsNullOrEmpty(slice.Label) ? "Slice " + (index + 1) : slice.Label;
            string value = slice.Value.ToString("0.##", CultureInfo.InvariantCulture);
            string percent = (_slicePercent[index] * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";

            SizeF titleSize = g.MeasureString(label, _tooltipFont);
            SizeF bodySize = g.MeasureString(value + "   " + percent, _tooltipFont);
            float boxWidth = Math.Max(titleSize.Width, bodySize.Width) + 18f;
            float boxHeight = titleSize.Height + bodySize.Height + 16f;
            float x = HoverPoint.X + 16f;
            float y = HoverPoint.Y + 16f;
            if (x + boxWidth > width - 4f) x = width - boxWidth - 4f;
            if (y + boxHeight > height - 4f) y = height - boxHeight - 4f;
            if (x < 4f) x = 4f;
            if (y < 4f) y = 4f;

            using (Brush background = new SolidBrush(Color.FromArgb(235, Theme.Surface)))
            using (Pen border = new Pen(Color.FromArgb(120, Theme.Accent)))
            using (Brush titleBrush = new SolidBrush(Theme.AccentSoft))
            using (Brush bodyBrush = new SolidBrush(Theme.Text))
            {
                g.FillRectangle(background, x, y, boxWidth, boxHeight);
                g.DrawRectangle(border, x, y, boxWidth, boxHeight);
                g.DrawString(label, _tooltipFont, titleBrush, x + 9f, y + 6f);
                g.DrawString(value + "   " + percent, _tooltipFont, bodyBrush, x + 9f, y + 8f + titleSize.Height);
            }
        }

        private void DrawBorder(Graphics g, int width, int height)
        {
            using (Pen pen = new Pen(Theme.Surface))
            {
                g.DrawRectangle(pen, 0, 0, width - 1, height - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _titleFont.Dispose();
                _tooltipFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: render 3d pie with hover animation and labels" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 12: DemoApp 黑金 Showroom

**Files:**
- Modify: `VogueControl.DemoApp/MainForm.cs`

- [ ] **Step 1: 实现 Showroom 主窗体**

Replace `VogueControl.DemoApp/MainForm.cs` with:
```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using VogueControl;

namespace VogueControl.DemoApp
{
    public sealed class MainForm : Form
    {
        private readonly VogueChart3D _chart = new VogueChart3D();
        private readonly VoguePie3D _pie = new VoguePie3D();
        private readonly List<Button> _navButtons = new List<Button>();
        private readonly VogueTheme _theme = new VogueTheme();
        private Panel _stage;
        private Label _modeLabel;

        public MainForm()
        {
            Text = "VogueControl Showroom";
            ClientSize = new Size(1200, 760);
            MinimumSize = new Size(980, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 11, 15);
            ForeColor = _theme.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.Dpi;

            BuildStage();
            BuildSidebar();
            BuildHeader();
            SwitchMode("surface");
        }

        private void BuildStage()
        {
            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(11, 11, 15),
                Padding = new Padding(22)
            };

            _stage = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(11, 11, 15)
            };

            _chart.Dock = DockStyle.Fill;
            _chart.ShowTooltip = true;
            _chart.ShowLegend = true;
            _chart.AutoRotate = false;
            _chart.XAxisTitle = "SEASON";
            _chart.YAxisTitle = "LINE";
            _chart.ZAxisTitle = "IMPACT";

            _pie.Dock = DockStyle.Fill;
            _pie.ShowLabels = true;
            _pie.HoverGrow = true;
            _pie.Visible = false;

            _stage.Controls.Add(_pie);
            _stage.Controls.Add(_chart);
            content.Controls.Add(_stage);
            Controls.Add(content);
        }

        private void BuildSidebar()
        {
            Panel sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 224,
                BackColor = Color.FromArgb(15, 13, 20),
                Padding = new Padding(20, 18, 20, 18)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84f));

            Label gallery = new Label
            {
                Text = "GALLERY",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = _theme.AccentSoft,
                Font = new Font("Segoe UI Semibold", 9f)
            };

            FlowLayoutPanel nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };

            AddNav(nav, "SURFACE", "surface");
            AddNav(nav, "LINE", "line");
            AddNav(nav, "BAR", "bar");
            AddNav(nav, "SCATTER", "scatter");
            AddNav(nav, "PIE", "pie");
            AddNav(nav, "DONUT", "donut");

            Label footer = new Label
            {
                Text = "拖拽旋转\n滚轮缩放\nShift + 拖拽平移\n双击复位",
                Dock = DockStyle.Fill,
                ForeColor = _theme.TextMuted,
                Font = new Font("Segoe UI", 8.5f)
            };

            layout.Controls.Add(gallery, 0, 0);
            layout.Controls.Add(nav, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            sidebar.Controls.Add(layout);
            Controls.Add(sidebar);
        }

        private void BuildHeader()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 92,
                BackColor = Color.FromArgb(14, 12, 18)
            };
            header.Paint += PaintHeader;

            Label title = new Label
            {
                Text = "VOGUE CONTROL",
                AutoSize = true,
                Location = new Point(28, 18),
                ForeColor = _theme.AccentSoft,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 22f, FontStyle.Regular)
            };

            Label subtitle = new Label
            {
                Text = "3D DATA SHOWROOM  ·  BLACK GOLD EDITION",
                AutoSize = true,
                Location = new Point(31, 58),
                ForeColor = _theme.TextMuted,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5f)
            };

            _modeLabel = new Label
            {
                Text = "SURFACE",
                Dock = DockStyle.Right,
                Width = 240,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = _theme.Accent,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 11f)
            };

            header.Controls.Add(_modeLabel);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            Controls.Add(header);
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Panel header = (Panel)sender;
            using (LinearGradientBrush brush = new LinearGradientBrush(
                header.ClientRectangle,
                Color.FromArgb(24, 19, 29),
                Color.FromArgb(10, 10, 14),
                0f))
            {
                e.Graphics.FillRectangle(brush, header.ClientRectangle);
            }
            using (Pen pen = new Pen(Color.FromArgb(150, _theme.Accent), 1f))
            {
                e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            }
        }

        private void AddNav(FlowLayoutPanel nav, string text, string mode)
        {
            Button button = new Button
            {
                Text = text,
                Tag = mode,
                Width = 176,
                Height = 40,
                Margin = new Padding(0, 0, 0, 8),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                BackColor = Color.FromArgb(26, 23, 32),
                ForeColor = _theme.Text,
                Font = new Font("Segoe UI Semibold", 9f),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(42, 35, 50);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(55, 45, 66);
            button.Click += delegate { SwitchMode(mode); };
            nav.Controls.Add(button);
            _navButtons.Add(button);
        }

        private void SwitchMode(string mode)
        {
            foreach (Button button in _navButtons)
            {
                bool active = (string)button.Tag == mode;
                button.BackColor = active ? _theme.Accent : Color.FromArgb(26, 23, 32);
                button.ForeColor = active ? Color.FromArgb(14, 12, 18) : _theme.Text;
            }
            _modeLabel.Text = mode.ToUpperInvariant();

            bool pieMode = mode == "pie" || mode == "donut";
            _pie.Visible = pieMode;
            _chart.Visible = !pieMode;

            if (pieMode)
            {
                EnsurePieData();
                _pie.DonutMode = mode == "donut";
                _pie.RefreshData();
                return;
            }

            PrepareChart(mode);
        }

        private void PrepareChart(string mode)
        {
            _chart.SuspendLayout();
            _chart.Series.Clear();
            _chart.Surface = null;
            _chart.ShowSurfaceWireframe = false;
            _chart.ShowGrid = true;

            switch (mode)
            {
                case "surface":
                    _chart.Mode = VogueChart3DMode.Surface;
                    _chart.Surface = BuildSurfaceData();
                    _chart.ShowSurfaceWireframe = true;
                    break;
                case "line":
                    _chart.Mode = VogueChart3DMode.Line;
                    AddLineSeries("Champagne", 0, -0.8f, 0f);
                    AddLineSeries("Rose", 1, 0f, 2.1f);
                    AddLineSeries("Noir", 3, 0.8f, 4.2f);
                    break;
                case "bar":
                    _chart.Mode = VogueChart3DMode.Bar;
                    _chart.BarWidth = 0.55f;
                    AddBarSeries("Atelier", 0, 0f);
                    AddBarSeries("Maison", 4, 0.3f);
                    break;
                case "scatter":
                    _chart.Mode = VogueChart3DMode.Scatter;
                    _chart.ScatterSize = 7f;
                    AddScatterSeries("Gold", 0, 1.0f, 17);
                    AddScatterSeries("Rose", 1, 0.7f, 29);
                    AddScatterSeries("Silver", 5, 0.5f, 41);
                    break;
            }

            _chart.RefreshData();
            _chart.ResumeLayout();
        }

        private VogueSurfaceData BuildSurfaceData()
        {
            int size = 41;
            float[,] heights = new float[size, size];
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    float x = -2f + 4f * c / (size - 1);
                    float y = -2f + 4f * r / (size - 1);
                    heights[r, c] = (float)(Math.Sin(x * 2.3f) * Math.Cos(y * 2.1f) * 0.8f
                        + Math.Sin(x * 3.7f + y * 2.9f) * 0.35f);
                }
            }
            return new VogueSurfaceData
            {
                Heights = heights,
                XMin = -2f,
                XMax = 2f,
                YMin = -2f,
                YMax = 2f,
                LowColor = _theme.SeriesColor(2),
                HighColor = _theme.AccentSoft
            };
        }

        private void AddLineSeries(string name, int colorIndex, float yOffset, float phase)
        {
            VogueSeries3D series = new VogueSeries3D
            {
                Name = name,
                Color = _theme.SeriesColor(colorIndex)
            };
            for (int i = 0; i < 40; i++)
            {
                float x = -2f + 4f * i / 39f;
                float z = (float)(Math.Sin(x * 1.7f + phase) * 0.8f
                    + Math.Cos(x * 0.9f + phase * 1.7f) * 0.35f);
                series.Points.Add(new VoguePoint3D(x, yOffset, z));
            }
            _chart.Series.Add(series);
        }

        private void AddBarSeries(string name, int colorIndex, float yShift)
        {
            VogueSeries3D series = new VogueSeries3D
            {
                Name = name,
                Color = _theme.SeriesColor(colorIndex)
            };
            for (int gx = 0; gx < 5; gx++)
            {
                for (int gy = 0; gy < 5; gy++)
                {
                    float x = -1.2f + 0.6f * gx;
                    float y = -1.2f + 0.6f * gy + yShift;
                    float z = 0.15f + 0.45f * (1f + (float)Math.Sin(gx * 1.1f + gy * 0.7f + colorIndex));
                    series.Points.Add(new VoguePoint3D(x, y, z));
                }
            }
            _chart.Series.Add(series);
        }

        private void AddScatterSeries(string name, int colorIndex, float spread, int seed)
        {
            Random random = new Random(seed);
            VogueSeries3D series = new VogueSeries3D
            {
                Name = name,
                Color = _theme.SeriesColor(colorIndex)
            };
            for (int i = 0; i < 36; i++)
            {
                float x = -1.8f + (float)random.NextDouble() * 3.6f;
                float y = -1.4f + (float)random.NextDouble() * 2.8f;
                float z = 0.2f + (float)random.NextDouble() * spread * 1.8f;
                series.Points.Add(new VoguePoint3D(x, y, z));
            }
            _chart.Series.Add(series);
        }

        private void EnsurePieData()
        {
            if (_pie.Slices.Count > 0)
            {
                return;
            }
            string[] labels = { "Haute Couture", "Pret-a-Porter", "Accessories", "Beauty", "Jewelry", "Archive" };
            float[] values = { 32f, 24f, 18f, 14f, 8f, 4f };
            for (int i = 0; i < labels.Length; i++)
            {
                _pie.Slices.Add(new VogueSlice
                {
                    Label = labels[i],
                    Value = values[i],
                    Color = _theme.SeriesColor(i)
                });
            }
        }
    }
}
```

- [ ] **Step 2: 构建验证**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
```
Expected: `Build succeeded.`

- [ ] **Step 3: 启动 DemoApp 手动验证**

Run:
```bash
./VogueControl.DemoApp/bin/Debug/net472/VogueControl.DemoApp.exe
```
Expected: 黑金 Showroom 窗口打开；左侧六个按钮切换 Surface/Line/Bar/Scatter/Pie/Donut；图表可用鼠标旋转、滚轮缩放、双击复位；切换无异常。检查后关闭窗口。

- [ ] **Step 4: 提交**

Run:
```bash
git add -A
git commit -m "feat: add black gold demo showroom" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 13: 离屏 PNG、README 与最终验证

**Files:**
- Create: `VogueControl.Tests/RenderSamples.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`
- Modify: `VogueControl.Controls/Vogue3DControl.cs`（新增 internal 样本钩子）
- Modify: `VogueControl.Controls/VoguePie3D.cs`（新增 internal 样本钩子）
- Create: `README.md`

- [ ] **Step 1: 给基类与饼图加样本钩子**

在 `Vogue3DControl.cs` 的 `RenderToBitmap` 方法之前插入：
```csharp
        internal void SetHoverState(object tag, Point point)
        {
            _hoverTag = tag;
            _hoverPoint = point;
            OnHoverChanged();
            Invalidate();
        }
```

在 `VoguePie3D.cs` 的 `OnAnimationTick` 之前插入：
```csharp
        internal void SetHoverStateForSample(int index, Point point)
        {
            EnsureGrowArray(_slices.Count);
            for (int i = 0; i < _grow.Length; i++)
            {
                _grow[i] = i == index ? 1f : 0f;
            }
            _hoverIndex = index;
            SetHoverState(index, point);
            MarkSceneDirty();
        }
```

- [ ] **Step 2: 实现离屏出图**

Create `VogueControl.Tests/RenderSamples.cs`:
```csharp
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class RenderSamples
    {
        public static void Run(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            VogueTheme theme = new VogueTheme();

            using (VogueChart3D chart = new VogueChart3D())
            {
                chart.Surface = BuildSurfaceData(theme);
                chart.Mode = VogueChart3DMode.Surface;
                chart.ShowSurfaceWireframe = true;
                chart.XAxisTitle = "SEASON";
                chart.YAxisTitle = "LINE";
                chart.ZAxisTitle = "IMPACT";
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "01-surface.png");

                chart.Surface = null;
                chart.ShowSurfaceWireframe = false;
                chart.Series.Clear();
                AddLineSeries(chart, theme);
                chart.Mode = VogueChart3DMode.Line;
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "02-line.png");

                chart.Series.Clear();
                AddBarSeries(chart, theme);
                chart.Mode = VogueChart3DMode.Bar;
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "03-bar.png");

                chart.Series.Clear();
                AddScatterSeries(chart, theme);
                chart.Mode = VogueChart3DMode.Scatter;
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "04-scatter.png");
            }

            using (VoguePie3D pie = new VoguePie3D())
            {
                FillPie(pie, theme);
                pie.RefreshData();
                Save(pie.RenderToBitmap(900, 600), outputDirectory, "05-pie.png");

                pie.DonutMode = true;
                pie.RefreshData();
                pie.SetHoverStateForSample(1, new Point(450, 300));
                Save(pie.RenderToBitmap(900, 600), outputDirectory, "06-pie-donut-hover.png");
            }

            Console.WriteLine("Samples written to " + outputDirectory);
        }

        private static void Save(Bitmap bitmap, string directory, string name)
        {
            string path = Path.Combine(directory, name);
            using (Bitmap bmp = bitmap)
            {
                bmp.Save(path, ImageFormat.Png);
            }
            Console.WriteLine("sample: " + path);
        }

        private static VogueSurfaceData BuildSurfaceData(VogueTheme theme)
        {
            int size = 41;
            float[,] heights = new float[size, size];
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    float x = -2f + 4f * c / (size - 1);
                    float y = -2f + 4f * r / (size - 1);
                    heights[r, c] = (float)(Math.Sin(x * 2.3f) * Math.Cos(y * 2.1f) * 0.8f
                        + Math.Sin(x * 3.7f + y * 2.9f) * 0.35f);
                }
            }
            return new VogueSurfaceData
            {
                Heights = heights,
                XMin = -2f,
                XMax = 2f,
                YMin = -2f,
                YMax = 2f,
                LowColor = theme.SeriesColor(2),
                HighColor = theme.AccentSoft
            };
        }

        private static void AddLineSeries(VogueChart3D chart, VogueTheme theme)
        {
            string[] names = { "Champagne", "Rose", "Noir" };
            int[] colors = { 0, 1, 3 };
            for (int s = 0; s < 3; s++)
            {
                VogueSeries3D series = new VogueSeries3D
                {
                    Name = names[s],
                    Color = theme.SeriesColor(colors[s])
                };
                for (int i = 0; i < 40; i++)
                {
                    float x = -2f + 4f * i / 39f;
                    float y = -0.8f + 0.8f * s;
                    float z = (float)(Math.Sin(x * 1.7f + s) * 0.8f
                        + Math.Cos(x * 0.9f + s * 1.7f) * 0.35f);
                    series.Points.Add(new VoguePoint3D(x, y, z));
                }
                chart.Series.Add(series);
            }
        }

        private static void AddBarSeries(VogueChart3D chart, VogueTheme theme)
        {
            string[] names = { "Atelier", "Maison" };
            int[] colors = { 0, 4 };
            for (int s = 0; s < 2; s++)
            {
                VogueSeries3D series = new VogueSeries3D
                {
                    Name = names[s],
                    Color = theme.SeriesColor(colors[s])
                };
                for (int gx = 0; gx < 5; gx++)
                {
                    for (int gy = 0; gy < 5; gy++)
                    {
                        float x = -1.2f + 0.6f * gx;
                        float y = -1.2f + 0.6f * gy + s * 0.3f;
                        float z = 0.15f + 0.45f * (1f + (float)Math.Sin(gx * 1.1f + gy * 0.7f + colors[s]));
                        series.Points.Add(new VoguePoint3D(x, y, z));
                    }
                }
                chart.Series.Add(series);
            }
        }

        private static void AddScatterSeries(VogueChart3D chart, VogueTheme theme)
        {
            string[] names = { "Gold", "Rose", "Silver" };
            int[] colors = { 0, 1, 5 };
            int[] seeds = { 17, 29, 41 };
            for (int s = 0; s < 3; s++)
            {
                Random random = new Random(seeds[s]);
                VogueSeries3D series = new VogueSeries3D
                {
                    Name = names[s],
                    Color = theme.SeriesColor(colors[s])
                };
                for (int i = 0; i < 36; i++)
                {
                    float x = -1.8f + (float)random.NextDouble() * 3.6f;
                    float y = -1.4f + (float)random.NextDouble() * 2.8f;
                    float z = 0.2f + (float)random.NextDouble() * 1.0f;
                    series.Points.Add(new VoguePoint3D(x, y, z));
                }
                chart.Series.Add(series);
            }
        }

        private static void FillPie(VoguePie3D pie, VogueTheme theme)
        {
            string[] labels = { "Haute Couture", "Pret-a-Porter", "Accessories", "Beauty", "Jewelry", "Archive" };
            float[] values = { 32f, 24f, 18f, 14f, 8f, 4f };
            for (int i = 0; i < labels.Length; i++)
            {
                pie.Slices.Add(new VogueSlice
                {
                    Label = labels[i],
                    Value = values[i],
                    Color = theme.SeriesColor(i)
                });
            }
        }
    }
}
```

- [ ] **Step 3: 接入测试入口**

Replace `VogueControl.Tests/TestRunner.cs` with:
```csharp
using System;
using System.IO;

namespace VogueControl.Tests
{
    internal static class TestRunner
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.WriteLine("VogueControl tests");
            MathTests.Run();
            CameraTests.Run();
            MeshTests.Run();
            RendererTests.Run();
            ControlTests.Run();
            ChartDataTests.Run();
            ChartRenderTests.Run();
            PieDataTests.Run();
            PieRenderTests.Run();

            if (Assert.Failures > 0)
            {
                Console.Error.WriteLine(Assert.Failures + " test(s) failed.");
                return 1;
            }

            Console.WriteLine("All tests passed.");
            if (args.Length > 0 && args[0] == "--samples")
            {
                RenderSamples.Run(Path.Combine(Directory.GetCurrentDirectory(), "tests", "out"));
            }
            return 0;
        }
    }
}
```

- [ ] **Step 4: 运行测试并生成 6 张 PNG**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe --samples
```
Expected: `All tests passed.`，随后打印 6 行 `sample: .../tests/out/...png`，末尾 `Samples written to ...`。

Run:
```bash
ls -1 tests/out
```
Expected:
```text
01-surface.png
02-line.png
03-bar.png
04-scatter.png
05-pie.png
06-pie-donut-hover.png
```

- [ ] **Step 5: 编写 README**

Create `README.md`:
````markdown
# VogueControl

零依赖的 WinForms 3D 数据可视化控件库。目标框架 `net472`，使用自研 GDI+ 软件 3D 渲染器（Z 缓冲光栅化），不依赖 DirectX、OpenGL 或第三方包。

## 特性

- **真 3D 渲染**：透视投影、近平面裁剪、背面剔除、逐像素 Z 测试、Gouraud 光照、深度雾、透明排序。
- **`VogueChart3D`**：曲面、折线、柱状、散点四种模式；自动量程、轴/网格、图例、悬停提示。
- **`VoguePie3D`**：饼图/环形图、悬停外扩动画、切片标签、射线拾取。
- **黑金主题**：`VogueTheme` 提供背景、网格、文本、强调色与系列调色板，可在设计器中替换。
- **自适应超采样**：内部缓冲为控件尺寸的 1.0–2.0 倍，按帧耗时自动降级/恢复。
- **离屏渲染**：`RenderToBitmap(width, height)` 无需窗口即可出图，适合测试、报表与缩略图。
- **零外部依赖**：仅使用 .NET Framework 与 GDI+。

## 目录

```text
VogueControl/
├─ VogueControl.Controls/     # 控件库（输出 VogueControl.dll）
│  ├─ Engine/                 # 数学、相机、网格、场景、渲染器（无 WinForms 依赖）
│  ├─ VogueTheme.cs
│  ├─ Vogue3DControl.cs
│  ├─ VogueChart3D*.cs
│  └─ VoguePie3D*.cs
├─ VogueControl.DemoApp/      # 黑金 Showroom
├─ VogueControl.Tests/        # 控制台测试 + 离屏出图
├─ tests/out/                 # 生成的样本 PNG（被 .gitignore 忽略）
└─ docs/superpowers/          # 设计与实施计划
```

## 构建与测试

```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```

测试失败时返回非零退出码。生成 6 张离屏样本：

```bash
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe --samples
```

样本输出到 `tests/out/`：

1. `01-surface.png` — 曲面 + 轴 + 图例
2. `02-line.png` — 三条折线
3. `03-bar.png` — 柱状
4. `04-scatter.png` — 散点
5. `05-pie.png` — 饼图
6. `06-pie-donut-hover.png` — 环形 + 悬停态

## 运行 Showroom

```bash
./VogueControl.DemoApp/bin/Debug/net472/VogueControl.DemoApp.exe
```

左侧按钮切换 Surface / Line / Bar / Scatter / Pie / Donut。鼠标拖拽旋转，滚轮缩放，`Shift + 拖拽`平移，双击复位。

## 快速开始

### 折线图

```csharp
using System.Drawing;
using System.Windows.Forms;
using VogueControl;

VogueChart3D chart = new VogueChart3D
{
    Dock = DockStyle.Fill,
    Mode = VogueChart3DMode.Line,
    ShowGrid = true,
    ShowLegend = true,
    XAxisTitle = "Season",
    YAxisTitle = "Line",
    ZAxisTitle = "Impact"
};

VogueSeries3D series = new VogueSeries3D
{
    Name = "Champagne",
    Color = Color.FromArgb(212, 175, 55)
};
for (int i = 0; i < 24; i++)
{
    series.Points.Add(new VoguePoint3D(i, 0f, (float)System.Math.Sin(i * 0.4f)));
}
chart.Series.Add(series);
chart.RefreshData();
Controls.Add(chart);
```

### 曲面

```csharp
float[,] heights = new float[41, 41];
for (int r = 0; r < 41; r++)
{
    for (int c = 0; c < 41; c++)
    {
        float x = -2f + 4f * c / 40f;
        float y = -2f + 4f * r / 40f;
        heights[r, c] = (float)System.Math.Sin(x * 2f) * (float)System.Math.Cos(y * 2f);
    }
}
chart.Mode = VogueChart3DMode.Surface;
chart.Surface = new VogueSurfaceData
{
    Heights = heights,
    XMin = -2f, XMax = 2f, YMin = -2f, YMax = 2f,
    LowColor = Color.FromArgb(140, 98, 57),
    HighColor = Color.FromArgb(240, 213, 140)
};
chart.RefreshData();
```

### 饼图

```csharp
VoguePie3D pie = new VoguePie3D { Dock = DockStyle.Fill, DonutMode = true };
pie.Slices.Add(new VogueSlice { Label = "Haute Couture", Value = 32f });
pie.Slices.Add(new VogueSlice { Label = "Pret-a-Porter", Value = 24f });
pie.Slices.Add(new VogueSlice { Label = "Accessories", Value = 18f });
pie.RefreshData();
Controls.Add(pie);
```

## 主要 API

### `Vogue3DControl`

| 成员 | 说明 |
|---|---|
| `Theme` | 黑金主题，替换 `SeriesPalette` 可换色 |
| `AutoRotate` / `RotationSpeed` | 自动旋转与速度（度/秒） |
| `Supersample` / `AdaptiveQuality` | 超采样倍率与自适应降级 |
| `TargetFps` / `ShowFps` | 动画帧率与 FPS 覆盖层 |
| `CameraYaw` / `CameraPitch` / `CameraDistance` | 相机参数 |
| `HoverTag` / `HoverPoint` / `HoverChanged` | 悬停状态 |
| `RenderToBitmap(w, h)` | 离屏渲染为 `Bitmap` |
| `MarkSceneDirty()` / `ResetCamera()` | 场景失效与复位 |

### `VogueChart3D`

| 成员 | 说明 |
|---|---|
| `Mode` | `Line` / `Surface` / `Bar` / `Scatter` |
| `Series` | 折线/柱状/散点数据 |
| `Surface` | 曲面数据；`Heights[row, col]` 行→Y、列→X |
| `ShowGrid` / `GridPlaneCount` | 网格与每轴分段数 |
| `ShowLegend` / `ShowTooltip` | 图例与悬停提示 |
| `ShowSurfaceWireframe` | 曲面投影网格线（GDI+ 覆盖层，不参与深度遮挡） |
| `BarWidth` / `ScatterSize` / `LineWidth` | 几何尺寸 |
| `XAxisTitle` / `YAxisTitle` / `ZAxisTitle` | 轴标题 |

### `VoguePie3D`

| 成员 | 说明 |
|---|---|
| `Slices` | 切片集合；`Value <= 0` 或非有限值被忽略 |
| `DonutMode` / `InnerRadiusRatio` | 环形模式与内径比例 |
| `Thickness` | 切片厚度 |
| `ShowLabels` | 切片标签 |
| `HoverGrow` | 悬停外扩与轻微放大（默认开启） |
| `StartAngle` | 起始角（度） |

## 渲染管线

```text
模型坐标 -> 世界坐标 -> 视图坐标 -> 近平面裁剪 -> 透视投影 -> 视口
-> 背面剔除 -> 屏幕三角形 -> 边缘函数光栅化 -> 逐像素 Z 测试
-> Gouraud 光照 + 深度雾 -> 透明第二遍（远到近排序）
-> ARGB 缓冲 -> LockBits -> Bitmap -> GDI+ 覆盖层
```

- 行向量矩阵约定：`p' = p * M`；世界 `+Y` 向上；相机朝 `-Z` 观察。
- 图表数据约定：X/Y 为平面轴，Z 为高度轴；控件内部将 `(x, y, z)` 映射为世界 `(x, z, -y)`。
- 曲面 `NaN` / `Infinity` 顶点形成洞。
- 线条与散点是投影后的屏幕空间四边形/点精灵，不随相机重建几何。

## 已知限制

- 透明三角形按图元排序，不做逐像素顺序无关透明。
- 线条/散点为屏幕空间图元，近平面处可能被整体裁掉。
- `ShowSurfaceWireframe` 是 GDI+ 覆盖层，不参与 Z 缓冲遮挡。
- 单一方向光，无阴影与环境光遮蔽。
- 饼图悬停只拾取顶面；外扩切片仍按原始扇区拾取。
- 覆盖层使用 GDI+ 像素坐标，不做额外 DPI 缩放。

## 设计文档

- 设计：`docs/superpowers/specs/2026-12-01-voguecontrol-3d-controls-design.md`
- 计划：`docs/superpowers/plans/2026-12-01-voguecontrol-3d-controls.md`
````

- [ ] **Step 6: 最终验证**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe --samples
```
Expected: `Build succeeded.`（或零错误），`All tests passed.`，6 个 PNG 生成。

人工目视 `tests/out/` 6 张 PNG：无全黑、无三角形破面、曲面/柱体深度关系正确、饼图切片无重叠错序。DemoApp 按 Task 12 Step 3 再次启动确认可交互。

- [ ] **Step 7: 提交**

Run:
```bash
git add -A
git commit -m "feat: add offscreen samples and readme" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 14: 设计器元数据（Category / DefaultValue / Browsable）

**Files:**
- Create: `VogueControl.Tests/DesignerMetadataTests.cs`
- Modify: `VogueControl.Tests/TestRunner.cs`
- Modify: `VogueControl.Controls/Vogue3DControl.cs`
- Modify: `VogueControl.Controls/VogueChart3D.cs`
- Modify: `VogueControl.Controls/VoguePie3D.cs`

- [ ] **Step 1: 写失败测试**

Create `VogueControl.Tests/DesignerMetadataTests.cs`:
```csharp
using System;
using System.ComponentModel;
using System.Reflection;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class DesignerMetadataTests
    {
        public static void Run()
        {
            Check(typeof(Vogue3DControl), "Vogue3D", "AutoRotate", "RotationSpeed", "Supersample",
                "AdaptiveQuality", "TargetFps", "ShowFps", "CameraYaw", "CameraPitch", "CameraDistance");
            Check(typeof(VogueChart3D), "VogueChart3D", "Mode", "XAxisTitle", "YAxisTitle", "ZAxisTitle",
                "ShowGrid", "ShowLegend", "ShowTooltip", "ShowSurfaceWireframe", "GridPlaneCount",
                "BarWidth", "ScatterSize", "LineWidth");
            Check(typeof(VoguePie3D), "VoguePie3D", "DonutMode", "InnerRadiusRatio", "Thickness",
                "ShowLabels", "HoverGrow", "StartAngle");
        }

        private static void Check(Type type, string category, params string[] propertyNames)
        {
            foreach (string name in propertyNames)
            {
                PropertyInfo property = type.GetProperty(name);
                Assert.True(property != null, type.Name + "." + name + " exists");
                if (property == null)
                {
                    continue;
                }
                CategoryAttribute categoryAttribute = property.GetCustomAttribute<CategoryAttribute>();
                Assert.True(categoryAttribute != null && categoryAttribute.Category == category,
                    type.Name + "." + name + " category");
                DefaultValueAttribute defaultValue = property.GetCustomAttribute<DefaultValueAttribute>();
                Assert.True(defaultValue != null, type.Name + "." + name + " has DefaultValue");
            }
        }
    }
}
```

Modify `TestRunner.cs` to add `DesignerMetadataTests.Run();` after `PieRenderTests.Run();`.

- [ ] **Step 2: 运行，确认测试失败**

Run:
```bash
cd "D:/Eric/work/mycontrol/VogueControl"
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: FAIL，大量 `category` / `has DefaultValue` 断言失败。

- [ ] **Step 3: 添加元数据**

在 `VogueChart3D.cs`、`VoguePie3D.cs` 中加入：
```csharp
using System.ComponentModel;
```

（`Vogue3DControl.cs` 已在 Task 6 中包含该 using。）

按下表把第一列属性声明前加第二列特性行。`Theme`、`Series`、`Surface`、`Slices`、`LastRenderMilliseconds`、`HoverTag`、`HoverPoint` 额外标 `Browsable(false)`（`Theme` 仅加 Category 与 Description，不加 `Browsable(false)`）。

| 类型 | 特性行 |
|---|---|
| `Vogue3DControl.Theme` | `[Category("Vogue3D"), Description("背景、文本与系列调色板。")]` |
| `Vogue3DControl.AutoRotate` | `[Category("Vogue3D"), DefaultValue(false), Description("自动旋转相机。")]` |
| `Vogue3DControl.RotationSpeed` | `[Category("Vogue3D"), DefaultValue(18f), Description("自动旋转速度（度/秒）。")]` |
| `Vogue3DControl.Supersample` | `[Category("Vogue3D"), DefaultValue(1.5f), Description("内部超采样倍率，1.0–2.0。")]` |
| `Vogue3DControl.AdaptiveQuality` | `[Category("Vogue3D"), DefaultValue(true), Description("按帧耗时自动降级/恢复超采样。")]` |
| `Vogue3DControl.TargetFps` | `[Category("Vogue3D"), DefaultValue(60), Description("动画目标帧率。")]` |
| `Vogue3DControl.ShowFps` | `[Category("Vogue3D"), DefaultValue(false), Description("显示 FPS 与渲染耗时。")]` |
| `Vogue3DControl.CameraYaw` | `[Category("Vogue3D"), DefaultValue(-35f), Description("相机水平角（度）。")]` |
| `Vogue3DControl.CameraPitch` | `[Category("Vogue3D"), DefaultValue(25f), Description("相机俯仰角（度）。")]` |
| `Vogue3DControl.CameraDistance` | `[Category("Vogue3D"), DefaultValue(10f), Description("相机距离。")]` |
| `Vogue3DControl.LastRenderMilliseconds` | `[Browsable(false)]` |
| `Vogue3DControl.HoverTag` | `[Browsable(false)]` |
| `Vogue3DControl.HoverPoint` | `[Browsable(false)]` |
| `VogueChart3D.Series` | `[Browsable(false)]` |
| `VogueChart3D.Mode` | `[Category("VogueChart3D"), DefaultValue(VogueChart3DMode.Surface), Description("图表模式。")]` |
| `VogueChart3D.Surface` | `[Browsable(false)]` |
| `VogueChart3D.XAxisTitle` | `[Category("VogueChart3D"), DefaultValue("X"), Description("X 轴标题。")]` |
| `VogueChart3D.YAxisTitle` | `[Category("VogueChart3D"), DefaultValue("Y"), Description("Y 轴标题。")]` |
| `VogueChart3D.ZAxisTitle` | `[Category("VogueChart3D"), DefaultValue("Z"), Description("Z 轴标题。")]` |
| `VogueChart3D.ShowGrid` | `[Category("VogueChart3D"), DefaultValue(true), Description("显示轴与网格。")]` |
| `VogueChart3D.ShowLegend` | `[Category("VogueChart3D"), DefaultValue(true), Description("显示图例。")]` |
| `VogueChart3D.ShowTooltip` | `[Category("VogueChart3D"), DefaultValue(true), Description("悬停时显示数据提示。")]` |
| `VogueChart3D.ShowSurfaceWireframe` | `[Category("VogueChart3D"), DefaultValue(false), Description("曲面叠加投影网格线。")]` |
| `VogueChart3D.GridPlaneCount` | `[Category("VogueChart3D"), DefaultValue(5), Description("每轴网格分段数。")]` |
| `VogueChart3D.BarWidth` | `[Category("VogueChart3D"), DefaultValue(0.6f), Description("柱体宽度（数据单位）。")]` |
| `VogueChart3D.ScatterSize` | `[Category("VogueChart3D"), DefaultValue(6f), Description("散点直径（像素）。")]` |
| `VogueChart3D.LineWidth` | `[Category("VogueChart3D"), DefaultValue(3f), Description("折线宽度（像素）。")]` |
| `VoguePie3D.Slices` | `[Browsable(false)]` |
| `VoguePie3D.DonutMode` | `[Category("VoguePie3D"), DefaultValue(false), Description("环形模式。")]` |
| `VoguePie3D.InnerRadiusRatio` | `[Category("VoguePie3D"), DefaultValue(0.45f), Description("环形内径比例。")]` |
| `VoguePie3D.Thickness` | `[Category("VoguePie3D"), DefaultValue(0.18f), Description("切片厚度。")]` |
| `VoguePie3D.ShowLabels` | `[Category("VoguePie3D"), DefaultValue(true), Description("显示切片标签。")]` |
| `VoguePie3D.HoverGrow` | `[Category("VoguePie3D"), DefaultValue(true), Description("悬停外扩与轻微放大。")]` |
| `VoguePie3D.StartAngle` | `[Category("VoguePie3D"), DefaultValue(0f), Description("起始角（度）。")]` |

示例（其他属性按同样方式插入）：
```csharp
        [Category("VogueChart3D"), DefaultValue(true), Description("显示轴与网格。")]
        public bool ShowGrid
        {
            get { return _showGrid; }
            set { _showGrid = value; MarkSceneDirty(); }
        }
```

- [ ] **Step 4: 运行测试，确认通过**

Run:
```bash
dotnet build VogueControl.sln -v q
./VogueControl.Tests/bin/Debug/net472/VogueControl.Tests.exe
```
Expected: `All tests passed.`

- [ ] **Step 5: 提交**

Run:
```bash
git add -A
git commit -m "feat: add designer metadata to public properties" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
```
