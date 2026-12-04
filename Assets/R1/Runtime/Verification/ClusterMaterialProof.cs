using System.Collections;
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

        static int ChangedPixels(Color[] before,Color[] after,float threshold)
        {
            int count=0;
            for(int i=0;i<before.Length;i++)
            {
                Color a=before[i],b=after[i];
                if(Mathf.Max(Mathf.Abs(b.r-a.r),Mathf.Max(Mathf.Abs(b.g-a.g),Mathf.Abs(b.b-a.b)))>threshold)count++;
            }
            return count;
        }

        // Find the real luminous band relative to the matching, settled page. Ordinary chrome and static mode seats subtract out.
        static float EnamelPosition(Color[] moving,Color[] settled,RectInt region,bool orange)
        {
            double sum=0,weight=0;
            for(int i=0;i<moving.Length;i++)
            {
                Color c=moving[i],old=settled[i];
                bool enamel=orange ? c.r>c.g+.028f && c.g>c.b+.022f : c.g>c.r+.013f && c.g>c.b+.06f;
                float gain=Mathf.Max(c.r-old.r,c.g-old.g);
                if(!enamel || gain<.066f)continue;
                weight+=gain;sum+=(i%region.width)*gain;
            }
            Check(weight>3,"A measurable "+(orange?"amber":"citron")+" light band in "+region+"; native weight "+weight);
            return region.x+(float)(sum/weight);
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

            m.Reset();m.Ready();cabin.ResetPresentationView();Sample(.4f);yield return null;yield return new WaitForEndOfFrame();
            VisualElement Overview()=>cabin.Root.Q("Home content Overview");
            Check(m.Scene=="home" && Overview()?.Q<Button>("Plan route") is Button publicRoute && OnGlass(publicRoute) &&
                Overview().Q("Home paddock track")==null,"A public-road Overview offers normal route planning");
            Check(player.SetPresenterInput("Position at APEX"),"The presenter can place the parked R1 at its selected circuit");
            Sample(.36f);yield return new WaitForEndOfFrame();
            Check(m.AtSelectedCircuit && Overview()?.Q<Button>("Home paddock track") is Button circuitAction && OnGlass(circuitAction),
                "The already visible Overview replaces its destination tile when the car reaches the paddock");
            foreach(var tick in TapHomeControl("Home paddock track"))yield return tick;
            Sample(.32f);yield return new WaitForEndOfFrame();
            Check(m.Scene=="track" && !m.Flag("guide") && m.Get("session")=="Idle",
                "The paddock tile opens real circuit setup without beginning a route or a timed session");
            Tap("Cockpit back");Sample(.32f);yield return new WaitForEndOfFrame();
            Check(m.Scene=="home" && Overview()?.Q<Button>("Home paddock track")!=null &&
                player.SetPresenterInput("Position on public road"),"Back restores the paddock Overview before a new GPS sample");
            Sample(.36f);yield return new WaitForEndOfFrame();
            Check(!m.AtSelectedCircuit && Overview()?.Q<Button>("Plan route") is Button restoredRoute && OnGlass(restoredRoute) &&
                Overview().Q("Home paddock track")==null,"Returning to the public road restores the normal route tile");

            m.PrepareWelcome(false);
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
            var coreInk=new RectInt((int)openingDial.center.x-64,(int)openingDial.center.y-39,128,78);
            var stillSpeed=GlassPatch(0,coreInk);
            var rearLamp=new RectInt(1070,300,610,92);
            var garageAtRest=GlassPatch(1,rearLamp);
            Rect macroPhoto=cabin.Root.Q("Opening companion camera").worldBound;
            Pair("01 Opening ready");
            m.ToggleWelcome();m.AdvanceWelcome(.68f);Sample();
            yield return new WaitForEndOfFrame();
            var wakingLamp=GlassPatch(1,rearLamp);
            int reds=0;
            for(int i=0;i<wakingLamp.Length;i++)
                if(wakingLamp[i].r>garageAtRest[i].r+.07f && wakingLamp[i].r>wakingLamp[i].g+.1f)reds++;
            Check(Visible(cabin,"Opening companion lamp signature") && reds>65 &&
                ChangedPixels(stillSpeed,GlassPatch(0,coreInk),.075f)<110,
                "The photograph's red emitter wakes while the live driver speed stays clear ("+reds+" lit pixels)");
            var panelJoinDriver=new RectInt(1798,342,122,18);var panelJoinCabin=new RectInt(0,333,146,35);
            var darkJoinDriver=GlassPatch(0,panelJoinDriver);var darkJoinCabin=GlassPatch(1,panelJoinCabin);
            CheckReadings();Pair("02a Rear lamp wakes");
            m.SeekWelcome(1.45f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver horizon") && Visible(cabin,"Opening companion light relay") &&
                ChangedPixels(darkJoinDriver,GlassPatch(0,panelJoinDriver),.12f)>22 &&
                ChangedPixels(darkJoinCabin,GlassPatch(1,panelJoinCabin),.12f)>22,
                "The same travelling light is visible at the two facing edges of the real glass");
            CheckReadings();Pair("02 Opening signature");
            var wings=new RectInt(110,103,1560,179);
            var earlyWings=GlassPatch(0,wings);
            m.SeekWelcome(2.03f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver vane banks") && ChangedPixels(earlyWings,GlassPatch(0,wings),.046f)>70,
                "The two banks change the image outside the actual speed aperture");
            Pair("02b Vane banks");
            var ringZone=new RectInt((int)openingDial.xMin-35,(int)openingDial.yMin-32,(int)openingDial.width+70,(int)openingDial.height+60);
            var beforeRegistration=GlassPatch(0,ringZone);
            m.SeekWelcome(3.25f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver dial registration") && DialBounds()==openingDial &&
                ChangedPixels(beforeRegistration,GlassPatch(0,ringZone),.049f)>70 &&
                ChangedPixels(stillSpeed,GlassPatch(0,coreInk),.075f)<160,
                "The pieces register around the dial while the centre reading stays in place");
            CheckReadings();Pair("02c Dial registration");
            m.ToggleWelcome();m.SeekWelcome(5.28f);Sample();
            yield return new WaitForEndOfFrame();
            Check(m.WelcomeState==WelcomeTransport.Paused && Visible(driver,"Opening driver greeting") &&
                LabelOn(driver,"Opening driver greeting")=="Welcome, "+m.Get("account")+"." &&
                LabelOn(cabin,"Companion opening profile")==m.Get("account")+".","Both parked displays use the active profile on seek");
            Rect widePhoto=cabin.Root.Q("Opening companion camera").worldBound;
            Check(widePhoto.width<macroPhoto.width*.6f,"The macro light detail opens to the full R1 photograph");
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
                LabelOn(cabin,"Companion opening profile")==m.Get("account")+"." && cabin.Root.Q("Opening companion camera").worldBound==widePhoto,
                "Holding the final frame keeps the profile on the companion and restores PARK beneath P on the driver display");
            m.SeekWelcome(1.55f);Sample();yield return new WaitForEndOfFrame();
            Check(Visible(driver,"Opening driver badge") && !Visible(driver,"Opening driver greeting") &&
                Visible(cabin,"Companion opening signature") && !Visible(cabin,"Companion opening profile"),
                "Seeking back restores the badge and the companion signature");
            string fullMotion=m.Get("motion");
            m.Set("motion","Reduced");Sample();yield return new WaitForEndOfFrame();
            var reducedPlate=GlassPatch(0,wings);var reducedCabin=GlassPatch(1,rearLamp);
            m.SeekWelcome(2.04f);Sample();yield return new WaitForEndOfFrame();
            Check(ChangedPixels(reducedPlate,GlassPatch(0,wings),.035f)<20 &&
                ChangedPixels(reducedCabin,GlassPatch(1,rearLamp),.035f)<20,
                "Reduced motion holds the still garage and instrument plate across the moving sequence");
            Pair("03c Reduced opening");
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
            Shot(0,"03d Opening interrupted");
            m.LeaveWelcome();m.Set("brake","false");m.AuditPage("home");Sample();

            Check(m.Operate("Stage cold start"),"The parked starter begins from a measured cold soak");
            Sample(.42f);yield return new WaitForEndOfFrame();
            var driverShoe=new RectInt(86,273,532,25);
            var cabinShoe=new RectInt(172,586,603,20);
            var driverUnlit=GlassPatch(0,driverShoe);var cabinUnlit=GlassPatch(1,cabinShoe);
            Check(m.Operate("Start"),"The cold-soaked parked vehicle accepts ignition");
            Sample();m.Advance(.14);Sample(.14f);yield return new WaitForEndOfFrame();
            Check(m.Starting && light.CrankTravel>0 && light.CatchLight==0 && !light.WarmActive,
                "Starter travel begins before the motor catches");
            float driverFirst=EnamelPosition(GlassPatch(0,driverShoe),driverUnlit,driverShoe,false);
            float cabinFirst=EnamelPosition(GlassPatch(1,cabinShoe),cabinUnlit,cabinShoe,false);
            Pair("04c Starter travel");
            m.Advance(.24);Sample(.24f);
            yield return new WaitForEndOfFrame();
            Check(m.Starting && light.StarterLight>.35f && light.EngineBreath==0 &&
                Visible(driver,"Cluster telltale oil") && !Visible(driver,"Driver warning"),
                "Ignition lifts the glass edges while the actual bulb check stays distinct from a fault");
            Check(EnamelPosition(GlassPatch(0,driverShoe),driverUnlit,driverShoe,false)>driverFirst+80 &&
                EnamelPosition(GlassPatch(1,cabinShoe),cabinUnlit,cabinShoe,false)>cabinFirst+80,
                "During the real crank both inward blades move towards the instruments");
            CheckReadings();Pair("04 Ignition proof");
            m.Advance(.33);Sample(.04f);yield return new WaitForEndOfFrame();
            Check(!m.Starting && light.CatchLight>.7f && light.CrankTravel==0 && light.WarmActive && !light.ReadyIndication,
                "The real motor catch releases the starter and begins the cold thermal phase");
            Pair("04d Engine catch");
            m.Advance(.70);Sample(.7f);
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
            m.AuditPage("home");Sample(.33f);yield return new WaitForEndOfFrame();
            Check(Visible(cabin,"Home thermal oil") && LabelOn(cabin,"Home thermal oil").Contains(m.Get("oilTemp")) &&
                LabelOn(cabin,"Home thermal coolant").Contains(m.Get("coolant")) && !m.PerformanceThermallyReady,
                "Home shows measured oil and coolant while the cold car remains in Park");
            int coldOil=FilmTemperature(m,"oilTemp");
            double coldTime=m.CurrentTrip.ElapsedSeconds;
            Pair("05a Cold temperatures");
            m.Advance(86);Sample(.52f);yield return new WaitForEndOfFrame();
            Check(m.OilWarming && light.WarmActive && light.WarmFlow>0 && FilmTemperature(m,"oilTemp")>coldOil &&
                FilmTemperature(m,"coolant")>FilmTemperature(m,"oilTemp") && m.CurrentTrip.StoppedSeconds>coldTime+85,
                "The fluid model and engine clock advance together, with the coolant warming before the oil");
            Pair("05b Warm-up in progress");
            for(int seconds=0;seconds<420 && !m.PerformanceThermallyReady;seconds++)
            {
                m.Advance(1);
                light.Advance(m,1f/30);
            }
            Sample(.24f);yield return new WaitForEndOfFrame();
            Check(m.VerifiedPark && m.PerformanceThermallyReady && !light.WarmActive && light.ReadyIndication && light.ReadyLight>.55f &&
                FilmTemperature(m,"oilTemp")>=70 && Visible(cabin,"Home thermal oil") && m.CurrentTrip.Distance==0,
                "Running the parked engine through 70°C earns a measured readiness acknowledgement");
            Pair("05c Oil in range");
            Sample(ClusterIllumination.ReadySeconds+.1f);
            Check(!light.ReadyIndication && light.ReadyLight==0,"The oil-ready cue settles, then stays settled");

            var intake=driver.Root.Q("Driver intake surface");
            Check(intake!=null && OnGlass(intake),"The cluster contains the sculpted intake");
            var leftRibs=new RectInt(9,502,168,77);
            var rightRibs=new RectInt(1781,102,127,66);
            const int samplesPerCycle=72;
            const float breathStep=ClusterIllumination.BreathSeconds/samplesPerCycle;
            // Anchor to an actual trough, independently of which point the starter catch handed off at.
            for(int i=0;i<=samplesPerCycle && light.EngineBreath>.003f;i++)Sample(breathStep);
            Check(light.EngineBreath<.005f && m.VerifiedPark && m.Flag("engine"),"The running engine reaches its idle trough in Park");
            yield return new WaitForEndOfFrame();
            var restingLeft=GlassPatch(0,leftRibs);var restingRight=GlassPatch(0,rightRibs);var restingInk=GlassPatch(0,coreInk);
            Pair("04a Idle trough");
            for(int i=0;i<samplesPerCycle/2;i++)Sample(breathStep);
            yield return new WaitForEndOfFrame();
            Check(light.EngineBreath>.985f && ChangedPixels(restingLeft,GlassPatch(0,leftRibs),.035f)>60 &&
                ChangedPixels(restingRight,GlassPatch(0,rightRibs),.035f)>50 &&
                ChangedPixels(restingInk,GlassPatch(0,coreInk),.05f)<20,
                "At idle the two intake banks change shape around steady, readable speed digits");
            Pair("04b Idle crest");CheckReadings();
            for(int i=0;i<samplesPerCycle/2;i++)Sample(breathStep);
            yield return new WaitForEndOfFrame();
            Check(light.EngineBreath<.005f && ChangedPixels(restingLeft,GlassPatch(0,leftRibs),.035f)<30,
                "A complete idle cycle returns the ribs to their original opening");

            IEnumerable MeasureModeChange(bool track)
            {
                string destination=track?"Track":"Road";
                var driverBar=new RectInt(66,79,1790,21);
                var cabinBar=new RectInt(168,63,1690,19);
                var driverWing=new RectInt(94,270,1738,30);
                var companionFloor=new RectInt(190,545,1664,62);
                SetMode(track);
                Sample(.34f);yield return new WaitForEndOfFrame();
                Check(light.TrackSelected==track && light.ModeAperture>.7f && light.ModeTravel is >.2f and <.45f &&
                    Visible(driver,"Driver cutline signature") && Visible(cabin,"Companion cutline signature"),
                    "A parked selection opens the two physical "+destination+" seams");
                var firstDriver=GlassPatch(0,driverBar);var firstCabin=GlassPatch(1,cabinBar);
                Pair(track?"06a Track entering":"08a Road entering");
                Sample(.08f);yield return new WaitForEndOfFrame();
                Check(light.ModeLight>.93f && light.ModeAperture>.9f,"The mode aperture opens before it seats");
                var openWing=GlassPatch(0,driverWing);var openFloor=GlassPatch(1,companionFloor);
                CheckReadings();Pair(track?"06 Track crest":"08 Road return");
                Sample(.24f);yield return new WaitForEndOfFrame();
                var laterDriver=GlassPatch(0,driverBar);var laterCabin=GlassPatch(1,cabinBar);
                Pair(track?"06b Track travelling":"08e Road travelling");
                Sample(.55f);yield return new WaitForEndOfFrame();
                Check(light.ModeTravel==1 && light.ModeAperture==0 && light.Mix==(track?1:0),
                    "The moving bands seat in the selected finish");
                var trimDriver=GlassPatch(0,driverBar);var trimCabin=GlassPatch(1,cabinBar);
                float driverTravel=EnamelPosition(laterDriver,trimDriver,driverBar,track)-EnamelPosition(firstDriver,trimDriver,driverBar,track);
                float cabinTravel=EnamelPosition(laterCabin,trimCabin,cabinBar,track)-EnamelPosition(firstCabin,trimCabin,cabinBar,track);
                Check((track?driverTravel< -360 && cabinTravel>330:driverTravel>360 && cabinTravel< -330) &&
                    ChangedPixels(openWing,GlassPatch(0,driverWing),.042f)>85 &&
                    ChangedPixels(openFloor,GlassPatch(1,companionFloor),.042f)>90,
                    destination+" has opposing native travel on the paired headers and depth on both lower surfaces ("+
                    driverTravel+" / "+cabinTravel+" px)");
                if(track)Pair("07 Track settled");
            }
            foreach(var frame in MeasureModeChange(true))yield return frame;
            foreach(var frame in MeasureModeChange(false))yield return frame;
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
            Check(light.EngineBreath==0 && light.WarmFlow==0 && light.ModeAperture==0 && !light.ClearInstrumentLane &&
                Visible(driver,"Driver parking sectors") && m.Get("gear")=="R",
                "Reverse lights no decorative pulse and retains the parking sectors and selector");
            CheckReadings();Shot(0,"08c Reverse priorities - driver");
            Check(m.Operate("Park"),"Park exits the rear camera at rest");
            m.AuditPage("home");Sample();yield return null;
            m.Set("motion","Reduced");SetMode(true);Sample(.01f);
            Sample(ClusterIllumination.BreathSeconds*.5f);
            Check(light.ModeLight==0 && light.ModeTravel==1 && light.ModeAperture==0 && light.Mix==1 &&
                light.StarterLight==0 && light.WarmFlow==0 && light.EngineBreath==0 &&
                Visible(driver,"Driver intake surface"),"Reduced motion applies the selected mode and leaves both material and instruments steady");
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
            Check(!m.InstrumentFeedAvailable && !light.ClearInstrumentLane && light.ModeLight==0 && light.EngineBreath==0,
                "Unavailable data cancels material motion and clears both readings");

            m.Reset();m.Ready();m.AuditPage("home");Sample(.5f);
            Check(m.Operate("Stage warm restart") && m.PerformanceThermallyReady && m.Operate("Start"),
                "A separate real restart is available with oil already in range");
            Sample();m.Advance(.26);Sample(.26f);
            Check(m.Starting && light.CrankTravel>0 && !light.WarmActive,"A warm engine still needs the actual starter");
            m.Advance(.36);Sample(.025f);yield return new WaitForEndOfFrame();
            Check(m.Flag("engine") && m.PerformanceThermallyReady && light.CatchLight>.85f &&
                !light.WarmActive && !light.ReadyIndication && !Visible(cabin,"Home thermal readings"),
                "A warm restart catches without drawing a cold warm-up or earning a false ready cue");
            CheckReadings();Pair("11 Warm restart");
            m.Advance(2);Sample(2);
            Check(!light.ReadyIndication && light.ReadyLight==0 && light.CatchLight==0,
                "Warm restarting settles into the continuously measured engine state");
            player.enabled=true;
            Debug.Log("APEX CLUSTER MATERIAL AND MOTION VERIFIED");
        }

    }
}
