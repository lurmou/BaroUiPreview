using System;
using System.IO;
using Barotrauma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BaroUiPreview
{
    /// <summary>
    /// Built-in vanilla showcase scene demonstrating native ItemUI chrome, localized strings,
    /// vanilla item prefabs/icons, RichString colors, GUITickBox lamps, and vector curve drawing
    /// without requiring any external mod.
    /// </summary>
    public sealed class DemoPreviewScene : IBaroUiPreviewScene
    {
        public string Name => "demo";

        private static readonly (string PrefabId, int Qty, int Quality)[] SampleItems =
        {
            ("steel", 32, 1),
            ("copper", 24, 0),
            ("fpgacircuit", 16, 0),
            ("aluminium", 18, 0),
            ("oxygenitetank", 10, 2),
            ("weldingfueltank", 8, 0),
            ("bandage", 20, 1),
            ("fuelrod", 4, 2),
            ("plasmacutter", 2, 3),
            ("divingmask", 3, 1),
            ("wrench", 2, 2),
            ("screwdriver", 2, 1)
        };

        public void RenderAll(BaroUiHost host, string outputDir)
        {
            var canvas = host.CreateRootCanvas();
            var frame = host.CreateCenteredItemUiFrame(
                canvas,
                relativeSize: new Vector2(0.68f, 0.74f),
                minSize: new Point(880, 560));

            BuildDemoPanel(frame);
            host.RenderPanelToPng(canvas, frame, Path.Combine(outputDir, "demo_panel.png"));
        }

        private static void BuildDemoPanel(GUIFrame rootFrame)
        {
            var margin = GUIStyle.ItemFrameMargin;
            var body = new GUILayoutGroup(
                new RectTransform(new Point(rootFrame.Rect.Width - margin.X, rootFrame.Rect.Height - margin.Y), rootFrame.RectTransform, Anchor.Center)
                {
                    AbsoluteOffset = GUIStyle.ItemFrameOffset
                },
                isHorizontal: false,
                Anchor.TopCenter)
            {
                Stretch = true,
                RelativeSpacing = 0.015f
            };

            // Header bar
            var header = new GUIFrame(new RectTransform(new Vector2(1f, 0.11f), body.RectTransform), "InnerFrameDark");
            var headerRow = new GUILayoutGroup(new RectTransform(new Vector2(0.96f, 0.80f), header.RectTransform, Anchor.Center), isHorizontal: true, Anchor.CenterLeft)
            {
                Stretch = true,
                RelativeSpacing = 0.02f
            };

            string title = TextManager.Get("entityname.fabricator").Fallback("Fabricator").Value + " & " + TextManager.Get("reactorturbineoutput").Fallback("Turbine Output").Value;
            new GUITextBlock(new RectTransform(new Vector2(0.36f, 1f), headerRow.RectTransform), title, GUIStyle.TextColorBright, GUIStyle.SubHeadingFont, Alignment.CenterLeft)
            {
                AutoScaleHorizontal = true
            };

            var lamp = new GUITickBox(new RectTransform(new Vector2(0.22f, 0.90f), headerRow.RectTransform, Anchor.CenterLeft), TextManager.Get("inprogress").Fallback("Active"), GUIStyle.SmallFont, "IndicatorLightGreen")
            {
                Selected = true
            };
            lamp.TextBlock.OverrideTextColor(GUIStyle.Green);

            var statusText = new GUITextBlock(new RectTransform(new Vector2(0.38f, 1f), headerRow.RectTransform), string.Empty, GUIStyle.TextColorNormal, GUIStyle.SmallFont, Alignment.CenterRight)
            {
                AutoScaleHorizontal = true
            };
            statusText.SetRichText("‖color:#66e099‖98%‖color:end‖ · ‖color:#ffd255‖2450 kW‖color:end‖ · BaroUiPreview");

            // Tabs
            var tabs = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.06f), body.RectTransform), isHorizontal: true, Anchor.CenterLeft)
            {
                Stretch = true,
                RelativeSpacing = 0.012f
            };
            new GUIButton(new RectTransform(new Vector2(0.33f, 1f), tabs.RectTransform), TextManager.Get("search").Fallback("Search"), Alignment.Center, "GUITabButton") { Selected = true };
            new GUIButton(new RectTransform(new Vector2(0.33f, 1f), tabs.RectTransform), TextManager.Get("entityname.fabricator").Fallback("Fabricator"), Alignment.Center, "GUITabButton");
            new GUIButton(new RectTransform(new Vector2(0.33f, 1f), tabs.RectTransform), TextManager.Get("output").Fallback("Output"), Alignment.Center, "GUITabButton");

            // Split body: Left vanilla item grid + Right telemetry & curve
            var split = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.72f), body.RectTransform), isHorizontal: true, Anchor.TopLeft)
            {
                Stretch = true,
                RelativeSpacing = 0.015f
            };

            var leftFrame = new GUIFrame(new RectTransform(new Vector2(0.55f, 1f), split.RectTransform), "InnerFrameDark");
            var itemList = new GUIListBox(new RectTransform(new Vector2(0.95f, 0.95f), leftFrame.RectTransform, Anchor.Center), isHorizontal: false)
            {
                Spacing = 4
            };
            BaroUiHost.ForceLayout(leftFrame);

            int rowW = Math.Max(200, itemList.Content.Rect.Width);
            foreach (var (prefabId, qty, quality) in SampleItems)
            {
                if (!ItemPrefab.Prefabs.TryGet(new Identifier(prefabId), out var prefab) || prefab == null) { continue; }
                var row = new GUIFrame(new RectTransform(new Point(rowW, 38), itemList.Content.RectTransform), "ListBoxElement");
                var rowLayout = new GUILayoutGroup(new RectTransform(new Vector2(0.96f, 0.86f), row.RectTransform, Anchor.Center), isHorizontal: true, Anchor.CenterLeft)
                {
                    Stretch = true,
                    RelativeSpacing = 0.02f
                };

                var sprite = prefab.InventoryIcon ?? prefab.Sprite;
                if (sprite != null)
                {
                    new GUIImage(new RectTransform(new Vector2(0.12f, 1f), rowLayout.RectTransform), sprite, scaleToFit: true)
                    {
                        Color = prefab.InventoryIcon != null ? prefab.InventoryIconColor : prefab.SpriteColor
                    };
                }

                new GUITextBlock(new RectTransform(new Vector2(0.56f, 1f), rowLayout.RectTransform), prefab.Name, GUIStyle.TextColorNormal, GUIStyle.SmallFont, Alignment.CenterLeft)
                {
                    AutoScaleHorizontal = true
                };

                Color qColor = quality > 0 ? GUIStyle.GetQualityColor(quality) : GUIStyle.TextColorDim;
                string qHex = XMLExtensions.ToStringHex(qColor);
                var countLbl = new GUITextBlock(new RectTransform(new Vector2(0.28f, 1f), rowLayout.RectTransform), string.Empty, GUIStyle.TextColorNormal, GUIStyle.SmallFont, Alignment.CenterRight);
                countLbl.SetRichText(quality > 0 ? $"‖color:{qHex}‖Q{quality}‖color:end‖  x{qty}" : $"x{qty}");
            }

            var rightCol = new GUILayoutGroup(new RectTransform(new Vector2(0.45f, 1f), split.RectTransform), isHorizontal: false, Anchor.TopLeft)
            {
                Stretch = true,
                RelativeSpacing = 0.02f
            };

            // Gauges card
            var gaugeCard = new GUIFrame(new RectTransform(new Vector2(1f, 0.36f), rightCol.RectTransform), "InnerFrameDark");
            var gaugeStack = new GUILayoutGroup(new RectTransform(new Vector2(0.92f, 0.86f), gaugeCard.RectTransform, Anchor.Center), isHorizontal: false, Anchor.TopLeft)
            {
                Stretch = true,
                RelativeSpacing = 0.06f
            };
            AddGaugeRow(gaugeStack, TextManager.Get("reactorturbineoutput").Fallback("Turbine Output"), 0.82f, GUIStyle.Green, "82%");
            AddGaugeRow(gaugeStack, TextManager.Get("reactorfissionrate").Fallback("Fission Rate"), 0.64f, GUIStyle.Orange, "64%");
            AddGaugeRow(gaugeStack, TextManager.Get("walls").Fallback("Hull"), 0.96f, Color.LightCyan, "96%");

            // Vector telemetry chart card
            var chartCard = new GUIFrame(new RectTransform(new Vector2(1f, 0.62f), rightCol.RectTransform), "InnerFrameDark");
            new GUICustomComponent(new RectTransform(new Vector2(0.94f, 0.90f), chartCard.RectTransform, Anchor.Center), (sb, comp) =>
            {
                Rectangle r = comp.Rect;
                GUI.DrawRectangle(sb, new Vector2(r.X, r.Y), new Vector2(r.Width, r.Height), new Color(10, 15, 20, 240), isFilled: true);
                GUI.DrawRectangle(sb, new Vector2(r.X, r.Y), new Vector2(r.Width, r.Height), new Color(75, 100, 120, 180), isFilled: false);

                const int N = 48;
                float step = r.Width / (float)(N - 1);
                for (int i = 1; i < N; i++)
                {
                    float t0 = (i - 1) / (float)(N - 1);
                    float t1 = i / (float)(N - 1);
                    float yA0 = r.Y + r.Height * (0.55f - 0.28f * MathF.Sin(t0 * 7f));
                    float yA1 = r.Y + r.Height * (0.55f - 0.28f * MathF.Sin(t1 * 7f));
                    GUI.DrawLine(sb, new Vector2(r.X + (i - 1) * step, yA0), new Vector2(r.X + i * step, yA1), new Color(85, 235, 155, 255), width: 2f);

                    float yB0 = r.Y + r.Height * (0.62f - 0.22f * MathF.Cos(t0 * 5.5f));
                    float yB1 = r.Y + r.Height * (0.62f - 0.22f * MathF.Cos(t1 * 5.5f));
                    GUI.DrawLine(sb, new Vector2(r.X + (i - 1) * step, yB0), new Vector2(r.X + i * step, yB1), new Color(80, 225, 255, 255), width: 2f);
                }
            });

            // Footer
            var footer = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.08f), body.RectTransform), isHorizontal: true, Anchor.CenterRight)
            {
                Stretch = true,
                RelativeSpacing = 0.02f
            };
            new GUIButton(new RectTransform(new Vector2(0.28f, 1f), footer.RectTransform), TextManager.Get("confirm").Fallback("Confirm"), Alignment.Center, "GUIButtonSmall");
            new GUIButton(new RectTransform(new Vector2(0.28f, 1f), footer.RectTransform), TextManager.Get("close").Fallback("Close"), Alignment.Center, "GUIButtonSmall");
        }

        private static void AddGaugeRow(GUILayoutGroup parent, LocalizedString label, float value, Color barColor, string readout)
        {
            var row = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.30f), parent.RectTransform), isHorizontal: true, Anchor.CenterLeft)
            {
                Stretch = true,
                RelativeSpacing = 0.02f
            };
            new GUITextBlock(new RectTransform(new Vector2(0.32f, 1f), row.RectTransform), label, GUIStyle.TextColorNormal, GUIStyle.SmallFont, Alignment.CenterLeft)
            {
                AutoScaleHorizontal = true
            };
            var bar = new GUIProgressBar(new RectTransform(new Vector2(0.68f, 0.78f), row.RectTransform, Anchor.Center), value, barColor);
            new GUITextBlock(new RectTransform(Vector2.One, bar.RectTransform, Anchor.Center), readout, Color.White, GUIStyle.SmallFont, Alignment.Center);
        }
    }
}
