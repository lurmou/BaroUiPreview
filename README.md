# BaroUiPreview

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Barotrauma](https://img.shields.io/badge/Barotrauma-C%23%20Mod%20Tool-1f6feb.svg)](https://github.com/FakeFishGames/Barotrauma)

**Offscreen, native MonoGame UI preview & screenshot renderer for Barotrauma C# mods and plugins.**

Render real Barotrauma `GUIFrame`, `GUIStyle`, `GUIComponent`, `RichString` colors, vanilla/mod item icons, progress bars, indicator lamps, and custom `GUICustomComponent` drawings straight to `.png` files **in ~2 seconds without launching Steam, loading a submarine, or entering a campaign.**

[English](README.md) · [简体中文](README_ZH.md) · [AI Agent Guide (EN)](AI_GUIDE.md) · [AI 编程助手使用指南 (中文)](AI_GUIDE_ZH.md)

---

## Screenshots (Rendered Offscreen with `BaroUiPreview`)

| English (`--lang en`, 1920×1080) | Simplified Chinese (`--lang zh`, 1920×1080) |
| --- | --- |
| ![English Demo](docs/images/demo_en.png) | ![Chinese Demo](docs/images/demo_zh.png) |

---

## Why Use BaroUiPreview?

Developing C# client UI in Barotrauma usually means restarting the game, loading a sub, opening terminals manually, and repeating for every language or screen resolution. `BaroUiPreview` eliminates that loop:

1. **Pixel-Exact Native Engine Rendering**: Loads your local installation's actual `Barotrauma.dll`, `Content/UI/style.xml`, `UIAtlas*.png`, localized fonts (`NotoSans` / `Exo2`), and `ItemPrefab` icons via MonoGame `RenderTarget2D`.
2. **Multi-Language & Multi-Resolution Matrix**: Export `en`, `zh`, `zh-tw`, `ru`, `de`, `fr`, `ja`, `ko`, etc. at `1920×1080`, `1280×720`, or custom `--hud-scale` in a single script run.
3. **Zero Workshop Bloat**: Keep your preview project completely **outside** `LocalMods/<YourMod>/` and pass it via `--scene-dll`. Players downloading your mod from Steam Workshop receive **0 extra bytes**.
4. **Built for AI-Assisted Modding**: Coding agents (Claude Code, Cursor, Codex, Antigravity, etc.) can build UI, render PNGs, inspect them directly with vision, catch clipped text / tiny fonts / overlapping controls, and iterate before you even launch the game. See [AI_GUIDE.md](AI_GUIDE.md).

---

## Requirements

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A local installation of **Barotrauma** (used at build & run time; **no game files or binaries are included in this repository**)
- A graphical desktop session / GPU context (MonoGame creates a hidden offscreen-positioned window briefly while rendering)

---

## Quick Start

```powershell
git clone https://github.com/lurmou/BaroUiPreview.git
cd BaroUiPreview

# Render the built-in vanilla showcase in English and Simplified Chinese
.\scripts\preview-ui.ps1 -Lang all
```

`BaroUiPreview` automatically searches standard Steam paths and the `BAROTRAUMA_DIR` environment variable. If your game is in a custom location:

```powershell
.\scripts\preview-ui.ps1 -BarotraumaDir "D:\Games\Barotrauma" -Lang all
```

Output images are written to `out\en\demo_panel.png` and `out\zh\demo_panel.png`.

---

## Previewing Your Own Barotrauma Mod UI (Zero Bloat Pattern)

Keep your preview scenes in a separate directory **outside** `LocalMods\<YourMod>\`:

```text
Barotrauma/
├── LocalMods/
│   └── MyAwesomeMod/             # Shipped to Steam Workshop (0 preview files!)
│       ├── filelist.xml
│       └── bin/Client/MyAwesomeMod.Client.dll
└── ModTools/
    ├── BaroUiPreview/            # This repo
    └── MyAwesomeModPreview/      # Your external scene project
        ├── MyAwesomeModPreview.csproj
        └── MyScenes.cs
```

### 1. Create an external `.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <CopyLocalLockFileAssemblies>false</CopyLocalLockFileAssemblies>
  </PropertyGroup>

  <ItemGroup>
    <!-- Do NOT copy BaroUiPreview.dll so IBaroUiPreviewScene type identity matches -->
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

### 2. Implement `IBaroUiPreviewScene`

See [samples/SampleModScene/SampleScene.cs](samples/SampleModScene/SampleScene.cs) for a full template:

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

        // Build your real mod UI using mock ViewModels / BaroMockWorld helpers
        var builder = new MyTerminalUiBuilder();
        builder.Build(frame);

        host.RenderPanelToPng(canvas, frame, Path.Combine(outputDir, "terminal.png"));
    }
}
```

### 3. Render

```powershell
.\scripts\preview-ui.ps1 `
  -ModDir "E:\SteamLibrary\steamapps\common\Barotrauma\LocalMods\MyAwesomeMod" `
  -SceneDll "..\MyAwesomeModPreview\bin\Release\net8.0\MyAwesomeModPreview.dll" `
  -Lang all
```

---

## CLI Options

| Flag | Description | Default |
| --- | --- | --- |
| `--baro <dir>` | Path to Barotrauma installation (`Barotrauma.dll`) | Auto-detected / `BAROTRAUMA_DIR` |
| `--mod <dir>` | Mod directory containing `filelist.xml` (repeatable) | None |
| `--scene-dll <path>` | External `.dll` implementing `IBaroUiPreviewScene` | Built-in `demo` |
| `--scene <name>` | Only render the matching `IBaroUiPreviewScene.Name` | All scenes in DLL |
| `--lang <code\|name>` | `en`, `zh`, `zh-tw`, `ru`, `de`, `fr`, `ja`, `ko`, `es`, `pt`, `pl`, `tr`, or exact XML name | `en` |
| `--width <px>` | Virtual backbuffer width | `1920` |
| `--height <px>` | Virtual backbuffer height | `1080` |
| `--hud-scale <float>` | Barotrauma `HUDScale` / `InventoryScale` | `1.0` |
| `--out <dir>` | Output PNG folder | `out/<lang>` |
| `--skip-items` | Skip `ItemFile` loading for faster text/layout-only iterations | `false` |

---

## Helper APIs Included

- **`BaroUiHost`**:
  - `CreateRootCanvas()` — full-screen transparent `GUIFrame`
  - `CreateCenteredItemUiFrame(canvas, relativeSize, minSize, maxSize, style)` — standard `ItemUI` window with top `GUIDragHandle` spacing
  - `ForceLayout(root)` — recursively recalculates `RectTransform`, `GUILayoutGroup`, and `GUIListBox` scrollbars
  - `RenderPanelToPng(canvas, panel, outPngPath, marginPx)` — renders via `DrawManually` into a `RenderTarget2D` and exports cropped PNG
- **`BaroMockWorld`**:
  - `CreateSubmarineShell(subId, name)`
  - `RegisterMockItem(id, prefabId, sub, roomName)` — creates & registers an offline `Item` in `Entity.dictionary` with real `ItemPrefab`, tags, and `CurrentHull`
  - `AttachComponentToItem(item, comp)` / `AttachMockPowered(item, watts, ...)`

---

## Troubleshooting & Limitations

- **`System.Collections.Immutable` version mismatch**: Barotrauma 1.x `.dll` files bind to `System.Collections.Immutable 9.0.0.0`, while the .NET 8 SDK includes `8.0.0.0`. `BaroUiPreview.csproj` references `$(BarotraumaDir)\System.Collections.Immutable.dll` with `<Private>true</Private>` so it runs out-of-the-box.
- **`GUIComponent.DrawAuto` vs `DrawManually`**: Standalone frames constructed outside `Screen.Selected` have `AutoDraw = false`, so `BaroUiHost` intentionally calls `canvas.DrawManually(..., alsoChildren: true, recursive: true)`.
- **Headless CI / no GPU**: MonoGame requires an active graphics context (GPU/display driver). On Linux headless servers without a display, wrap execution with `xvfb-run` + Mesa software rendering if needed.
- **No Steamworks / Audio / Simulation**: Submarines, AI characters, water, and physics are intentionally skipped. Code paths calling `Entity.FindEntityByID(...)` should register lightweight mock shells via `BaroMockWorld`.

---

## License & Disclaimer

- Licensed under the [MIT License](LICENSE).
- **Disclaimer**: `BaroUiPreview` is an independent community modding tool and is not affiliated with FakeFish or Undertow Games. It contains **zero** Barotrauma copyrighted assets or binaries; users must provide their own licensed copy of Barotrauma locally.
