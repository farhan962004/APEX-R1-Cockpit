using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // Opt-in inventory. Each state fixture is isolated. Driving, gestures, timers and audio have separate journey checks.
    public sealed partial class CockpitState
    {
        internal void AuditPage(string page) { Scene = page; }
        internal string AuditValues() => string.Join("|", fields.OrderBy(k => k.Key).Select(p => p.Key + "=" + p.Value))+
            "|"+MusicQuery+"|"+string.Join(",",MusicQueue.Select(item=>item.Title))+"|"+PhoneSection+"|"+CallPhase+"|"+CallMicMuted+
            "|"+ParkingChimesMuted+"|"+InstrumentRetryRequested+"|"+Destination?.Name+"|"+ParkingSteering+"|"+ParkingSensorFaults+"|"+CameraFramesHeld+
            "|"+DriveSoundEnabled+"|"+SpeedTarget+"|"+NearbyCircuit?.Name+"|"+WeatherFresh+"|"+WeatherOnline+"|"+SurfaceReportFresh;
        internal void AuditMusic(string page)
        {
            if (page == "musicMixEdit" || page == "musicPlaylist") BrowsedPlaylist = MyMix;
            if (page == "musicOptions") OptionRecording = SessionRecording.For("Blue Hour");
        }
    }
    internal sealed partial class StudioSurface
    {
        internal void AuditCloseStrip() { if (simOpen) SetSimOpen(false); }
        internal string AuditLocal() => detail+"|"+simOpen+"|"+faultDrawer+"|"+climateAirflow+"|"+homePageIndex+"|"+zoom+"|"+pendingMapZoom+
            "|"+placeScope+"|"+placeQuery+"|"+musicNumberKeys+"|"+musicTouchKeys+"|"+parkingView+"|"+rearGuides;
    }
    public sealed partial class CockpitPlayer
    {
        // The two distribution canvases stay at device resolution. This third proof target uses
        // the shipping desktop constructor, so the operator controls live outside both glasses.
        internal UIDocument AuditMonitor(RenderTexture target)
        {
            MakePanel(0,true,true);
            var panel=panels[panels.Count-1];panel.targetTexture=target;
            foreach(var surface in surfaces) surface.Refresh();
            driveDesk.Refresh();
            return GetComponentsInChildren<UIDocument>().First(doc=>doc.panelSettings==panel);
        }
        internal void RefreshAuditMonitor()
        {
            driveDesk.Refresh();
            foreach(var surface in surfaces)surface.Refresh();
        }
    }
    public sealed partial class StudioPlaybackProof
    {
        [Serializable] class ControlReview { public string key, label, result, destination; public int occurrence; public bool enabled, picked; public float x,y,w,h; }
        [Serializable] class PageReview { public string key, source; public List<ControlReview> controls=new List<ControlReview>(); public List<string> labels=new List<string>(), inputs=new List<string>(); }
        [Serializable] class ReviewIndex { public List<PageReview> pages=new List<PageReview>(); }
        static readonly HashSet<string> WorkshopPages = new HashSet<string>{"demo","lighting","faults","lampTest","roadBench","vehicleBench","trackBench","reset"};
        static readonly string[] DrivingVariants = { "appsDrive","mediaDrive","weatherDrive","quickPlay","phoneDrive","lightsDrive" };
        static readonly string[] CustomerVariants = {
            "homeJourney","homeCabin","appsDrive","climateAirflow","climateMax","lightsReading","lightsSync","lightsDrive",
            "mediaFM","mediaBluetooth","mediaDrive","quickPlay","weatherQuarry","weatherDrive","weatherOffline","weatherWetSurface",
            "roadSearch","roadSaved","roadRecents","roadItinerary","trackAtlas","phoneContacts","phoneRecents","phoneDrive",
            "callRinging","callConnected","alertHot","alertCritical","reverseFrozen","reverseLost"
        };

        void Fixture(string id)
        {
            var m=player.State;
            m.Reset(); m.Ready(); m.Set("motion","Reduced");
            player.Cabin.AuditCloseStrip(); player.Cabin.ResetPresentationView();
            m.AuditPage("home"); player.Cabin.Refresh();
            if(Array.IndexOf(ExtraBoothStates,id)>=0){ExtraFixture(id);return;}
            if(DrivingVariants.Contains(id) || id is "stop" or "navActive" or "follow" or "gps" or "arrived" or "reverse" or "reverseFrozen" or "reverseLost" or "endRoute" or "tripReport" or "selectorGate" or "speedGate" or "driver" or "parkOnly" or "alertHot" or "alertCritical" or "driveWithSim"){
                m.Operate("Start"); m.Advance(.61); m.Advance(1.2);
            }
            if(id is "navActive" or "follow" or "gps" or "arrived" or "endRoute" or "tripReport"){
                m.Press("Plan route");m.Press("Start route");
                if(id=="gps")m.Operate("GPS unavailable");
                if(id=="arrived" || id=="tripReport")AuditArrival();
                if(id=="follow")m.Set("mapFollow","true");
            }
            if(id is "reverse" or "reverseFrozen" or "reverseLost")m.Operate("Reverse");
            if(id=="reverseLost")m.ApplyPresenterInput("Camera signal");
            if(id=="reverseFrozen"){m.ApplyPresenterInput("Park freeze camera");for(int i=0;i<40;i++)m.StepDrive(.05);}
            if(id=="parkOnly" || id=="speedGate" || id=="driveWithSim" || DrivingVariants.Contains(id))m.Operate("Drive");
            if(id is "trackArmed" or "trackLive" or "results" or "finish" or "newSession") {
                m.AuditPage("trackBench");m.Press("Load track setup");m.AuditPage("track");m.Press("Arm timing");
                if(id!="trackArmed"){m.AuditPage("trackBench");m.Press("Cross start line");m.Advance(96.4);m.AuditPage("trackBench");m.Press("Cross lap line");}
                if(id=="results" || id=="newSession"){m.AuditPage("trackLive");m.Press("Finish session");m.Press("Finish session");}
            }
            if(id is "managePhone" or "forget" or "call" or "phoneContacts" or "phoneRecents" or "phoneDrive" or "callRinging" or "callConnected" or "mediaBluetooth")
            {m.Set("paired","true");m.Set("phone","true");m.Set("phoneState","R1 demo phone · Connected");}
            if(id=="call"){m.AuditPage("phone");m.Press("Call circuit desk");}
            if(id is "callRinging" or "callConnected" or "phoneRecents"){
                m.SimulateIncomingCall();m.AuditPage("call");
                if(id!="callRinging")m.Press("Answer incoming call");
                if(id=="phoneRecents"){m.Advance(8);m.Press("End call");m.Press("Phone recents");}
            }
            if(id=="phoneContacts"){m.AuditPage("phone");m.Press("Phone contacts");}
            if(id is "mediaFM" or "mediaBluetooth"){m.AuditPage("collection");m.Press("Blue Hour");m.AuditPage("radio");m.Press("98.7 FM");if(id=="mediaBluetooth")m.Press("Bluetooth audio");}
            if(id=="mediaDrive"){m.AuditPage("collection");m.Press("Blue Hour");}
            if(id=="weatherDrive") m.Operate("Rain · 12°C");
            if(id=="weatherOffline") m.ApplyPresenterInput("Station offline");
            if(id=="weatherWetSurface")m.ApplyPresenterInput("Marshal surface report");
            if(id.StartsWith("music",StringComparison.Ordinal)){
                m.AuditPage("collection");m.Press("Blue Hour");m.AuditMusic(id);
            }
            if(id=="valetEnd" || id=="valetBlock")m.Set("valet","true");
            if(id=="lampTest")m.Operate("Command test");
            if(id=="alertHot" || id=="alerts")m.Operate("Oil temp 132°C");
            if(id=="alertCritical"){m.Operate("Oil temp 132°C");m.Operate("Oil pressure low");}
            if(id=="startupFailed"){m.AuditPage("lampTest");m.Press("Simulate startup failure");}
            if(id=="assistanceOn")m.Operate("Hazards");
            m.Refresh();
            string page=id switch {
                "boot"=>"startup","driver" or "homeJourney" or "homeCabin" or "driveWithSim"=>"home","appsDrive"=>"apps",
                "alertHot" or "alertCritical"=>"alerts","climateAirflow" or "climateMax"=>"climate","lightsReading" or "lightsSync" or "lightsDrive"=>"cabinLighting",
                "mediaFM" or "mediaBluetooth" or "mediaDrive"=>"media","quickPlay"=>"collection","weatherQuarry" or "weatherDrive" or "weatherOffline" or "weatherWetSurface"=>"weather",
                "roadSearch" or "roadRecents" or "roadSaved" or "roadItinerary"=>"nav","trackAtlas"=>"track","phoneContacts" or "phoneRecents" or "phoneDrive"=>"phone",
                "callRinging" or "callConnected"=>"call","reverseFrozen" or "reverseLost"=>"reverse",_=>id };
            m.AuditPage(page);
            player.Cabin.RequestLayout();player.Cabin.Refresh();player.Instruments.Refresh();
            switch(id)
            {
                case "homeJourney":Tap("Home page Journey");break;
                case "homeCabin":Tap("Home page Cabin");break;
                case "climateAirflow":Tap("Air settings");break;
                case "climateMax":PathThrough("Air settings","Start max defrost");break;
                case "lightsReading":Tap("Cabin reading tab");break;
                case "lightsSync":Tap("Cabin music tab");break;
                case "weatherQuarry":Tap("Weather location quarry");break;
                case "roadSearch":Tap("Search places");break;
                case "roadRecents":PathThrough("Search places","Road places Recents");break;
                case "roadSaved":PathThrough("Search places","Road places Saved");break;
                case "roadItinerary":Tap("Route details");break;
                case "trackAtlas":Tap("Browse circuits");break;
            }
            // Sampling a frozen fixture still needs a paint step for Reduced-motion immediate output.
            player.Cabin.Animate(0);player.Instruments.Animate(0);
        }
        static bool OnGlass(VisualElement e)
        {
            for(var p=e;p!=null;p=p.parent) if(p.resolvedStyle.display==DisplayStyle.None || p.resolvedStyle.visibility==Visibility.Hidden || p.resolvedStyle.opacity<=.02f) return false;
            var r=e.worldBound;
            return r.width>0 && r.height>0 && r.Overlaps(new Rect(0,0,1920,720));
        }
        static string Face(Button b) => !string.IsNullOrWhiteSpace(b.text) ? b.text : string.Join(" / ", b.Query<Label>().ToList().Where(l=>OnGlass(l)).Select(l=>l.text).Where(s=>!string.IsNullOrWhiteSpace(s)).Take(3));
        static void SubmitOnce(Button b){using var e=NavigationSubmitEvent.GetPooled();e.target=b;b.SendEvent(e);}
        void AuditShot(RenderTexture surface,string name){
            var texture=Read(surface);
            File.WriteAllBytes(Path.Combine(directory,name+".png"),texture.EncodeToPNG());
            Destroy(texture);
        }
        static bool InViewport(VisualElement element,Rect viewport)
        {
            for(var p=element;p!=null;p=p.parent)
            {
                if(p.resolvedStyle.display==DisplayStyle.None || p.resolvedStyle.visibility==Visibility.Hidden || p.resolvedStyle.opacity<=.02f)return false;
                if(p==element || p.style.overflow.value!=Overflow.Hidden && !p.ClassListContains("unity-scroll-view__content-viewport"))continue;
                var clip=p.worldBound;
                viewport=Rect.MinMaxRect(Mathf.Max(viewport.xMin,clip.xMin),Mathf.Max(viewport.yMin,clip.yMin),
                    Mathf.Min(viewport.xMax,clip.xMax),Mathf.Min(viewport.yMax,clip.yMax));
                if(viewport.width<=0 || viewport.height<=0)return false;
            }
            var bounds=element.worldBound;
            return bounds.width>0 && bounds.height>0 && viewport.Overlaps(bounds);
        }
        static void Inventory(PageReview page,VisualElement scope,Rect viewport)
        {
            bool Visible(VisualElement e)=>InViewport(e,viewport);
            foreach(var label in scope.Query<Label>().ToList())
                if(Visible(label) && !string.IsNullOrWhiteSpace(label.text) && !page.labels.Contains(label.text))page.labels.Add(label.text);
            foreach(var input in scope.Query<VisualElement>().ToList())
                if(!string.IsNullOrWhiteSpace(input.name) && input is not Button && Visible(input) &&
                    (input is TextField or Slider || input.focusable && input.pickingMode==PickingMode.Position) &&
                    !input.name.StartsWith("unity-",StringComparison.Ordinal) && !page.inputs.Contains(input.name))page.inputs.Add(input.name);
            var ordinal=new Dictionary<string,int>();
            foreach(var b in scope.Query<Button>().ToList())
            {
                string key=b.name??"";
                ordinal.TryGetValue(key,out int occurrence);ordinal[key]=occurrence+1;
                if(!Visible(b))continue;
                var r=b.worldBound;var hit=b.panel.Pick(r.center);
                bool picked=hit==b || hit!=null&&b.Contains(hit);
                var existing=page.controls.Find(c=>c.key==key && c.occurrence==occurrence);
                if(existing!=null && (existing.picked || !picked))continue;
                if(existing!=null)page.controls.Remove(existing);
                page.controls.Add(new ControlReview{key=key,occurrence=occurrence,label=Face(b),enabled=b.enabledInHierarchy,picked=picked,x=r.x,y=r.y,w=r.width,h=r.height});
            }
        }
        IEnumerator PresenterCensus(ReviewIndex index)
        {
            Fixture("home");
            var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);target.Create();
            var monitor=player.AuditMonitor(target);
            var root=monitor.rootVisualElement;
            var bar=root.Q("Desktop preview controls");
            var viewport=new Rect(0,0,target.width,target.height);
            yield return null;yield return new WaitForEndOfFrame();
            Check(bar!=null && bar.Q<Button>("Monitor more")!=null,"The separate monitor includes its shipping presenter launcher");
            var compact=new PageReview{key="presenter-closed",source="Shipping Windows presenter strip outside the simulated device"};
            Inventory(compact,bar,viewport);index.pages.Add(compact);
            foreach(var c in compact.controls)c.result=c.enabled?"Centre inspected; desktop journey exercises monitor controls":"Disabled in fixture";
            AuditShot(target,"page-presenter-closed");
            SubmitOnce(bar.Q<Button>("Monitor more"));yield return null;
            foreach(string category in new[]{"Drive","Signals","Faults","Road","Track","Parking","Phone","Display"})
            {
                Fixture(category=="Parking"?"reverse":category=="Phone"?"phoneContacts":category=="Track"?"trackArmed":"home");
                player.RefreshAuditMonitor();
                var tab=bar.Q<Button>("Simulator tab "+category);
                Check(tab!=null && tab.enabledInHierarchy,"Presenter tab available: "+category);
                SubmitOnce(tab);yield return null;yield return new WaitForEndOfFrame();
                var page=new PageReview{key="presenter-"+category.ToLowerInvariant(),source="Shipping Windows simulator drawer, category selected on its own monitor"};
                Inventory(page,bar,viewport);
                AuditShot(target,"page-"+page.key);
                var scroll=bar.Q<ScrollView>();
                if(scroll!=null && scroll.verticalScroller.highValue>2)
                {
                    scroll.scrollOffset=new Vector2(0,scroll.verticalScroller.highValue);yield return null;yield return new WaitForEndOfFrame();
                    Inventory(page,bar,viewport);scroll.scrollOffset=Vector2.zero;
                }
                foreach(var c in page.controls){
                    c.result=c.enabled?"Centre inspected in presenter drawer; monitor journey checks the desktop shell":"Disabled in fixture";
                    SubmitPresenterFixture(c,bar,category);
                }
                index.pages.Add(page);
            }
            SubmitOnce(bar.Q<Button>("Monitor more"));
            monitor.panelSettings.targetTexture=null;
            target.Release();Destroy(target);
        }
        IEnumerator PresentationReview()
        {
            player.enabled=false;
            var definition=JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text);
            bool workshop=player.State.TouchWorkshop;
            var ids=definition.scenes.Select(s=>s.id).Where(id=>workshop || !WorkshopPages.Contains(id))
                .Concat(new[]{"cabinLighting","musicSearch","musicPlaylists","musicPlaylist","musicMixEdit","musicOptions","musicQueue","musicLyrics"})
                .Concat(workshop?Array.Empty<string>():CustomerVariants).Concat(workshop?Array.Empty<string>():ExtraBoothStates).Distinct().ToList();
            var index=new ReviewIndex();
            foreach(string id in ids){
                Fixture(id);
                player.Instruments.Illumination.Advance(player.State,ClusterIllumination.ModeSeconds);
                if(id=="driver-indicators")while(Time.unscaledTime%1f>.3f)yield return null;
                player.Cabin.Animate(0);player.Instruments.Animate(0);
                yield return null;yield return new WaitForEndOfFrame();
                var glass=DriverAudit(id)?player.Instruments.Root:player.Cabin.Root;
                var page=new PageReview{key=id,source=CustomerVariants.Contains(id)||ExtraBoothStates.Contains(id)?"Customer task or condition in the native Windows player":"Declared state in the native Windows player"};
                index.pages.Add(page);
                Inventory(page,glass,new Rect(0,0,1920,720));
                if(!workshop) foreach(var control in page.controls)
                    Check(control.key is not ("Simulation strip" or "Demo controls" or "Vehicle inputs" or "Road scenario") &&
                        !(control.key??"").StartsWith("Sim/",StringComparison.Ordinal),"External presenter control leaked onto "+id+": "+control.key);
                AuditShot(displayTargets[DriverAudit(id)?0:1],"page-"+id);
                foreach(var control in page.controls){
                    if(!control.enabled){control.result="Disabled in fixture";continue;}
                    if(!control.picked){control.result="Centre covered or outside viewport";continue;}
                    if(string.IsNullOrEmpty(control.key)){control.result="Unnamed control";continue;}
                    Fixture(id);
                    // Geometry was measured on the settled first frame. Dispatch once to the same named native control.
                    var b=glass.Query<Button>(control.key).ToList().ElementAtOrDefault(control.occurrence);
                    if(b==null||!b.enabledInHierarchy){control.result="State-specific setup required";continue;}
                    string before=player.State.AuditValues(),scene=player.State.Scene,local=player.Cabin.AuditLocal();
                    try{
                        SubmitOnce(b);player.Cabin.Refresh();player.Instruments.Refresh();
                        control.destination=player.State.Scene;
                        control.result=scene!=control.destination?"Opened another page":before!=player.State.AuditValues()?"Model changed":local!=player.Cabin.AuditLocal()?"View or overlay changed":"Submitted; inspect gesture or feedback";
                    }catch(Exception ex){control.result="Exception: "+ex.GetBaseException().Message;}
                }
                if(index.pages.Count%10==0) File.WriteAllText(Path.Combine(directory,"control-map.json"),JsonUtility.ToJson(index));
            }
            if(workshop){
                Fixture("home");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-1-closed");
                Tap("Simulation strip");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-2-strip");
                Tap("Sim Signals");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-3-drawer");
                Tap("Sim Signals");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-4-closed-drawer");
                Tap("Sim Close");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-5-dismissed");
            }else{
                var monitor=PresenterCensus(index);while(monitor.MoveNext())yield return monitor.Current;
            }
            File.WriteAllText(Path.Combine(directory,"control-map.json"),JsonUtility.ToJson(index,true));
            int placements=index.pages.Sum(p=>p.controls.Count),enabled=index.pages.Sum(p=>p.controls.Count(c=>c.enabled));
            int picked=index.pages.Sum(p=>p.controls.Count(c=>c.enabled&&c.picked));
            Check(index.pages.All(p=>p.controls.All(c=>!(c.result??"").StartsWith("Exception",StringComparison.Ordinal))),"An inventoried native action threw an exception");
            Debug.Log("APEX FULL SCREEN CENSUS VERIFIED "+index.pages.Count+" states, "+placements+" button placements, "+picked+" of "+enabled+" enabled centres picked");
        }
    }
}
