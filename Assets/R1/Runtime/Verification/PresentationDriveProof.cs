using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator PresentationDriveJourney()
        {
            var model=player.State;
            string Driver(string name)=>player.Instruments.Root.Q<Label>(name)?.text;
            string Cabin(string name)=>player.Cabin.Root.Q<Label>(name)?.text;
            bool DriverShows(string name)=>player.Instruments.Root.Q<VisualElement>(name)?.style.display.value==DisplayStyle.Flex;
            void RefreshPair(){player.Cabin.Refresh();player.Instruments.Refresh();}
            void DriveUntil(Func<bool> reached,int maxTicks,string milestone)
            {
                for(int i=0;i<maxTicks && !reached();i++){model.StepDrive(.025);model.Advance(.025);}
                RefreshPair();
                Check(reached(),"Presentation drive: "+milestone+" ("+model.Scene+", "+model.Get("speed")+" km/h)");
            }

            // The gallery may follow an earlier journey. Use the ordinary reset once, before Robert enters.
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
            yield return new WaitForEndOfFrame();
            Check(model.Scene=="home" && model.VerifiedPark && model.Get("account")=="Robert" && !model.Flag("engine") &&
                model.TripMetres==0 && model.PerformanceThermallyReady && Driver("Cluster selected gear")=="P",
                "Presentation starts in the untouched warm garage with Robert and no trip");
            var starter=Find("Engine control");
            Pointer(starter,EventType.MouseDown,starter.worldBound.center);
            float deadline=Time.realtimeSinceStartup+4;
            while(!model.Starting && !model.Flag("engine") && Time.realtimeSinceStartup<deadline)yield return null;
            if(starter.panel!=null)Pointer(starter,EventType.MouseUp,starter.worldBound.center);
            DriveUntil(()=>model.Flag("engine"),90,"Holding the ignition starts the V8");
            Check(Driver("Driver engine status").Contains("ENGINE RUNNING"),"The cluster confirms ignition");

            PathThrough("Plan route","Search places","Place APEX Test Circuit","Start route");
            Check(model.ShowRoadGuidance && Cabin("Roadbook instruction")==model.Get("nextTurn") &&
                Driver("Driver context value")==model.Get("nextTurn") && DriverShows("Driver route progress"),
                "Selecting the paddock synchronises both displays before departure");
            PathThrough("Dock · Open climate","Simulation strip","Sim Drive");
            yield return new WaitForEndOfFrame();
            Pedal(true,"Sim Throttle");
            DriveUntil(()=>model.ExactSpeedKph>=40,400,"The touch pedal accelerates on the road");
            Pedal(false,"Sim Throttle");
            Check(model.Scene=="climate" && model.TripMetres>0 && Driver("Cluster road speed")==model.Get("speed"),
                "Climate stays visible while the cluster reports measured speed");

            // Release the accelerator when the advisory asks the driver to reduce engine load.
            PathThrough("Sim Signals","Sim Oil temp 132°C");
            Check(model.Scene=="climate" && model.Flag("caution") && model.Get("alertTitle")=="Oil temperature high" &&
                player.Cabin.Root.Q<Button>("Read warning details")!=null && DriverShows("Driver warning") &&
                !DriverShows("Driver route progress"),"The oil advisory interrupts the cluster and adds a banner on Climate");
            yield return new WaitForSecondsRealtime(.28f);yield return new WaitForEndOfFrame();
            Shot(0,"Presentation 01 oil advisory cluster");Shot(1,"Presentation 01 oil advisory Climate");
            PathThrough("Sim Signals","Sim Restore oil signals");
            Check(model.Scene=="climate" && !model.Flag("caution") && !DriverShows("Driver warning") &&
                DriverShows("Driver route progress") && player.Cabin.Root.Q<Button>("Read warning details")==null,
                "A restored sample clears the banner and returns guidance without leaving Climate");
            PathThrough("Sim Signals","Sim Approach","Sim Close","Navigation");
            DriveUntil(()=>model.Flag("arrived") && model.CanPark,2200,"The normal approach brakes to the mapped destination");
            Check(model.AtSelectedCircuit && model.Destination==CircuitDirectory.Apex.RoadDestination &&
                Driver("Cluster road speed")=="0" && Cabin("Roadbook instruction")==model.Destination.Name,
                "The cluster and arrival roadbook agree at the paddock");
            PathThrough("Simulation strip","Sim Drive","Sim Close","Open track preparation","Drive modes","Apply Track");
            Check(model.VerifiedPark && model.AtSelectedCircuit && model.PerformanceThermallyReady && model.CanPrepareTiming,
                "Track preparation follows actual road arrival and confirmed Park");

            PathThrough("Manual start mode","Simulation strip","Sim Drive","Sim Close","Start manual timer");
            foreach(string cue in new[]{"3","2","1","GO"})
            {
                DriveUntil(()=>model.TrackStartCue==cue,65,"Standing start reaches "+cue);
                Check(Cabin("Track countdown numeral")==cue && Driver("Driver context value")==cue,
                    "Both displays show the same standing start cue "+cue);
            }
            Check(model.ManualOutLap && model.TrackTopKph==null && model.ExactSpeedKph==0,
                "GO starts the stopwatch while the driver still holds stationary");
            yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
            Shot(0,"Presentation 02 GO cluster");Shot(1,"Presentation 02 GO timer");
            Tap("Simulation strip");yield return new WaitForEndOfFrame();
            Pedal(true,"Sim Throttle");
            DriveUntil(()=>model.TrackZeroHundredSeconds.HasValue,350,"The touch launch crosses 100 km/h");
            Pedal(false,"Sim Throttle");
            PathThrough("Sim Close","Finish session","Finish session");
            Check(model.Scene=="results" && model.TrackZeroSixtySeconds<model.TrackZeroHundredSeconds &&
                Cabin("Track measured top speed")==model.TrackTopText && model.TimedLaps.Count==0,
                "Finishing keeps measured sprints and top speed without inventing a completed lap");

            Tap("Simulation strip");yield return new WaitForEndOfFrame();
            Pedal(true,"Sim Brake");
            DriveUntil(()=>model.CanPark,450,"The touch brake stops the car after the session");
            Pedal(false,"Sim Brake");
            PathThrough("Sim Drive","Sim Parking","Sim Close");
            Check(model.ParkingActive && model.Scene=="reverse" && Driver("Cluster selected gear")=="R" &&
                DriverShows("Driver parking sectors") && player.Cabin.Root.Q<Button>("Parking view Rear")!=null,
                "Reverse brings up the camera and cluster parking sectors");
            yield return new WaitForSecondsRealtime(.28f);yield return new WaitForEndOfFrame();
            Shot(0,"Presentation 03 Reverse cluster");Shot(1,"Presentation 03 Reverse camera");
            Tap("Open parking controls");
            Pedal(true,"Parking creep");
            DriveUntil(()=>model.ParkingSpeed>.1,100,"The car creeps into the bay");
            Pedal(false,"Parking creep");Pedal(true,"Parking brake");
            DriveUntil(()=>model.CanPark,240,"Reverse braking restores the Park interlock");
            Pedal(false,"Parking brake");
            PathThrough("Sim Close","Select Park","Home","Engine control","Stop engine");
            Check(model.Scene=="home" && model.VerifiedPark && !model.Flag("engine") && !model.ParkingActive &&
                Driver("Cluster selected gear")=="P" && Driver("Driver engine status").Contains("ENGINE OFF") &&
                model.PreviousTrip.HasValue && model.TrackZeroHundredSeconds.HasValue,
                "Final shutdown retains the drive and session with both screens back in Park");
            Debug.Log("R1 PRESENTATION DRIVE VERIFIED | warm Park, road guidance, oil warning, arrival, standing start, measured sprint, reverse and shutdown");
        }
    }
}
