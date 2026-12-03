# BaroUiPreview

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Barotrauma](https://img.shields.io/badge/Barotrauma-潜渊症%20UI%20预览工具-1f6feb.svg)](https://github.com/FakeFishGames/Barotrauma)

**《潜渊症》(Barotrauma) Mod 离屏原生 UI 渲染与截图预览工具。**

无需启动 Steam、无需进潜艇、无需进战役存档，约 **2 秒** 直接调用游戏本体的 `Barotrauma.dll` + MonoGame 引擎，将你的 C# `GUIFrame`、`GUIStyle`、`RichString` 富文本颜色、原版/Mod 物品图标、进度条、指示灯及自定义矢量绘图 **1:1 像素级渲染为 PNG 图片**。

[English](README.md) · [简体中文](README_ZH.md) · [AI Agent Guide (EN)](AI_GUIDE.md) · [AI 编程助手使用指南 (中文)](AI_GUIDE_ZH.md)

---

## 实机级离屏渲染效果（由 `BaroUiPreview` 直接输出）

| 英文环境（`--lang en`, 1920×1080） | 简体中文环境（`--lang zh`, 1920×1080） |
| --- | --- |
| ![English Demo](docs/images/demo_en.png) | ![Chinese Demo](docs/images/demo_zh.png) |

---

## 核心优势

做《潜渊症》C# 客户端 UI 最痛苦的是每次微调边距或字号都要重启游戏、开潜艇、点开设备界面，多语言还得切一次语言再进一次。`BaroUiPreview` 彻底省掉这步：

1. **100% 原版引擎逐像素还原**：直接引导你本机安装的 `Barotrauma.dll`、原版 `Content/UI/style.xml`、`UIAtlas*.png`、字体文件（中/英文原生字体）以及原版/Mod `ItemPrefab` 图标与词条。
2. **多语言 + 多分辨率一键批量出图**：一条命令同时导出 `en` / `zh`（也支持 `zh-tw`、`ru`、`de`、`fr`、`ja`、`ko` 等）以及 `1920×1080`、`1280×720` 或不同 `--hud-scale` 的布局对比图。
3. **对工坊 Mod 体积零污染**：预览工程完全放在 `LocalMods/<你的Mod>/` **之外**，通过 `--scene-dll` 外挂加载。玩家从创意工坊订阅下载你的 Mod **不会多下载哪怕 1 字节**。
4. **专为 AI 辅助开发闭环设计**：配合 Claude Code、Cursor、Codex、Antigravity 等具有视觉读图能力的 AI 编程工具，可实现“改代码 → 自动出图 → AI 自己看 PNG 查压字/截断/对齐 → 修复后再出图验收”。详见 [AI_GUIDE_ZH.md](AI_GUIDE_ZH.md)。

---

## 环境要求

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- 本机已安装正版 **《潜渊症》(Barotrauma)**（本开源仓库 **不包含** 任何游戏二进制文件或美术资源）
- 正常桌面图形环境 / 显卡驱动（渲染时 MonoGame 会在屏幕外创建一个极短暂的隐藏窗口用于获取 GPU 上下文）

---

## 快速上手

```powershell
git clone https://github.com/lurmou/BaroUiPreview.git
cd BaroUiPreview

# 一键构建并渲染自带的内置原版 UI 示例（同时导出英文 + 简体中文）
.\scripts\preview-ui.ps1 -Lang all
```

工具会自动检索环境变量 `BAROTRAUMA_DIR` 与常见 Steam 安装目录。如果游戏安装在其他路径：

```powershell
.\scripts\preview-ui.ps1 -BarotraumaDir "D:\Games\Barotrauma" -Lang all
```

生成的图片位于 `out\en\demo_panel.png` 与 `out\zh\demo_panel.png`。

---

## 接入你自己的 Mod UI（推荐与 Mod 本体分离）

建议把外挂场景工程放在 `LocalMods\<你的Mod>\` 外部，避免玩家打包上传创意工坊时把开发工具一起打进去：

```text
Barotrauma/
├── LocalMods/
│   └── MyAwesomeMod/             # 真正发布到工坊的 Mod（0 开发垃圾！）
│       ├── filelist.xml
│       └── bin/Client/MyAwesomeMod.Client.dll
└── ModTools/
    ├── BaroUiPreview/            # 本开源工具仓库
    └── MyAwesomeModPreview/      # 你自己的外部场景工程
        ├── MyAwesomeModPreview.csproj
        └── MyScenes.cs
```

### 1. 新建外部 `.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <CopyLocalLockFileAssemblies>false</CopyLocalLockFileAssemblies>
  </PropertyGroup>

  <ItemGroup>
    <!-- 必须 Private=false，防止重复复制 BaroUiPreview.dll 导致接口类型不匹配 -->
    <ProjectReference Include="..\BaroUiPreview\src\BaroUiPreview\BaroUiPreview.csproj">
      <Private>false</Private>
    </ProjectReference>
    <Reference Include="Barotrauma"><HintPath>$(BarotraumaDir)\Barotrauma.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="BarotraumaCore"><HintPath>$(BarotraumaDir)\BarotraumaCore.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="XNATypes"><HintPath>$(BarotraumaDir)\XNATypes.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="MyAwesomeMod.Client"><HintPath>$(MyModDir)\bin\Client\MyAwesomeMod.Client.dll</HintPath><Private>false</Private></Reference>
  </ItemGroup>
</Project>
```

### 2. 实现 `IBaroUiPreviewScene`

完整模板可参考 [samples/SampleModScene/SampleScene.cs](samples/SampleModScene/SampleScene.cs)：

```csharp
public sealed class MyModScenes : IBaroUiPreviewScene
{
    public string Name => "my-mod";

    public void RenderAll(BaroUiHost host, string outputDir)
    {
        var canvas = host.CreateRootCanvas();
        var frame = host.CreateCenteredItemUiFrame(
            canvas,
            relativeSize: new Vector2(0.72f, 0.80f),
            minSize: new Point(920, 620));

        // 传入模拟数据或构建你的真实 UI Builder
        var builder = new MyTerminalUiBuilder();
        builder.Build(frame);

        host.RenderPanelToPng(canvas, frame, Path.Combine(outputDir, "terminal.png"));
    }
}
```

### 3. 运行出图

```powershell
.\scripts\preview-ui.ps1 `
  -ModDir "E:\SteamLibrary\steamapps\common\Barotrauma\LocalMods\MyAwesomeMod" `
  -SceneDll "..\MyAwesomeModPreview\bin\Release\net8.0\MyAwesomeModPreview.dll" `
  -Lang all
```

---

## 常用命令行参数

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `--baro <dir>` | 游戏本体目录（含 `Barotrauma.dll`） | 自动检测 / `BAROTRAUMA_DIR` |
| `--mod <dir>` | 含 `filelist.xml` 的 Mod 目录（可多次传入） | 无 |
| `--scene-dll <path>` | 实现 `IBaroUiPreviewScene` 的外部场景 DLL | 运行内置 `demo` |
| `--scene <name>` | 仅渲染指定名称的场景 | 运行 DLL 内全部场景 |
| `--lang <code\|name>` | 语言：`en`、`zh`、`zh-tw`、`ru`、`de`、`fr`、`ja`、`ko` 等 | `en` |
| `--width <px>` | 虚拟分辨率宽度 | `1920` |
| `--height <px>` | 虚拟分辨率高度 | `1080` |
| `--hud-scale <float>` | 潜渊症 `HUDScale` 倍率 | `1.0` |
| `--out <dir>` | PNG 输出目录 | `out/<lang>` |
| `--skip-items` | 跳过加载 `ItemFile`（纯测文本/框架时更快） | `false` |

---

## 常见注意事项

- **为何包含 `System.Collections.Immutable` 私有引用**：`Barotrauma.dll` 编译期绑定 `v9.0.0.0`，而 .NET 8 SDK 默认提供 `v8.0.0.0`，`BaroUiPreview.csproj` 已自动从游戏目录绑定正确版本。
- **不跑模拟世界**：本工具跳过音频、Steamworks、关卡、潜艇与物理仿真；若 UI 内部调用了 `Entity.FindEntityByID(...)`，可使用内置 `BaroMockWorld.RegisterMockItem(...)` 与 `CreateSubmarineShell(...)` 一行注入轻量实体壳。

---

## 开源协议与免责声明

- 采用 [MIT License](LICENSE) 开源。
- **免责声明**：本项目为《潜渊症》第三方社区开发辅助工具，与 FakeFish / Undertow Games 无关联；仓库内不包含任何游戏版权资产或运行库，使用者需在本机拥有合法的游戏安装副本。
