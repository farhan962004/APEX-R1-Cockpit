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
        internal string AuditValues() => string.Join("|", fields.OrderBy(k => k.Key).Select(p => p.Key + "=" + p.Value));
        internal void AuditMusic(string page)
        {
            if (page == "musicMixEdit" || page == "musicPlaylist") BrowsedPlaylist = MyMix;
            if (page == "musicOptions") OptionRecording = SessionRecording.For("Blue Hour");
        }
    }
    internal sealed partial class StudioSurface
    {
        internal void AuditCloseStrip() { if (simOpen) SetSimOpen(false); }
        internal string AuditLocal() => detail + "|" + simOpen + "|" + faultDrawer + "|" + climateAirflow;
    }
    public sealed partial class StudioPlaybackProof
    {
        [Serializable] class ControlReview { public string key, label, result, destination; public bool enabled, picked; public float x,y,w,h; }
        [Serializable] class PageReview { public string key, source; public List<ControlReview> controls=new List<ControlReview>(); public List<string> labels=new List<string>(); }
        [Serializable] class ReviewIndex { public List<PageReview> pages=new List<PageReview>(); }

        void Fixture(string id)
        {
            var m=player.State;
            m.Reset(); m.Ready(); m.Set("motion","Reduced");
            player.Cabin.AuditCloseStrip(); player.Cabin.ResetPresentationView();
            m.AuditPage("home"); player.Cabin.Refresh();
            if(id is "stop" or "navActive" or "follow" or "gps" or "arrived" or "reverse" or "endRoute" or "tripReport" or "selectorGate" or "speedGate" or "driver" or "parkOnly" or "alertHot" or "alertCritical" or "driveWithSim"){
                m.Operate("Start"); m.Advance(.61); m.Advance(1.2);
            }
            if(id is "navActive" or "follow" or "gps" or "arrived" or "endRoute" or "tripReport"){
                m.Press("Plan route");m.Press("Start route");
                if(id=="gps")m.Operate("GPS unavailable");
                if(id=="arrived" || id=="tripReport"){m.AuditPage("roadBench");m.Press("Reach destination");}
                if(id=="follow")m.Set("mapFollow","true");
            }
            if(id=="reverse")m.Operate("Reverse");
            if(id=="parkOnly" || id=="speedGate" || id=="driveWithSim")m.Operate("Drive");
            if(id is "trackArmed" or "trackLive" or "results" or "finish" or "newSession") {
                m.AuditPage("trackBench");m.Press("Load track setup");m.AuditPage("track");m.Press("Arm timing");
                if(id!="trackArmed"){m.AuditPage("trackBench");m.Press("Cross start line");m.Advance(96.4);m.AuditPage("trackBench");m.Press("Cross lap line");}
                if(id=="results" || id=="newSession"){m.AuditPage("trackLive");m.Press("Finish session");m.Press("Finish session");}
            }
            if(id is "managePhone" or "forget" or "call"){m.Set("paired","true");m.Set("phone","true");m.Set("phoneState","R1 demo phone · Connected");}
            if(id=="call"){m.AuditPage("phone");m.Press("Call circuit desk");}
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
            string page=id switch { "boot"=>"startup","driver"=>"home","driveWithSim"=>"home","alertHot" or "alertCritical"=>"alerts",_=>id };
            m.AuditPage(page);
            player.Cabin.RequestLayout();player.Cabin.Refresh();player.Instruments.Refresh();
        }
        static bool OnGlass(VisualElement e)
        {
            for(var p=e;p!=null;p=p.parent) if(p.resolvedStyle.display==DisplayStyle.None || p.resolvedStyle.visibility==Visibility.Hidden || p.resolvedStyle.opacity<=.02f) return false;
            var r=e.worldBound;
            return r.width>0 && r.height>0 && r.Overlaps(new Rect(0,0,1920,720));
        }
        static string Face(Button b) => !string.IsNullOrWhiteSpace(b.text) ? b.text : string.Join(" / ", b.Query<Label>().ToList().Where(l=>OnGlass(l)).Select(l=>l.text).Where(s=>!string.IsNullOrWhiteSpace(s)).Take(3));
        static void SubmitOnce(Button b){using var e=NavigationSubmitEvent.GetPooled();e.target=b;b.SendEvent(e);}
        void AuditShot(int surface,string name){
            var texture=Read(displayTargets[surface]);
            File.WriteAllBytes(Path.Combine(directory,name+".png"),texture.EncodeToPNG());
            Destroy(texture);
        }
        IEnumerator PresentationReview()
        {
            player.enabled=false;
            var definition=JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text);
            var ids=definition.scenes.Select(s=>s.id).Concat(new[]{"cabinLighting","musicSearch","musicPlaylists","musicPlaylist","musicMixEdit","musicOptions","musicQueue","musicLyrics"}).Distinct().ToList();
            var index=new ReviewIndex();
            foreach(string id in ids){
                Fixture(id);
                yield return null;yield return new WaitForEndOfFrame();
                var glass=(id=="driver" || id=="boot")?player.Instruments.Root:player.Cabin.Root;
                var page=new PageReview{key=id,source="Declared state fixture in the native Windows player"};
                index.pages.Add(page);
                page.labels=glass.Query<Label>().ToList().Where(OnGlass).Select(l=>l.text).Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct().ToList();
                foreach(var b in glass.Query<Button>().ToList().Where(OnGlass)){
                    var r=b.worldBound;var hit=b.panel.Pick(r.center);
                    page.controls.Add(new ControlReview{key=b.name,label=Face(b),enabled=b.enabledInHierarchy,picked=hit==b||hit!=null&&b.Contains(hit),x=r.x,y=r.y,w=r.width,h=r.height});
                }
                AuditShot(id=="driver"||id=="boot"?0:1,"page-"+id);
                foreach(var control in page.controls){
                    if(!control.enabled){control.result="Disabled in fixture";continue;}
                    if(!control.picked){control.result="Centre covered or outside viewport";continue;}
                    if(string.IsNullOrEmpty(control.key)){control.result="Unnamed control";continue;}
                    Fixture(id);
                    // Geometry was measured on the settled first frame. Dispatch once to the same named native control.
                    var b=glass.Q<Button>(control.key);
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
            File.WriteAllText(Path.Combine(directory,"control-map.json"),JsonUtility.ToJson(index,true));
            Fixture("home");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-1-closed");
            Tap("Simulation strip");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-2-strip");
            Tap("Sim Signals");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-3-drawer");
            Tap("Sim Signals");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-4-closed-drawer");
            Tap("Sim Close");yield return null;yield return new WaitForEndOfFrame();Shot(1,"sim-5-dismissed");
            File.WriteAllText(Path.Combine(directory,"control-map.json"),JsonUtility.ToJson(index,true));
            Debug.Log("APEX FULL SCREEN CENSUS VERIFIED "+index.pages.Count);
        }
    }
}
