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

        void VerifyRestrictedControlsAndSignalRecovery()
        {
            var model = player.State;
            model.Present(CockpitState.PresentationStep.Reset);
            model.Operate("Start");
            Check(model.IsTelltaleLit("abs") && model.IsTelltaleLit("airbag") && model.IsTelltaleLit("battery") &&
                model.IsTelltaleLit("oil") && model.IsTelltaleLit("mil") &&
                model.IsTelltaleLit("passenger") == model.Flag("passenger") &&
                model.IsTelltaleLit("door") == model.Flag("door") && model.IsTelltaleLit("lowFuel") == model.Flag("lowFuel"),
                "Ignition proves five warning lamps while occupant, door and fuel retain their actual state");
            model.Advance(.61); model.Advance(1.2);
            player.Cabin.Refresh();
            PathThrough("Navigation","Search places");
            Check(player.Cabin.Root.Q("Destination query") != null, "Search is available in verified Park");
            model.Set("core","false"); model.Refresh(); player.Cabin.Refresh();
            Check(player.Cabin.Root.Q("Destination query") == null && !model.SelectDestination(GroundsStop.Places[1]),
                "Losing instrument data dismisses the keyboard and rejects destination edits");
            model.Set("core","true"); model.Refresh(); player.Cabin.Refresh();
            Check(player.Cabin.Root.Q("Destination query") == null, "Restoring Park does not reopen a dismissed editor");

            PathThrough("Home","Engine control");
            Check(model.Scene == "stop" && model.Operate("Drive"), "Start in the parked shutdown confirmation");
            model.Press("Stop engine");
            Check(model.Scene == "home" && model.Flag("engine") && !model.VerifiedPark, "Selecting Drive at zero revokes shutdown immediately");
            Check(model.Operate("Park") && model.Operate("Command test") && model.IsTelltaleLit("oil") && !model.Flag("oil"),
                "A lamp check illuminates the display without creating an oil fault");
            model.Operate("Left"); model.Operate("Reverse");
            Check(!model.Flag("lampTest") && !model.IsTelltaleLit("oil") && model.IsTelltaleLit("left"),
                "Reverse clears test illumination and retains a live indicator received during the test");
            model.Press("Select Park"); player.Cabin.Refresh();

            PathThrough("Navigation","Start route","Follow");
            model.Operate("Drive"); model.SetPedals(true,false);
            for (int i=0;i<100;i++) { model.StepDrive(.02); model.Advance(.02); }
            double fix = model.MapMetres, trip = model.TripMetres;
            var fixTime = model.LastValidFixUtc;
            model.Operate("GPS unavailable"); player.Cabin.Refresh();
            Tap("Navigation");
            Check(fixTime.HasValue, "The simulator supplied a timestamped position before losing GPS");
            var localFix = fixTime.Value.ToLocalTime();
            model.Set("clockMode","12 hour"); player.Cabin.Refresh();
            Check(player.Cabin.Root.Q<Label>("Last GPS fix").text.EndsWith(localFix.ToString("h:mm tt",System.Globalization.CultureInfo.InvariantCulture)),
                "The paused map shows the original fix in the driver's 12-hour clock");
            model.Set("clockMode","24 hour"); player.Cabin.Refresh();
            Check(player.Cabin.Root.Q<Label>("Last GPS fix").text.EndsWith(localFix.ToString("HH:mm",System.Globalization.CultureInfo.InvariantCulture)),
                "Changing to a 24-hour clock reformats the same fix");
            PathThrough("End route","Keep route","End route","End route");
            model.Advance(.1);
            model.Press("Start route");
            Check(fix > 0 && model.MapMetres == fix && model.LastValidFixUtc == fixTime && model.Flag("gpsLost") && !model.Flag("nav") && !model.Flag("guide"),
                "Cancelling guidance preserves the last GPS fix, including its timestamp");
            model.Operate("Restore GPS");
            Check(model.Scene == "nav" && !model.Flag("guide") && model.Get("nextTurn") == "Plan on companion" && model.TripMetres >= trip,
                "Only receiver recovery restores the map; an ended route stays ended and trip distance survives");
            model.SetPedals(false,true);
            for (int i=0;i<200;i++) { model.StepDrive(.02); model.Advance(.02); }
            Check(model.Operate("Park"), "Park the car after its measured drive");
            double completed = model.TripMetres;
            Tap("Home");
            model.Press("Home trip summary");
            Check(model.Scene == "tripReport", "The verified-Park Home shortcut opens the measured trip");
            model.Press("Cockpit back");
            Check(model.Scene == "home", "Back from the parked Home trip shortcut returns directly Home");
            player.Cabin.Refresh();
            PathThrough("Engine control","Stop engine");
            Check(model.PreviousDriveMetres == completed && model.TripMetres == completed, "Shutdown preserves the completed drive");
            model.Operate("Start");
            Check(model.TripMetres == completed, "Cranking does not reset the trip");
            model.Advance(.61);
            Check(model.TripMetres == 0 && model.PreviousDriveMetres == completed, "New ignition begins a fresh trip and retains the previous drive");
        }

        void VerifyStagedRouteDistance()
        {
            var model = player.State;
            model.Present(CockpitState.PresentationStep.Reset);
            void RoadFixture(string action)
            {
                model.Press("Demo"); model.Press("Road scenario"); model.Press(action);
            }
            model.SelectDestination(GroundsStop.Places[1]);
            model.Press("Navigation"); model.Press("Start route");
            RoadFixture("Drive · 60 km/h"); RoadFixture("Drive · 60 km/h");
            Check(model.RouteMetres == 600 && model.TripMetres == 600, "A repeated drive sample stages its 600 metres once");
            model.Advance(6);
            RoadFixture("Drive · 60 km/h");
            Check(model.RouteMetres == 700 && model.TripMetres == 700, "A later sample cannot rewind the route or bill its distance twice");
            model.Operate("GPS unavailable");
            var fix = model.LastValidFixUtc;
            RoadFixture("Drive · 60 km/h");
            Check(!model.PositionAvailable && model.RouteMetres == 700 && model.TripMetres == 700 && model.LastValidFixUtc == fix,
                "A sample cannot fast-forward a route or refresh its missing GPS fix");
            model.Advance(6);
            Check(model.RouteMetres==700 && model.MapMetres==700 && model.TripMetres==800 && model.LastValidFixUtc==fix,
                "A moving car retains its published fix while the receiver is unavailable");
            model.Operate("Restore GPS");
            Check(model.MapMetres==800 && model.RouteMetres==800 && model.Get("nextTurn")=="Arrive in 100 m",
                "Reacquisition publishes the new position and immediate guidance without restaging the car");
            RoadFixture("Reach destination"); model.Advance(6);
            Check(model.Flag("arrived") && model.CanPark && model.TripMetres == 900 && model.Get("tripDistance") == "0.9 km",
                "The Ridge sample accounts for the full 0.9 km and stops adding distance at arrival");
            model.Operate("Park"); model.SelectDestination(GroundsStop.Places[1]);
            model.Press("Navigation");model.Press("Start route");
            Check(!model.Flag("guide") && model.ForwardRouteIssue=="Already at this destination",
                "Choosing the present position never restages the vehicle at the beginning of the survey");
            model.SelectDestination(GroundsStop.Places[0]);model.Press("Start route");
            Check(model.MapMetres==900 && model.RouteProgress==0 && model.Get("dRoute")=="1.5 km" && model.Get("nextTurn")=="Left in 800 m",
                "Onward guidance begins at Ridge Overlook with a new progress scale");
            model.Operate("Drive");
            model.Operate("Approach");
            double staged = model.TripMetres;
            Check(staged == model.RouteMetres && model.RouteMetres > 1700 && model.Operate("Approach") &&
                model.TripMetres == staged, "A repeated live approach counts only the skipped distance");
            for (int tick=0; tick<3000 && !model.Flag("arrived"); tick++) { model.StepDrive(.02); model.Advance(.02); }
            Check(model.Flag("arrived") && System.Math.Abs(model.TripMetres-2400) < .01 && model.Get("odo") == "12,482 km",
                "Ridge followed by its 1.5 km onward leg totals 2.4 km and advances the odometer once");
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
            PathThrough("Call circuit desk","Navigation");
            yield return new WaitForEndOfFrame();
            ActivateAtCentre("Dock · End call");
            Check(model.Scene=="nav" && !model.Flag("callActive") && model.Flag("playing"),
                "The dock ends a call in one touch while leaving the map and media intent in place");

            PathThrough("Settings","Display & units","Brightness target 40%","Temperature °F");
            var dim=player.Cabin.Root.Q<VisualElement>("Companion brightness preview");
            Check(model.Get("bright")=="40%"&&dim!=null&&dim.style.backgroundColor.value.a>.2f,
                "Selecting brightness dims the rendered companion content");
            Check(dim.style.top.value.value==69 && dim.style.height.value.value==539,
                "The dimming layer reaches both edges of the app surface");
            Check(player.Instruments.Root.Q<VisualElement>("Companion brightness preview")==null,
                "Instrument telltales retain full contrast");
            PathThrough("Brightness target 100%","Route distance Miles");
            Check(player.Cabin.Root.Q<VisualElement>("Companion brightness preview").style.backgroundColor.value.a==0,
                "Full brightness restores the app surface");
            foreach(var frame in ServiceFrame("33 Display and units"))yield return frame;
            PathThrough("Navigation","Start route");
            var scale = player.Cabin.Root.Q<Label>("Map distance scale");
            Check(model.Get("nextTurn") == "Right in 0.6 mi" && scale != null && scale.text.EndsWith(" ft") &&
                model.NavigationDistance(30) == "100 ft", "Miles use miles and feet for guidance and the map scale");
            PathThrough("End route","End route");
            PathThrough("Settings","Sound","Bass +","Treble −","Balance +");
            Check(model.Get("bass")=="1"&&model.Get("treble")=="-1"&&model.Get("balance")=="Right","Tone and balance controls");
            foreach(var frame in ServiceFrame("34 Cabin equalizer"))yield return frame;

            PathThrough("Open driver profile","Home start Journey");
            Check(model.HomeStartupPage=="Journey"&&model.Get("homeStartup")=="Journey","Owner can choose a startup Home page");
            foreach(var frame in ServiceFrame("34b Driver profile"))yield return frame;
            Tap("Use guest");
            Check(model.HomeStartupPage=="Overview"&&model.Get("homeStartup")=="Overview","Guest Home uses its own neutral default");
            Tap("Return to Robert");
            Check(model.HomeStartupPage=="Journey" && model.Get("homeStartup")=="Journey","Returning to Robert restores the owner's chosen startup page");
            Tap("Home start Overview");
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
            VerifyRestrictedControlsAndSignalRecovery();
            VerifyStagedRouteDistance();
            foreach(var frame in LiveWarningList())yield return frame;
        }
    }
}
