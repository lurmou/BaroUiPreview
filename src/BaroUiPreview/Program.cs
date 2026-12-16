using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace BaroUiPreview
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (Array.Exists(args, a => a is "--help" or "-h" or "/?"))
            {
                PrintHelp();
                return 0;
            }

            string? baroDir = GetArg(args, "--baro");
            if (string.IsNullOrWhiteSpace(baroDir))
            {
                baroDir = BaroUiHost.AutoDetectBarotraumaDir();
            }
            if (string.IsNullOrWhiteSpace(baroDir) || !File.Exists(Path.Combine(baroDir, "Barotrauma.dll")))
            {
                Console.Error.WriteLine("[BaroUiPreview] Could not locate Barotrauma.dll. Pass --baro <path> or set BAROTRAUMA_DIR.");
                return 2;
            }
            baroDir = Path.GetFullPath(baroDir);

            List<string> modDirs = GetArgs(args, "--mod");
            string? sceneDll = GetArg(args, "--scene-dll");
            string? sceneFilter = GetArg(args, "--scene");
            string langArg = GetArg(args, "--lang") ?? "en";
            string outDir = GetArg(args, "--out") ?? Path.Combine(Environment.CurrentDirectory, "out", langArg.ToLowerInvariant());
            int width = int.TryParse(GetArg(args, "--width"), out int w) ? w : 1920;
            int height = int.TryParse(GetArg(args, "--height"), out int h) ? h : 1080;
            float hudScale = float.TryParse(GetArg(args, "--hud-scale"), System.Globalization.CultureInfo.InvariantCulture, out float s) ? s : 1.0f;
            if (width <= 0 || height <= 0)
            {
                Console.Error.WriteLine($"[BaroUiPreview] Invalid screen dimensions: {width}x{height}. Both --width and --height must be positive.");
                return 2;
            }
            if (float.IsNaN(hudScale) || float.IsInfinity(hudScale) || hudScale <= 0f)
            {
                Console.Error.WriteLine($"[BaroUiPreview] Invalid --hud-scale: {hudScale}. Must be a finite positive number.");
                return 2;
            }
            bool skipItems = Array.Exists(args, a => string.Equals(a, "--skip-items", StringComparison.OrdinalIgnoreCase));

            var searchDirs = new List<string>();
            if (!string.IsNullOrWhiteSpace(sceneDll))
            {
                sceneDll = Path.GetFullPath(sceneDll);
                if (!File.Exists(sceneDll))
                {
                    Console.Error.WriteLine($"[BaroUiPreview] Scene assembly not found: {sceneDll}");
                    return 2;
                }
                string? sceneDir = Path.GetDirectoryName(sceneDll);
                if (!string.IsNullOrWhiteSpace(sceneDir)) { searchDirs.Add(sceneDir); }
            }

            foreach (string modDir in modDirs)
            {
                searchDirs.Add(Path.Combine(modDir, "bin", "Client"));
                searchDirs.Add(Path.Combine(modDir, "bin"));
            }

            BaroUiHost.RegisterResolvers(baroDir, searchDirs);

            string baroLanguage = NormalizeLanguage(langArg);
            return RunHost(baroDir, modDirs, sceneDll, sceneFilter, baroLanguage, width, height, hudScale, !skipItems, Path.GetFullPath(outDir));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int RunHost(
            string baroDir,
            IReadOnlyList<string> modDirs,
            string? sceneDll,
            string? sceneFilter,
            string language,
            int width,
            int height,
            float hudScale,
            bool loadItems,
            string outDir)
        {
            Console.WriteLine($"[BaroUiPreview] Lang='{language}' {width}x{height} scale={hudScale:0.##} loadItems={loadItems} -> {outDir}");
            int code = BaroUiHost.Run(baroDir, modDirs, language, width, height, hudScale, loadItems, host =>
            {
                var scenes = LoadScenes(sceneDll, sceneFilter);
                if (scenes.Count == 0)
                {
                    throw new InvalidOperationException("No matching IBaroUiPreviewScene implementations found.");
                }
                foreach (var scene in scenes)
                {
                    Console.WriteLine($"[BaroUiPreview] Rendering scene '{scene.Name}'...");
                    scene.RenderAll(host, outDir);
                }
            });
            Console.WriteLine($"[BaroUiPreview] Completed exit={code}");
            return code;
        }

        private static List<IBaroUiPreviewScene> LoadScenes(string? sceneDll, string? sceneFilter)
        {
            var result = new List<IBaroUiPreviewScene>();
            if (string.IsNullOrWhiteSpace(sceneDll))
            {
                result.Add(new DemoPreviewScene());
                return result;
            }

            Assembly asm = AssemblyLoadContext.Default.LoadFromAssemblyPath(sceneDll);
            foreach (Type t in asm.GetTypes())
            {
                if (t.IsAbstract || t.IsInterface || !typeof(IBaroUiPreviewScene).IsAssignableFrom(t))
                {
                    continue;
                }
                if (Activator.CreateInstance(t) is IBaroUiPreviewScene scene)
                {
                    if (string.IsNullOrWhiteSpace(sceneFilter) || string.Equals(scene.Name, sceneFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(scene);
                    }
                }
            }
            return result;
        }

        private static string NormalizeLanguage(string langArg)
        {
            return langArg.Trim().ToLowerInvariant() switch
            {
                "zh" or "cn" or "zh-cn" or "simplifiedchinese" or "simplified chinese" => "Simplified Chinese",
                "zh-tw" or "traditionalchinese" or "traditional chinese" => "Traditional Chinese",
                "en" or "english" => "English",
                "ru" or "russian" => "Russian",
                "de" or "german" => "German",
                "fr" or "french" => "French",
                "ja" or "jp" or "japanese" => "Japanese",
                "ko" or "kr" or "korean" => "Korean",
                "es" or "spanish" => "Castilian Spanish",
                "pt" or "pt-br" => "Brazilian Portuguese",
                "pl" or "polish" => "Polish",
                "tr" or "turkish" => "Turkish",
                _ => langArg
            };
        }

        private static string? GetArg(string[] args, string key)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        private static List<string> GetArgs(string[] args, string key)
        {
            var list = new List<string>();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(Path.GetFullPath(args[i + 1]));
                }
            }
            return list;
        }

        private static void PrintHelp()
        {
            Console.WriteLine(
@"BaroUiPreview - Offscreen native MonoGame UI renderer for Barotrauma mods

Usage:
  BaroUiPreview [options]

Options:
  --baro <dir>         Path to Barotrauma installation (auto-detected if omitted)
  --mod <dir>          Mod directory containing filelist.xml (repeatable)
  --scene-dll <path>   Assembly implementing IBaroUiPreviewScene (defaults to built-in demo)
  --scene <name>       Filter specific scene name inside --scene-dll
  --lang <code|name>   Language: en, zh, zh-tw, ru, de, fr, ja, ko, es, pt, pl, tr (default: en)
  --width <px>         Virtual screen width (default: 1920)
  --height <px>        Virtual screen height (default: 1080)
  --hud-scale <float>  Barotrauma HUD scale multiplier (default: 1.0)
  --out <dir>          Output PNG directory
  --skip-items         Skip loading ItemPrefabs for faster text/style-only checks
  --help, -h           Show this help");
        }
    }
}
