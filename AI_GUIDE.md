# AI Coding Agent Guide — Using BaroUiPreview

This guide explains how AI coding agents (Claude Code, Antigravity, Cursor, Codex, GitHub Copilot, etc.) can use `BaroUiPreview` to **self-verify Barotrauma C# UI changes visually** before asking a human player to launch the game.

[中文版本 (AI_GUIDE_ZH.md)](AI_GUIDE_ZH.md)

---

## 1. The Closed-Loop Visual Workflow

When modifying or creating any `GUIFrame`, `GUILayoutGroup`, `GUIListBox`, `GUITickBox`, `GUITextBlock`, or custom `GUICustomComponent` chart in a Barotrauma mod:

1. **Build the Mod**: Compile your mod's client assembly (e.g., `MyMod.Client.dll`).
2. **Build & Run the External Preview Scene**:
   ```powershell
   .\scripts\preview-ui.ps1 `
     -ModDir "<PathToMod>" `
     -SceneDll "<PathToExternalSceneDll>" `
     -Lang all
   ```
   Optionally test tight resolutions too (`-Width 1280 -Height 720`).
3. **Inspect Every Rendered PNG Directly** using your file/image-reading tool (`read_file` / vision input).
4. **Fix Visual Defects Before Reporting Done**: Catch clipping, tiny scaled fonts, overlapping columns, dark/unlit indicator lamps, missing translations, and raw identifiers yourself — then re-run and re-inspect the updated PNG.

---

## 2. Ready-to-Paste `AGENTS.md` / `.cursorrules` Snippet

Drop this into your Barotrauma mod repository's `AGENTS.md` or `.cursorrules`:

```markdown
## Offline Native UI Verification (BaroUiPreview)
- After creating or modifying any client UI (`GUIFrame`, layout ratios, `RichString` formatting, XML localization keys used in UI), you MUST run the external preview harness (`..\BaroUiPreview\scripts\preview-ui.ps1` / `preview-mod.ps1`) for both `en` and `zh` (and `1280x720` if changing dense panels).
- Read the generated `.png` screenshots with your image viewer tool before reporting completion.
- Verify: zero text clipping/overlap, crisp `AutoScaleHorizontal` legibility, lit `GUITickBox` lamps where expected, populated mock lists, and zero raw localization keys (`xe.*` / fallback English inside CN renders).
- Never commit or place preview harnesses or `.png` artifacts inside the shipped mod folder (`LocalMods/<ModName>/`). Keep them in a sibling folder outside the mod.
```

---

## 3. Barotrauma-Specific Visual Audit Checklist

When inspecting rendered PNGs from `BaroUiPreview`, check these Barotrauma engine gotchas specifically:

1. **`AutoScaleHorizontal` Shrinkage**:
   - Barotrauma silently shrinks `GUITextBlock` text to micro-size when `RectTransform` width is too narrow for Chinese or German/English labels. If text looks blurry or tiny compared to neighbors, widen its relative column width or shorten the label.
2. **Indicator Lamps (`GUITickBox` vs `GUIFrame`)**:
   - Vanilla styles `"IndicatorLightGreen"`, `"IndicatorLightYellow"`, `"IndicatorLightRed"` rely on `Selected = true` + **`GUITickBox.Box`**. Applying indicator styles to a plain `GUIFrame` without matching sprite states often renders dark/unlit! Verify lamps actually glow in screenshots.
3. **`RichString` (`‖color:...‖...‖color:end‖`) Tags**:
   - Never use `SetRichText` where raw `‖color:` tags appear as literal text (check that `GUITextBlock.SetRichText(...)` is called rather than `.Text = ...`!).
   - Verify contrast against `"InnerFrameDark"` (`#0e1216`–`#151c22`) backgrounds; prefer `#d8e6f0`, `#66e099`, `#7fd8ff`, `#ffd255`.
4. **Raw Localization Keys or Fallback Leakage**:
   - Look at both `en` and `zh` PNGs side by side: if any Chinese screenshot shows raw English words or `mod.key.name`, check your `TextFile` key spelling or `fallback` logic.
5. **List Row Clipping (`GUIListBox`)**:
   - Check the bottom item and vertical scrollbar of `GUIListBox` containers (especially inspector boxes under 150px height). Ensure long multi-line descriptions wrap cleanly (`wrap: true`) or fit cleanly within the viewport.
6. **Stale Search Filters Across Sub-Tabs**:
   - When simulating multi-step flows (e.g., jumping to a recipe then switching to another sub-tab), verify search inputs don't silently hide everything on the target view.

---

## 4. Mocking Patterns for AI-Generated Scenes

When a mod UI calls runtime singletons (`Entity.FindEntityByID`, `Submarine`, `GameMain.Client`, cached network packets), do **not** modify production UI classes just to render them. Instead, populate mock state inside your external `IBaroUiPreviewScene`:

- **World Entities (`Entity.FindEntityByID`)**: Use `BaroMockWorld.CreateSubmarineShell(...)`, `BaroMockWorld.RegisterMockItem(id, prefabId, sub, roomName)`, and `BaroMockWorld.AttachMockPowered(item, watts)`.
- **Tab / Sub-View Switching**: Drive `GUIButton.OnClicked?.Invoke(btn, btn.UserData)` or invoke your ViewModel / `ApplySync` methods directly with representative non-empty data (include both active items, idle rows, error/warning states, and `Q0`–`Q3` items).
- **Static Isolation Between Languages**: Always render each language in a separate child process (which `scripts/preview-ui.ps1` already does automatically) so Barotrauma's static `TextManager` and font atlases re-initialize cleanly per language.
