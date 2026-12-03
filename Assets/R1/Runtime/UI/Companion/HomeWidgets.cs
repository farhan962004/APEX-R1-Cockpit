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
            float photoH = h - 92;
            var photo = Picture(tile, 0, 0, w, photoH, "Studio/departure-hero", Color.white, ScaleMode.ScaleAndCrop);
            photo.name = "R1 departure photograph";
            Panel(tile, 32, 35, 38, 4, Accent, 2);
            Text(tile, 31, 50, w * .40f, 36, "APEX R1  /  V8", 21, Muted, true);
            string status = state.Starting ? "Starting V8" : F("engine") ? "Ready to drive" : "Ready to start";
            var stateLabel = Text(tile, 27, 87, w * .42f, 84, status, 66, Ink, true, TextAnchor.MiddleLeft, true);
            stateLabel.name = "Home departure state";
            Live(tile, 32, 171, w * .42f, 45, () => state.Starting ? "Ignition sequence" : F("engine")
                ? V("rpm") + " rpm  ·  Park" : "Engine off  ·  Park", 25, Muted);

            Panel(tile, 0, photoH, w, 92, C("#151f22"));
            Panel(tile, 0, photoH, w, 1, C("#48575a"));
            void ReadingPair(float left, float width, string glyph, string caption, Func<string> reading)
            {
                Glyph(tile, left, photoH + 33, 25, glyph, Muted);
                Text(tile, left + 38, photoH + 10, width - 38, 28, caption, 18, Muted);
                Live(tile, left + 37, photoH + 34, width - 38, 50, reading, 33, Ink, true, TextAnchor.MiddleLeft, true);
            }
            ReadingPair(31, 204, "fuel", "Fuel", () => F("core") ? V("fuel") : "—");
            Panel(tile, 245, photoH + 20, 1, 52, Line);
            ReadingPair(269, 225, "heat", "Oil temperature", () => F("core") && !F("oilUnknown") ? V("oilTemp") : "—");
            TileLink(tile, w - 30, photoH + 25, "Vehicle status");
            var statusLink=Touch(tile,1,photoH+1,w-2,90,"Home vehicle",()=>dispatch("Vehicle"),Control.Overlay,true,9);
            statusLink.tooltip="Open vehicle status";
        }

        void HomeActiveGuidance(VisualElement parent, float w, float h)
        {
            var tile = HomeTile(parent, 0, 0, w, h, true);
            const float pane = 616;
            bool lost = !state.PositionAvailable, arrived = F("arrived");
            GroundMap(tile, pane - 7, 1, w - pane + 6, h - 2, true, !lost && !arrived && !state.VerifiedPark, false, true);
            Panel(tile, 0, 0, pane, h, C("#142127"));
            Panel(tile, pane - 2, 0, 2, h, C("#405357"));
            Color accent = lost ? Amber : arrived ? Road : Aqua;
            TileLabel(tile, 32, 23, pane - 60, lost ? "Guidance paused" : arrived ? "Destination reached" : "Next turn",
                lost ? "signal" : arrived ? "flag" : "nav", accent);
            var glyph = Glyph(tile, 31, 86, 71, lost ? "signal" : ManoeuvreGlyph(V("nextTurn")), accent);
            string lastGlyph = "";
            readings.Add(() => {
                string key = lost ? "signal" : ManoeuvreGlyph(V("nextTurn"));
                if (lastGlyph != key) { glyph.image = Load("Studio/" + key); lastGlyph = key; }
            });
            Live(tile, 123, 66, pane - 150, 101, () => lost ? "GPS unavailable" : arrived ? "Arrived" : V("nextTurn"),
                57, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 126, 159, pane - 158, 51, () => lost ? state.LastValidFixUtc.HasValue ?
                "Last fix  " + state.LastFixTime : "Waiting for a position" : V("leg"), 25, Muted);
            Panel(tile, 34, h - 144, pane - 68, 1, C("#3d4d50"));
            Text(tile, 34, h - 132, pane - 68, 32, state.Destination.Name, 25, Ink, true);
            var rail = Panel(tile, 35, h - 83, pane - 70, 4, Line, 2);
            var progress = Panel(rail, 0, 0, 0, 4, accent, 2);
            readings.Add(() => progress.style.width = (pane - 70) * state.RouteProgress);
            Live(tile, 34, h - 68, pane - 67, 45, () => lost ? "Awaiting a fresh position" : arrived ? "Route complete" : V("dRoute") + " remaining", 25, Muted);
            var mapAction = Panel(tile, w - 208, h - 72, 182, 51, A(Base, .90f), 10);
            Glyph(mapAction, 15, 13, 25, "map", Aqua);
            Text(mapAction, 54, 0, 122, 51, "Open map", 22, Ink, true);
            TileTarget(tile, w, h, "Plan route", "Open guidance", () => dispatch("Navigation"));
        }

        void HomeTrackCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            bool finished = V("session") == "Finished";
            bool TimedLap() => F("runningLap");
            bool RunOnly() => state.ManualOutLap || finished && state.TimedLaps.Count == 0;
            readings.Add(() => { if ((V("session") == "Finished") != finished) RequestLayout(); });
            TileLabel(tile, 31, 23, w * .55f, state.SelectedCircuit.Name, "track", Track);
            CircuitTrace(tile, w * .58f, 44, w * .37f, h - 143, false, state.SelectedCircuit);
            Live(tile, 32, 102, w * .55f, 43, () => RunOnly() ? "Run time" : TimedLap() ? "Current lap" : finished ? "Best lap" : "Lap timer", 29, Muted);
            Live(tile, 27, 144, w * .56f, 92,
                () => RunOnly() ? CockpitState.TimeText(state.TrackElapsedSeconds) : TimedLap() ? V("lap") : finished ? V("best") : "Armed",
                77, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 33, 242, w * .54f, 40,
                () => state.ManualOutLap ? "Out lap   ·   " + state.TrackLineDistance + " to the line" :
                    TimedLap() ? "Lap " + (Reading(V("laps"), 0) + 1).ToString("00") + "   ·   S" + (state.CurrentSector + 1) :
                    finished ? RunOnly() && state.TrackTopKph.HasValue ? "Top speed  " + state.TrackTopText : V("sessionReport") :
                    state.TrackLineDistance + " to the start line", 25, Muted);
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
            GroundMap(tile, 2, 2, w - 4, mapHeight, active || arrived, active && !lost && !state.VerifiedPark, false, true);
            Panel(tile, 2, mapHeight + 1, w - 4, 2, lost ? Amber : active ? Aqua : Line);
            string label = lost ? (state.LastValidFixUtc.HasValue ? "LAST KNOWN POSITION" : "GPS UNAVAILABLE") : arrived ? "DESTINATION REACHED" :
                active ? "NEXT MANOEUVRE" : journey ? "GROUNDS MAP" : "SUGGESTED DESTINATION";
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
            string heading = next ? "Next journey" : guiding ? "Destination" : "Suggested destination";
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
                readings.Add(() => progress.style.width = trackWidth * state.RouteProgress);
                Live(tile, 29, railY + 13, w - 58, 41, () => V("dRoute") + " remaining", 29, Ink, true);
            }
            else if (!compact && !next)
            {
                string detail = lost ? (guiding ? "Destination retained" : "Waiting for GPS") :
                    arrived ? "Select Park to review the drive" : state.ForwardRouteIssue.Length!=0 ? state.ForwardRouteIssue : state.RouteDistance(state.PlannedMetres) + " from here";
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
                Live(tile, 28, 78, w - 59, 112, () => state.TripDistanceText(state.TripMetres), 86, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 33, 199, w - 68, 52, () => arrival ? V("tripDistance") + " driven" :
                state.CurrentTrip.HasSpeed ? CockpitState.TripDuration(state.CurrentTrip.DisplaySeconds.Moving) + " moving   ·   " +
                    state.TripSpeed(state.CurrentTrip.AverageKph) + " average" :
                F("core") ? "Waiting for first movement" : "Vehicle data unavailable", 31, Muted);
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
            Text(tile, 25, h * .28f, w - 72, 62, surface ? "Wet on " + state.SurfaceArea(state.WeatherRegion) : "Rain at " + state.WeatherRegion.Name,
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

        static void AmbientMark(VisualElement host, float x, float y, float size, Color color)
        {
            Drawing(host, x, y, size, size, pen => {
                Vector2 Pt(float px, float py) => P(px * size, py * size);
                pen.strokeColor = color; pen.lineWidth = size * .06f; pen.lineCap = LineCap.Round;
                pen.BeginPath(); pen.MoveTo(Pt(.11f, .62f));
                pen.BezierCurveTo(Pt(.27f, .53f), Pt(.31f, .32f), Pt(.52f, .32f));
                pen.LineTo(Pt(.73f, .32f)); pen.LineTo(Pt(.9f, .51f)); pen.Stroke();
                Stroke(pen, color, size * .06f, Pt(.13f, .74f), Pt(.48f, .62f), Pt(.88f, .62f));
            });
        }

        void HomeLightingCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            string preset = V("ambientPreset");
            bool lit = state.AmbientZoneLit("ambientDash") || state.AmbientZoneLit("ambientDoors") || state.AmbientZoneLit("ambientFeet");
            Color tint = !lit ? Muted : preset switch {
                "Glacier" => Aqua, "Ember" => C("#efaa7a"), "Ultraviolet" => C("#c3a1ff"), _ => Road
            };
            AmbientMark(tile, 24, 16, 35, tint);
            Text(tile, 69, 11, w - 118, 45, "Lighting", 23, Ink, true);
            Text(tile, 25, h * .34f, w - 56, 57, lit ? preset : state.AmbientSummary, 41, Ink, true, TextAnchor.MiddleLeft, true);
            Text(tile, 26, h - 47, w - 52, 37, lit ? "Intensity  " + V("ambientLevel") + "%" : "Choose ambience", 21, Muted);
            Glyph(tile, w - 41, 24, 18, "chevron", Muted);
            TileTarget(tile, w, h, "Home cabin lighting", "Open cabin lighting", () => dispatch("Cabin lighting"));
        }

        void HomePhoneCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            TileLabel(tile, 25, 17, w - 77, "Phone", "phone", Aqua);
            string status = F("valet") ? "Valet privacy" : F("callActive") ? "Call in progress" :
                F("phone") ? "Connected" : F("paired") ? "Disconnected" : "Connect phone";
            string detail = F("valet") ? "Personal devices hidden" : F("callActive") ? "Open call controls" :
                F("phone") ? "Favourite   ·   Circuit desk" : F("park") ? (F("paired") ? "Reconnect in Devices" : "Bluetooth devices") : "Connect when parked";
            Text(tile, 24, h * .34f, w - 51, 56, status, 40, Ink, true, TextAnchor.MiddleLeft, true);
            Text(tile, 26, h - 46, w - 52, 34, detail, 20, Muted);
            Glyph(tile, w - 41, 24, 18, "chevron", Muted);
            TileTarget(tile, w, h, "Home phone", "Open phone", () => dispatch("Home phone"));
        }
    }
}
