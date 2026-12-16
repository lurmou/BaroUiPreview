# BaroUiPreview — Contributor & AI Agent Guide

Offscreen, native MonoGame UI preview and screenshot renderer for Barotrauma
C# mods: it loads the player's real `Barotrauma.dll`, UI style, atlases, and
fonts, renders `GUIFrame` trees to PNG in seconds, and exists so UI defects
are caught by inspecting images instead of launching the game.

Two audiences, two documents — do not confuse them:

- **Using this tool from a mod repository** (rendering your mod's UI):
  [AI_GUIDE.md](AI_GUIDE.md) / [AI_GUIDE_ZH.md](AI_GUIDE_ZH.md), including the
  ready-to-paste snippet for a mod's own `AGENTS.md`.
- **Developing this repository itself**: this file.

## Architecture boundaries

- Single .NET 8 executable in `src/BaroUiPreview/` (`Program.cs` entry,
  `BaroUiHost.cs` engine bootstrap and render loop,
  `IBaroUiPreviewScene.cs` the scene contract, `BaroMockWorld.cs` mock
  world/entity helpers, `DemoPreviewScene.cs` the built-in showcase).
  Keep the scene contract small and stable: external scene projects compile
  against `IBaroUiPreviewScene`, so breaking it breaks every consumer.
- **No game files in this repository.** Barotrauma assemblies are referenced
  from the local installation (`BarotraumaDir` / `BAROTRAUMA_DIR`, standard
  Steam paths as fallback) with `Private=false`. Never commit
  `Barotrauma.dll`, game content, fonts, or atlases, and never copy them into
  build output.
- Type identity matters: external scenes must reference this project with
  `Private=false` so there is exactly one `IBaroUiPreviewScene` type.
  Changes that would duplicate the assembly into scene output are defects.
- Rendering fidelity is the product. A change that makes output faster but
  diverges from the game's real style, scaling, or font behaviour is a
  regression, not an optimisation. Prefer driving the real engine types over
  reimplementing layout or text measurement.
- Each language renders in a separate child process so Barotrauma's static
  `TextManager` and font atlases re-initialise cleanly. Do not "optimise"
  this into in-process language switching.

## Mocking rules

- Scenes populate mock state through `BaroMockWorld` and the scene itself;
  production mod UI classes are never modified just to make them renderable.
- Mock data must be representative: populated lists, empty states, active and
  idle rows, error/warning states. A preview that only shows the happy path
  verifies nothing.
- Preview harnesses and rendered PNGs live **outside** any shipped mod folder
  (`LocalMods/<ModName>/`); Workshop subscribers receive zero preview bytes.
  `out/` output is gitignored and stays that way, except the curated demo
  images under `docs/images/`.

## Code intelligence workflow

- **Own code first, symbol-level:** prefer an LSP-backed tool (Serena) for
  reference lookup across the host/scene boundary and diagnostics immediately
  after editing, instead of waiting for a full render run. This codebase is
  small; the win is precise cross-references, not bulk reading.
- **Vanilla Barotrauma sources are a large external tree:** search them with
  `rg`, and audit structure (method calls, Harmony patch targets, subclass
  relationships) with `ast-grep` YAML `kind:` rules — bare inline patterns
  miss attribute-decorated and multi-line C# signatures. Never point an LSP
  server at the decompiled vanilla tree.
- Verify engine signatures against the actual `Barotrauma.dll` in the local
  installation before writing code against them. Do not guess member names,
  parameter order, or style identifiers from memory; a wrong guess renders a
  plausible-looking but false preview.

## Verification gate (before calling anything done)

There is no CI for this repository yet: it needs a local Barotrauma
installation and a GPU/desktop session, so verification is a local,
recorded procedure. State exactly what was run and inspected; "builds" is
not "renders correctly".

```powershell
# Built-in showcase, both languages
.\scripts\preview-ui.ps1 -Lang all

# Dense panels also at a tight resolution
.\scripts\preview-ui.ps1 -Lang all -Width 1280 -Height 720
```

- Open and inspect every rendered PNG directly. Check, per
  [AI_GUIDE.md](AI_GUIDE.md): no text clipping or `AutoScaleHorizontal`
  micro-shrinkage, indicator lamps actually lit (`GUITickBox` + `Selected`,
  not a plain `GUIFrame`), `RichString` colour tags rendered rather than
  literal, no raw localisation keys or fallback-language leakage in either
  language, list rows and scrollbars unclipped.
- A change to host bootstrap, mocking, or the scene contract must be verified
  against at least one external scene (`samples/SampleModScene` or a real
  mod scene via `-SceneDll`), not only the built-in demo.
- README and AI_GUIDE exist in English and Chinese pairs; a behaviour or
  usage change updates both languages in the same change, and demo images in
  `docs/images/` are regenerated when rendering output visibly changes.
- Reproduce first: for a rendering bug, keep the failing PNG (or the scene
  that produces it) as the baseline, fix, re-render the same scene, and
  compare. Enumerate the forms (language, resolution, HUD scale, empty vs
  populated) instead of verifying only the reported one.
