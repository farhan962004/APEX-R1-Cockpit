using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator TripJourney()
        {
            var model = player.State;
            model.Present(CockpitState.PresentationStep.Reset);
            player.Cabin.ResetPresentationView();
            player.Cabin.Refresh();
            player.Instruments.Refresh();
            bool Visible(string name) => player.Instruments.Root.Q<VisualElement>(name).style.display.value == DisplayStyle.Flex;
            string Reading(string name) => player.Cabin.Root.Q<Label>("Trip " + name).text;
            void Travel(int ticks)
            {
                for (int i = 0; i < ticks; i++) { model.StepDrive(.02); model.Advance(.02); }
                player.Cabin.Refresh();
                player.Instruments.Refresh();
            }
            yield return new WaitForEndOfFrame();
            PathThrough("Open apps", "Trip summary");
            Check(Reading("Elapsed") == "—" && Reading("Average speed") == "—" &&
                !player.Cabin.Root.Q<Button>("Trip previous drive").enabledInHierarchy, "An unstarted vehicle has no trip history to browse");
            PathThrough("Home", "Engine control");
            while (model.Starting) yield return null;
            PathThrough("Dock · Open media", "FM radio", "98.7 FM", "Home", "Open apps", "Trip summary");
            Check(Reading("Moving") == "0:00" && Reading("Top speed") == "—", "First ignition has a real clock and no recorded speed");
            PathThrough("Simulation strip", "Sim Drive");
            Check(model.Scene == "parkOnly" && model.LiveDrive, "Leaving Park closes the detailed Trip computer");
            yield return new WaitForEndOfFrame();
            Pedal(true, "Sim Throttle");
            Travel(158);
            Pedal(false, "Sim Throttle");
            Check(model.CurrentTrip.HasSpeed && model.ExactSpeedKph > 90 && Visible("Driver now playing") &&
                !Visible("Driver route progress") && player.Instruments.Root.Q<Label>("Driver context value").text == model.TripDistanceText(model.TripMetres),
                "At speed the cluster has measured trip distance and a quiet source glance");
            // The inputs above advanced several seconds within one rendered frame. Give
            // the eased peripheral indices their display time without advancing the car.
            double metresAtFrame = model.TripMetres;
            player.Instruments.Animate(.55f);
            Check(model.TripMetres == metresAtFrame, "settling the capture leaves the measured drive untouched");
            yield return new WaitForEndOfFrame(); Shot(0, "Driver trip glance");
            Pedal(true, "Sim Brake");
            Travel(270);
            Pedal(false, "Sim Brake");
            Check(model.CanPark && model.CurrentTrip.MovingSeconds > 3 && model.CurrentTrip.StoppedSeconds > 0,
                "Accelerating, braking and waiting produce distinct measured intervals");
            PathThrough("Sim Drive", "Sim Close", "Home", "Open apps", "Trip summary");
            Check(Reading("distance reference label") == "Odometer" && Reading("Distance reference") == model.TripOdometerText(model.CurrentTrip.OdometerKm) &&
                Reading("Moving") == CockpitState.TripDuration(model.CurrentTrip.DisplaySeconds.Moving) &&
                Reading("Stopped") == CockpitState.TripDuration(model.CurrentTrip.DisplaySeconds.Stopped) &&
                Reading("Average speed") == model.TripSpeed(model.CurrentTrip.AverageKph) &&
                Reading("Top speed") == model.TripSpeed(model.CurrentTrip.PeakKph) &&
                !player.Cabin.Root.Q<Button>("Trip previous drive").enabledInHierarchy,
                "Selecting Park reviews the current drive without closing it");
            yield return new WaitForSecondsRealtime(.32f); yield return new WaitForEndOfFrame();
            Shot(1, "Trip current drive");
            PathThrough("Navigation", "Start route", "Simulation strip", "Sim Drive");
            Check(model.ShowRoadGuidance && Visible("Driver route progress") && !Visible("Driver now playing"),
                "A handed-off maneuver and destination take precedence over playing audio");
            PathThrough("Sim Signals", "Sim Oil pressure low");
            Check(Visible("Driver warning") && !Visible("Driver route progress") && !Visible("Driver now playing") &&
                model.IsTelltaleLit("oil"), "An active safety warning owns the secondary cluster field and preserves the lamp");
            PathThrough("Sim Signals", "Sim Restore oil signals");
            Check(Visible("Driver route progress") && !Visible("Driver warning"), "Clearing the warning restores the same route");
            PathThrough("Sim Drive", "Sim Close", "Home", "Engine control", "Stop engine", "Open apps", "Trip summary");
            var saved = model.PreviousTrip.GetValueOrDefault();
            string savedDistance = model.TripDistanceText(saved.Distance);
            Check(!model.Flag("engine") && saved.HasSpeed && Reading("total distance") == savedDistance &&
                Reading("Elapsed") == CockpitState.TripDuration(saved.ElapsedSeconds), "Shutdown presents the frozen completed drive");
            PathThrough("Home", "Engine control");
            while (model.Starting) yield return null;
            PathThrough("Open apps", "Trip summary");
            Check(Reading("total distance") == "0 m" && Reading("Top speed") == "—", "The second ignition has a new current drive");
            Tap("Trip previous drive");
            Check(Reading("total distance") == savedDistance && Reading("Top speed") == model.TripSpeed(saved.PeakKph),
                "The previous drive remains unchanged during a new drive");
            yield return new WaitForSecondsRealtime(.32f); yield return new WaitForEndOfFrame();
            Shot(1, "Trip previous drive");
            Tap("Trip current drive");
            Check(Reading("total distance") == "0 m" && Reading("Top speed") == "—", "Current and Last drive can be revisited independently");
        }
    }
}
