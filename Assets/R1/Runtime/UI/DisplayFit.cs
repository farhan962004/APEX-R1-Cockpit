using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        VisualElement fitLayer;

        void SyncDisplayFit()
        {
            if (!state.DisplayFitOpen)
            {
                if (fitLayer == null) return;
                fitLayer.RemoveFromHierarchy();
                fitLayer = null;
                contentRoot.style.display = DisplayStyle.Flex;
                if (!Instrument)
                {
                    SyncStrip();
                    if (state.Scene == "demo") Root.Q<Button>("Display fit")?.Focus();
                }
                return;
            }
            if (!Instrument && simLayer != null) simLayer.style.display = DisplayStyle.None;
            if (fitLayer != null) return;
            contentRoot.style.display = DisplayStyle.None;
            var sheet = fitLayer = Panel(Root, 0, 0, 1920, 720, C("#10181d"));
            sheet.name = "Display fit native frame";
            var color = Instrument ? Road : Aqua;
            // Pixel-aligned endpoints use each render target's 1920 × 720 reference coordinates.
            Panel(sheet, 0, 0, 1920, 1, Color.white);
            Panel(sheet, 0, 719, 1920, 1, Color.white);
            Panel(sheet, 0, 0, 1, 720, Color.white);
            Panel(sheet, 1919, 0, 1, 720, Color.white);
            foreach (bool right in new[] { false, true })
                foreach (bool bottom in new[] { false, true })
                {
                    float x = right ? 1912 : 6, y = bottom ? 712 : 6;
                    Panel(sheet, right ? x - 56 : x, y, 58, 2, color);
                    Panel(sheet, x, bottom ? y - 56 : y, 2, 58, color);
                }
            Text(sheet, 38, 26, 841, 63, Instrument ? "Driver display fit" : "Companion display fit",
                49, Ink, true, TextAnchor.MiddleLeft, true);
            Text(sheet, 39, 90, 1070, 42, "1920 × 720 reference image", 26, Muted);
            Text(sheet, 1210, 33, 663, 57, Instrument ? "Instrument cluster" : "Touch companion", 26, color, true, TextAnchor.MiddleRight);
            // A one-pixel cross spans both centre axes. The anchor is the exact logical centre.
            var centre = Box(sheet, 960, 360, 1, 1); centre.name = "Display fit center";
            Panel(centre, -31, 0, 63, 1, Color.white);
            Panel(centre, 0, -31, 1, 63, Color.white);
            Panel(sheet, 960, 0, 1, 15, color);
            Panel(sheet, 960, 705, 1, 15, color);
            Panel(sheet, 0, 360, 15, 1, color);
            Panel(sheet, 1905, 360, 15, 1, color);
            Text(sheet, 661, 415, 598, 44, "480 px reference", 28, Ink, true, TextAnchor.MiddleCenter);
            var ruler = Panel(sheet, 720, 490, 480, 2, color); ruler.name = "Display fit ruler";
            foreach (int tick in new[] { 0, 120, 240, 360, 480 })
            {
                int half = tick == 0 || tick == 480 ? 14 : 7;
                Panel(ruler, tick, -half, 1, half * 2 + 1, color);
            }
            Text(sheet, 240, 531, 1440, 42, "Measure between the two end marks on the glass.", 27, Ink, false, TextAnchor.MiddleCenter);
            Text(sheet, 218, 578, 1484, 36, "Nominal 73.1 mm on the standard 12.3-inch panel at 1:1 with square pixels.",
                23, Muted, false, TextAnchor.MiddleCenter);
            Text(sheet, 510, 645, 900, 45, state.TouchWorkshop ? (Instrument ? "Close the pattern on the touch companion" : "Tap anywhere to close") : "Simulator  /  Display  /  Close alignment",
                25, color, true, TextAnchor.MiddleCenter);
            if (!state.TouchWorkshop) return;
            var close = new Button(() => state.SetDisplayFit(false)) {
                name = "Close display fit", tooltip = "Close display fit and return to the cockpit", focusable = true
            };
            Place(close, 0, 0, 1920, 720);
            close.style.marginLeft = close.style.marginRight = close.style.marginTop = close.style.marginBottom = 0;
            close.style.backgroundColor = Color.clear;
            close.style.backgroundImage = StyleKeyword.None;
            Border(close, Color.clear, 0);
            sheet.Add(close);
            close.RegisterCallback<KeyDownEvent>(ev => {
                if (ev.keyCode != KeyCode.Escape) return;
                state.SetDisplayFit(false);
                ev.StopPropagation();
            });
            if (!Instrument) close.Focus();
        }
    }
}
