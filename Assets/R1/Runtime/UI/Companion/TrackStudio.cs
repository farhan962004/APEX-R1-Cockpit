using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        int lapHistoryPage;

        void TrackSession(VisualElement p, string id)
        {
            bool armed = id == "trackArmed", timing = id == "trackLive", result = id == "results";
            bool confirmFinish = id == "finish", confirmNew = id == "newSession";
            var selected = state.SelectedCircuit;
            bool setup = !armed && !timing && !result && !confirmFinish && !confirmNew;
            if (detail == "circuits" && setup && state.VerifiedPark) { CircuitAtlas(p); return; }
            var circuit = SurfaceCard(p, 178, 88, 750, 450);
            Kicker(circuit, 31, 20, 425, setup ? "CIRCUIT SURVEY" : "COURSE TELEMETRY");
            if (setup)
                Key(circuit, 474, 13, 248, 56, "Browse circuits", "Saved circuits", "map", Control.Ghost,
                    () => OpenDetail("circuits"), state.VerifiedPark);
            Text(circuit, 26, 65, 702, 67, selected.Name, 51, Ink, true, TextAnchor.MiddleLeft, true);
            CircuitTrace(circuit, 22, 137, 707, 234, true, selected);
            Panel(circuit, 31, 382, 689, 1, Line);
            Text(circuit, 30, 391, 266, 41, state.RouteDistance(selected.LengthMetres) + "  ·  3 sectors", 23, Ink, true);
            Text(circuit, 301, 391, 415, 41, selected.Locality, 22, Muted, false, TextAnchor.MiddleRight);
            var timingCard = SurfaceCard(p, 947, 88, 911, 450, true);
            if (confirmFinish || confirmNew)
            {
                Kicker(timingCard, 32, 26, 793, "LAP TIMING");
                Text(timingCard, 27, 84, 853, 91, confirmFinish ? "Finish this session?" : "Start a new session?", 61, Ink, true, TextAnchor.MiddleLeft, true);
                Text(timingCard, 33, 193, 836, 55, confirmFinish ? "Only completed laps will be saved." : "This clears the previous session’s lap times.", 27, Muted);
                if (confirmFinish)
                    Text(timingCard, 33, 257, 838, 48, V("laps") + " completed laps", 27, Ink, true);
                Key(timingCard, 32, 345, 397, 74, confirmFinish ? "Keep timing" : "Keep results", confirmFinish ? "Keep timing" : "Keep results", "back", Control.Soft);
                Key(timingCard, 449, 345, 426, 74, confirmFinish ? "Finish session" : "New session", confirmFinish ? "Finish session" : "Clear and start", "flag", Control.Primary);
                return;
            }
            if (timing || result)
            {
                int count = state.TimedLaps.Count;
                readings.Add(() => { if (state.TimedLaps.Count != count) RequestLayout(); });
                if (detail == "laps" && state.VerifiedPark) { TrackHistory(timingCard); return; }
                bool completed = count > 0;
                Kicker(timingCard, 32, 21, 494, result ? "SESSION RESULTS" : "LIVE TIMING");
                Live(timingCard, 25, 64, 652, 92, () => result ? completed ? V("best") : "No complete lap" : V("lap"),
                    result && !completed ? 54 : 86, Ink, true, TextAnchor.MiddleLeft, true);
                string status = result ? completed ? "Best completed lap" : "Waiting for a complete lap" : "Lap " + (count + 1).ToString("00");
                Text(timingCard, 33, 157, 800, 36, status, 25, Muted);
                if (result && state.TimingStopReason.Length > 0)
                    Text(timingCard, 32, 200, 835, 43, state.TimingStopReason + "  ·  Incomplete lap discarded", 25, Amber);
                else
                    Live(timingCard, 32, 198, 836, 44, () => result && !completed ? "No reference recorded" : state.TimingReferenceText, 28, Track, true);
                Panel(timingCard, 32, 251, 840, 1, Line);
                for (int i = 0; i < 3; i++)
                {
                    int sector = i;
                    float left = 33 + i * 284;
                    Live(timingCard, left, 256, 261, 31, () => state.SectorCaption(sector), 18, Muted, true);
                    Live(timingCard, left, 281, 265, 48, () => state.SectorResult(sector), 31, Ink, true, TextAnchor.MiddleLeft, true);
                }
                if (timing)
                {
                    Key(timingCard, 31, 346, 401, 73, "Track lap times", "Lap history in Park", "list", Control.Soft, OpenLapHistory,
                        count > 0 && state.VerifiedPark);
                    Key(timingCard, 449, 346, 427, 73, "Finish session", "Finish session", "flag", Control.Soft);
                }
                else
                {
                    Key(timingCard, 627, 19, 249, 62, "Track lap times", "Lap history", "list", Control.Ghost, OpenLapHistory,
                        count > 0 && state.VerifiedPark);
                    Key(timingCard, 31, 346, 401, 73, "New session", "New session", "timer", Control.Soft, null, state.VerifiedPark);
                    Key(timingCard, 449, 346, 427, 73, "Return to Road", "Return to Road", "vehicle", Control.Primary, null, state.VerifiedPark);
                }
                return;
            }
            bool track = F("trackMode"), ready = state.CanPrepareTiming;
            if (armed)
            {
                Kicker(timingCard, 32, 26, 825, "TIMING ARMED");
                Text(timingCard, 26, 78, 843, 85, "Ready at the line", 63, Ink, true, TextAnchor.MiddleLeft, true);
                Live(timingCard, 32, 177, 834, 62, () => state.NavigationDistance(state.LiveDrive ?
                    System.Math.Max(0, CockpitState.StartLineMetres - state.RunMetres) : CockpitState.StartLineMetres)
                    + " to the start line", 36, Ink, true);
                Text(timingCard, 32, 244, 835, 56, "Cross the line to start your first timed lap.", 26, Muted);
                Key(timingCard, 31, 346, 413, 73, "Disarm", "Disarm timing", "timer", Control.Soft);
                return;
            }
            Kicker(timingCard, 32, 26, 825, "TRACK SETUP");
            var nearby = state.NearbyCircuit;
            string title = !state.PositionAvailable ? "Waiting for GPS" : nearby == null ? "No circuit nearby" :
                state.AtSelectedCircuit ? "At the circuit" : "Another circuit nearby";
            Text(timingCard, 26, 74, 855, 88, title, 60, Ink, true, TextAnchor.MiddleLeft, true);
            string condition = !state.PositionAvailable ? "Waiting for a GPS position fix" : !F("core") ? "Waiting for vehicle data" :
                F("redFault") ? "Resolve the engine warning before timing" : !state.VerifiedPark ? "Park to set up lap timing" :
                nearby != null && !state.AtSelectedCircuit ? "Vehicle at " + nearby.Name :
                !state.AtSelectedCircuit ? "Timing unlocks inside the selected circuit." :
                !F("engine") ? "Start the engine to arm timing" : !track ? "Select Track mode to arm timing" :
                F("guide") ? "Road guidance stays active until you arm timing" : "Ready to arm the start / finish line";
            Text(timingCard, 32, 166, 837, 62, condition, 30, ready ? Ink : Muted);
            Panel(timingCard, 32, 249, 839, 1, Line);
            string positionDetail = state.AtSelectedCircuit ? selected.Locality + "  ·  GPS fix" :
                selected.RoadDestination == null ? "Road map unavailable for this circuit" :
                F("guide") ? "Road guidance active" : "Paddock approach available on the offline map";
            Text(timingCard, 33, 264, 835, 52, positionDetail, 24, Muted);
            Key(timingCard, 31, 346, 405, 73, "Arm timing", "Arm timing", "timer", ready ? Control.Primary : Control.Soft, null, ready);
            if (state.AtSelectedCircuit && (!track || !F("engine")))
                Key(timingCard, 449, 346, 427, 73, !F("engine") ? "Home" : "Drive preset", !F("engine") ? "Engine controls" : "Choose drive mode",
                    !F("engine") ? "power" : "settings", Control.Soft, null, state.VerifiedPark);
            else if (F("guide"))
                Key(timingCard, 449, 346, 427, 73, "Navigation", "View active route", "nav", Control.Soft);
            else if (!state.AtSelectedCircuit && selected.RoadDestination != null)
                Key(timingCard, 449, 346, 427, 73, "Route to circuit", "Plan route to circuit", "nav", Control.Primary, null, state.VerifiedPark && state.PositionAvailable);
            else if (nearby != null && !state.AtSelectedCircuit)
                Key(timingCard, 449, 346, 427, 73, "Use nearby circuit", "Use nearby circuit", "locate", Control.Soft,
                    () => { dispatch("Select circuit " + nearby.Id); RequestLayout(); }, state.VerifiedPark);

        }

        void CircuitAtlas(VisualElement p)
        {
            Text(p, 185, 83, 1080, 74, "Saved circuits", 57, Ink, true, TextAnchor.MiddleLeft, true);
            Key(p, 1574, 87, 281, 65, "Close circuits", "Session setup", "back", Control.Ghost, () => OpenDetail(""));
            for (int i = 0; i < CircuitDirectory.Saved.Count; i++)
            {
                var item = CircuitDirectory.Saved[i];
                var card = SurfaceCard(p, 178 + i * 850, 173, 828, 358, item == state.SelectedCircuit);
                Kicker(card, 27, 23, 505, item.Locality.ToUpperInvariant());
                Text(card, 24, 67, 772, 68, item.Name, 46, Ink, true, TextAnchor.MiddleLeft, true);
                CircuitTrace(card, 317, 153, 456, 119, false, item);
                Text(card, 30, 158, 281, 48, state.RouteDistance(item.LengthMetres), 37, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 30, 213, 273, 43, item == state.NearbyCircuit ? "At this circuit" :
                    item.RoadDestination == null ? "Road map unavailable" : "Paddock route available", 22, Muted);
                Panel(card, 28, 277, 770, 1, Line);
                Key(card, 20, 284, 770, 60, "Select circuit " + item.Id,
                    item == state.SelectedCircuit ? "Return to selected circuit" : "Select circuit", "right", Control.Ghost, () => {
                        dispatch("Select circuit " + item.Id);
                        OpenDetail("");
                    });
            }
        }

        void OpenLapHistory()
        {
            lapHistoryPage = 0;
            OpenDetail("laps");
        }

        void TrackHistory(VisualElement card)
        {
            var laps = state.TimedLaps;
            const int pageSize = 3;
            int pages = Mathf.Max(1, (laps.Count + pageSize - 1) / pageSize);
            lapHistoryPage = Mathf.Clamp(lapHistoryPage, 0, pages - 1);
            int first = laps.Count - 1 - lapHistoryPage * pageSize;
            Kicker(card, 32, 25, 490, "SESSION LAPS");
            Key(card, 573, 13, 295, 64, "Close lap times", "Timing", "back", Control.Ghost, () => OpenDetail(""));
            Text(card, 28, 71, 834, 76, "Lap times", 55, Ink, true, TextAnchor.MiddleLeft, true);
            for (int row = 0; row < pageSize && first - row >= 0; row++)
            {
                int index = first - row; float top = 151 + row * 67;
                string time = CockpitState.TimeText(laps[index]);
                bool best = time == V("best");
                Text(card, 32, top, 233, 58, "Lap " + (index + 1).ToString("00"), 27, Muted);
                Text(card, 302, top, 277, 58, time, 35, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 578, top, 273, 58, state.LapComparison(index), 23, best ? Track : Muted, true, TextAnchor.MiddleRight);
                Panel(card, 32, top + 63, 838, 1, Line);
            }
            if (pages > 1)
            {
                Key(card, 32, 366, 337, 59, "Older laps", "Older laps", "back", Control.Ghost,
                    () => { lapHistoryPage++; RequestLayout(); }, lapHistoryPage + 1 < pages);
                Key(card, 480, 366, 388, 59, "More recent laps", "Recent laps", "right", Control.Ghost,
                    () => { lapHistoryPage--; RequestLayout(); }, lapHistoryPage > 0);
            }
        }

        void Presets(VisualElement p)
        {
            Text(p, 184, 81, 1100, 77, "Drive mode", 58, Ink, true, TextAnchor.MiddleLeft, true);
            void Mode(float x, bool track)
            {
                bool current = F("trackMode") == track;
                bool available = state.VerifiedPark;
                bool timerActive = !track && In(V("session"),"Armed","Timing");
                var panel = SurfaceCard(p, x, 171, 833, 364, current);
                panel.style.overflow = Overflow.Hidden;
                Color tone = track ? Track : Road;
                Panel(panel, 2, 2, 6, 359, current ? tone : Line);
                if (track) CircuitTrace(panel, 431, 50, 365, 165, false);
                else Picture(panel, 405, 58, 411, 171, "Studio/coupe", Color.white);
                Glyph(panel, 32, 27, 37, track ? "track" : "vehicle", tone);
                Text(panel, 28, 83, 423, 86, track ? "Track" : "Road", 66, Ink, true, TextAnchor.MiddleLeft, true);
                Text(panel, 32, 177, 443, 56, track ? "Lap timing and shift cues" : "Navigation and trip distance", 25, Muted);
                Panel(panel, 31, 252, 770, 1, Line);
                string action = track ? "Apply Track" : "Apply Road";
                string text = !available ? "Available in Park" : timerActive ? "Review active timer" : current ? "Selected" : track ? "Select Track" : "Select Road";
                if (current)
                {
                    Glyph(panel, 33, 289, 30, "check", tone);
                    Text(panel, 83, 274, 313, 60, "Selected", 26, Ink, true);
                }
                else Key(panel, 31, 271, 385, 68, action, text, null, Control.Soft, null, available);
            }
            Mode(178, false);
            Mode(1026, true);
        }
    }
}
