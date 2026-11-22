using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool IsRain => V("weather").IndexOf("rain", System.StringComparison.OrdinalIgnoreCase) >= 0;

        void WeatherSky(VisualElement host, float x, float y, float width, float height, bool rain)
        {
            string artwork = rain ? "Studio/grounds-rain" : "Studio/grounds-clear";
            Picture(host, x, y, width, height, artwork, Color.white, ScaleMode.ScaleAndCrop);
        }

        void Weather(VisualElement p)
        {
            bool rain = IsRain;
            var landscape = SurfaceCard(p, 178, 89, 1050, 448);
            landscape.style.overflow = Overflow.Hidden;
            WeatherSky(landscape, 2, 2, 1046, 300, rain);
            var caption = Panel(landscape, 2, 298, 1046, 147, C("#162123"));
            Panel(caption, 0, 0, 1046, 2, rain ? Aqua : Road);
            Glyph(caption, 29, 34, 51, rain ? "rain" : "light", rain ? Aqua : Road);
            Text(caption, 103, 10, 563, 52, "APEX test grounds", 28, Muted);
            Text(caption, 99, 55, 590, 75, rain ? "Rain" : "Clear skies", 63, Ink, true, TextAnchor.MiddleLeft, true);
            Text(caption, 740, 16, 268, 108, rain ? "12°C" : "18°C", 85, Ink, true, TextAnchor.MiddleRight, true);

            var cabin = SurfaceCard(p, 1246, 89, 612, 448, true);
            Kicker(cabin, 31, 25, 550, "LOCAL CONDITIONS");
            Text(cabin, 27, 78, 553, 73, rain ? "Wet pavement" : "Dry pavement", 53, Ink, true, TextAnchor.MiddleLeft, true);
            Text(cabin, 32, 161, 547, 46, "Simulated circuit conditions", 26, Muted);
            Panel(cabin, 30, 233, 549, 1, Line);
            Text(cabin, 32, 251, 289, 47, "Cabin temperature", 24, Muted);
            Live(cabin, 327, 242, 251, 63, () => V("tempDisplay"), 38, Ink, true, TextAnchor.MiddleRight, true);
            Key(cabin, 30, 335, 275, 75, "Open climate", "Open climate", "climate", Control.Soft);
            Key(cabin, 317, 335, 264, 75, "Weather defrost", F("defrost") ? "Turn off MAX" : "Front MAX defrost",
                F("defrost") ? "check" : null, F("defrost") ? Control.Selected : Control.Ghost,
                () => dispatch("Dock · Toggle front max defrost"));
        }
    }
}
