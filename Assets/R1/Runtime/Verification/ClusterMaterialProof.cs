using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        // UI panels have a top-left origin, unlike a RenderTexture readback.
        static Color GlassPixel(Texture2D frame,int x,int y) => frame.GetPixel(x,frame.height-1-y);

        Color[] GlassPatch(int display,RectInt area)
        {
            var frame=Read(displayTargets[display]);
            var colours=frame.GetPixels(area.x,frame.height-area.yMax,area.width,area.height);
            Destroy(frame);
            return colours;
        }

        static Color BrightestRed(Color[] pixels)
        {
            var peak=Color.black;
            foreach(var colour in pixels)if(colour.r>peak.r)peak=colour;
            return peak;
        }

        // Sample the enamel inside the pointer, clear of the outer arc, markings and text.
        static float NeedleColour(Texture2D frame,Rect dial,float kph,bool track)
        {
            float angle=(153f+234f*Mathf.Clamp01(kph/320f))*Mathf.Deg2Rad;
            var point=dial.center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*dial.width*.435f;
            float best=0;
            int x=Mathf.RoundToInt(point.x),y=Mathf.RoundToInt(point.y);
            for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++)
            {
                Color c=GlassPixel(frame,x+dx,y+dy);
                best=Mathf.Max(best,track?c.r-c.g:c.g-c.b);
            }
            return best;
        }

        IEnumerator ClusterMaterialJourney()
        {
            // Freeze the live clock and render exact production timestamps on the two native 1920×720 targets.
            player.enabled=false;
            var m=player.State;var driver=player.Instruments;var cabin=player.Cabin;var light=driver.Illumination;
            Check(ReferenceEquals(light,cabin.Illumination),"Both physical displays share the same illumination clock");
            void Sample(float seconds=0)
            {
                m.Refresh();driver.Refresh();cabin.Refresh();
                light.Advance(m,seconds);driver.Animate(seconds);cabin.Animate(seconds);
            }
            string LabelOn(StudioSurface surface,string name)=>surface.Root.Q<Label>(name)?.text;
            bool Visible(StudioSurface surface,string name)=>surface.Root.Q(name) is VisualElement item && OnGlass(item);
            void Pair(string name){Shot(0,name+" - driver");Shot(1,name+" - companion");}
            void CheckReadings()
            {
                var group=driver.Root.Q("Driver primary instruments");
                var speed=driver.Root.Q<Label>("Cluster road speed");
                var gear=driver.Root.Q<Label>("Cluster selected gear");
                Check(group!=null && speed!=null && gear!=null && group.Contains(speed) && group.Contains(gear) &&
                    OnGlass(speed) && OnGlass(gear) && speed.text==(m.InstrumentFeedAvailable?m.Get("speed"):"—") &&
                    gear.text==(m.InstrumentFeedAvailable?m.Get("gear"):"—"),
                    "The fixed primary instruments show the reported speed and gear in "+m.Scene);
            }
            Rect DialBounds()
            {
                var dial=driver.Root.Q("Driver classic speed dial");
                var primary=driver.Root.Q("Driver primary instruments");
                Check(dial!=null && primary!=null && primary.Contains(dial) && OnGlass(dial),
                    "The native circular speedometer belongs to the primary instruments");
                Rect bounds=dial.worldBound;
                Check(bounds.width>285 && Mathf.Abs(bounds.width-bounds.height)<1 &&
                    bounds.yMin>driver.Root.Q("APEX chequered rev ribbon").worldBound.yMax &&
                    bounds.Contains(driver.Root.Q("Cluster road speed").worldBound.center) &&
                    bounds.xMax<driver.Root.Q("Cluster selected gear").worldBound.center.x,
                    "The circular gauge surrounds the live speed and leaves the rev flag and gear clear");
                return bounds;
            }
            void DriveStep(float seconds)
            {
                m.StepDrive(seconds);m.Advance(seconds);Sample(seconds);
            }
            void SetMode(bool track)
            {
                Tap("Drive modes");Tap(track?"Apply Track":"Apply Road");
                Check(m.Flag("trackMode")==track,"Vehicle accepted the requested drive mode in Park");
            }

            m.Reset();m.Ready();m.PrepareWelcome(false);
            Sample();yield return null;yield return new WaitForEndOfFrame();
            CheckReadings();
            Rect openingDial=DialBounds();
            var parkedSpeed=m.Get("speed");var parkedGear=m.Get("gear");
            Check(Visible(driver,"Opening driver plate") && Visible(driver,"Opening driver badge") &&
                Visible(cabin,"Opening companion badge") && Visible(cabin,"APEX R1 garage photograph") &&
                !Visible(driver,"Opening driver greeting") && cabin.Root.Q("Opening timeline")==null && cabin.Root.Q<Button>("Skip")==null,
                "The parked opening holds the APEX badge on both physical displays");
            var plate=driver.Root.Q("Opening driver plate");
            var primary=driver.Root.Q("Driver primary instruments");
            var badge=driver.Root.Q<Image>("Opening driver badge");
            Check(plate.parent==primary.parent && plate.parent.IndexOf(plate)<plate.parent.IndexOf(primary) &&
                badge?.image!=null && cabin.Root.Q<Image>("Opening companion badge")?.image==badge.image,
                "The normal instruments sit above the opening and both panels use the same real badge");
            Check(!m.Flag("engine") && light.EngineBreath==0 && driver.Root.Q("Opening road speed")==null &&
                driver.Root.Q("Opening selected gear")==null && Visible(driver,"Cluster transmission status") &&
                LabelOn(driver,"Cluster transmission status")=="ENGINE OFF",
                "The starting plate retains the real instruments and identifies the stopped engine beneath P");
            for(var element=cabin.Root.Q("Companion opening artwork");element!=null;element=element.parent)
                Check(element.resolvedStyle.opacity>=.99f,"The companion film is fully opaque over the prior app");
            Pair("01 Opening ready");
            m.ToggleWelcome();m.AdvanceWelcome(1.55f);Sample();
            yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver optical pass") && Visible(cabin,"Opening companion optical pass"),
                "The same timeline carries the single optical pass across both badges");
            CheckReadings();Pair("02 Opening signature");
            m.ToggleWelcome();m.SeekWelcome(5.28f);Sample();
            yield return new WaitForEndOfFrame();
            Check(m.WelcomeState==WelcomeTransport.Paused && Visible(driver,"Opening driver greeting") &&
                LabelOn(driver,"Opening driver greeting")=="Welcome, "+m.Get("account")+"." &&
                LabelOn(cabin,"Companion opening profile")==m.Get("account")+".","Both parked displays use the active profile on seek");
            Pair("03 Opening driver welcome");CheckReadings();
            m.SeekWelcome(5.96f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver plate") && DialBounds()==openingDial &&
                parkedSpeed==m.Get("speed") && parkedGear==m.Get("gear"),
                "The original speed, gear and circular gauge stay in position through handover");
            CheckReadings();Shot(0,"03b Instruments reveal");
            m.SeekWelcome(CockpitState.WelcomeLength);Sample();yield return new WaitForEndOfFrame();
            Check(m.WelcomeState==WelcomeTransport.Finished && !Visible(driver,"Opening driver plate") && DialBounds()==openingDial &&
                LabelOn(driver,"Cluster selected gear")=="P" && Visible(driver,"Cluster transmission status") &&
                LabelOn(driver,"Cluster transmission status")=="PARK" && Visible(cabin,"Companion opening profile") &&
                LabelOn(cabin,"Companion opening profile")==m.Get("account")+".",
                "Holding the final frame keeps the profile on the companion and restores PARK beneath P on the driver display");
            m.SeekWelcome(1.55f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver badge") && !Visible(driver,"Opening driver greeting") &&
                Visible(cabin,"Companion opening signature") && !Visible(cabin,"Companion opening profile"),
                "Seeking back restores the badge and the companion signature");
            string fullMotion=m.Get("motion");
            m.Set("motion","Reduced");Sample();yield return new WaitForEndOfFrame();
            Check(!Visible(driver,"Opening driver optical pass") && !Visible(cabin,"Opening companion optical pass"),"Reduced motion leaves both badges still");
            m.SeekWelcome(CockpitState.WelcomeLength);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(cabin,"Companion opening profile") && LabelOn(cabin,"Companion opening profile")==m.Get("account")+"." &&
                !Visible(driver,"Opening driver plate"),"The reduced-motion held frame retains the same profile and live instruments");
            m.SeekWelcome(1.55f);Sample();
            CheckReadings();m.Set("motion",fullMotion);
            m.Set("brake","true");Sample();
            yield return new WaitForEndOfFrame();
            Check(!m.CanShowWelcome && !Visible(driver,"Opening driver plate") && Visible(driver,"Driver warning") &&
                Visible(driver,"Cluster telltale brake") && LabelOn(driver,"Cluster warning headline")=="Brake system warning",
                "A real brake fault immediately owns the driver display and blocks the opening");
            CheckReadings();Check(m.Get("speed")==parkedSpeed && m.Get("gear")==parkedGear && DialBounds()==openingDial,
                "Pre-emption keeps the original gear, speed and calibrated gauge");
            m.LeaveWelcome();m.Set("brake","false");m.AuditPage("home");Sample();

            Check(m.Operate("Stage cold start") && m.Operate("Start"),"Cold-soaked parked fixture accepts ignition");
            Sample();m.Advance(.38);Sample(.38f);
            yield return new WaitForEndOfFrame();
            Check(m.Starting && light.StarterLight>.35f && light.EngineBreath==0 &&
                Visible(driver,"Cluster telltale oil") && !Visible(driver,"Driver warning"),
                "Ignition lifts the glass edges while the actual bulb check stays distinct from a fault");
            CheckReadings();Pair("04 Ignition proof");
            m.Advance(.33);Sample(.04f);m.Advance(.70);Sample(.7f);
            Check(m.Flag("engine") && m.OilWarming && light.StarterLight==0,"The warm-up advisory outlives the single ignition pulse");
            Check(m.CanShowWelcome,"An engine running in verified Park permits an opening replay");
            m.PrepareWelcome(true);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver plate") && LabelOn(driver,"Cluster selected gear")=="P" &&
                Visible(driver,"Cluster transmission status") && LabelOn(driver,"Cluster transmission status")=="ENGINE RUNNING",
                "Replaying the parked opening reads the running ignition state");
            m.LeaveWelcome();Sample();
            m.AuditPage("view");m.Press("Powertrain");Sample();
            yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Driver powertrain temperatures") && LabelOn(driver,"Driver measured oil")==m.Get("oilTemp") &&
                LabelOn(driver,"Driver measured coolant")==m.Get("coolant"),"Powertrain uses the real cold oil and coolant samples");
            Shot(0,"05 Powertrain warming");
            m.AuditPage("home");Sample();yield return null;

            var carbon=driver.Root.Q<Image>("Driver forged carbon");
            Check(carbon!=null && carbon.image!=null && OnGlass(carbon),"A real texture supplies the exposed carbon");
            var exposedCarbon=new RectInt(28,278,247,22);
            const int samplesPerCycle=72;
            const float breathStep=ClusterIllumination.BreathSeconds/samplesPerCycle;
            // Anchor to an actual trough, independently of which point the starter catch handed off at.
            for(int i=0;i<=samplesPerCycle && light.EngineBreath>.003f;i++)Sample(breathStep);
            Check(light.EngineBreath<.005f && m.VerifiedPark && m.Flag("engine"),"The running engine reaches its idle trough in Park");
            yield return new WaitForEndOfFrame();
            var lowTint=carbon.tintColor;var darkCarbon=GlassPatch(0,exposedCarbon);
            Pair("04a Idle trough");
            for(int i=0;i<samplesPerCycle/2;i++)Sample(breathStep);
            yield return new WaitForEndOfFrame();
            var litCarbon=GlassPatch(0,exposedCarbon);
            int glints=0;
            for(int i=0;i<litCarbon.Length;i++)
                if(Mathf.Max(litCarbon[i].g-darkCarbon[i].g,litCarbon[i].b-darkCarbon[i].b)>.008f)glints++;
            Check(light.EngineBreath>.985f && carbon.tintColor.g>lowTint.g+.1f && glints>25,
                "The native carbon visibly changes across the idle half-cycle ("+glints+" matching pixels)");
            Pair("04b Idle crest");CheckReadings();
            for(int i=0;i<samplesPerCycle/2;i++)Sample(breathStep);
            Check(light.EngineBreath<.005f && Mathf.Abs(lowTint.g-carbon.tintColor.g)<.012f,
                "A full idle cycle returns the same material to its original exposure");

            var driverTrim=new RectInt(545,82,12,5);
            var cabinTrim=new RectInt(495,65,11,5);
            SetMode(true);Sample(.42f);yield return new WaitForEndOfFrame();
            Check(light.ModeLight>.95f && light.Mix>.93f && light.Mix<1,"The warm Track reveal reaches one crest already carrying its new orange palette");
            var driverPeak=BrightestRed(GlassPatch(0,driverTrim));var cabinPeak=BrightestRed(GlassPatch(1,cabinTrim));
            CheckReadings();Pair("06 Track crest");
            Sample(.8f);yield return new WaitForEndOfFrame();
            var driverRest=BrightestRed(GlassPatch(0,driverTrim));var cabinRest=BrightestRed(GlassPatch(1,cabinTrim));
            Check(light.ModeLight==0 && light.Mix==1 && driverPeak.r>driverRest.r+.12f && cabinPeak.r>cabinRest.r+.12f &&
                driverPeak.r>driverPeak.g+.07f && cabinPeak.r>cabinPeak.g+.07f &&
                driverPeak.g>driverPeak.b+.05f && cabinPeak.g>cabinPeak.b+.05f,
                "The real driver header and companion fascia both turn orange on the same frame and return to their steady finish");
            Pair("07 Track settled");
            SetMode(false);Sample(.42f);yield return new WaitForEndOfFrame();
            Check(light.ModeLight>.95f && light.Mix>0 && light.Mix<1,"Road returns through the same single breath");
            var roadDriver=BrightestRed(GlassPatch(0,driverTrim));var roadCabin=BrightestRed(GlassPatch(1,cabinTrim));
            Check(roadDriver.g>roadDriver.r+.02f && roadCabin.g>roadCabin.r+.02f,
                "Both native panel highlights return to the green Road enamel");
            Pair("08 Road return");Sample(1.1f);yield return new WaitForEndOfFrame();
            var restDial=DialBounds();
            var parkedImage=Read(displayTargets[0]);
            Check(NeedleColour(parkedImage,restDial,0,false)>.20f,"The real parked needle meets the zero graduation");
            Check(m.Operate("Drive"),"The presenter selects automatic Drive");
            m.SetPedalDemand(.40,0);
            for(int i=0;i<60 && m.ExactSpeedKph<12;i++)DriveStep(.04f);
            m.SetPedalDemand(0,0);
            Check(m.ExactSpeedKph>=10 && m.Operate("Hold"),"The drivetrain can hold the low-speed sample");
            float movingCrest=0;
            for(int i=0;i<samplesPerCycle;i++)
            {
                DriveStep(breathStep);
                movingCrest=Mathf.Max(movingCrest,light.EngineBreath);
            }
            Check(movingCrest is >.18f and <.24f && m.ExactSpeedKph is >3 and <30,
                "At low road speed the full lighting cycle is subdued to the driving amplitude");
            m.SetPedalDemand(1,0);
            for(int i=0;i<230 && m.ExactSpeedKph<110;i++)DriveStep(.025f);
            m.SetPedalDemand(0,0);
            // Let the actual needle catch the last reported sample to check absolute calibration.
            Sample(.4f);yield return new WaitForEndOfFrame();
            int reported=int.Parse(m.Get("speed"),System.Globalization.CultureInfo.InvariantCulture);
            Check(reported>=100 && int.TryParse(m.Get("gear"),out int forward) && forward>=2 && DialBounds()==restDial,
                "The car accelerates and changes gear on the calibrated dial");
            var movingImage=Read(displayTargets[0]);
            float atSpeed=NeedleColour(movingImage,restDial,reported,false);
            Check(atSpeed>.2f && atSpeed>NeedleColour(parkedImage,restDial,reported,false)+.13f &&
                NeedleColour(movingImage,restDial,0,false)<.12f,
                "The recorded needle leaves zero and matches "+reported+" km/h (enamel "+atSpeed+")");
            Destroy(parkedImage);Destroy(movingImage);
            CheckReadings();Pair("08b Classic speed in Drive");
            m.SetPedalDemand(1,0);
            for(int i=0;i<1600 && m.ExactSpeedKph<200;i++)m.StepDrive(.025);
            m.SetPedalDemand(0,0);
            Sample(.5f);yield return new WaitForEndOfFrame();
            Check(m.ExactSpeedKph>=200 && m.ExactSpeedKph<202 && DialBounds()==restDial,
                "A wide three-digit speed uses the same dial and scale");
            CheckReadings();Shot(0,"08d Three digit clearance");

            m.SetPedalDemand(0,1);
            for(int i=0;i<300 && !m.CanPark;i++)DriveStep(.025f);
            m.SetPedalDemand(0,0);
            Check(m.Operate("Park") && m.Operate("Reverse"),"A real stop allows Park then Reverse");
            Sample(ClusterIllumination.BreathSeconds*.5f);yield return new WaitForEndOfFrame();
            Check(light.EngineBreath==0 && Visible(driver,"Driver parking sectors") && m.Get("gear")=="R",
                "Reverse lights no decorative pulse and retains the parking sectors and selector");
            CheckReadings();Shot(0,"08c Reverse priorities - driver");
            Check(m.Operate("Park"),"Park exits the rear camera at rest");
            m.AuditPage("home");Sample();yield return null;
            m.Set("motion","Reduced");SetMode(true);Sample(.01f);
            Sample(ClusterIllumination.BreathSeconds*.5f);
            Check(light.ModeLight==0 && light.Mix==1 && light.StarterLight==0 && light.EngineBreath==0 &&
                driver.Root.Q<Image>("Driver forged carbon")?.image!=null,"Reduced motion applies Track immediately and retains the static surface finish");
            SetMode(false);Sample(.01f);
            m.Set("motion",fullMotion);Sample(ClusterIllumination.BreathSeconds*.5f);
            Check(light.EngineBreath>.97f,"Leaving Reduced motion re-enables the healthy parked cycle");
            m.AuditPage("home");m.Press("Plan route");m.Press("Start route");Sample();
            yield return new WaitForEndOfFrame();
            Check(m.ShowRoadGuidance && LabelOn(driver,"Driver context value")==m.Get("nextTurn") && Visible(driver,"Driver route progress"),
                "Navigate hands off the same turn and route progress with the fixed instrumentation intact");
            Shot(0,"09 Navigate");CheckReadings();
            m.Operate("Oil pressure low");Sample();
            yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Driver warning") && Visible(driver,"Cluster telltale oil") && !Visible(driver,"Driver route progress") &&
                light.EngineBreath==0 && light.ModeLight==0,
                "The urgent powertrain warning displaces the optional right-hand module");
            Shot(0,"10 Priority warning");
            Check(m.ApplyPresenterInput("Core data lost"),"The presenter can disconnect the actual simulated feed");
            Sample();yield return new WaitForEndOfFrame();CheckReadings();
            Check(!m.InstrumentFeedAvailable && light.ModeLight==0 && light.EngineBreath==0,
                "Unavailable data cancels material motion and clears both readings");
            player.enabled=true;
            Debug.Log("APEX CLUSTER MATERIAL AND MOTION VERIFIED");
        }

        IEnumerator PairedCockpitFilm()
        {
            const int fps=24, frames=516, panelWidth=1280, frameHeight=480, bezel=8;
            const float dt=1f/fps;
            var m=player.State;
            var illumination=player.Instruments.Illumination;
            float idleLow=1,idleHigh=0;
            int troughFrame=-1,crestFrame=-1;
            string liftGear=null;
            string path=Path.Combine(directory,"cockpit-film-24fps");
            Directory.CreateDirectory(path);
            player.enabled=false;
            m.Reset();m.Ready();
            Check(m.ApplyPresenterInput("Position at APEX") && m.AtSelectedCircuit,
                "The filmed rehearsal starts parked in the APEX paddock, with a valid position fix");
            m.PrepareWelcome(false);
            var small=new RenderTexture(panelWidth,frameHeight,0,RenderTextureFormat.ARGB32);
            var pair=new RenderTexture(2*panelWidth+bezel,frameHeight,0,RenderTextureFormat.ARGB32);
            var reader=new Texture2D(pair.width,pair.height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            small.Create();pair.Create();RenderTexture.active=pair;GL.Clear(false,true,new Color32(8,11,12,255));
            RenderTexture.active=previous;
            try
            {
                for(int index=0;index<frames;index++)
                {
                    if(index==12)m.ToggleWelcome();
                    if(index==180)
                    {
                        Check(m.WelcomeState==WelcomeTransport.Finished,"The native opening reached its final frame");
                        m.LeaveWelcome();
                    }
                    if(index==192)Tap("Engine control");
                    if(index==340)Tap("Drive modes");
                    if(index==361)Tap("Apply Track");
                    if(index==383)
                    {
                        Tap("Arm timing");
                        Check(m.Get("session")=="Armed","The driver arms the rolling line at the selected circuit");
                    }
                    if(index==397)Check(m.Operate("Drive"),"The simulated transmission engages Drive after the mode transition");
                    if(index==405)m.SetPedalDemand(1,0);
                    if(index==505)
                    {
                        liftGear=m.Get("gear");
                        m.SetPedalDemand(0,0);
                    }
                    if(m.Scene=="startup")m.AdvanceWelcome(dt);
                    m.StepDrive(dt);m.Advance(dt);m.Refresh();
                    // A fixed readout clock makes successive captures comparable. Vehicle, mode and opening all run normally.
                    m.Set("time","10:18");
                    player.Instruments.Refresh();player.Cabin.Refresh();
                    illumination.Advance(m,dt);player.Instruments.Animate(dt);player.Cabin.Animate(dt);
                    yield return new WaitForEndOfFrame();

                    if(liftGear!=null)
                        Check(m.Get("transmission")=="Automatic" && m.Get("gear")==liftGear &&
                            player.Instruments.Root.Q<Label>("Cluster selected gear")?.text==liftGear,
                            "Track automatic retains gear "+liftGear+" through lift-off; frame "+index+" reported "+m.Get("gear"));
                    if(index>=220 && index<340)
                    {
                        Check(m.VerifiedPark && m.Flag("engine") && illumination.StarterLight==0,
                            "The idle material is recorded with the starter released");
                        if(illumination.EngineBreath<idleLow){idleLow=illumination.EngineBreath;troughFrame=index;}
                        if(illumination.EngineBreath>idleHigh){idleHigh=illumination.EngineBreath;crestFrame=index;}
                    }
                    if(index==370)
                        Check(m.Flag("trackMode") && illumination.ModeLight>.95f && illumination.HighlightMix>.97f,
                            "The film captures the orange crest before Drive is engaged");
                    for(int display=0;display<2;display++)
                    {
                        Graphics.Blit(displayTargets[display],small);
                        Graphics.CopyTexture(small,0,0,0,0,panelWidth,frameHeight,pair,0,0,display*(panelWidth+bezel),0);
                    }
                    RenderTexture.active=pair;
                    reader.ReadPixels(new Rect(0,0,pair.width,pair.height),0,0,false);
                    reader.Apply(false,false);RenderTexture.active=previous;
                    if(index is 1 or 48 or 370 or 504)
                    {
                        for(int display=0;display<2;display++)
                        {
                            float peak=0;
                            for(int y=9;y<frameHeight;y+=16)for(int x=11;x<panelWidth;x+=19)
                                peak=Mathf.Max(peak,reader.GetPixel(x+display*(panelWidth+bezel),y).maxColorComponent);
                            Check(peak>.48f,"Both native HMI surfaces appear in the film at frame "+index);
                        }
                        Check(reader.GetPixel(panelWidth+bezel/2,frameHeight/2).maxColorComponent<.16f,"The recorded native panels keep their physical separator");
                    }
                    File.WriteAllBytes(Path.Combine(path,"Cockpit-"+index.ToString("0000")+".jpg"),reader.EncodeToJPG(87));
                }
                var dial=player.Instruments.Root.Q("Driver classic speed dial");
                int speed=int.Parse(m.Get("speed"),System.Globalization.CultureInfo.InvariantCulture);
                bool forwardGear=int.TryParse(m.Get("gear"),out int gear) && gear>=2;
                Check(m.AtSelectedCircuit && m.Get("session")=="Timing" && m.TrackElapsedSeconds>0 &&
                    m.RunMetres>=CockpitState.StartLineMetres,
                    "The final Track shot follows a measured rolling start on the circuit");
                Check(dial!=null && m.LiveDrive && m.InstrumentFeedAvailable && m.Flag("engine") && m.Flag("trackMode") &&
                    illumination.ModeLight==0 && speed>100 && m.RunMetres>70 && !m.ThrottleHeld &&
                    forwardGear &&
                    player.Instruments.Root.Q<Label>("Cluster road speed")?.text==m.Get("speed") &&
                    player.Instruments.Root.Q<Label>("Cluster selected gear")?.text==m.Get("gear") &&
                    File.Exists(Path.Combine(path,"Cockpit-0515.jpg")),"The recording ends on a real rolling Track sample after accelerating and lifting off");
                var liveFrame=Read(displayTargets[0]);
                float recordedPointer=NeedleColour(liveFrame,dial.worldBound,speed,true);
                Destroy(liveFrame);
                Check(recordedPointer>.13f && idleHigh>.97f && idleLow<.035f,
                    "The film records the calibrated moving pointer and the full range of the parked finish");
                Debug.Log("APEX COCKPIT FILM CUES · badge 48, greet 136, engine 192, idle trough "+troughFrame+
                    ", idle crest "+crestFrame+", modes 340, apply Track 361, orange crest 370, arm rolling start 383, Drive 397, accelerator 405, lift 505, final "+
                    speed+" km/h in gear "+gear);
            }
            finally
            {
                RenderTexture.active=previous;
                small.Release();pair.Release();Destroy(small);Destroy(pair);Destroy(reader);
                player.enabled=true;
            }
            Debug.Log("APEX PAIRED COCKPIT FILM VERIFIED · 516 frames at 24 fps, 2568×480");
        }
    }
}
