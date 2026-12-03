using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator ParkingJourney()
        {
            var model=player.State;
            bool DriverShows(string name)=>player.Instruments.Root.Q<VisualElement>(name).style.display.value==DisplayStyle.Flex;
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
            PathThrough("Open apps","Weather app","Dock · Open climate","Seat High","Rear glass");
            Check(model.Get("seatHeat")=="High" && model.Get("rear")=="On","Seat heat and rear glass are independent");
            PathThrough("Seat Low");Check(model.Get("seatHeat")=="Low","Seat Low sets the heat level");
            PathThrough("Seat Off");Check(model.Get("seatHeat")=="Off","Seat Off clears heat");
            PathThrough("Seat High");
            PathThrough("Cooler","Warmer","Dock · +","Dock · −");
            Check(model.Get("cabin")=="21" && model.Get("tempDisplay")=="21°C","Comfort and dock change the same cabin target");
            Tap("Auto");Check(model.Get("automatic")=="Auto","Auto enables automatic fan control");
            Tap("Auto");Check(model.Get("automatic")=="Manual","Auto toggles back to manual");
            Tap("Open airflow controls");
            for(int level=0;level<=5;level++)
            {
                Tap("Fan level "+level);
                Check(model.Get("fan")==level.ToString(),"Direct fan level "+level);
            }
            Check(player.Cabin.Root.Q<Button>("Fan +")==null && player.Cabin.Root.Q<Button>("Fan −")==null,"Airflow offers one bank of fan detents");
            PathThrough("Fan level 4","Face","Glass","Feet");
            Check(model.Get("fan")=="4" && model.Get("vent")=="Feet","Direct fan selection and all three outlets");
            var cooling=model.Get("ac");
            Tap("A/C");Check(model.Get("ac")!=cooling,"Cooling toggles");
            Tap("Intake");Check(model.Get("recirc")=="Recirculate","Intake selects cabin air");
            yield return new WaitForSecondsRealtime(.28f);yield return new WaitForEndOfFrame();Shot(1,"Cabin manual airflow");
            Tap("Start max defrost");
            Check(model.Flag("defrost") && model.Get("fan")=="5" && model.Get("vent")=="Windshield" &&
                !player.Cabin.Root.Q<Button>("Feet").enabledInHierarchy &&
                !player.Cabin.Root.Q<Button>("A/C").enabledInHierarchy &&
                !player.Cabin.Root.Q<Button>("Intake").enabledInHierarchy,"MAX shows locked controls and effective settings");
            yield return new WaitForSecondsRealtime(.28f);yield return new WaitForEndOfFrame();Shot(1,"Cabin MAX lock");
            Tap("Release max defrost");
            Check(!model.Flag("defrost") && model.Get("fan")=="4" && model.Get("vent")=="Feet" &&
                model.Get("ac")!=cooling && model.Get("recirc")=="Recirculate","MAX restores the full manual setup");
            Tap("Intake");Check(model.Get("recirc")=="Fresh air","Intake toggles back to fresh air");
            Tap("Cockpit back");
            Check(model.Scene=="climate" && player.Cabin.Root.Q<Button>("Seat High")!=null,"Back returns to primary Climate");
            Tap("Cockpit back");Check(model.Scene=="weather","Weather to climate has a return path");
            Tap("Dock · Toggle front max defrost");Check(model.Flag("defrost"),"The global dock starts MAX from Weather");
            Tap("Dock · Toggle front max defrost");Check(!model.Flag("defrost"),"Dock can release MAX started from Weather");
            PathThrough("Home","Engine control");while(model.Starting)yield return null;
            Tap("Simulation strip");Tap("Sim Signals");
            yield return new WaitForEndOfFrame();Shot(1,"44 Touch test controls");
            Tap("Sim Reverse");Check(model.Scene=="reverse" && model.Get("gear")=="R","Reverse opens the rear view");
            Tap("Sim Close");yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();Shot(1,"45 Rear camera");
            Check(player.Cabin.Root.Q<VisualElement>("Parking camera frame").layout.height>=370 && !player.Cabin.OperatorVisible,
                "Reverse reserves 370 design pixels for the camera with presenter controls closed");
            foreach (var name in new[]{"Park chimes","Open parking controls","Select Park"})
                Check(!Find(name).Q<Label>().isElided,"Parking controls have a complete label: "+name);
            Check(!player.Cabin.Root.Q<Button>("Navigation").enabledInHierarchy,"Rear view is retained while in Reverse");
            foreach (string view in new[]{"Front","Left","Right","Rear"})
            {
                ActivateAtCentre("Parking view "+view);
                Check(model.ParkingActive,"Camera selection keeps Reverse active");
            }
            Tap("Park chimes");Check(model.ParkingChimesMuted,"Mute silences the parking chime");
            Tap("Park chimes");Check(!model.ParkingChimesMuted,"Chime can be restored");
            PathThrough("Simulation strip","Sim Signals","Sim Parking course");Check(model.ParkingOffsetCourse,"Load the offset course while stopped");
            Tap("Sim Parking course");Check(!model.ParkingOffsetCourse,"Return to the lined bay");
            Tap("Sim Close");
            ActivateAtCentre("Dock · Play or pause");Check(model.Flag("playing")&&model.ParkingActive,"Playback can start without leaving the camera");
            yield return new WaitForEndOfFrame();
            string priorVolume=model.Get("volume");
            ActivateAtCentre("Dock · Mute media");
            Check(model.Get("volume")=="0%" && model.ParkingActive && !model.ParkingChimesMuted,
                "Dock mute silences media without opening a page or muting proximity chimes");
            ActivateAtCentre("Dock · Mute media");
            Check(model.Get("volume")==priorVolume && model.ParkingActive,"Unmute restores the selected media level in Reverse");
            yield return new WaitForEndOfFrame();
            string recording = model.Get("song");
            ActivateAtCentre("Dock · ›");Check(model.Get("song")!=recording&&model.ParkingActive,"Dock skips without leaving Reverse");
            yield return new WaitForEndOfFrame();
            ActivateAtCentre("Dock · Play or pause");Check(!model.Flag("playing"),"Pause from Reverse");
            yield return new WaitForEndOfFrame();
            PathThrough("Open parking controls","Park steering left","Park steering right");
            Check(model.ParkingSteering==1,"Steering follows the selected direction");
            Pedal(true,"Parking creep");
            for (int frame=0;frame<22;frame++) yield return null;
            Check(model.ParkingSpeed>0 && model.ParkingPosition.y<0 && model.ParkingHeading<0,"Hold to move steers the reverse simulation");
            Check(!player.Cabin.Root.Q<Button>("Select Park").enabledInHierarchy && !model.CanPark,"Park locks while moving");
            model.Press("Park offset cones");
            Check(!model.ParkingOffsetCourse,"The model rejects a course change while rolling");
            var heldButton = player.Cabin.Root.Q<Button>("Parking creep");
            ActivateAtCentre("Parking view Left");
            ActivateAtCentre("Park chimes");
            ActivateAtCentre("Park steering centre");
            Check(model.ThrottleHeld && model.ParkingSteering==0 && model.ParkingChimesMuted &&
                ReferenceEquals(heldButton,player.Cabin.Root.Q<Button>("Parking creep")),
                "Camera, chime and steering changes preserve the held pedal");
            ActivateAtCentre("Parking view Rear");
            ActivateAtCentre("Park chimes");
            model.Press("Select Park");Check(model.ParkingActive,"The simulation also rejects Park while rolling");
            Pedal(true,"Parking brake");
            for(int frame=0;frame<24;frame++) yield return null;
            Check(model.ParkingSpeed==0,"Brake overrides reverse creep");
            Pedal(false,"Parking creep");Pedal(false,"Parking brake");
            PathThrough("Park steering centre","Sim Signals","Sim Parking reset","Sim Close");
            Check(model.ParkingPosition==Vector2.zero && model.ParkingHeading==0,"Reset restores the opening pose");
            model.SetPedals(true,false); model.StepDrive(.025);
            Check(!model.CanPark && !model.ParkingStopped && model.ParkingMotionStatus=="Creeping · <1 km/h",
                "A still-moving sub-km/h car cannot show Stationary or select Park");
            model.SetPedals(false,true); model.StepDrive(.2); model.SetPedals(false,false); model.Press("Park reset");
            model.SetPedals(true,false);
            for(int step=0;step<125;step++) model.StepDrive(.02);
            player.Cabin.Refresh();player.Instruments.Refresh();
            Check(float.IsPositiveInfinity(model.ParkingClearance(ParkingSide.Rear)) &&
                Mathf.Abs(model.ClosestParkingObstacle()-.64f)<.01f &&
                model.NearestParkingDirections==(ParkingDirections.Left|ParkingDirections.Right),
                "Lined bay detects both flanks at 0.64 m with no rear return");
            Check(player.Cabin.Root.Q<Label>("Parking clearance Rear").text=="No detection" &&
                player.Cabin.Root.Q<Label>("Parking proximity").text.Contains("Both sides") &&
                player.Instruments.Root.Q<Label>("Driver context value").text=="0.6 m" &&
                player.Instruments.Root.Q<Label>("Driver context detail").text=="Both sides",
                "Both displays report the same lateral hazard that triggers the chime");
            Check(DriverShows("Driver parking sectors")&&!DriverShows("Driver outside weather")&&
                !DriverShows("Driver now playing")&&!DriverShows("Driver track pedals"),
                "Reverse gives the spare cluster slot to the four parking sectors");
            yield return new WaitForEndOfFrame();Shot(0,"Parking sides driver");Shot(1,"Parking sides cabin");
            model.Press("Park sensor Left"); player.Cabin.Refresh();player.Instruments.Refresh();
            Check(float.IsNaN(model.ParkingClearance(ParkingSide.Left)) && model.NearestParkingDirections==ParkingDirections.Right &&
                player.Cabin.Root.Q<Label>("Parking clearance Left").text=="Unavailable" && model.ParkingCameraFresh,
                "Losing the left sensor preserves right-side distance and the live camera");
            model.Press("Park sensor Left");
            for(int step=0;step<700&&!model.ParkingBlocked;step++) model.StepDrive(.02);
            Check(model.ParkingBlocked && model.ParkingSpeed==0 && model.ParkingClearance(ParkingSide.Rear)<.42f,
                "Rear sensors show the close obstacle and the exercise stops at the vehicle footprint");
            player.Cabin.Refresh();player.Instruments.Refresh();
            yield return new WaitForEndOfFrame();Shot(1,"46 Close obstacle");
            model.SetPedals(false,false);
            PathThrough("Simulation strip","Sim Signals","Sim Parking camera","Sim Close");Check(!model.Flag("cameraOK"),"Loss of camera feed");
            Check(!player.Cabin.Root.Q<Button>("Parking view Front").enabledInHierarchy &&
                model.ParkingClearance(ParkingSide.Rear)<.42f,"Camera loss disables the views and preserves independent sensor readings");
            yield return new WaitForEndOfFrame();Shot(1,"47 Camera unavailable");
            PathThrough("Simulation strip","Sim Signals","Sim Parking camera","Sim Close");Check(model.Flag("cameraOK"),"Rear feed recovers");
            PathThrough("Open parking controls","Sim Signals","Sim Parking freeze","Sim Close");
            Check(model.CameraFramesHeld && model.ParkingCameraFresh, "Holding delivery initially retains the last fresh frame");
            model.StepDrive(.6);player.Cabin.Refresh();
            Check(model.ParkingCameraStale && player.Cabin.Root.Q<VisualElement>("Parking live image").style.display.value==DisplayStyle.None &&
                player.Cabin.Root.Q<Label>("Parking surround source").text=="SENSOR COVERAGE" &&
                !float.IsNaN(model.ParkingClearance(ParkingSide.Rear)) && model.CanPark, "Expired frames disappear while independent sensors and Park remain available");
            yield return new WaitForEndOfFrame();Shot(1,"Parking stale camera");
            PathThrough("Open parking controls","Sim Signals","Sim Parking freeze","Sim Close");
            Check(model.ParkingCameraFresh && !model.CameraFramesHeld, "Receiving a fresh camera frame restores the selected view");
            model.Set("core","false");model.StepDrive(.05);player.Cabin.Refresh();player.Instruments.Refresh();
            Check(!model.ParkingSensorsAvailable && float.IsNaN(model.ClosestParkingObstacle()) &&
                player.Cabin.Root.Q<Label>("Parking clearance Left").text=="Unavailable" &&
                player.Instruments.Root.Q<Label>("Driver context value").text=="Unavailable" &&
                DriverShows("Driver warning")&&!DriverShows("Driver parking sectors"),
                "Unavailable sensor data cannot produce a valid distance, chime or no-detection message");
            model.Set("core","true");
            Check(!model.ParkingCameraFresh,"Restoring a link alone cannot reuse the preceding frame");
            model.StepDrive(.04);player.Cabin.Refresh();player.Instruments.Refresh();
            Check(model.ParkingCameraFresh,"The first post-recovery sample restores the view");
            model.Operate("Oil pressure low");player.Instruments.Refresh();
            Check(DriverShows("Driver warning")&&!DriverShows("Driver parking sectors")&&
                player.Instruments.Root.Q<Label>("Driver context title").text=="PARKING ASSIST"&&model.IsTelltaleLit("oil"),
                "A critical oil warning takes the right slot while parking distance and the oil telltale stay available");
            model.Operate("Restore oil signals");player.Instruments.Refresh();
            Check(DriverShows("Driver parking sectors")&&!DriverShows("Driver warning"),"Healthy sensors reclaim the slot in Reverse");
            Tap("Select Park");Check(model.Flag("park")&&model.Scene=="home","Selecting Park exits reverse");
            Check(!DriverShows("Driver parking sectors")&&DriverShows("Driver outside weather"),"Park restores the normal Road cluster");
            PathThrough("Dock · Open climate","Simulation strip","Sim Parking","Sim Close","Select Park");
            Check(model.VerifiedPark && model.Scene=="climate" && model.Get("seatHeat")=="High",
                "Ending the parking maneuver restores the interrupted Climate task and its settings");
            PathThrough("Simulation strip","Sim Drive","Sim Gearbox");
            Check(!model.Operate("Shift down") && !player.Cabin.Root.Q<Button>("Sim Shift down").enabledInHierarchy,
                "First gear rejects a downshift in the model and the touchscreen");
            Tap("Sim Shift up");
            Check(model.Get("gear")=="2" && !model.Operate("Shift up") &&
                !player.Cabin.Root.Q<Button>("Sim Shift up").enabledInHierarchy,
                "A second-gear start is available; higher ratios require road speed");
            model.SetPedals(true,false);
            for (int step=0;step<11000;step++)
            {
                model.StepDrive(.02);
                if (model.Get("rpm")!="8,000") continue;
                if (model.Get("gear")=="8") break;
                player.Cabin.Refresh();
                Tap("Sim Shift up");
            }
            player.Instruments.Refresh();player.Cabin.Refresh();
            Check(model.Get("gear")=="8" && model.Get("rpm")=="8,000" &&
                player.Instruments.Root.Q<Label>("Driver engine status").text=="RPM LIMIT" &&
                !model.CanShiftDown && !model.Operate("Shift down") && !model.Operate("Shift up") &&
                !player.Cabin.Root.Q<Button>("Sim Shift up").enabledInHierarchy,
                "At the limiter in eighth the cluster shows the limit and rejects an over-rev downshift");
            model.SetPedals(false,true);
            for (int step=0;step<600 && !model.CanPark;step++) model.StepDrive(.02);
            model.SetPedals(false,false);player.Cabin.Refresh();
            PathThrough("Sim Drive","Sim Close");
            Tap("Home");
            PathThrough("Engine control","Stop engine");
            Check(!model.Flag("engine")&&model.Get("seatHeat")=="High","Shutting down retains selected cabin state");
        }
    }
}
