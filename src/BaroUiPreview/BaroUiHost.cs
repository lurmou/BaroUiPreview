using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Threading;
using Barotrauma;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BaroUiPreview
{
    /// <summary>
    /// Mod-agnostic offscreen MonoGame + Barotrauma UI rendering host.
    /// Initializes GraphicsDevice, TextureLoader, KeyboardDispatcher, TextManager, GUIStyle, GUI,
    /// and optionally ItemPrefabs without launching Steam, Audio, Levels, or Submarines.
    /// </summary>
    public sealed class BaroUiHost
    {
        public string BarotraumaDir { get; }
        public IReadOnlyList<string> ModDirs { get; }
        public string Language { get; }
        public int ScreenWidth { get; }
        public int ScreenHeight { get; }
        public float HudScale { get; }
        public GraphicsDevice GraphicsDevice { get; private set; } = null!;
        public SpriteBatch SpriteBatch { get; private set; } = null!;

        private BaroUiHost(string baroDir, IReadOnlyList<string> modDirs, string language, int width, int height, float hudScale)
        {
            BarotraumaDir = baroDir;
            ModDirs = modDirs;
            Language = language;
            ScreenWidth = width;
            ScreenHeight = height;
            HudScale = hudScale;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);

        public static string? AutoDetectBarotraumaDir()
        {
            var candidates = new List<string>();
            string? env = Environment.GetEnvironmentVariable("BAROTRAUMA_DIR");
            if (!string.IsNullOrWhiteSpace(env))
            {
                candidates.Add(env);
            }

            // Walk upward in case the tool sits under <BarotraumaDir>\ModTools\...
            for (DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                candidates.Add(dir.FullName);
            }

            candidates.Add(@"C:\Program Files (x86)\Steam\steamapps\common\Barotrauma");
            candidates.Add(@"D:\SteamLibrary\steamapps\common\Barotrauma");
            candidates.Add(@"E:\SteamLibrary\steamapps\common\Barotrauma");
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam", "steamapps", "common", "Barotrauma"));

            foreach (string c in candidates)
            {
                if (!string.IsNullOrWhiteSpace(c) && File.Exists(Path.Combine(c, "Barotrauma.dll")))
                {
                    return Path.GetFullPath(c);
                }
            }
            return null;
        }

        public static void RegisterResolvers(string baroDir, IEnumerable<string> extraSearchDirs)
        {
            Environment.CurrentDirectory = baroDir;

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                string x64Dir = Path.Combine(baroDir, "x64");
                string currentPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
                Environment.SetEnvironmentVariable("PATH", $"{baroDir};{x64Dir};{currentPath}");
                try { SetDllDirectory(baroDir); } catch { }
            }

            var dirs = new List<string> { baroDir };
            foreach (string d in extraSearchDirs)
            {
                if (!string.IsNullOrWhiteSpace(d) && Directory.Exists(d))
                {
                    dirs.Add(Path.GetFullPath(d));
                }
            }

            AssemblyLoadContext.Default.Resolving += (alc, name) =>
            {
                foreach (string dir in dirs)
                {
                    string candidate = Path.Combine(dir, name.Name + ".dll");
                    if (File.Exists(candidate))
                    {
                        return alc.LoadFromAssemblyPath(candidate);
                    }
                }
                return null;
            };
        }

        public static int Run(
            string baroDir,
            IReadOnlyList<string> modDirs,
            string language,
            int width,
            int height,
            float hudScale,
            bool loadItems,
            Action<BaroUiHost> renderCallback)
        {
            var host = new BaroUiHost(baroDir, modDirs, language, width, height, hudScale);
            Exception? captured = null;

            using var game = new PreviewGame(host, loadItems, () =>
            {
                try
                {
                    renderCallback(host);
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
            });

            game.Run();

            if (captured != null)
            {
                Console.Error.WriteLine(captured.ToString());
                return 1;
            }
            return 0;
        }

        private sealed class PreviewGame : Game
        {
            private readonly BaroUiHost host;
            private readonly bool loadItems;
            private readonly Action onReady;
            private readonly GraphicsDeviceManager graphics;

            public PreviewGame(BaroUiHost host, bool loadItems, Action onReady)
            {
                this.host = host;
                this.loadItems = loadItems;
                this.onReady = onReady;

                graphics = new GraphicsDeviceManager(this)
                {
                    PreferredBackBufferWidth = host.ScreenWidth,
                    PreferredBackBufferHeight = host.ScreenHeight,
                    IsFullScreen = false,
                    SynchronizeWithVerticalRetrace = false,
                    GraphicsProfile = GraphicsProfile.HiDef
                };

                try
                {
                    Window.Position = new Point(-32000, -32000);
                    Window.IsBorderless = true;
                }
                catch { }
            }

            protected override void LoadContent()
            {
                host.GraphicsDevice = GraphicsDevice;
                host.SpriteBatch = new SpriteBatch(GraphicsDevice);
                BootstrapBarotraumaUi(this, host, loadItems);
                onReady();
                Exit();
            }

            protected override void Draw(GameTime gameTime)
            {
                // Rendered once inside LoadContent before Exit().
            }
        }

        private static void BootstrapBarotraumaUi(Game previewGame, BaroUiHost host, bool loadItems)
        {
            // 1. Minimal GameMain shell wired to PreviewGame's active GraphicsDevice & services
            var gameMain = (GameMain)RuntimeHelpers.GetUninitializedObject(typeof(GameMain));
            CopyGameFields(previewGame, gameMain);

            SetStaticProp(typeof(GameMain), "Instance", gameMain);
            SetStaticProp(typeof(GameMain), "MainThread", Thread.CurrentThread);
            SetStaticProp(typeof(GameMain), "GraphicsWidth", host.ScreenWidth);
            SetStaticProp(typeof(GameMain), "GraphicsHeight", host.ScreenHeight);
            SetStaticProp(typeof(GameMain), "ScissorTestEnable", new RasterizerState { ScissorTestEnable = true });

            var spriteBatchField = typeof(GameMain).GetField("spriteBatch", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            spriteBatchField?.SetValue(null, host.SpriteBatch);

            // Wire a lightweight GameClient shell so client-side UI components behave as in a client render context.
            var clientShell = (GameClient)RuntimeHelpers.GetUninitializedObject(typeof(GameClient));
            var gameClientField = typeof(GameMain).GetField("Client", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            gameClientField?.SetValue(null, clientShell);

            // 2. Initialize GameSettings and configure language, resolution & scale
            GameSettings.Init();
            var cfg = GameSettings.CurrentConfig;
            cfg.Language = new LanguageIdentifier(new Identifier(host.Language));
            cfg.Graphics.Width = host.ScreenWidth;
            cfg.Graphics.Height = host.ScreenHeight;
            cfg.Graphics.HUDScale = host.HudScale;
            cfg.Graphics.InventoryScale = host.HudScale;
            cfg.Graphics.TextScale = 1.0f;
            GameSettings.SetCurrentConfig(in cfg);

            // 3. Init TextureLoader, KeyboardDispatcher & GUI primitives
            TextureLoader.Init(host.GraphicsDevice, needsBmp: false);
            GUI.KeyboardDispatcher = new EventInput.KeyboardDispatcher(previewGame.Window);
            GUI.Init();
            CrossThread.ProcessTasks();

            // 4. Load Vanilla CorePackage Texts & UIStyle
            string vanillaXml = Path.Combine(host.BarotraumaDir, "Content", "ContentPackages", "Vanilla.xml");
            var vanillaResult = ContentPackage.TryLoad(vanillaXml);
            if (!vanillaResult.TryUnwrapSuccess(out var vanillaPkg) || vanillaPkg is not CorePackage corePkg)
            {
                throw new InvalidOperationException($"Failed to load Vanilla content package at {vanillaXml}");
            }
            SetStaticProp(typeof(ContentPackageManager), "VanillaCorePackage", corePkg);

            corePkg.LoadFilesOfType<TextFile>();
            CrossThread.ProcessTasks();

            corePkg.LoadFilesOfType<UIStyleFile>();
            CrossThread.ProcessTasks();

            // 5. Load configured Mod RegularPackages (Texts + UIStyle)
            var loadedMods = new List<RegularPackage>();
            foreach (string modDir in host.ModDirs)
            {
                string fileList = Path.Combine(modDir, "filelist.xml");
                if (!File.Exists(fileList)) { continue; }
                var modResult = ContentPackage.TryLoad(fileList);
                if (modResult.TryUnwrapSuccess(out var loadedMod) && loadedMod is RegularPackage rp)
                {
                    loadedMods.Add(rp);
                    rp.LoadFilesOfType<TextFile>();
                    rp.LoadFilesOfType<UIStyleFile>();
                }
            }

            // 6. Load ItemPrefabs if enabled (populates inventory icons, localized item names & recipes)
            if (loadItems)
            {
                try { corePkg.LoadFilesOfType<ItemFile>(); }
                catch (Exception ex) { Console.WriteLine($"[Warn] Vanilla ItemFile partial load: {ex.Message}"); }

                foreach (var rp in loadedMods)
                {
                    try { rp.LoadFilesOfType<ItemFile>(); }
                    catch (Exception ex) { Console.WriteLine($"[Warn] Mod '{rp.Name}' ItemFile partial load: {ex.Message}"); }
                }
            }

            TextManager.LanguageChanged();
            GUIStyle.RecalculateFonts();
            GUIStyle.RecalculateSizeRestrictions();
            CrossThread.ProcessTasks();
        }

        private static void CopyGameFields(Game source, GameMain target)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type gameType = typeof(Game);
            foreach (string name in new[] { "_graphicsDeviceService", "_graphicsDeviceManager", "Platform", "_services", "_content" })
            {
                var f = gameType.GetField(name, flags);
                f?.SetValue(target, f.GetValue(source));
            }
        }

        private static void SetStaticProp(Type type, string name, object? value)
        {
            var p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p?.SetMethod != null)
            {
                p.SetValue(null, value);
                return;
            }
            var bf = type.GetField($"<{name}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            bf?.SetValue(null, value);
        }

        private static readonly MethodInfo? RecalculateAllMethod = typeof(RectTransform).GetMethod(
            "RecalculateAll",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        public GUIFrame CreateRootCanvas()
        {
            return new GUIFrame(new RectTransform(new Point(ScreenWidth, ScreenHeight)), style: null)
            {
                Color = Color.Transparent,
                OutlineColor = Color.Transparent,
                CanBeFocused = false
            };
        }

        public GUIFrame CreateCenteredItemUiFrame(
            GUIFrame canvas,
            Vector2 relativeSize,
            Point minSize,
            Point? maxSize = null,
            string style = "ItemUI")
        {
            var frame = new GUIFrame(
                new RectTransform(relativeSize, canvas.RectTransform, Anchor.Center, minSize: minSize, maxSize: maxSize),
                style: style);
            GUIStyle.Apply(frame, style);

            int topBarH = GUIStyle.ItemFrameTopBarHeight > 0 ? GUIStyle.ItemFrameTopBarHeight : 28;
            _ = new GUIDragHandle(new RectTransform(new Point(frame.Rect.Width, topBarH), frame.RectTransform, Anchor.TopCenter), frame.RectTransform)
            {
                CanBeFocused = false
            };
            ForceLayout(canvas);
            return frame;
        }

        public static void ForceLayout(GUIComponent root)
        {
            RecalculateAllMethod?.Invoke(root.RectTransform, new object[] { true, true, true });
            ForceLayoutRecursive(root);
            RecalculateAllMethod?.Invoke(root.RectTransform, new object[] { true, true, true });
            ForceLayoutRecursive(root);
        }

        private static void ForceLayoutRecursive(GUIComponent comp)
        {
            if (comp is GUILayoutGroup lg)
            {
                lg.Recalculate();
            }
            else if (comp is GUIListBox lb)
            {
                lb.RecalculateChildren();
                lb.UpdateScrollBarSize();
            }

            foreach (var child in comp.Children)
            {
                ForceLayoutRecursive(child);
            }
        }

        public void RenderPanelToPng(GUIFrame canvas, GUIFrame panel, string outPngPath, int marginPx = 24)
        {
            ForceLayout(canvas);
            CrossThread.ProcessTasks();

            using var rt = new RenderTarget2D(GraphicsDevice, ScreenWidth, ScreenHeight, false, SurfaceFormat.Color, DepthFormat.None);
            GraphicsDevice.SetRenderTarget(rt);
            GraphicsDevice.ScissorRectangle = new Rectangle(0, 0, ScreenWidth, ScreenHeight);
            GraphicsDevice.Clear(new Color(14, 18, 22, 255));

            SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, GUI.SamplerState, null, GameMain.ScissorTestEnable);
            canvas.DrawManually(SpriteBatch, alsoChildren: true, recursive: true);
            SpriteBatch.End();

            GraphicsDevice.SetRenderTarget(null);

            Rectangle crop = panel.Rect;
            int safeMargin = Math.Max(0, marginPx);
            int x0 = Math.Clamp(crop.X - safeMargin, 0, Math.Max(0, ScreenWidth - 1));
            int y0 = Math.Clamp(crop.Y - safeMargin, 0, Math.Max(0, ScreenHeight - 1));
            int x1 = Math.Clamp(crop.Right + safeMargin, x0 + 1, ScreenWidth);
            int y1 = Math.Clamp(crop.Bottom + safeMargin, y0 + 1, ScreenHeight);
            int cw = Math.Max(1, x1 - x0);
            int ch = Math.Max(1, y1 - y0);

            var data = new Color[cw * ch];
            rt.GetData(0, new Rectangle(x0, y0, cw, ch), data, 0, data.Length);

            using var outTex = new Texture2D(GraphicsDevice, cw, ch, false, SurfaceFormat.Color);
            outTex.SetData(data);

            string fullPath = Path.GetFullPath(outPngPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            using var fs = File.Create(fullPath);
            outTex.SaveAsPng(fs, cw, ch);
        }
    }
}
