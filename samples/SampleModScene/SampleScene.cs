using System.IO;
using Barotrauma;
using BaroUiPreview;
using Microsoft.Xna.Framework;

namespace SampleModPreview
{
    /// <summary>
    /// Minimal template showing how a Barotrauma mod keeps preview code completely outside LocalMods/&lt;MyMod&gt;/.
    /// Build as a net8.0 class library referencing BaroUiPreview (Private=false) + your Mod's Client DLL,
    /// then run: scripts/preview-ui.ps1 -ModDir &lt;path-to-mod&gt; -SceneDll &lt;path-to-this-dll&gt;
    /// </summary>
    public sealed class SampleScene : IBaroUiPreviewScene
    {
        public string Name => "sample-mod";

        public void RenderAll(BaroUiHost host, string outputDir)
        {
            var canvas = host.CreateRootCanvas();
            var frame = host.CreateCenteredItemUiFrame(
                canvas,
                relativeSize: new Vector2(0.42f, 0.50f),
                minSize: new Point(520, 400));

            // Replace this with your mod's real UI builder, e.g. new MyModTerminalUiBuilder(101).Build(frame);
            var sub = BaroMockWorld.CreateSubmarineShell(1, "Sample Sub");
            var mockItem = BaroMockWorld.RegisterMockItem(101, "steelcabinet", sub, "Cargo Bay");

            var body = new GUILayoutGroup(new RectTransform(new Vector2(0.92f, 0.84f), frame.RectTransform, Anchor.BottomCenter)
            {
                RelativeOffset = new Vector2(0f, 0.04f)
            }, isHorizontal: false, Anchor.TopCenter)
            {
                Stretch = true,
                RelativeSpacing = 0.04f
            };

            new GUITextBlock(new RectTransform(new Vector2(1f, 0.20f), body.RectTransform), mockItem.Name, GUIStyle.TextColorBright, GUIStyle.SubHeadingFont, Alignment.Center);
            var rich = new GUITextBlock(new RectTransform(new Vector2(1f, 0.40f), body.RectTransform), string.Empty, GUIStyle.TextColorNormal, GUIStyle.SmallFont, Alignment.Center, wrap: true);
            rich.SetRichText("‖color:#66e099‖Connected‖color:end‖ — Replace with your mod's GUIComponent builder!");

            host.RenderPanelToPng(canvas, frame, Path.Combine(outputDir, "sample_panel.png"));
        }
    }
}
