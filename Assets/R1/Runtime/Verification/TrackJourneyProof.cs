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
            PathThrough("Navigation", "Start route", "Drive modes", "Apply Track");
            yield return new WaitForEndOfFrame();
            Check(model.Scene == "track" && model.Flag("trackMode"), "Closed-course setup");
            Check(model.ShowRoadGuidance && model.Get("session") == "Idle", "The Track preset keeps the road maneuver until timing is armed");
            Shot(1, "40 Track paddock");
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
            string measured = model.Get("last");
            Check(model.Get("laps") == "1" && model.TimedLaps[0] > 40 && measured == model.Get("best"), "Full driven lap saved as current best");
            Check(!model.Operate("Timing pulse") && model.Get("laps") == "1", "Repeated pulse at the same line ignored");
            Tap("Sim Close");
            for (int i = 0; i < 65; i++) yield return null;
            yield return new WaitForEndOfFrame();
            Shot(1, "41 Live lap timing");
            ActivateAtCentre("Track lap times");
            yield return new WaitForEndOfFrame();
            Check(player.Cabin.Root.Query<Label>().ToList().Exists(item => item.text == measured), "Lap sheet shows the recorded time");
            ActivateAtCentre("Close lap times");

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
            PathThrough("Sim Drive", "Sim Close", "New session", "Keep results");
            Check(model.Get("best") == measured, "Cancelling a new session preserves the result");
            PathThrough("New session", "New session");
            Check(model.Get("laps") == "0" && model.Get("best") == "—", "Confirmed new session clears the lap sheet");
            PathThrough("Home", "Engine control", "Stop engine");
            Check(model.Scene == "home" && model.Flag("park") && !model.Flag("engine"), "Return from the circuit parked and shut down");
            player.FilmClock = previousClock;
        }
    }
}
