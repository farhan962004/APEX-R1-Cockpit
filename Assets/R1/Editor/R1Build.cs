using System;
using System.IO;
using Apex.R1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class R1Build
{
    public const string CockpitScene = "Assets/R1/Scenes/Cockpit.unity";

    [MenuItem("APEX R1/Open cockpit scene")]
    public static void Prepare()
    {
        const string file=CockpitScene;
        if (!File.Exists(file)) throw new FileNotFoundException("The versioned cockpit scene is missing.",file);
        if (EditorSceneManager.GetActiveScene().path==file)return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(file);
    }
    [MenuItem("APEX R1/Verify simulation")]
    public static void Verify()
    {
        var layout=JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text);
        Apex.R1.Editor.InstallationDimensions.VerifyGeometry();
        Debug.Log(DriveDynamicsProof.Verify(layout));
        Debug.Log(TrackPerformanceProof.Verify(layout));
        Debug.Log(TripReadingsProof.Verify(layout));
        MusicQueueProof.Verify(layout);
        var model=new CockpitState(layout);
        void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        void Tap(params string[] keys){foreach(var key in keys)model.Press(key);}
        model.Ready();Tap("Engine control");Check(model.Starting&&!model.Flag("engine"),"Cranking before idle");model.Advance(.7);Tap("Plan route","Start route");Check(model.Flag("engine")&&model.Flag("guide")&&model.Flag("driverNav"),"Ignition and automatic driver handoff");
        Tap("Home","Dock · Open climate","Warmer","Auto","Dock · Toggle front max defrost");Check(model.Get("fan")=="5"&&model.Get("vent")=="Windshield","Front defrost override");
        Tap("Dock · Toggle front max defrost");Check(model.Get("fan")=="2"&&model.Get("automatic")=="Auto"&&model.Get("cabin")=="22","Front defrost restore");
        Tap("Demo","Road scenario","Drive · 60 km/h");model.Advance(6);Check(Math.Abs(model.RouteMetres-700)<0.001&&model.Get("nextTurn")=="Right in 200 m","Route physics");
        Tap("Navigation", "Follow", "End route", "Keep route");
        Check(model.Scene == "follow" && model.Flag("guide") && model.Flag("driverNav"), "Keeping guidance restores follow view");
        Tap("End route", "End route");
        Check(model.Scene == "nav" && !model.Flag("guide") && model.Get("driverView") == "Drive" &&
              model.Get("nextTurn") == "Plan on companion" && model.RouteMetres == 0, "Ending guidance clears the route and restores the cluster");
        Tap("Demo","Signals & lamps","Hazards","High beam","Demo","Inject a fault","Oil pressure low","Dock · Open climate");Check(model.Flag("left")&&model.Flag("right")&&model.Flag("high")&&model.Flag("redFault"),"Independent warning lamps");
        model.Reset();model.Ready();Tap("Demo","Track timing","Load track setup","Arm timing","Cross start line");model.Advance(93.5);Tap("Cross lap line","Finish session","Finish session");Check(model.Get("best")=="—"&&model.Get("laps")=="0","Operator crossings stay outside measured lap history");
        model.Reset();model.Ready();Tap("Demo","Vehicle inputs","Start driving simulator");
        Check(model.LiveDrive&&model.Get("rpm")=="900"&&model.Get("gear")=="1","Stationary manual fixture");
        model.SetPedals(true,false);for(int i=0;i<160;i++)model.StepDrive(.025);
        Check(model.Get("rpm")=="8,000"&&int.Parse(model.Get("speed"))==64,"Live first-gear limiter and speed");
        Tap("Shift up");for(int i=0;i<14;i++)model.StepDrive(.025);
        Check(model.Get("gear")=="2"&&int.Parse(model.Get("rpm").Replace(",",""))<CockpitState.RedlineRpm,"Upshift drops RPM");
        model.SetPedals(false,true);for(int i=0;i<85;i++)model.StepDrive(.025);
        Check(model.Get("speed")=="0"&&!model.Flag("moving"),"Full braking");
        Tap("Change gearbox");model.SetPedals(true,false);for(int i=0;i<350;i++)model.StepDrive(.025);
        Check(int.Parse(model.Get("gear"))>=3,"Automatic upshifts");
        Tap("Demo","Inject a fault","Core data lost");model.StepDrive(.1);Check(!model.LiveDrive&&model.Get("speed")=="—","Lost samples cut drive simulation");
        model.Present(CockpitState.PresentationStep.Reset);
        Check(!model.Present(CockpitState.PresentationStep.Drive),"Presenter requires ignition and guidance");
        Tap("Engine control");model.Advance(.7);Check(model.Get("rpm")=="2,800","Ignition flare");
        model.Advance(1.2);Check(model.Get("rpm")=="900","Settled idle");
        Check(model.SelectDestination(GroundsStop.Places[1]),"Parked destination selection");
        Tap("Plan route","Start route");
        Check(model.Flag("driverNav") && model.Get("routeDistance")=="0.9 km","Selected route on both screens");
        Check(model.Present(CockpitState.PresentationStep.Drive)&&model.Get("speed")=="0","Drive starts from rest");
        void Roll(float seconds){for(int i=0;i<(int)(seconds*50);i++){model.StepDrive(.02);model.Advance(.02);}}
        Roll(10); Check(model.Get("speed")=="60" && model.Get("transmission")=="Automatic","Cruise holds 60");
        Check(!model.Operate("Park"),"Park interlock while moving");
        Tap("Dock · Open climate");model.Operate("Oil temp 132°C");model.Operate("Oil pressure low");
        Check(model.Scene=="climate"&&model.Flag("redFault")&&model.Get("banner").Contains("Stop safely"),"Operator keeps Climate visible under overlapping warnings");
        model.Operate("Restore oil signals");
        Check(model.Present(CockpitState.PresentationStep.Arrive),"Shorten to final approach");
        Roll(50);Check(model.Flag("arrived")&&model.CanPark&&model.Get("speed")=="0","Stop before arrival");
        Check(model.Present(CockpitState.PresentationStep.Park)&&model.Scene=="home"&&model.Flag("park"),"Park after braking");
        Tap("Engine control","Stop engine");Check(!model.Flag("engine"),"Shutdown in Park");
        model.Reset();model.Ready();Tap("Demo","Track timing","Load track setup","Arm timing");
        Check(model.Operate("Drive"),"Engage Drive with timer armed");model.SetPedals(true,false);
        for(int i=0;i<4000 && model.RunMetres<1855;i++){model.StepDrive(.02);model.Advance(.02);}
        Check(model.Get("session")=="Timing" && model.Get("laps")=="1" && model.Get("best")!="—","Lap measured between successive simulated line crossings");
        Debug.Log("APEX R1 VERIFIED · native routes, HVAC, warning priority, track timing, throttle, brake, redline, manual/automatic shifts and lost data.");
    }
    [MenuItem("APEX R1/Build Windows demonstration")]
    public static void BuildDesktop()
    {
        Verify();
        PlayerSettings.productName="APEX R1 Cockpit";
        PlayerSettings.companyName="APEX R1 University Team";
        PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{CockpitScene},locationPathName="Builds/Windows/APEX R1.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new InvalidOperationException("Windows demonstration build failed");
        const string notices="Builds/Windows/Licences";
        Directory.CreateDirectory(notices);
        foreach(string source in Directory.GetFiles("Licences", "*.txt"))
            File.Copy(source, Path.Combine(notices,Path.GetFileName(source)),true);
        File.WriteAllLines("Builds/Windows/Open in-car preview.cmd", new[]
        {
            "@echo off",
            "start \"\" \"%~dp0APEX R1.exe\" -r1-window -r1-interior -screen-fullscreen 0 -screen-width 1280 -screen-height 720"
        });
        File.WriteAllLines("Builds/Windows/Open side-by-side preview.cmd", new[]
        {
            "@echo off",
            "start \"\" \"%~dp0APEX R1.exe\" -r1-window -r1-side-by-side -screen-fullscreen 0"
        });
        File.WriteAllLines("Builds/Windows/Open laptop preview.cmd", new[]
        {
            "@echo off",
            "start \"\" /max \"%~dp0APEX R1.exe\" -r1-window -r1-stacked -screen-fullscreen 0"
        });
        Debug.Log("APEX R1 WINDOWS BUILD VERIFIED");
    }
}
