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
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
            PathThrough("Open apps","Weather app","Open climate","Climate overview","Seat High","Rear glass");
            Check(model.Get("seatHeat")=="High" && model.Get("rear")=="On","Seat heat and rear glass are independent");
            PathThrough("Air settings","Fan level 4","Feet","Dock · Toggle front max defrost");
            Check(model.Flag("defrost") && model.Get("fan")=="5" && !player.Cabin.Root.Q<Button>("Feet").enabledInHierarchy,"MAX defrost owns airflow until released");
            Tap("Release max defrost");
            Check(!model.Flag("defrost") && model.Get("fan")=="4" && model.Get("vent")=="Feet","Defrost restores the driver's chosen setup");
            Tap("Cockpit back");
            Check(model.Scene=="climate" && player.Cabin.Root.Q<Button>("Seat High")!=null,"Back returns to primary Climate");
            Tap("Cockpit back");Check(model.Scene=="weather","Weather to climate has a return path");
            PathThrough("Home","Engine control");while(model.Starting)yield return null;
            Tap("Simulation strip");Tap("Sim Signals");
            yield return new WaitForEndOfFrame();Shot(1,"44 Touch test controls");
            Tap("Sim Reverse");Check(model.Scene=="reverse" && model.Get("gear")=="R","Reverse opens the rear view");
            Tap("Sim Close");yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();Shot(1,"45 Rear camera");
            Check(!player.Cabin.Root.Q<Button>("Navigation").enabledInHierarchy,"Rear view is retained while in Reverse");
            foreach (string view in new[]{"Front","Left","Right","Rear"})
            {
                Tap("Parking view "+view);
                Check(model.ParkingActive,"Camera selection keeps Reverse active");
            }
            Tap("Park chimes");Check(model.ParkingChimesMuted,"Mute silences the parking chime");
            Tap("Park chimes");Check(!model.ParkingChimesMuted,"Chime can be restored");
            Tap("Park offset cones");Check(model.ParkingOffsetCourse,"Load the offset course while stopped");
            Tap("Park lined bay");Check(!model.ParkingOffsetCourse,"Return to the lined bay");
            PathThrough("Park steering left","Park steering right");
            Check(model.ParkingSteering==1,"Steering follows the selected direction");
            Pedal(true,"Parking creep");
            for (int frame=0;frame<22;frame++) yield return null;
            Check(model.ParkingSpeed>0 && model.ParkingPosition.y<0 && model.ParkingHeading<0,"Hold to move steers the reverse simulation");
            Check(!player.Cabin.Root.Q<Button>("Select Park").enabledInHierarchy,"Park locks while the car moves");
            model.Press("Select Park");Check(model.ParkingActive,"The simulation also rejects Park while rolling");
            Pedal(true,"Parking brake");
            for(int frame=0;frame<24;frame++) yield return null;
            Check(model.ParkingSpeed==0,"Brake overrides reverse creep");
            Pedal(false,"Parking creep");Pedal(false,"Parking brake");
            PathThrough("Park steering centre","Park reset");
            Check(model.ParkingPosition==Vector2.zero && model.ParkingHeading==0,"Reset restores the opening pose");
            model.SetPedals(true,false);
            for(int step=0;step<700&&!model.ParkingBlocked;step++) model.StepDrive(.02);
            Check(model.ParkingBlocked && model.ParkingSpeed==0 && model.ParkingClearance(ParkingSide.Rear)<.42f,
                "Rear sensors show the close obstacle and the exercise stops at the vehicle footprint");
            yield return new WaitForEndOfFrame();Shot(1,"46 Close obstacle");
            model.SetPedals(false,false);
            Tap("Camera signal");Check(!model.Flag("cameraOK"),"Loss of camera feed");
            Check(!player.Cabin.Root.Q<Button>("Parking view Front").enabledInHierarchy &&
                model.ParkingClearance(ParkingSide.Rear)<.42f,"Camera loss disables the views and preserves independent sensor readings");
            yield return new WaitForEndOfFrame();Shot(1,"47 Camera unavailable");
            Tap("Camera signal");Check(model.Flag("cameraOK"),"Rear feed recovers");
            Tap("Select Park");Check(model.Flag("park")&&model.Scene=="home","Selecting Park exits reverse");
            PathThrough("Engine control","Stop engine");
            Check(!model.Flag("engine")&&model.Get("seatHeat")=="High","Shutting down retains selected cabin state");
        }
    }
}
