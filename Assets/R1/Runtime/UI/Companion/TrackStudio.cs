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
                Key(circuit, 402, 13, 320, 56, "Browse circuits", "Saved circuits", "map", Control.Ghost,
                    () => OpenDetail("circuits"), state.VerifiedPark);
            Text(circuit, 26, 65, 702, 67, selected.Name, 51, Ink, true, TextAnchor.MiddleLeft, true);
            if (timing || result || confirmFinish || confirmNew)
                TrackPerformance(circuit, selected);
            else
            {
                CircuitTrace(circuit, 22, 137, 707, 234, true, selected);
                Panel(circuit, 31, 382, 689, 1, Line);
                Text(circuit, 30, 391, 296, 41, state.SurveyLength(selected) + "  ·  3 sectors", 23, Ink, true);
                Text(circuit, 326, 391, 390, 41, selected.Locality, 22, Muted, false, TextAnchor.MiddleRight);
            }
            var timingCard = SurfaceCard(p, 947, 88, 911, 450, true);
            if (confirmFinish || confirmNew)
            {
                Kicker(timingCard, 32, 26, 793, "LAP TIMING");
                Text(timingCard, 27, 84, 853, 91, confirmFinish ? "Finish this session?" : "Start a new session?", 61, Ink, true, TextAnchor.MiddleLeft, true);
                Text(timingCard, 33, 193, 836, 55, confirmFinish ? "Keeps completed laps and measured run data." : "This clears the previous laps and run measurements.", 27, Muted);
                if (confirmFinish)
                    Text(timingCard, 33, 257, 838, 48, V("laps") + " completed laps", 27, Ink, true);
                Key(timingCard, 32, 345, 397, 74, confirmFinish ? "Keep timing" : "Keep results", confirmFinish ? "Keep timing" : "Keep results", "back", Control.Soft);
                Key(timingCard, 449, 345, 426, 74, confirmFinish ? "Finish session" : "New session", confirmFinish ? "Finish session" : "Clear and start", "flag", Control.Primary);
                return;
            }
            if (timing || result)
            {
                if (timing && state.ManualOutLap && state.TrackStartCue == "GO")
                {
                    StandingStartBoard(timingCard, true);
                    readings.Add(() => { if (!state.ManualOutLap || state.TrackStartCue != "GO") RequestLayout(); });
                    return;
                }
                int count = state.TimedLaps.Count;
                bool outLap = state.ManualOutLap;
                bool rehearsal = state.RehearsalLap && state.Flag("runningLap");
                bool rehearsed = state.RehearsalCrossings > 0;
                readings.Add(() => { if (state.TimedLaps.Count != count || state.ManualOutLap != outLap ||
                    (state.RehearsalLap && state.Flag("runningLap")) != rehearsal) RequestLayout(); });
                if (detail == "laps" && state.VerifiedPark) { TrackHistory(timingCard); return; }
                bool completed = count > 0;
                bool launch = state.TrackZeroHundredSeconds.HasValue || state.TrackZeroSixtySeconds.HasValue;
                Kicker(timingCard, 32, 21, 552, result ? state.VerifiedPark ? "SESSION RESULTS" : "SESSION RESULTS  /  PARK TO REVIEW" : "LIVE TIMING");
                Live(timingCard, 25, 64, 542, 92, () => result ? completed ? V("best") : launch ? "Standing launch" : rehearsed ? "Rehearsal" : "Session finished" :
                    outLap ? "Out lap" : V("lap"),
                    result && !completed || outLap ? 58 : 86, Ink, true, TextAnchor.MiddleLeft, true);
                if (completed)
                {
                    Text(timingCard, 581, 88, 80, 38, "LAST", 18, Muted, true);
                    Live(timingCard, 664, 84, 207, 45, () => V("last"), 30, Ink, true, TextAnchor.MiddleRight, true);
                    if (timing)
                    {
                        Text(timingCard, 581, 128, 80, 38, "BEST", 18, Muted, true);
                        Live(timingCard, 664, 125, 207, 45, () => V("best"), 30, Ink, true, TextAnchor.MiddleRight, true);
                    }
                }
                string status = result ? completed ? "Best measured lap" : launch ? "Closed-course acceleration" : "No measured lap" :
                    rehearsal ? "Rehearsal clock · operator crossing" : outLap ? "Manual stopwatch running" : "Lap " + (count + 1).ToString("00");
                Text(timingCard, 33, 157, 800, 36, status, 25, Muted);
                if (timing) TrackCrossingCue(timingCard);
                if (result && state.TimingStopReason.Length > 0)
                    Text(timingCard, 32, 200, 835, 43, state.TimingStopReason + "  ·  Incomplete lap discarded", 25, Amber);
                else if (result && !completed && launch)
                    Text(timingCard, 32, 198, 836, 44, state.TrackZeroHundredSeconds.HasValue ? "100 km/h reached" : "60 mph reached", 28, Track, true);
                else if (result && rehearsed)
                    Text(timingCard, 32, 198, 836, 44, "Operator crossings excluded from lap history", 26, Muted);
                else if (!result || completed)
                {
                    var reference = Live(timingCard, 32, 198, 836, 44, () => timing && !state.PerformanceThermallyReady ? state.ThermalStatus + " · timing continues" :
                        rehearsal ? "Drive across the line to begin a measured lap" :
                        outLap ? state.TrackLineDistance + " to start / finish" :
                        state.TimingReferenceText, 28, Track, true);
                    if (timing) readings.Add(() => reference.style.color = state.PerformanceThermallyReady ? Track : Amber);
                }
                Panel(timingCard, 32, 251, 840, 1, Line);
                if (result && !completed)
                {
                    Kicker(timingCard, 33, 255, 375, "START METHOD");
                    Text(timingCard, 32, 283, 390, 44, state.ManualTimingStart ? "Manual stopwatch" : "Rolling line", 32, Ink, true, TextAnchor.MiddleLeft, true);
                    Kicker(timingCard, 457, 255, 375, "COMPLETED LAPS");
                    Text(timingCard, 456, 283, 380, 44, "0", 32, Ink, true, TextAnchor.MiddleLeft, true);
                }
                else
                {
                    for (int i = 0; i < 3; i++)
                    {
                        int sector = i;
                        float left = 33 + i * 284;
                        Live(timingCard, left, 256, 261, 31, () => state.SectorCaption(sector), 18, Muted, true);
                        Live(timingCard, left, 281, 265, 48, () => state.SectorResult(sector), 31, Ink, true, TextAnchor.MiddleLeft, true);
                    }
                }
                if (timing)
                {
                    string history = !completed ? "No completed laps" : state.VerifiedPark ? "Lap history" : "Lap history in Park";
                    Key(timingCard, 31, 346, 401, 73, "Track lap times", history, "list", Control.Soft, OpenLapHistory,
                        count > 0 && state.VerifiedPark);
                    Key(timingCard, 449, 346, 427, 73, "Finish session", "Finish session", "flag", Control.Soft);
                }
                else
                {
                    if (completed)
                        Key(timingCard, 592, 19, 284, 62, "Track lap times", "Lap history", "list", Control.Ghost, OpenLapHistory, state.VerifiedPark);
                    Key(timingCard, 31, 346, 401, 73, "New session", "New session", "timer", Control.Soft, null, state.VerifiedPark);
                    Key(timingCard, 449, 346, 427, 73, "Return to Road", "Return to Road", "vehicle", Control.Primary, null, state.VerifiedPark);
                }
                return;
            }
            bool track = F("trackMode"), ready = state.CanStartTrackTimer;
            if (armed)
            {
                if (state.TrackCountdownActive) { StandingStartBoard(timingCard, false); return; }
                Kicker(timingCard, 32, 26, 825, "ROLLING START ARMED");
                Text(timingCard, 26, 67, 843, 85, "Approach start / finish", 58, Ink, true, TextAnchor.MiddleLeft, true);
                Live(timingCard, 32, 153, 834, 58, () => state.TrackLineDistance
                    + " to the line", 36, Ink, true);
                TrackApproach(timingCard);
                Text(timingCard, 32, 260, 835, 56, "The run clock starts as the car crosses the line.", 25, Muted);
                Key(timingCard, 31, 346, 413, 73, "Disarm", "Disarm timing", "timer", Control.Soft);
                return;
            }
            bool flying = state.LiveDrive && state.ExactSpeedKph > 0;
            string thermal = state.ThermalStatus;
            string stopWarning = state.TrackStopWarning;
            var nearby = state.NearbyCircuit;
            readings.Add(() => {
                if (ready != state.CanStartTrackTimer || thermal != state.ThermalStatus || stopWarning != state.TrackStopWarning ||
                    nearby != state.NearbyCircuit || selected != state.SelectedCircuit ||
                    flying != (state.LiveDrive && state.ExactSpeedKph > 0)) RequestLayout();
            });
            Kicker(timingCard, 32, 26, 825, "TRACK SETUP");
            string title = !state.PositionAvailable ? "Waiting for GPS" : nearby == null ? "No circuit nearby" :
                state.AtSelectedCircuit ? "At the circuit" : "Another circuit nearby";
            Text(timingCard, 26, 74, 855, 88, title, 60, Ink, true, TextAnchor.MiddleLeft, true);
            string condition = !state.PositionAvailable ? "Waiting for a GPS position fix" : !state.InstrumentFeedAvailable ? "Waiting for vehicle data" :
                stopWarning != null ? stopWarning + " · timing unavailable" :
                nearby != null && !state.AtSelectedCircuit ? "Vehicle at " + nearby.Name :
                !state.AtSelectedCircuit ? "Timing unlocks inside the selected circuit." :
                !F("engine") ? "Start the engine to use timing" : !state.PerformanceThermallyReady ? state.ThermalStatus + " · timing unavailable" :
                !track ? "Select Track mode to use timing" :
                F("guide") ? state.VerifiedPark ? "Confirm before ending road guidance." : "Park to hand off road guidance." :
                F("pause") ? "Resume the simulation to start timing." :
                state.TrackCountdownNotice.Length > 0 ? state.TrackCountdownNotice :
                state.ManualTimingStart ? flying ? "Start the clock here. Lap one begins at the line." :
                "Hold stationary through 3–2–1. The run clock starts on GO." : "Arm now. The next start-line crossing starts the clock.";
            Text(timingCard, 32, 166, 837, 62, condition, 27, stopWarning!=null ? Danger : ready ? Ink : Muted).name="Track readiness";
            Panel(timingCard, 32, 249, 839, 1, Line);
            string positionDetail = state.AtSelectedCircuit ? selected.Locality + "  ·  GPS fix" :
                !state.OnMappedRoadNetwork ? "No road route from this circuit" : selected.RoadDestination == null ? "Road map unavailable for this circuit" :
                F("guide") ? "Road guidance active" : "Paddock approach available on the offline map";
            if (state.AtSelectedCircuit && state.VerifiedPark)
            {
                void SelectMethod(bool manual)
                {
                    dispatch(manual ? "Manual start mode" : "Rolling start mode");
                    RequestLayout();
                }
                Key(timingCard, 31, 259, 403, 64, "Rolling start mode", "Rolling line", "flag",
                    state.ManualTimingStart ? Control.Soft : Control.Selected, () => SelectMethod(false));
                Key(timingCard, 449, 259, 426, 64, "Manual start mode", "Manual stopwatch", "timer",
                    state.ManualTimingStart ? Control.Selected : Control.Soft, () => SelectMethod(true));
            }
            else Text(timingCard, 33, 264, 835, 52, positionDetail, 24, Muted);
            string start = state.ManualTimingStart ? "Start manual timer" : "Arm timing";
            string manualAction = flying ? "Start timer now" : "Start countdown";
            bool offerNearby = nearby != null && !state.AtSelectedCircuit && state.VerifiedPark;
            if (offerNearby)
                Key(timingCard, 31, 346, 405, 73, "Use nearby circuit", "Use nearby circuit", "locate", Control.Primary,
                    () => { dispatch("Select circuit " + nearby.Id); RequestLayout(); });
            else
                Key(timingCard, 31, 346, 405, 73, start, state.ManualTimingStart ? manualAction : "Arm rolling start",
                    state.ManualTimingStart ? "timer" : "flag", ready ? Control.Primary : Control.Soft, null, ready);
            if (ready && state.LiveDrive)
            {
                bool manual = !state.ManualTimingStart;
                Key(timingCard, 449, 346, 427, 73, manual ? "Start manual timer" : "Arm timing",
                    manual ? manualAction : "Arm rolling start", manual ? "timer" : "flag", Control.Soft);
            }
            else if (state.AtSelectedCircuit && (!track || !F("engine")))
                Key(timingCard, 449, 346, 427, 73, !F("engine") ? "Home" : "Drive preset", !F("engine") ? "Engine controls" : "Choose drive mode",
                    !F("engine") ? "power" : "settings", Control.Soft, null, state.VerifiedPark);
            else if (F("guide"))
                Key(timingCard, 449, 346, 427, 73, "Navigation", "View active route", "nav", Control.Soft);
            else if (!state.AtSelectedCircuit && selected.RoadDestination != null && state.OnMappedRoadNetwork)
                Key(timingCard, 449, 346, 427, 73, "Route to circuit", "Plan route to circuit", "nav",
                    offerNearby ? Control.Soft : Control.Primary, null, state.CanPlanCircuitApproach);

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
                Text(card, 30, 158, 281, 48, state.SurveyLength(item), 37, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 30, 213, 273, 43, item == state.NearbyCircuit ? "At this circuit" :
                    item.RoadDestination == null ? "Road map unavailable" : state.OnMappedRoadNetwork ? "Paddock route available" : "No road route from here", 22, Muted);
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
                else
                {
                    var garage = Box(panel, 414, 41, 388, 167);
                    garage.style.overflow = Overflow.Hidden;
                    // Crop only the empty garage wall. Leave the roof, splitter and rear bumper visible.
                    Picture(garage, -220, -3, 610, 203, R1CabinArtwork.Exterior, Color.white);
                }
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
