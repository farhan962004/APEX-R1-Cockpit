using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // Runs only from a distribution explicitly launched with -r1-gallery <output folder>.
    public sealed class StudioPlaybackProof : MonoBehaviour
    {
        string directory;
        CockpitPlayer player;
        readonly RenderTexture[] displayTargets=new RenderTexture[2];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            string[] args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-r1-gallery");
            if(index<0||index+1>=args.Length)return;
            Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            var proof=new GameObject("Studio distribution verification").AddComponent<StudioPlaybackProof>();proof.directory=args[index+1];
        }
        static void Check(bool result,string reason){if(!result)throw new InvalidOperationException(reason);}
        IEnumerator Start()
        {
            var run=Run();
            while(true){
                object yielded=null;bool more;
                try{more=run.MoveNext();if(more)yielded=run.Current;}
                catch(Exception e){Debug.LogError("STUDIO PLAYBACK FAILED: "+e);Application.Quit(7);yield break;}
                if(!more)break;yield return yielded;
            }
            Debug.Log("APEX STUDIO PLAYBACK VERIFIED");Application.Quit();
        }
        Button Find(string id)
        {
            var button=player.Cabin.Root.Q<Button>(id);Check(button!=null&&button.enabledInHierarchy,player.State.Scene+" missing active control "+id);return button;
        }
        void Tap(string id)
        {
            var button=Find(id);
            using(var ev=NavigationSubmitEvent.GetPooled()){ev.target=button;button.SendEvent(ev);}
            player.Cabin.Refresh();player.Instruments.Refresh();
        }
        void PathThrough(params string[] actions){foreach(string action in actions)Tap(action);}
        void Pedal(bool down)
        {
            var b=Find("Accelerator pedal");var input=new Event(){type=down?EventType.MouseDown:EventType.MouseUp,button=0,mousePosition=b.worldBound.center};
            if(down){using(var ev=PointerDownEvent.GetPooled(input)){ev.target=b;b.SendEvent(ev);}}
            else{using(var ev=PointerUpEvent.GetPooled(input)){ev.target=b;b.SendEvent(ev);}}
        }
        void PanMap()
        {
            var pad=player.Cabin.Root.Q<VisualElement>("Map surface");Check(pad!=null,"Map has a touch surface");
            Vector2 origin=pad.worldBound.center;
            var mouse=new Event{type=EventType.MouseDown,button=0,mousePosition=origin};
            using(var ev=PointerDownEvent.GetPooled(mouse)){ev.target=pad;pad.SendEvent(ev);}
            mouse.type=EventType.MouseDrag;mouse.mousePosition=origin+new Vector2(69,42);
            using(var ev=PointerMoveEvent.GetPooled(mouse)){ev.target=pad;pad.SendEvent(ev);}
            mouse.type=EventType.MouseUp;using(var ev=PointerUpEvent.GetPooled(mouse)){ev.target=pad;pad.SendEvent(ev);}
            Check(player.Cabin.MapPan.sqrMagnitude>100,"One-finger map pan. Map bounds "+pad.worldBound+"; offset "+player.Cabin.MapPan);
        }
        Texture2D Read(RenderTexture target)
        {
            var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();RenderTexture.active=old;return image;
        }
        void Shot(int display,string name)
        {
            var img=Read(displayTargets[display]);var bytes=img.EncodeToPNG();Destroy(img);
            Check(bytes.Length>26000,"Empty display capture: "+name);File.WriteAllBytes(System.IO.Path.Combine(directory,name+".png"),bytes);
        }
        IEnumerator Run()
        {
            Directory.CreateDirectory(directory);yield return null;
            player=FindFirstObjectByType<CockpitPlayer>();Check(player!=null&&player.Panels.Count==2,"Two independent native panels");
            for(int i=0;i<2;i++){var rt=new RenderTexture(1920,720,24,RenderTextureFormat.ARGB32);rt.Create();displayTargets[i]=rt;player.Panels[i].targetTexture=rt;}
            yield return new WaitForSecondsRealtime(2.2f);yield return new WaitForEndOfFrame();
            Check(player.State.Scene=="home","Parked home");Shot(1,"01 Parked home");Shot(0,"02 Parked instruments");
            PathThrough("Engine control","Open apps");yield return new WaitForSecondsRealtime(.23f);yield return new WaitForEndOfFrame();Shot(1,"03 App library");
            PathThrough("Climate","Warmer","Auto");Check(player.State.Get("cabin")=="22"&&player.State.Get("automatic")=="Auto","Climate temperature and Auto");
            yield return new WaitForSecondsRealtime(.24f);yield return new WaitForEndOfFrame();Shot(1,"04 Climate");
            PathThrough("Air settings","Fan +","Feet");Check(player.State.Get("vent")=="Feet","Air direction");
            Tap("Dock · Toggle front max defrost");Check(player.State.Flag("defrost")&&!player.Cabin.Root.Q<Button>("Fan +").enabledInHierarchy,"MAX defrost holds fan controls");
            Tap("Dock · Toggle front max defrost");Check(player.State.Get("fan")=="3"&&player.State.Get("vent")=="Feet","Restored air setup");
            yield return new WaitForEndOfFrame();Shot(1,"05 Air settings");
            PathThrough("Navigation","Start route");Check(player.State.Flag("driverNav"),"Route sent to driver");
            Tap("Zoom in");Check(player.Cabin.MapZoom>1,"Zoom took effect");yield return new WaitForEndOfFrame();
            PanMap();Tap("Recenter map");Check(player.Cabin.MapZoom==1&&player.Cabin.MapPan.sqrMagnitude<1,"Recentered map");
            yield return new WaitForSecondsRealtime(.23f);yield return new WaitForEndOfFrame();Shot(1,"06 Navigation");
            PathThrough("Settings","System information","Demo controls","Road scenario","Drive · 60 km/h","Settings","System information","Demo controls","Signals & lamps","Left","High beam","Settings","System information","Demo controls","Inject a fault","Oil pressure low","Dock · Open climate");
            Check(player.State.Flag("left")&&player.State.Flag("high")&&player.State.Flag("redFault"),"Independent lamps and priority alert");
            yield return new WaitForSecondsRealtime(.25f);while(Time.unscaledTime%1f>.38f)yield return null;yield return new WaitForEndOfFrame();
            Shot(0,"07 Road instruments");Shot(1,"08 Warning during climate");
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset","Engine control","Drive modes");
            player.FilmClock=true;
            string movieFolder=System.IO.Path.Combine(directory,"frames");Directory.CreateDirectory(movieFolder);
            var small=new RenderTexture(1280,480,0,RenderTextureFormat.ARGB32);small.Create();
            void WriteFrame(int frameIndex){
                var old=RenderTexture.active;Graphics.Blit(displayTargets[0],small);var frame=Read(small);byte[] jpg=frame.EncodeToJPG(85);Destroy(frame);RenderTexture.active=old;
                File.WriteAllBytes(System.IO.Path.Combine(movieFolder,frameIndex.ToString("0000")+".jpg"),jpg);
            }
            for(int f=0;f<47;f++){
                if(f==18)Tap("Apply Track");yield return new WaitForEndOfFrame();WriteFrame(f);
            }
            Check(player.State.Flag("trackMode")&&player.State.Scene=="track","Confirmed track mode");
            yield return new WaitForSecondsRealtime(.4f);yield return new WaitForEndOfFrame();Shot(1,"09 Track session");
            PathThrough("Settings","System information","Demo controls","Vehicle inputs","Start driving simulator");Check(player.State.LiveDrive,"Real-time fixture");
            bool crossed=false,drop=false;double before=0;
            for(int f=0;f<182;f++){
                if(f==11){Pedal(true);Check(player.State.ThrottleHeld,"Native accelerator press");}
                if(f==91){before=double.Parse(player.State.Get("rpm").Replace(",",""));Check(before>=CockpitState.RedlineRpm,"Reached calibrated redline");Shot(0,"10 Redline");Tap("Shift up");}
                if(f==112){double now=double.Parse(player.State.Get("rpm").Replace(",",""));drop=now<before-450;}
                if(f==142){Pedal(false);Check(!player.State.ThrottleHeld,"Released throttle");}
                yield return new WaitForEndOfFrame();
                if(player.State.Get("rpm")=="8,000")crossed=true;
                WriteFrame(47+f);
            }
            Check(crossed&&drop&&player.State.Get("gear")=="2","Limiter and post-shift speed response");
            Shot(0,"11 Track instruments");
            Tap("Stop driving simulator");
            if(player.State.LiveDrive){
                var start=Time.realtimeSinceStartup;
                while(player.State.Get("speed")!="0"&&Time.realtimeSinceStartup-start<12)yield return null;
                Tap("Stop driving simulator");
            }
            Check(!player.State.LiveDrive&&player.State.Flag("park"),"Park at end of rehearsal");
            PathThrough("Settings","System information","Demo controls","Inject a fault","Core data lost","Home");
            Check(player.State.Get("speed")=="—"&&player.Cabin.Root.Query<Label>().ToList().Exists(l=>l.text=="Instrument data unavailable"),"Unknown input has its own parked screen");
            yield return new WaitForEndOfFrame();Shot(0,"12 Unavailable instruments");
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset","Engine control");
            yield return new WaitForSecondsRealtime(.85f);yield return new WaitForEndOfFrame();Shot(1,"13 Parked running");
            PathThrough("Plan route","Start route","Settings","System information","Demo controls","Road scenario","Drive · 60 km/h","Home");
            Check(!player.Cabin.Root.Q<Button>("Engine control").enabledInHierarchy,"Ignition stays visible and locked while moving");
            yield return new WaitForEndOfFrame();Shot(1,"14 Driving home");
            PathThrough("Settings","System information","Demo controls","Inject a fault","GPS unavailable");
            double lastPosition=player.State.RouteMetres;
            yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();Shot(1,"15 GPS lost");
            Check(lastPosition==player.State.RouteMetres,"GPS loss preserves last known position");
            PathThrough("End route","Keep route");
            Check(player.State.Scene=="gps","Keep route returns to signal loss");
            PathThrough("Settings","System information","Demo controls","Inject a fault","Restore GPS","Settings","System information","Demo controls","Road scenario","Reach destination");
            yield return new WaitForEndOfFrame();Shot(1,"16 Arrival");
            PathThrough("Settings","System information","Demo controls","Road scenario","Park vehicle","Home","Engine control","Stop engine");
            Check(!player.State.Flag("engine"),"Park and stop after arrival");
            yield return new WaitForEndOfFrame();Shot(1,"17 Stopped");
            player.FilmClock=false;small.Release();Destroy(small);
        }
    }
}
