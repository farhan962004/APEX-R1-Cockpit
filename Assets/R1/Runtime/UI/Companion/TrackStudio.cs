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
            var circuit = SurfaceCard(p, 178, 88, 750, 450);
            Kicker(circuit, 31, 23, 530, "CLOSED COURSE");
            Text(circuit, 26, 62, 702, 69, "APEX Test Circuit", 51, Ink, true, TextAnchor.MiddleLeft, true);
            CircuitTrace(circuit, 22, 119, 707, 267, true);
            if (!result || F("park"))
                Text(circuit, 31, 391, 684, 42, state.RouteDistance(CockpitState.CircuitLengthMetres) + "   ·   Start / finish transponder", 22, Muted);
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
                if (detail == "laps") { TrackHistory(timingCard); return; }
                bool completed = Reading(V("laps"), 0) > 0;
                Kicker(timingCard, 32, 24, 826, result ? "SESSION RESULTS" : "CURRENT LAP");
                Live(timingCard, 26, 68, 844, 102, () => result ? completed ? V("best") : "No completed laps" : V("lap"),
                    result && !completed ? 58 : 89, Ink, true, TextAnchor.MiddleLeft, true);
                Text(timingCard, 33, 175, 840, 39, result ? completed ? "Best lap" : "Cross the timing line to record a lap." : "Lap " + (count + 1).ToString("00"), 24, Muted);
                Panel(timingCard, 32, 234, 839, 1, Line);
                void ReadingPair(int x, string label, System.Func<string> value)
                {
                    Text(timingCard, x, 241, 237, 35, label, 20, Muted);
                    Live(timingCard, x, 277, 254, 47, value, 32, Ink, true, TextAnchor.MiddleLeft, true);
                }
                ReadingPair(33, "Completed", () => V("laps"));
                ReadingPair(318, "Last lap", () => V("last"));
                ReadingPair(602, result ? "Last vs. prior best" : "Best lap", () => result ? V("delta") : V("best"));
                if (timing)
                {
                    Key(timingCard, 31, 346, 401, 73, "Track lap times", "Lap times", "list", Control.Soft, OpenLapHistory, count > 0);
                    Key(timingCard, 449, 346, 427, 73, "Finish session", "Finish session", null, Control.Soft);
                }
                else
                {
                    if (count > 0)
                        Key(timingCard, 614, 11, 260, 61, "Track lap times", "Lap times", "list", Control.Ghost, OpenLapHistory);
                    Key(timingCard, 31, 346, 401, 73, "New session", "New session", "timer", Control.Soft, null, F("park") && F("core"));
                    Key(timingCard, 449, 346, 427, 73, "Return to Road", "Return to Road", "vehicle", Control.Primary, null, F("park") && F("core"));
                    if (!F("park")) Text(circuit, 29, 403, 689, 35, "Park to change session or drive mode.", 21, Muted);
                }
                return;
            }
            bool track = F("trackMode"), ready = state.CanPrepareTiming;
            Kicker(timingCard, 32, 26, 825, armed ? "TIMING ARMED" : "SESSION SETUP");
            Text(timingCard, 26, 78, 843, 85, armed ? "Ready at the line" : "Lap timing", 63, Ink, true, TextAnchor.MiddleLeft, true);
            if (armed)
            {
                Live(timingCard, 32, 177, 834, 62, () => (state.LiveDrive ?
                    System.Math.Max(0, System.Math.Ceiling(CockpitState.StartLineMetres - state.RunMetres)) : CockpitState.StartLineMetres)
                    + " m to the start line", 36, Ink, true);
                Text(timingCard, 32, 244, 835, 56, "Timing starts automatically at the gate.", 26, Muted);
                Key(timingCard, 31, 346, 413, 73, "Disarm", "Disarm timing", "timer", Control.Soft);
                return;
            }
            string condition = F("redFault") ? "Resolve the engine warning before timing" : !F("core") ? "Waiting for vehicle data" : !state.VerifiedPark ? "Park to set up lap timing"
                : !F("engine") ? "Start the engine to arm timing" : !state.PositionAvailable ? "Waiting for a GPS position fix" : track && F("guide") ? "Road guidance stays active until you arm timing"
                : !track ? "Select Track mode to arm timing" : "Ready to arm the timing line";
            Text(timingCard, 32, 179, 834, 65, condition, 32, ready ? Ink : Muted, ready);
            Panel(timingCard, 32, 268, 839, 1, Line);
            Text(timingCard, 33, 279, 804, 41, track ? "Track mode" : "Road mode", 23, track ? Track : Road, true);
            if (!track)
            {
                Key(timingCard, 31, 346, 403, 73, "Drive preset", "Choose drive mode", "settings", Control.Primary, null, state.VerifiedPark);
                Key(timingCard, 449, 346, 423, 73, "Arm timing", "Arm timing", "timer", Control.Soft, null, false);
            }
            else
            {
                Key(timingCard, 31, 346, 403, 73, "Arm timing", "Arm timing", "timer", Control.Primary, null, ready);
                string action = F("guide") ? "Navigation" : !F("engine") ? "Home" : "Drive preset";
                string label = F("guide") ? "Open route" : !F("engine") ? "Engine controls" : "Drive mode";
                Key(timingCard, 449, 346, 423, 73, action, label, F("guide") ? "nav" : !F("engine") ? "power" : "settings", Control.Soft);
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
                if (best) Text(card, 632, top, 226, 58, "Best lap", 23, Track, true, TextAnchor.MiddleRight);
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
