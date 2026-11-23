using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool IsRain => state.WeatherFresh && state.Raining;

        void Weather(VisualElement parent)
        {
            ServiceHeading(parent, "Local conditions");
            var station = SurfaceCard(parent, ServiceX, ServiceTop, 973, ServiceHeight, true);
            bool fresh = state.WeatherFresh;
            Color accent = fresh ? (state.Raining ? Aqua : Road) : Amber;
            TileLabel(station, 30, 23, 880, "Test grounds weather station", "locate", accent);
            var badge = Panel(station, 32, 99, 92, 92, A(accent, .09f), 14);
            Glyph(badge, 19, 19, 54, fresh ? (state.Raining ? "rain" : "light") : "signal", accent);
            Text(station, 148, 83, 518, 108, state.SkyText, fresh ? 71 : 50, Ink, true, TextAnchor.MiddleLeft, true);
            Text(station, 658, 81, 271, 110, state.AmbientText, 80, Ink, true, TextAnchor.MiddleRight, true);
            Text(station, 666, 185, 257, 35, "Outside air", 23, Muted, false, TextAnchor.MiddleRight);
            Panel(station, 30, 250, 908, 1, Line);
            string observation = !state.HasWeatherObservation ? "No observation received" :
                fresh ? "Observed at " + state.WeatherTime :
                "Last reading  " + state.LastAmbientText + "  ·  " + state.WeatherTime;
            Text(station, 31, 268, 901, 47, observation, 27, fresh ? Muted : Amber, true);
            Text(station, 32, 319, 900, 30, "Local station simulation", 20, Muted);

            var surface = SurfaceCard(parent, 1209, ServiceTop, 644, ServiceHeight);
            TileLabel(surface, 29, 23, 585, "Circuit surface", "track", Track);
            string report = state.SurfaceReportFresh ? "Wet on Ridge Road" :
                state.HasSurfaceReport ? "Report out of date" : "No surface report";
            Text(surface, 26, 85, 593, 90, report, 49, Ink, true, TextAnchor.MiddleLeft, true);
            string location = state.SurfaceReportFresh ? "Reported by the simulated track marshal." :
                state.HasSurfaceReport ? "Last reported wet on Ridge Road." :
                "The marshal has not reported a surface condition.";
            ServiceNote(surface, 30, 181, 576, 70, location);
            Panel(surface, 30, 274, 583, 1, Line);
            Text(surface, 30, 289, 580, 47, state.HasSurfaceReport ? "Reported at " + state.SurfaceTime : "APEX Test Circuit",
                25, Muted, true);
        }
    }
}
