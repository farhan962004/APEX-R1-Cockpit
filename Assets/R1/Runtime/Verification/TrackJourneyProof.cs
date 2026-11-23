using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator TrackJourney()
        {
            var model = player.State;
            bool previousClock = player.FilmClock;
            player.FilmClock = true;
            model.Present(CockpitState.PresentationStep.Reset);
            player.Cabin.ResetPresentationView();
            player.Cabin.Refresh();
            player.Instruments.Refresh();
            yield return new WaitForEndOfFrame();

            Tap("Engine control");
            float deadline = Time.realtimeSinceStartup + 5;
            while (model.Starting && Time.realtimeSinceStartup < deadline) yield return null;
            Check(model.Flag("engine"), "Track rehearsal starts the engine");
            void PositionAt(string fixture)
            {
                PathThrough("Settings", "System information", "Demo controls", "Track timing", fixture, "Open current session");
            }
            PathThrough("Open apps", "Track");
            Check(model.NearbyCircuit == null && !model.CanPrepareTiming, "A garage position cannot arm a saved course");
            Tap("Browse circuits");
            yield return new WaitForEndOfFrame(); Shot(1, "Track circuit library");
            Tap("Select circuit quarry");
            Check(model.SelectedCircuit == CircuitDirectory.Quarry && model.NearbyCircuit == null &&
                player.Cabin.Root.Q<Button>("Route to circuit") == null, "Viewing a remote survey neither changes location nor invents a road map");
            PathThrough("Browse circuits", "Select circuit apex", "Route to circuit", "Start route", "Drive modes", "Apply Track");
            yield return new WaitForEndOfFrame();
            Check(model.Scene == "track" && model.Flag("trackMode"), "Closed-course setup");
            Check(model.ShowRoadGuidance && model.Get("session") == "Idle", "The Track preset keeps the road maneuver until timing is armed");
            Check(!player.Cabin.Root.Q<Button>("Arm timing").enabledInHierarchy, "The Track preset cannot arm a circuit from a public road");
            yield return new WaitForEndOfFrame(); Shot(1, "Track outside circuit");
            PositionAt("Position at APEX");
            Check(model.AtSelectedCircuit && model.CanPrepareTiming && model.ShowRoadGuidance,
                "An explicit parked location fix recognises the circuit independently of an active route");
            yield return new WaitForEndOfFrame(); Shot(1, "40 Track paddock");
            Tap("Arm timing");
            model.Operate("GPS unavailable"); model.Press("End route"); model.Press("Arm timing");
            player.Cabin.Refresh();
            Check(model.Scene == "track" && model.Flag("guide") && model.Get("session") == "Idle" &&
                !player.Cabin.Root.Q<Button>("Arm timing").enabledInHierarchy &&
                player.Cabin.Root.Query<Label>().ToList().Exists(label => label.text == "Waiting for a GPS position fix"),
                "GPS loss revokes the pending handoff and blocks direct arming with a recovery reason");
            model.Operate("Restore GPS"); player.Cabin.Refresh();
            PathThrough("Arm timing", "Keep route");
            Check(model.Scene == "track" && model.ShowRoadGuidance, "Cancelling the timing handoff preserves navigation");
            Tap("Arm timing");
            Check(model.RouteToTimingConfirmation && model.Operate("Drive"), "The handoff is pending in Park");
            Check(!model.RouteToTimingConfirmation && model.Flag("guide") && model.Get("session") == "Idle",
                "Selecting Drive cancels the pending handoff without ending the route");
            Check(model.Operate("Park"), "Return to verified Park at zero");
            player.Cabin.Refresh();
            yield return new WaitForEndOfFrame();
            ActivateAtCentre("Arm timing");
            Tap("End route");
            Check(model.Scene == "trackArmed" && !model.Flag("guide") && !model.ShowRoadGuidance,
                "One confirmation ends road guidance and arms the timing line");
            Tap("Simulation strip");
            yield return new WaitForEndOfFrame();
            ActivateAtCentre("Sim Drive");
            Check(model.LiveDrive && model.Get("speed") == "0" && model.Get("session") == "Armed", "Start the track drive at rest");

            Pedal(true, "Sim Throttle");
            deadline = Time.realtimeSinceStartup + 8;
            while (model.Scene != "trackLive" && Time.realtimeSinceStartup < deadline) yield return null;
            Pedal(false, "Sim Throttle");
            Check(model.Get("session") == "Timing" && model.RunMetres >= CockpitState.StartLineMetres,
                "Actual driven distance starts the clock at the line");
            for (int step = 0; step < 6; step++) Tap("Sim Faster");
            // Advance ordinary driving ticks between rendered frames so the demonstration
            // records the full 1.8 km without requiring a real minute of playback.
            for (int tick = 0; model.TimedLaps.Count == 0 && tick < 6000; tick++)
            {
                model.StepDrive(.025); model.Advance(.025);
                if (tick % 150 == 149) yield return null;
            }
            string first = model.Get("last");
            Check(model.Get("laps") == "1" && model.TimedLaps[0] > 40 && first == model.Get("best") &&
                model.TimingReferenceText == "Reference lap set" && model.SectorResult(2) != "—", "The first driven lap creates a measured three-sector reference");
            Check(!model.Operate("Timing pulse") && model.Get("laps") == "1", "Repeated pulse at the same line ignored");
            for (int step = 0; step < 3; step++) Tap("Sim Faster");
            for (int tick = 0; model.TimedLaps.Count < 2 && tick < 6500; tick++)
            {
                model.StepDrive(.025); model.Advance(.025);
                if (tick % 175 == 174) yield return null;
            }
            string measured = model.Get("best");
            Check(model.TimedLaps.Count == 2 && model.TimedLaps[1] < model.TimedLaps[0] && model.Get("delta").StartsWith("−") &&
                measured == model.Get("last"), "The faster second lap compares against the actual reference and replaces the best");
            Tap("Sim Close");
            for (int i = 0; i < 65; i++) yield return null;
            yield return new WaitForEndOfFrame();
            Shot(1, "41 Live lap timing");
            Check(!player.Cabin.Root.Q<Button>("Track lap times").enabledInHierarchy, "Detailed lap browsing waits for a parked driver");

            PathThrough("Finish session", "Keep timing");
            Check(model.Scene == "trackLive" && model.Flag("runningLap"), "Cancelling finish keeps the clock running");
            Tap("Finish session");
            yield return new WaitForEndOfFrame();
            Shot(1, "42 Finish session");
            ActivateAtCentre("Finish session");
            Check(model.Scene == "results" && !model.Flag("runningLap") && model.Get("best") == measured, "Only completed lap appears in results");
            yield return new WaitForEndOfFrame();
            Shot(1, "43 Session result");
            Check(!player.Cabin.Root.Q<Button>("New session").enabledInHierarchy, "New track session waits for Park");

            Tap("Simulation strip");
            yield return new WaitForEndOfFrame();
            Pedal(true, "Sim Brake");
            deadline = Time.realtimeSinceStartup + 6;
            while (!model.CanPark && Time.realtimeSinceStartup < deadline) yield return null;
            Pedal(false, "Sim Brake");
            Check(model.CanPark, "Stop the rehearsal car");
            PathThrough("Sim Drive", "Sim Close", "Track lap times");
            yield return new WaitForEndOfFrame();
            Check(player.Cabin.Root.Query<Label>().ToList().Exists(item => item.text == measured), "Parked lap history shows the recorded best");
            PathThrough("Close lap times", "New session", "Keep results");
            Check(model.Get("best") == measured, "Cancelling a new session preserves the result");
            PathThrough("New session", "New session");
            Check(model.Get("laps") == "0" && model.Get("best") == "—", "Confirmed new session clears the lap sheet");
            PathThrough("Browse circuits", "Select circuit quarry");
            Check(!model.CanPrepareTiming && model.NearbyCircuit == CircuitDirectory.Apex, "Choosing another map does not move the car");
            PositionAt("Position at Quarry");
            Check(model.CanPrepareTiming && model.SelectedCircuit.LengthMetres == 2350, "The second survey has its own circuit and length");
            PathThrough("Arm timing");
            yield return new WaitForEndOfFrame(); Shot(1, "Quarry circuit armed");
            Check(model.Operate("Timing pulse") && model.Get("session") == "Timing", "Quarry timing accepts its own start line");
            model.Operate("GPS unavailable"); player.Cabin.Refresh();
            Check(model.Get("session") == "Finished" && model.TimedLaps.Count == 0 && model.NearbyCircuit == null &&
                !model.Operate("Timing pulse"), "Loss of a location fix discards an incomplete lap and inhibits further crossings");
            model.Operate("Restore GPS"); model.Operate("Park"); player.Cabin.Refresh();
            PathThrough("Home", "Engine control", "Stop engine");
            Check(model.Scene == "home" && model.Flag("park") && !model.Flag("engine"), "Return from the circuit parked and shut down");
            player.FilmClock = previousClock;
        }
    }
}
