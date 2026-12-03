using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        const int FilmFps=30, FilmFrames=960;
        const int WarmupStartFrame=372, ThermalRate=60;
        const int ChooseModeFrame=588, TrackFrame=630, ArmFrame=695;
        const int DriveFrame=739, AccelerateFrame=766, LiftFrame=900;

        static string FilmTime(int frame)
        {
            return TimeSpan.FromMilliseconds(Math.Round(frame*1000d/FilmFps))
                .ToString(@"hh\:mm\:ss\,fff",CultureInfo.InvariantCulture);
        }

        static int FilmTemperature(CockpitState state,string key) =>
            int.Parse(state.Get(key).Replace("°C",""),CultureInfo.InvariantCulture);

        static void FilmTelemetry(StreamWriter csv,int frame,string cue,double vehicleTime,double step,CockpitState state)
        {
            int.TryParse(state.Get("rpm"),NumberStyles.Number,CultureInfo.InvariantCulture,out int rpm);
            string mode=state.Flag("trackMode")?"Track":"Road";
            string engine=state.Flag("engine")?"1":"0";
            string starting=state.Starting?"1":"0";
            string ready=state.PerformanceThermallyReady?"1":"0";
            csv.WriteLine(FormattableString.Invariant(
                $"{frame},{frame/(double)FilmFps:F6},{vehicleTime:F6},{step:F6},{state.CurrentTrip.ElapsedSeconds:F6},{engine},{starting},{state.IgnitionProgress:F5},{rpm},{state.EngineSpeedRpm:F2},{state.EngineLoad:F5},{state.AppliedThrottle:F5},{state.AppliedBrake:F5},{state.ExactSpeedKph:F3},{state.Get("gear")},{FilmTemperature(state,"oilTemp")},{FilmTemperature(state,"coolant")},{ready},{mode},{state.RunMetres:F4},{state.Get("session")},{state.TrackElapsedSeconds:F6},{state.Scene},{cue}"));
        }

        IEnumerator PairedCockpitFilm()
        {
            const int panelWidth=1280, frameHeight=480, bezel=8;
            const float dt=1f/FilmFps;
            var state=player.State;
            var driver=player.Instruments;
            var cabin=player.Cabin;
            var light=driver.Illumination;
            string path=Path.Combine(directory,"cockpit-film-30fps");
            Directory.CreateDirectory(path);
            player.enabled=false;
            state.Reset();state.Ready();
            Check(state.ApplyPresenterInput("Position at APEX") && state.AtSelectedCircuit &&
                state.Operate("Stage cold start") && state.OilWarming,
                "The photographed cold-soaked car starts in the selected circuit paddock");
            int coldOil=FilmTemperature(state,"oilTemp");
            state.PrepareWelcome(false);
            var small=new RenderTexture(panelWidth,frameHeight,0,RenderTextureFormat.ARGB32);
            var pair=new RenderTexture(2*panelWidth+bezel,frameHeight,0,RenderTextureFormat.ARGB32);
            var reader=new Texture2D(pair.width,pair.height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            small.Create();pair.Create();RenderTexture.active=pair;GL.Clear(false,true,new Color32(8,11,12,255));
            RenderTexture.active=previous;
            int crank=-1,catchFrame=-1,ready=-1,crossing=-1;
            int warmedOil=0,warmedCoolant=0;
            double vehicleSeconds=0,compressedSeconds=0,engineAtStart=0,engineAtReady=0;
            string liftGear=null;
            Button starter=null;
            bool restoreMute=false;
            try
            {
                using var csv=new StreamWriter(Path.Combine(path,"cockpit-cues.csv"),false,new UTF8Encoding(false));
                using var soundtrack=new CockpitFilmSoundtrack(path,FilmFps,FilmFrames);
                csv.WriteLine("frame,film_seconds,vehicle_seconds,vehicle_dt,engine_elapsed_s,engine_on,starting,ignition_progress,reported_rpm,drivetrain_rpm,engine_load,throttle,brake,speed_kph,gear,oil_c,coolant_c,oil_ready,drive_mode,run_metres,session,track_seconds,scene,cue");
                for(int frame=0;frame<FilmFrames;frame++)
                {
                    string cue="";
                    void Mark(string name) => cue=cue.Length==0?name:cue+"+"+name;
                    if(frame==0)Mark("cold_soak");
                    if(frame==12){state.ToggleWelcome();Mark("wake");}
                    if(frame==216)
                    {
                        Check(state.WelcomeState==WelcomeTransport.Finished,"The opening has reached the held paired greeting");
                        state.LeaveWelcome();Mark("enter");
                        if(!state.DriveSoundEnabled)restoreMute=state.ApplyPresenterInput("Simulated engine sound");
                    }
                    if(frame==236)
                    {
                        starter=Find("Engine control");
                        Pointer(starter,EventType.MouseDown,starter.worldBound.center);
                        Mark("hold_starter");
                    }
                    if(frame==263 && starter?.panel!=null)Pointer(starter,EventType.MouseUp,starter.worldBound.center);
                    if(frame==WarmupStartFrame)
                    {
                        Check(state.VerifiedPark && state.Flag("engine") && state.OilWarming && state.CurrentTrip.Distance==0,
                            "Time compression starts only after a genuine cold start, at rest");
                        engineAtStart=state.CurrentTrip.ElapsedSeconds;Mark("warmup_60x");
                    }
                    if(frame==ChooseModeFrame)
                    {
                        Check(ready>=0 && state.PerformanceThermallyReady,"The thermal model reaches its working band before the driver selects Track");
                        Tap("Drive modes");Mark("choose_mode");
                    }
                    if(frame==TrackFrame){Tap("Apply Track");Mark("apply_track");}
                    if(frame==ArmFrame)
                    {
                        Tap("Arm timing");Check(state.Get("session")=="Armed","The driver arms the actual rolling line");
                        Mark("arm_rolling");
                    }
                    if(frame==DriveFrame){Check(state.Operate("Drive"),"The simulator accepts Drive in the paddock");Mark("drive");}
                    if(frame==AccelerateFrame){state.SetPedalDemand(1,0);Mark("accelerator");}
                    if(frame==LiftFrame){liftGear=state.Get("gear");state.SetPedalDemand(0,0);Mark("lift");}

                    bool compress=frame>=WarmupStartFrame && ready<0;
                    double vehicleStep=compress?(double)ThermalRate/FilmFps:1d/FilmFps;
                    if(compress)
                    {
                        Check(state.VerifiedPark && state.InstrumentFeedAvailable && state.Flag("engine") && !state.LiveDrive,
                            "Only a healthy parked engine can contribute accelerated thermal time");
                        compressedSeconds+=vehicleStep;
                    }
                    if(state.Scene=="startup")state.AdvanceWelcome(dt);
                    state.StepDrive(vehicleStep);state.Advance(vehicleStep);state.Refresh();
                    vehicleSeconds+=vehicleStep;
                    driver.Refresh();cabin.Refresh();light.Advance(state,dt);driver.Animate(dt);cabin.Animate(dt);
                    if(crank<0 && state.Starting){crank=frame;Mark("starter");}
                    if(catchFrame<0 && state.Flag("engine")){catchFrame=frame;Mark("engine_catch");}
                    if(ready<0 && state.PerformanceThermallyReady)
                    {
                        ready=frame;engineAtReady=state.CurrentTrip.ElapsedSeconds;
                        warmedOil=FilmTemperature(state,"oilTemp");warmedCoolant=FilmTemperature(state,"coolant");
                        Mark("oil_ready");
                    }
                    if(crossing<0 && state.Get("session")=="Timing")
                    {
                        crossing=frame;Mark("measured_crossing");
                        Check(frame>AccelerateFrame && state.RunMetres>=CockpitState.StartLineMetres && state.RehearsalCrossings==0,
                            "The timed lap begins on the measured physical line");
                    }
                    yield return new WaitForEndOfFrame();
                    if(liftGear!=null)
                        Check(state.Get("transmission")=="Automatic" && state.Get("gear")==liftGear &&
                            driver.Root.Q<Label>("Cluster selected gear")?.text==liftGear,
                            "Track retains the selected gear on lift, at frame "+frame);
                    FilmTelemetry(csv,frame,cue,vehicleSeconds,vehicleStep,state);
                    soundtrack.WriteFrame(state);
                    for(int display=0;display<2;display++)
                    {
                        Graphics.Blit(displayTargets[display],small);
                        Graphics.CopyTexture(small,0,0,0,0,panelWidth,frameHeight,pair,0,0,display*(panelWidth+bezel),0);
                    }
                    RenderTexture.active=pair;
                    reader.ReadPixels(new Rect(0,0,pair.width,pair.height),0,0,false);
                    reader.Apply(false,false);RenderTexture.active=previous;
                    if(frame==ready)
                    {
                        var oil=cabin.Root.Q<Label>("Home thermal oil");
                        var coolant=cabin.Root.Q<Label>("Home thermal coolant");
                        Check(oil!=null && coolant!=null && OnGlass(oil) && OnGlass(coolant) &&
                            oil.text.Contains(state.Get("oilTemp")) && coolant.text.Contains(state.Get("coolant")),
                            "The exact frame that reaches working oil temperature retains both live Home readings");
                        var ink=oil.worldBound;
                        int bright=0;
                        for(int y=(int)(ink.yMin*frameHeight/720);y<(int)(ink.yMax*frameHeight/720);y+=2)
                            for(int x=(int)(ink.xMin*panelWidth/1920);x<(int)(ink.xMax*panelWidth/1920);x+=2)
                                if(GlassPixel(reader,panelWidth+bezel+x,y).maxColorComponent>.44f)bright++;
                        Check(bright>20,"The actual oil label remains lit through the cold-to-ready handoff");
                    }
                    if(frame is 1 or 72 or 288 or 485 or 648 or 880)
                    {
                        for(int display=0;display<2;display++)
                        {
                            float peak=0;
                            for(int y=9;y<frameHeight;y+=16)for(int x=11;x<panelWidth;x+=19)
                                peak=Mathf.Max(peak,reader.GetPixel(x+display*(panelWidth+bezel),y).maxColorComponent);
                            Check(peak>.38f,"Both native panels appear in film frame "+frame);
                        }
                        Check(reader.GetPixel(panelWidth+bezel/2,frameHeight/2).maxColorComponent<.16f,
                            "The filmed physical panels retain their separator");
                    }
                    File.WriteAllBytes(Path.Combine(path,"Cockpit-"+frame.ToString("0000")+".jpg"),reader.EncodeToJPG(92));
                }
                Check(crank>236 && catchFrame>crank && catchFrame<WarmupStartFrame && ready>WarmupStartFrame && ready<ChooseModeFrame &&
                    warmedOil>=70 && warmedCoolant>warmedOil && warmedOil>coldOil && compressedSeconds>240 &&
                    Math.Abs(engineAtReady-engineAtStart-compressedSeconds)<.015,
                    "The native clock accounts for each second of the labelled parked warm-up");
                Check(crossing>AccelerateFrame && state.AtSelectedCircuit && state.Get("session")=="Timing" &&
                    state.TrackElapsedSeconds>0 && state.RunMetres>=CockpitState.StartLineMetres && state.RehearsalCrossings==0,
                    "The final shot records a measured circuit departure");
                int speed=int.Parse(state.Get("speed"),CultureInfo.InvariantCulture);
                bool forward=int.TryParse(state.Get("gear"),out int gear) && gear>=2;
                var dial=driver.Root.Q("Driver classic speed dial");
                Check(dial!=null && state.LiveDrive && state.InstrumentFeedAvailable && state.Flag("engine") && state.Flag("trackMode") &&
                    !state.ThrottleHeld && speed>100 && forward && driver.Root.Q<Label>("Cluster road speed")?.text==state.Get("speed") &&
                    File.Exists(Path.Combine(path,"Cockpit-0959.jpg")),"Final frame carries the real rolling speed, selector and timer");
                var finalFrame=Read(displayTargets[0]);
                float recordedPointer=NeedleColour(finalFrame,dial.worldBound,speed,true);
                Destroy(finalFrame);
                Check(recordedPointer>.13f,"The recorded speedometer points at its final digital reading");

                // This is a filmmaker's subtitle outside either car display. The publisher burns it only in this interval.
                string caption="Parked warm-up  ·  60× simulation time";
                File.WriteAllText(Path.Combine(path,"cockpit-captions.srt"),
                    "1\n"+FilmTime(WarmupStartFrame)+" --> "+FilmTime(ready+1)+"\n"+caption+"\n",new UTF8Encoding(false));
                Debug.Log(FormattableString.Invariant(
                    $"APEX COCKPIT FILM CUES · 30 fps; wake 12, enter 216, hold 236, starter {crank}, catch {catchFrame}, parked 60x {WarmupStartFrame}–{ready}, oil-ready {ready} at {engineAtReady:F2}s motor time ({warmedOil} C oil, {warmedCoolant} C coolant), modes {ChooseModeFrame}, Track {TrackFrame}, rolling arm {ArmFrame}, Drive {DriveFrame}, accelerator {AccelerateFrame}, measured line {crossing}, lift {LiftFrame}, final frame 959 at {speed} km/h in gear {gear}"));
            }
            finally
            {
                if(restoreMute)state.ApplyPresenterInput("Simulated engine sound");
                RenderTexture.active=previous;small.Release();pair.Release();Destroy(small);Destroy(pair);Destroy(reader);
                player.enabled=true;
            }
            Debug.Log("APEX PAIRED COCKPIT FILM VERIFIED · 960 frames at 30 fps, 2568×480");
        }
    }
}
