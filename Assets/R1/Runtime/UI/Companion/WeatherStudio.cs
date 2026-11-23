using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool IsRain => state.WeatherFresh && state.Raining;
        static readonly Dictionary<int, Texture2D> skyFinishes = new Dictionary<int, Texture2D>();
        static bool WeatherNight(DateTime utc) => utc.ToLocalTime().Hour < 7 || utc.ToLocalTime().Hour >= 18;

        static Texture2D WeatherFinish(StationSky sky, bool fresh, bool night)
        {
            int key = (int)sky + (fresh ? 0 : 4) + (night ? 8 : 0);
            if (skyFinishes.TryGetValue(key, out var cached)) return cached;
            Color upper = !fresh ? C("#222d35") : night ? C("#19283c") : sky == StationSky.Clear ? C("#294c61") : C("#293e4c");
            Color lower = !fresh ? C("#394044") : sky == StationSky.Clear
                ? (night ? C("#5c646e") : C("#b5a886")) : sky == StationSky.Cloud ? C("#899196") : C("#758c93");
            var texture = new Texture2D(80, 60, TextureFormat.RGBA32, false) {
                name = "Circuit weather sky", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[80 * 60];
            for (int y = 0; y < 60; y++)
                for (int x = 0; x < 80; x++)
                {
                    var atmosphere = Color.Lerp(lower, upper, Mathf.Pow(y / 59f, .73f));
                    float reveal = Mathf.SmoothStep(.02f, .9f, x / 79f);
                    pixels[y * 80 + x] = Color.Lerp(C("#14222b"), atmosphere, reveal);
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            skyFinishes[key] = texture;
            return texture;
        }

        static void WeatherSymbol(VisualElement parent, float x, float y, float size, StationSky sky, bool night, Color ink)
        {
            Drawing(parent, x, y, size, size, pen => {
                float k = size / 100;
                Vector2 Pt(float px, float py) => P(px * k, py * k);
                if (sky == StationSky.Clear && night)
                {
                    pen.fillColor = ink; pen.BeginPath(); pen.MoveTo(Pt(68, 12));
                    pen.BezierCurveTo(Pt(20, 10), Pt(7, 56), Pt(33, 81));
                    pen.BezierCurveTo(Pt(50, 96), Pt(78, 91), Pt(90, 70));
                    pen.BezierCurveTo(Pt(53, 77), Pt(38, 37), Pt(68, 12)); pen.ClosePath(); pen.Fill();
                }
                else if (sky == StationSky.Clear)
                {
                    Arc(pen, size * .5f, size * .5f, size * .22f, 0, 360, ink, 4 * k);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        Vector2 d = P(Mathf.Cos(angle), Mathf.Sin(angle));
                        Stroke(pen, ink, 4 * k, Pt(50, 50) + d * (34 * k), Pt(50, 50) + d * (44 * k));
                    }
                }
                else
                {
                    pen.strokeColor = ink; pen.lineWidth = 4 * k; pen.lineCap = LineCap.Round;
                    pen.BeginPath(); pen.MoveTo(Pt(25, 65));
                    pen.BezierCurveTo(Pt(0, 63), Pt(7, 34), Pt(28, 35));
                    pen.BezierCurveTo(Pt(33, 9), Pt(70, 7), Pt(77, 36));
                    pen.BezierCurveTo(Pt(96, 36), Pt(100, 64), Pt(78, 65));
                    pen.LineTo(Pt(25, 65)); pen.ClosePath(); pen.Stroke();
                    if (sky == StationSky.Rain)
                        for (int i = 0; i < 3; i++)
                            Stroke(pen, ink, 4 * k, Pt(35 + i * 16, 76), Pt(30 + i * 16, 88));
                }
            });
        }

        void WeatherHorizon(VisualElement host, float w, float h, StationReport report, bool quarry)
        {
            bool night = WeatherNight(report.ObservedUtc ?? DateTime.UtcNow);
            var sky = Panel(host, 0, 0, w, h, Color.white);
            sky.style.backgroundImage = WeatherFinish(report.Sky, report.Fresh, night);
            sky.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            if (report.Fresh)
            {
                var ink = report.Sky == StationSky.Clear ? C("#f1deaa") : C("#d0e6e8");
                WeatherSymbol(sky, w * .77f, h * .12f, Mathf.Min(105, h * .46f), report.Sky, night, ink);
            }
            Drawing(sky, 0, 0, w, h, pen => {
                void Ridge(float lift, Color color)
                {
                    pen.fillColor = color; pen.BeginPath(); pen.MoveTo(P(0, h)); pen.LineTo(P(0, h * .95f));
                    if (quarry)
                    {
                        pen.LineTo(P(w * .42f, h * .95f - lift)); pen.LineTo(P(w * .54f, h * .86f - lift));
                        pen.LineTo(P(w * .65f, h * .86f - lift)); pen.LineTo(P(w * .67f, h * .77f - lift));
                        pen.LineTo(P(w * .76f, h * .77f - lift)); pen.LineTo(P(w * .78f, h * .70f - lift));
                        pen.LineTo(P(w, h * .70f - lift));
                    }
                    else
                    {
                        pen.BezierCurveTo(P(w * .25f, h * .96f), P(w * .42f, h * .73f - lift), P(w * .57f, h * .79f - lift));
                        pen.BezierCurveTo(P(w * .74f, h * .88f - lift), P(w * .78f, h * .64f - lift), P(w, h * .72f - lift));
                    }
                    pen.LineTo(P(w, h)); pen.ClosePath(); pen.Fill();
                }
                Ridge(11, C("#41535b")); Ridge(-9, C("#293c44")); Ridge(-25, C("#1c2c34"));
            });
        }

        void Weather(VisualElement parent)
        {
            Text(parent, 184, 81, 760, 72, "Weather", 58, Ink, true, TextAnchor.MiddleLeft, true);
            Glyph(parent, 1614, 106, 26, "signal", Muted);
            Text(parent, 1655, 94, 207, 49, "Offline demo data", 22, Muted, false, TextAnchor.MiddleRight);
            var location = state.WeatherRegion;
            foreach (var circuit in CircuitDirectory.Saved)
                if (detail == "weather " + circuit.Id) location = circuit;
            var weather = state.WeatherAt(location);
            bool fresh = weather.Fresh, surfaceFresh = weather.FreshSurface;
            Kicker(parent, 186, 176, 350, "SAVED CIRCUITS");
            int i = 0;
            foreach (var circuit in CircuitDirectory.Saved)
            {
                var choice = circuit;
                float y = 231 + i++ * 113;
                bool current = location == choice;
                var row = Touch(parent, 176, y, 358, 97, "Weather location " + choice.Id,
                    () => OpenDetail("weather " + choice.Id), current ? Control.Selected : Control.Ghost, true, 11);
                Glyph(row, 15, 17, 22, "pin", current ? Accent : Muted);
                Text(row, 51, 6, 290, 47, choice.Name, 28, Ink, true, TextAnchor.MiddleLeft, true);
                Text(row, 51, 52, 280, 31, choice.Locality, 20, Muted);
            }

            const float w = 1313;
            float h = F("alerts") ? 378 : 421, skyH = h - 171;
            var body = Panel(parent, 567, 160, w, h, C("#121e24"), 16);
            body.style.overflow = Overflow.Hidden;
            Border(body, C("#3e4e53"));
            WeatherHorizon(body, w, skyH, weather, location == CircuitDirectory.Quarry);
            Text(body, 31, 14, 480, 39, location.Name, 25, Ink, true).name = "Weather location name";
            Text(body, 25, 48, 263, 117, fresh ? state.FormatWeatherTemp(weather.Celsius) : "—",
                100, Ink, true, TextAnchor.MiddleLeft, true).name = "Weather reading";
            float conditionX = fresh ? 215 : 157;
            Text(body, conditionX, 59, 475, 71, weather.Condition, 49, Ink, true, TextAnchor.MiddleLeft, true);
            string issued = weather.ObservedUtc.HasValue ? state.ObservationTime(weather.ObservedUtc) : "";
            string observation = fresh ? "Observed at " + issued : weather.ObservedUtc.HasValue ?
                "Last reading " + state.FormatWeatherTemp(weather.Celsius) + " at " + issued : "No station observation";
            Text(body, conditionX + 2, 129, 503, 32, observation, 22, Muted);
            if (fresh)
            {
                var stats = Panel(body, 29, skyH - 65, 510, 47, A(C("#102027"), .81f), 7);
                Drawing(stats, 12, 11, 27, 25, pen => {
                    Color breeze = C("#b7cfce");
                    pen.strokeColor = breeze; pen.lineWidth = 1.8f; pen.lineCap = LineCap.Round;
                    pen.BeginPath(); pen.MoveTo(P(2, 8)); pen.LineTo(P(14, 8));
                    pen.BezierCurveTo(P(22, 8), P(20, 0), P(15, 3)); pen.Stroke();
                    Stroke(pen, breeze, 1.8f, P(5, 13), P(24, 13));
                    pen.BeginPath(); pen.MoveTo(P(2, 18)); pen.LineTo(P(12, 18));
                    pen.BezierCurveTo(P(19, 18), P(19, 24), P(13, 23)); pen.Stroke();
                });
                Text(stats, 48, 0, 239, 45, "Wind  " + state.FormatWind(weather), 21, Ink);
                Panel(stats, 279, 11, 1, 24, C("#526367"));
                Text(stats, 300, 0, 200, 45, "Humidity  " + weather.Humidity + "%", 21, Ink);
            }

            Panel(body, 0, skyH, w, 1, C("#4d6066"));
            float bottom = skyH + 7, split = 831;
            Text(body, 31, bottom, 306, 40, "Hourly forecast", 24, Ink, true);
            if (weather.ForecastUtc.HasValue)
                Text(body, 325, bottom, split - 352, 40, (fresh ? "Issued " : "Cached forecast  ·  ") + state.ObservationTime(weather.ForecastUtc),
                    19, Muted, false, TextAnchor.MiddleRight);
            int firstHour = 0;
            while (firstHour < weather.Hours.Length && weather.ForecastHourUtc(firstHour) <= DateTime.UtcNow) firstHour++;
            int count = weather.ForecastUtc.HasValue ? weather.Hours.Length - firstHour : 0;
            if (count == 0)
                Text(body, 31, bottom + 62, split - 58, 56, "Forecast expired", 30, Muted);
            for (int index = 0; index < count; index++)
            {
                int hour = index + firstHour;
                float left = 31 + index * 197;
                var data = weather.Hours[hour];
                DateTime timestamp = weather.ForecastHourUtc(hour);
                Text(body, left, bottom + 40, 166, 32, state.ObservationTime(timestamp), 21, Muted);
                WeatherSymbol(body, left + 1, bottom + 78, 35, data.Sky, WeatherNight(timestamp), data.Sky == StationSky.Clear ? C("#e8d7a4") : Aqua);
                Text(body, left + 51, bottom + 69, 128, 49, state.FormatWeatherTemp(data.Celsius), 35, Ink, true, TextAnchor.MiddleLeft, true);
                Text(body, left + 2, bottom + 117, 171, 31, data.RainChance + "% rain", 20, Muted);
            }
            Panel(body, split, bottom + 13, 1, 134, Line);
            Glyph(body, split + 30, bottom + 11, 22, "flag", Track);
            Text(body, split + 66, bottom, 363, 40, "Track surface", 24, Ink, true);
            string surface = surfaceFresh ? "Wet on " + state.SurfaceArea(location) : weather.SurfaceUtc.HasValue ?
                "Report expired" : "No marshal report";
            Text(body, split + 28, bottom + 47, w - split - 52, 63, surface, 39, surfaceFresh ? Track : Ink,
                true, TextAnchor.MiddleLeft, true).name = "Weather surface report";
            Text(body, split + 30, bottom + 112, w - split - 55, 36, weather.SurfaceUtc.HasValue ?
                "Marshal update  " + state.ObservationTime(weather.SurfaceUtc) : "Surface unconfirmed", 22, Muted);
            readings.Add(() => {
                if (weather.Fresh != fresh || weather.FreshSurface != surfaceFresh ||
                    firstHour < weather.Hours.Length && weather.ForecastHourUtc(firstHour) <= DateTime.UtcNow) RequestLayout();
            });
        }
    }
}
