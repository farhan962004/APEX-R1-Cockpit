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
            Tap("Camera signal");Check(!model.Flag("cameraOK"),"Loss of camera feed");
            yield return new WaitForEndOfFrame();Shot(1,"46 Camera unavailable");
            Tap("Camera signal");Check(model.Flag("cameraOK"),"Rear feed recovers");
            Tap("Select Park");Check(model.Flag("park")&&model.Scene=="home","Selecting Park exits reverse");
            PathThrough("Engine control","Stop engine");
            Check(!model.Flag("engine")&&model.Get("seatHeat")=="High","Shutting down retains selected cabin state");
        }
    }
}
