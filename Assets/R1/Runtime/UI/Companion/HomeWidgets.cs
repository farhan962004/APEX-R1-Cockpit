using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        VisualElement HomeTile(VisualElement parent, float x, float y, float w, float h, bool lead = false)
        {
            var tile = SurfaceCard(parent, x, y, w, h, lead);
            tile.style.overflow = Overflow.Hidden;
            return tile;
        }

        void TileTarget(VisualElement tile, float width, float height, string id, string title, Action action)
        {
            var target = Touch(tile, 1, 1, width - 2, height - 2, id, action, Control.Overlay, true, 10);
            target.tooltip = title;
        }

        static void TileLabel(VisualElement tile, float x, float y, float width, string name, string glyph, Color accent)
        {
            Glyph(tile, x, y + 5, 24, glyph, accent);
            Text(tile, x + 36, y, width - 36, 33, name, 20, Muted, true);
        }

        static void TileLink(VisualElement tile, float right, float y, string action)
        {
            const float width = 210;
            Text(tile, right - width - 28, y, width, 40, action, 23, Ink, true, TextAnchor.MiddleRight);
            Glyph(tile, right - 18, y + 11, 18, "chevron", Muted);
        }

        void HomeDepartureCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            // Match the stage of the original car photograph and keep its full three-quarter silhouette.
            Panel(tile, 2, 2, w - 4, h - 4, Base, 10);
            Kicker(tile, 34, 17, w - 70, "APEX R1   /   V8");
            string status = state.Starting ? "Firing the V8" : !F("engine") ? "Ready to start" :
                F("park") ? "Ready to drive" : F("moving") ? "On the road" : "Drive selected";
            Text(tile, 30, 49, w - 66, 78, status, 66, Ink, true, TextAnchor.MiddleLeft, true);
            Picture(tile, 26, 112, w - 52, h - 169, "Studio/coupe", Color.white);
            Panel(tile, 28, h - 58, w - 56, 1, Line);
            var trace = Drawing(tile, 33, h - 37, 157, 18, pen =>
            {
                int cells = state.Starting ? Mathf.CeilToInt(state.IgnitionProgress * 8) : F("engine") ? 8 : 0;
                for (int i = 0; i < 8; i++)
                {
                    float start = i * 19;
                    Shape(pen, i < cells ? Accent : Line, P(start + 3, 1), P(start + 16, 1),
                        P(start + 13, 10), P(start, 10));
                }
            });
            float phase = -1;
            animation.Add(_ =>
            {
                float now = state.Starting ? state.IgnitionProgress : F("engine") ? 1 : 0;
                if (phase == now) return;
                phase = now;
                trace.MarkDirtyRepaint();
            });
            Live(tile, 203, h - 55, w - 442, 49,
                () => state.Starting ? "Ignition" : !F("engine") ? "Engine off" : F("park") ?
                    V("rpm") + " rpm" : V("tripDistance") + " driven",
                23, Muted);
            TileLink(tile, w - 32, h - 50, "Vehicle status");
            TileTarget(tile, w, h, "Home vehicle", "Open vehicle status", () => dispatch("Vehicle"));
        }

        void HomeTrackCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            bool timing = V("session") == "Timing", finished = V("session") == "Finished";
            TileLabel(tile, 31, 23, w * .55f, "APEX Test Circuit", "track", Track);
            CircuitTrace(tile, w * .58f, 44, w * .37f, h - 143, false);
            Text(tile, 32, 102, w * .55f, 43, timing ? "Current lap" : finished ? "Best lap" : "Lap timer", 29, Muted);
            Live(tile, 27, 144, w * .56f, 92,
                () => timing ? V("lap") : finished ? V("best") : "Armed",
                77, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 33, 242, w * .54f, 40,
                () => timing ? "Lap " + (Reading(V("laps"), 0) + 1).ToString("00") :
                    finished ? V("sessionReport") : "Waiting for the start line", 25, Muted);
            Panel(tile, 30, h - 65, w - 60, 1, Line);
            TileLink(tile, w - 32, h - 54, finished ? "View results" : "Open lap timing");
            TileTarget(tile, w, h, "Home track session", "Open track session", () => dispatch("Track"));
        }

        void HomeAttentionCard(VisualElement parent, float x, float y, float w, float h)
        {
            bool critical = F("redFault");
            Color colour = critical ? Danger : Amber;
            var tile = HomeTile(parent, x, y, w, h, true);
            Panel(tile, 0, 0, 6, h, colour);
            Original(tile, 36, 32, 55, 51, critical ? "a024" : "a029");
            Text(tile, 105, 32, w - 143, 51, critical ? "Powertrain warning" : "Vehicle signal", 26, colour, true);
            Text(tile, 33, 111, w - 72, 84, critical ? "Low oil pressure" : "Instrument data unavailable",
                critical ? 70 : 57, Ink, true, TextAnchor.MiddleLeft, true);
            Text(tile, 38, 202, w - 79, 60, critical ? "Stop safely. Switch off the engine once parked." :
                "Waiting for a valid vehicle signal.", 28, Muted);
            Panel(tile, 35, h - 71, w - 70, 1, Line);
            TileLink(tile, w - 36, h - 57, critical ? "Warning details" : "Vehicle status");
            TileTarget(tile, w, h, "Home vehicle alert", critical ? "Open warning details" : "Open vehicle status",
                () => dispatch(critical ? "Read warning details" : "Vehicle"));
        }

        void HomeMapCard(VisualElement parent, float x, float y, float w, float h, bool compact, bool journey = false)
        {
            var tile = HomeTile(parent, x, y, w, h, !compact);
            bool lost = F("gpsLost") || !F("nav"), active = F("guide"), arrived = F("arrived");
            bool parkedArrival = arrived && F("park");
            float mapHeight = h - (compact ? 92 : 115);
            GroundMap(tile, 2, 2, w - 4, mapHeight, active || arrived || F("park"), active && !lost, false, true);
            Panel(tile, 2, mapHeight + 1, w - 4, 2, lost ? Amber : active ? Aqua : Line);
            string label = lost ? "LAST KNOWN POSITION" : arrived ? "DESTINATION REACHED" :
                active ? "NEXT MANOEUVRE" : journey ? "GROUNDS MAP" : "DESTINATION";
            Text(tile, 26, mapHeight + 8, w - 259, 31, label, 18, lost ? Amber : active ? Aqua : Muted, true);
            Live(tile, 23, mapHeight + 34, w - 265, compact ? 48 : 57,
                () => lost ? (active ? "Guidance paused" : "GPS unavailable") :
                    active ? V("nextTurn") : journey ? "APEX Test Grounds" : state.Destination.Name,
                compact ? 38 : 49, Ink, true, TextAnchor.MiddleLeft, true);
            if (!compact)
                Live(tile, 26, h - 30, w - 256, 26,
                    () => lost ? (state.LastValidFixUtc.HasValue ? "Last GPS fix at " + state.LastFixTime : "Waiting for a location fix") : active ? V("leg") :
                        journey ? GroundsStop.Places.Length + " mapped destinations" : state.Destination.Area, 20, Muted);
            string action = journey ? "Open map" : parkedArrival ? V("homeAction") :
                active || lost || arrived ? "View route" : state.VerifiedPark ? "Plan route" : "View map";
            TileLink(tile, w - 27, h - (compact ? 61 : 72), action);
            TileTarget(tile, w, h, "Plan route", action, () => dispatch(!journey && parkedArrival ? "Plan route" : "Navigation"));
        }

        void OpenHomeRouteDetails(bool search)
        {
            dispatch("Navigation");
            if (!state.VerifiedPark) return;
            if (search && state.Scene == "arrived") dispatch("New destination");
            // Apply the new app root before restoring a detail inside it.
            Refresh();
            if (search && state.Scene == "nav")
            {
                placeQuery = "";
                returnToResults = false;
                OpenDetail("search");
            }
            else if (!search && !F("gpsLost") && (state.Scene == "nav" || state.Scene == "navActive" || state.Scene == "follow"))
                OpenDetail("itinerary");
        }

        void HomeRouteDetails(VisualElement parent, float x, float y, float w, float h, bool allowAction = true)
        {
            var tile = HomeTile(parent, x, y, w, h);
            bool guiding = F("guide"), lost = !F("nav") || F("gpsLost"), arrived = F("arrived");
            bool compact = h < 270;
            allowAction &= state.VerifiedPark;
            bool next = arrived && state.VerifiedPark;
            string heading = next ? "Next journey" : guiding ? "Destination" : "Route plan";
            TileLabel(tile, 28, 18, w - 60, heading, next ? "pin" : "nav", lost ? Amber : Aqua);
            string title = next ? "Choose a destination" : state.Destination.Name;
            Text(tile, 24, compact ? 51 : 67, w - 50, compact ? 62 : 85, title, compact ? 39 : 51, Ink, true, TextAnchor.MiddleLeft, true);
            string note = next ? "Search the test grounds" : state.Destination.Area;
            if (!compact) Text(tile, 29, 154, w - 60, 40, note, 25, Muted);

            if (!next && guiding && !lost)
            {
                float trackWidth = w - 63, railY = compact ? 110 : h - (allowAction ? 168 : 104);
                var rail = Panel(tile, 30, railY, trackWidth, 5, Line, 2);
                var progress = Panel(rail, 0, 0, 0, 5, Aqua, 2);
                readings.Add(() => progress.style.width = trackWidth * Mathf.Clamp01((float)(state.RouteMetres / state.Destination.Metres)));
                Live(tile, 29, railY + 13, w - 58, 41, () => V("dRoute") + " remaining", 29, Ink, true);
            }
            else if (!compact && !next)
            {
                string detail = lost ? (guiding ? "Destination retained" : "Waiting for GPS") :
                    arrived ? "Select Park to review the drive" : state.RouteDistance(state.Destination.Metres) + " planned";
                Text(tile, 29, h - 156, w - 59, 52, detail, 31, lost ? Amber : Ink, true);
            }
            if (!allowAction) return;
            bool plan = !guiding && (!arrived || next);
            bool canPlan = plan && state.VerifiedPark && V("session") != "Armed" && V("session") != "Timing";
            string action = canPlan ? "Find destination" : state.VerifiedPark && !lost && !arrived ? "Itinerary" : "Open map";
            Panel(tile, 28, h - 63, w - 56, 1, Line);
            TileLink(tile, w - 28, h - 55, action);
            TileTarget(tile, w, h, "Home journey details", action, () => OpenHomeRouteDetails(canPlan));
        }

        void HomeTripCard(VisualElement parent, float x, float y, float w, float h, bool arrival)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            TileLabel(tile, 32, 24, w - 60, arrival ? "Destination reached" : "This drive", arrival ? "flag" : "trip", arrival ? Road : Aqua);
            if (arrival)
                Text(tile, 28, 78, w - 59, 112, state.Destination.Name, 72, Ink, true, TextAnchor.MiddleLeft, true);
            else
                Live(tile, 28, 78, w - 59, 112, () => V("tripDistance"), 86, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 33, 199, w - 68, 52, () => arrival ? V("tripDistance") + " driven" :
                state.VerifiedPark ? "Parked" : "Driving without guidance", 31, Muted);
            Panel(tile, 31, h - 73, w - 62, 1, Line);
            if (state.VerifiedPark)
            {
                string action = arrival ? V("homeAction") : "View trip";
                TileLink(tile, w - 32, h - 60, action);
                TileTarget(tile, w, h, arrival ? "Plan route" : "Home trip", action, () => dispatch(arrival ? "Plan route" : "Home trip summary"));
            }
            else Text(tile, 32, h - 60, w - 64, 41, "Park to review this drive", 23, Muted);
        }

        void HomeAudioCard(VisualElement parent, float x, float y, float w, float h)
        {
            if (F("callActive"))
            {
                HomeCallCard(parent, x, y, w, h);
                return;
            }
            var tile = HomeTile(parent, x, y, w, h, true);
            float size = Mathf.Min(283, h - 121);
            float left = size + 65;
            bool radio = V("source") == "FM radio";
            AlbumCover(tile, 27, 28, size, V("song"), radio);
            Glyph(tile,left,44,24,"audio",Aqua);
            Live(tile,left + 36,39,w - left - 226,33,AudioSummary,20,Muted,true);
            Live(tile, left - 3, 92, w - left - 36, 84, () => V("song"), 63, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, left, 181, w - left - 36, 43, () => V("artist"), 27, Muted);
            AudioPlaybackProgress(tile,left,254,w - left - 42);
            TileLink(tile, w - 33, 19, "Open player");
            TileTarget(tile, w, h - 89, "Widget Now playing", "Open audio player", () => dispatch("Dock · Open media"));
            Panel(tile, 26, h - 86, w - 52, 1, Line);
            Key(tile, 27, h - 71, 320, 54, "Home music library", "Browse music", "list", Control.Soft,
                () => dispatch("Home music library"));
            Key(tile, 362, h - 71, 282, 54, "Home FM presets", "FM presets", "signal", Control.Soft,
                () => dispatch("Home FM presets"));
        }

        void HomeComfortCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            string status = ClimateSummary();
            TileLabel(tile, 27, 17, w * .49f, "Cabin climate", "climate", Aqua);
            var temperature = Live(tile,23,h * .29f,w * .5f,h * .38f,()=>V("tempDisplay"),Mathf.Min(80,h * .42f),
                Ink,true,TextAnchor.MiddleLeft,true);
            ClimateTemperatureFeedback(temperature);
            string seat = V("seatHeat");
            string rear = V("rear") == "On" ? "Rear defrost" : "";
            string seatStatus = seat is "Low" or "High" ? "Seat heat " + seat.ToLowerInvariant() : "";
            string extras = seatStatus + (seatStatus.Length > 0 && rear.Length > 0 ? " · " : "") + rear;
            Text(tile,29,h - (extras.Length > 0 ? 60 : 48),w * .49f,32,status,23,F("defrost") ? Aqua : Muted,true);
            if (extras.Length > 0)
                Text(tile,29,h - 31,w * .46f,24,extras,17,Muted);
            CabinDiagram(tile, w * .49f, 10, w * .45f, h - 18);
            Glyph(tile, w - 44, 20, 20, "chevron", Muted);
            TileTarget(tile, w, h, "Widget Climate", "Open cabin climate", () => dispatch("Dock · Open climate"));
        }

        void HomeWeatherCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            bool surface = state.SurfaceReportFresh;
            TileLabel(tile, 28, 15, w - 70, surface ? "Track marshal" : "Route conditions", surface ? "track" : "rain", surface ? Track : Aqua);
            Text(tile, 25, h * .28f, w - 72, 62, surface ? "Wet on Ridge Road" : "Rain at test grounds",
                40, Ink, true, TextAnchor.MiddleLeft, true);
            string detail = surface ? "Surface report  ·  " + state.SurfaceTime : "Station report  ·  " + state.WeatherTime;
            Text(tile, 28, h - 48, w - 75, 34, detail, 23, Muted);
            Glyph(tile, w - 44, h * .45f, 21, "chevron", Muted);
            TileTarget(tile, w, h, "Widget Weather", "Open local conditions", () => dispatch("Outside conditions"));
        }

        void HomeVehicleReadings(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            TileLabel(tile, 27, 16, w - 86, "Vehicle status", "vehicle", Accent);
            Glyph(tile, w - 45, 22, 20, "chevron", Muted);
            float middle = w * .50f;
            Panel(tile, middle, 65, 1, h - 87, Line);
            float labelY = Mathf.Min(62, h * .34f);
            Text(tile, 28, labelY, middle - 47, 31, "Fuel level", 21, Muted);
            Text(tile, middle + 26, labelY, middle - 50, 31, "Oil temperature", 21, Muted);
            Live(tile, 25, labelY + 32, middle - 45, 58, () => F("core") ? V("fuel") : "—",
                47, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, middle + 23, labelY + 32, middle - 48, 58, () => F("core") && !F("oilUnknown") ? V("oilTemp") : "—",
                47, F("caution") ? Amber : Ink, true, TextAnchor.MiddleLeft, true);
            TileTarget(tile, w, h, "Home vehicle readings", "Open vehicle status", () => dispatch("Vehicle"));
        }

        void HomeCallCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            TileLabel(tile, 29, 29, w - 64, "Hands-free call", "phone", Aqua);
            Text(tile, 26, h * .24f, w - 76, 94, "Circuit desk", 73, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 29, h * .54f, w - 93, 40, () => state.CallDuration.ToString(@"mm\:ss") + "   ·   R1 demo phone", 25, Muted);
            Panel(tile, 28, h - 70, w - 56, 1, Line);
            TileLink(tile, w - 34, h - 57, "Call controls");
            TileTarget(tile, w, h, "Home current call", "Open call controls", () => dispatch("Home phone"));
        }

        void HomePhoneCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            TileLabel(tile, 27, 17, w - 90, "Phone", "phone", Aqua);
            string status = F("valet") ? "Valet privacy" : F("callActive") ? "Call in progress" :
                F("phone") ? "Demo phone connected" : F("paired") ? "Phone disconnected" : "Connect a phone";
            string detail = F("valet") ? "Personal devices hidden" : F("callActive") ? "Open call controls" :
                F("phone") ? "Favourite   ·   Circuit desk" : F("park") ? (F("paired") ? "Reconnect in Devices" : "Bluetooth devices") : "Connect when parked";
            Text(tile, 25, h * .35f, w - 96, 56, status, 43, Ink, true, TextAnchor.MiddleLeft, true);
            Text(tile, 28, h - 48, w - 96, 32, detail, 22, Muted);
            Glyph(tile, w - 50, h * .49f, 22, "chevron", Muted);
            TileTarget(tile, w, h, "Home phone", "Open phone", () => dispatch("Home phone"));
        }
    }
}
