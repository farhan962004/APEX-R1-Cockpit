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
            PathThrough("Drive modes", "Apply Track");
            yield return new WaitForEndOfFrame();
            Check(model.Scene == "track" && model.Flag("trackMode"), "Closed-course setup");
            Shot(1, "40 Track paddock");
            ActivateAtCentre("Arm timing");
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
            Tap("Sim Close");
            for (int i = 0; i < 40; i++) yield return null;
            ActivateAtCentre("Cross lap line");
            string measured = model.Get("last");
            Check(model.Get("laps") == "1" && measured != "—" && measured == model.Get("best"), "Measured lap saved as current best");
            Tap("Cross lap line");
            Check(model.Get("laps") == "1", "Repeated pulse at the same crossing ignored");
            yield return new WaitForEndOfFrame();
            Shot(1, "41 Live lap timing");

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
