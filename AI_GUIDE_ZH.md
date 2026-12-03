# AI 编程助手使用指南（`BaroUiPreview`）

本文档说明如何让 AI 编程助手（Antigravity、Claude Code、Cursor、Codex、GitHub Copilot 等）接入 `BaroUiPreview`，实现**《潜渊症》Mod UI 改完代码后不启动游戏直接出图、AI 自己看图验收与修复问题**的闭环工作流。

[English Version (AI_GUIDE.md)](AI_GUIDE.md)

---

## 1. AI 视觉自检标准闭环

当让 AI 修改或新建任何 `GUIFrame`、`GUILayoutGroup`、`GUIListBox`、`GUITickBox`、`GUITextBlock` 或自定义 `GUICustomComponent` 图表时，推荐固定走以下 4 步：

1. **构建 Mod 客户端 DLL**：编译你的 Mod（例如 `MyMod.Client.dll`）。
2. **构建并运行外部预览场景**：
   ```powershell
   .\scripts\preview-ui.ps1 `
     -ModDir "<Mod路径>" `
     -SceneDll "<外部场景DLL路径>" `
     -Lang all
   ```
   对于紧凑弹窗或密集表格，可追加 `-Width 1280 -Height 720` 测试小屏适配。
3. **AI 主动调用图像读取能力检查 PNG**（如 `read_file` / 视觉识别输入）。
4. **先修图再交付**：在用户打开游戏测试之前，AI 自己抓出压字、缩字、指示灯不亮、列表底部截断、漏翻译等问题，修改后重新出图确认。

---

## 2. 可直接复制到 `AGENTS.md` / `.cursorrules` 的规范片段

把下面这段直接贴进你的《潜渊症》Mod 仓库根目录 `AGENTS.md` 或 `.cursorrules` 中即可生效：

```markdown
## 离线原生 UI 视觉自检（BaroUiPreview）
- 凡新增或修改客户端 UI 布局（`GUIFrame`、列宽比例、`RichString` 富文本、UI 相关本地化词条）后，必须运行外部预览脚本输出 `zh` 与 `en` 双语截图（密集面板建议加跑 `1280x720`）。
- 交付前必须亲自用图片读取工具回读生成的 `.png` 截图核验效果。
- 核验重点：无压字/无溢出、`AutoScaleHorizontal` 未缩成极小蚂蚁字、`GUITickBox` 状态灯正常点亮、列表数据饱满无空白、无裸露 Key 或中文界面混入英文 Fallback。
- 预览工程与生成的 `.png` 严禁放进发布的 Mod 目录（`LocalMods/<ModName>/`）内，保持外部独立目录零污染。
```

---

## 3. 《潜渊症》UI 看图专项检查清单（AI 必查 6 项）

AI 回读 PNG 截图时，重点盯紧以下《潜渊症》原版 UI 常见坑：

1. **`AutoScaleHorizontal` 悄悄把字缩太小**
   - 当 `GUITextBlock` 宽度略窄时，原版引擎会自动等比缩放字体而不报错；肉眼看图时如果某行字明显比同行小一圈，应加宽列占比或精简文案（如改用精简主标签 + `ToolTip` 悬停详述）。
2. **状态指示灯不亮（`GUITickBox` vs `GUIFrame`）**
   - `IndicatorLightGreen` / `IndicatorLightYellow` / `IndicatorLightRed` 必须配合 `GUITickBox`（操作 `lamp.Box` 样式与 `Selected = true`）；若误用普通 `GUIFrame` 且未正确触发状态图集，截图中灯位往往发黑不亮。
3. **`RichString`（`‖color:...‖...‖color:end‖`）未解析**
   - 检查图中是否把 `‖color:` 原样印成了字符串（需调用 `SetRichText(...)` 而非直接赋值 `.Text`）。
   - 检查颜色在 `InnerFrameDark` 深底上的可读性（推荐 `#d8e6f0` 柔白、`#66e099` 绿、`#7fd8ff` 浅青、`#ffd255` 琥珀金）。
4. **漏翻译 / 英文 Fallback 泄露**
   - 并排对比 `en` 与 `zh` 两套图：若中文图中混出 `Apply` / `Item` 或裸露 `mod.key`，立即修正对应 `ChineseSimplified.xml` 词条键名。
5. **`GUIListBox` 底部截断与滚动条遮挡**
   - 检查高度较紧的列表框最后一行文字是否被底部裁切一半，必要时增大行容器比例或开启 `wrap: true`。
6. **跨子页切换残留搜索过滤词**
   - 模拟完“搜索跳转 -> 切去其他子页”流程后，看图确认原搜索词有没有把新页签的内容全部过滤成空列表。

---

## 4. 给 AI 编写外部 Mock 场景的通用技巧

不要为了预览而改动 Mod 生产 UI 代码的业务边界，尽量全部在外部 `IBaroUiPreviewScene` 中造轻量 Mock 数据：

- **模拟世界实体（供 `Entity.FindEntityByID` 读取名称/房间/潜艇）**：直接调用内置 `BaroMockWorld.CreateSubmarineShell(...)`、`BaroMockWorld.RegisterMockItem(id, prefabId, sub, roomName)`、`BaroMockWorld.AttachMockPowered(...)`。
- **还原真实业务饱满态**：往你的 ViewModel / Sync 缓存里注入包含“运行中 68%、空闲、缺料警告、Q1~Q3 品质物品、90 秒曲线采样”的完整数据集，不要只渲染空骨架。
- **双语隔离渲染**：`BaroUiPreview` 通过每次独立子进程切换语言（`scripts/preview-ui.ps1` 已自动拆分），确保 `TextManager` 与字体图集在切换中/英文时完全洁净无残留缓存。
