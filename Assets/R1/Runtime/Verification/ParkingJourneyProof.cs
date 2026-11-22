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
            Check(!player.Cabin.Root.Q<Button>("Fan +").enabledInHierarchy,"Fan plus disables at maximum");
            PathThrough("Fan −","Fan +","Fan −","Face","Glass","Feet");
            Check(model.Get("fan")=="4" && model.Get("vent")=="Feet","Fan steppers and all three outlets");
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
            Tap("Weather defrost");Check(model.Flag("defrost"),"Weather starts the same MAX override");
            Tap("Dock · Toggle front max defrost");Check(!model.Flag("defrost"),"Dock can release MAX started from Weather");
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
