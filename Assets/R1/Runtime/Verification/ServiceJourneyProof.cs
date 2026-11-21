using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerable ServiceFrame(string title)
        {
            yield return new WaitForSecondsRealtime(.22f);
            yield return new WaitForEndOfFrame();
            Shot(1,title);
        }

        IEnumerator ServiceJourney()
        {
            var model=player.State;
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
            Check(model.Scene=="home"&&model.Flag("park")&&!model.Flag("phone"),"Service walkthrough starts fresh in Park");

            PathThrough("Open apps","Phone","Manage devices","Pair new device","R1 demo phone");
            Check(model.Scene=="pairCode","Comparing the codes precedes pairing");
            foreach(var frame in ServiceFrame("30 Compare phone codes"))yield return frame;
            ActivateAtCentre("Different code");
            Check(model.Scene=="pairFail"&&!model.Flag("paired"),"Mismatched codes keep the device unpaired");
            PathThrough("Try again","R1 demo phone","Codes match");
            Check(model.Scene=="phone"&&model.Flag("phone"),"Successful pairing returns to Phone");
            foreach(var frame in ServiceFrame("31 Connected phone"))yield return frame;
            PathThrough("Dock · Play or pause","Call circuit desk");
            Check(model.Scene=="call"&&model.Flag("wasPlaying")&&!model.Flag("playing"),"Hands-free call pauses the selected media");
            foreach(var frame in ServiceFrame("32 Hands-free call"))yield return frame;
            Tap("Home");
            Check(model.Scene=="home"&&model.Flag("callActive"),"Returning Home keeps the call active");
            Tap("Home current call");
            Check(model.Scene=="call"&&model.Flag("callActive"),"The Home call control returns to the active call");
            yield return new WaitForSecondsRealtime(.22f);
            yield return new WaitForEndOfFrame();
            ActivateAtCentre("End call");
            Check(!model.Flag("callActive")&&model.Flag("playing"),"Hanging up resumes interrupted music");

            PathThrough("Settings","Display & units","Brightness target 40%","Temperature °F");
            var dim=player.Cabin.Root.Q<VisualElement>("Companion brightness preview");
            Check(model.Get("bright")=="40%"&&dim!=null&&dim.style.backgroundColor.value.a>.2f,
                "Selecting brightness dims the rendered companion content");
            Check(player.Instruments.Root.Q<VisualElement>("Companion brightness preview")==null,
                "Instrument telltales retain full contrast");
            PathThrough("Brightness target 100%","Route distance Miles");
            Check(player.Cabin.Root.Q<VisualElement>("Companion brightness preview").style.backgroundColor.value.a==0,
                "Full brightness restores the app surface");
            foreach(var frame in ServiceFrame("33 Display and units"))yield return frame;
            PathThrough("Settings","Sound","Bass +","Treble −","Balance +");
            Check(model.Get("bass")=="1"&&model.Get("treble")=="-1"&&model.Get("balance")=="Right","Tone and balance controls");
            foreach(var frame in ServiceFrame("34 Cabin equalizer"))yield return frame;

            PathThrough("Open driver profile","Home start Journey");
            Check(model.HomeStartupPage=="Journey"&&model.Get("homeStartup")=="Journey","Owner can choose a startup Home page");
            foreach(var frame in ServiceFrame("34b Driver profile"))yield return frame;
            Tap("Use guest");
            Check(model.HomeStartupPage=="Overview"&&model.Get("homeStartup")=="Journey","Guest Home keeps its neutral default without replacing the owner selection");
            PathThrough("Return to Robert","Home start Overview");
            Check(model.HomeStartupPage=="Overview"&&model.Get("homeStartup")=="Overview","Owner can restore Overview at startup");

            PathThrough("Home","Engine control");
            float deadline=Time.realtimeSinceStartup+6;
            while(model.Starting && Time.realtimeSinceStartup<deadline)yield return null;
            Check(model.Flag("engine"),"Engine available for live status");
            PathThrough("Open apps","Vehicle","Fuel level","Pin to driver");
            Check(model.Scene=="vehicle"&&model.Get("pinMetric")=="Fuel level"&&model.PinnedReading==model.Get("fuel"),"Vehicle pin updates the cluster");
            foreach(var frame in ServiceFrame("35 Vehicle telemetry"))yield return frame;
            PathThrough("Simulation strip","Sim Signals","Sim Oil temp 132°C","Sim Signals","Sim Oil pressure low","Sim Close","Warnings");
            Check(model.Scene=="alerts"&&model.Flag("redFault")&&model.Flag("caution"),"Two independently active warning conditions");
            foreach(var frame in ServiceFrame("36 Warning priority"))yield return frame;
            PathThrough("Warning lamp guide","Lamps Powertrain","Inspect Oil pressure");
            Check(model.Scene=="lamps" && player.Cabin.Root.Query<Label>().ToList().Exists(label=>label.text=="Illuminated"),
                "Directory describes the actual illuminated telltale");
            foreach(var frame in ServiceFrame("37 Indicator details"))yield return frame;
            PathThrough("Simulation strip","Sim Signals","Sim Restore oil signals","Sim Close","Home");
            Check(!model.Flag("redFault")&&!model.Flag("caution"),"Live signal recovery");

            PathThrough("Plan route","Start route","Settings","System information","Demo controls","Road scenario","Drive · 60 km/h",
                "Settings","System information","Demo controls","Road scenario","Reach destination",
                "Settings","System information","Demo controls","Road scenario","Park vehicle","Open apps","Trip summary");
            Check(model.Scene=="tripReport"&&model.LastFinishedStop!=null&&model.Flag("park"),"Completed route available in trip history");
            foreach(var frame in ServiceFrame("38 Completed journey"))yield return frame;
            PathThrough("Open apps","Assistance","Activate hazards");
            Check(model.Flag("hazard")&&model.Flag("left")&&model.Flag("right"),"Roadside flashers reach both instruments");
            foreach(var frame in ServiceFrame("39 Roadside visibility"))yield return frame;
            PathThrough("Turn hazards off","Home","Engine control","Stop engine");
            Check(model.Scene=="home"&&model.Flag("park")&&!model.Flag("hazard")&&!model.Flag("engine")&&
                model.Flag("phone")&&model.Get("pinMetric")=="Fuel level"&&model.Get("tempUnit")=="°F",
                "Ending the drive preserves device, display and vehicle selections");
        }
    }
}
