using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // Runs only from a distribution explicitly launched with -r1-gallery <output folder>.
    public sealed partial class StudioPlaybackProof : MonoBehaviour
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
            if (id=="Engine control" && !player.State.Flag("engine") && !player.State.Starting)
            {
                // The accessible switch path asks for a second activation. Touch timing is exercised separately.
                using var confirm=NavigationSubmitEvent.GetPooled();
                confirm.target=button;button.SendEvent(confirm);
            }
            player.Cabin.Refresh();player.Instruments.Refresh();
        }
        void PathThrough(params string[] actions){foreach(string action in actions)Tap(action);}
        void Pedal(bool down,string id="Accelerator pedal")
        {
            var b=Find(id);var input=new Event(){type=down?EventType.MouseDown:EventType.MouseUp,button=0,mousePosition=b.worldBound.center};
            if(down){using(var ev=PointerDownEvent.GetPooled(input)){ev.target=b;b.SendEvent(ev);}}
            else{using(var ev=PointerUpEvent.GetPooled(input)){ev.target=b;b.SendEvent(ev);}}
        }
        static void CheckMapFrame(VisualElement page, bool overview)
        {
            Check(page != null, "Expected the selected Home page");
            var viewport = page.Q<VisualElement>(overview ? "Route overview viewport" : "Route follow viewport");
            Check(viewport != null, overview ? "Parked route overview" : "Moving vehicle follow");
            var car = viewport.Q<VisualElement>("Vehicle map marker");
            var flag = viewport.Q<VisualElement>("Destination map flag");
            Rect frame = viewport.worldBound;
            Check(car != null && flag != null && frame.width > 0, "Survey markers have rendered");
            Vector2 centre = car.worldBound.center;
            float radius = Vector2.Distance(car.LocalToWorld(Vector2.zero), car.LocalToWorld(Vector2.right * (car.layout.width * .44f)));
            Check(frame.Contains(centre - Vector2.one * radius) && frame.Contains(centre + Vector2.one * radius),
                "Vehicle entirely visible in " + viewport.name + ": " + car.worldBound + " in " + frame);
            if (overview)
                Check(frame.Contains(flag.worldBound.min) && frame.Contains(flag.worldBound.max),
                    "Destination flag entirely visible in parked overview: " + flag.worldBound + " in " + frame);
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
        static void Pointer(VisualElement element,EventType type,Vector2 position)
        {
            var input=new Event{type=type,button=0,mousePosition=position};
            if(type==EventType.MouseDown){
                using var e=PointerDownEvent.GetPooled(input);e.target=element;element.SendEvent(e);
            }else if(type==EventType.MouseDrag){
                using var e=PointerMoveEvent.GetPooled(input);e.target=element;element.SendEvent(e);
            }else{
                using var e=PointerUpEvent.GetPooled(input);e.target=element;element.SendEvent(e);
            }
        }
        void ActivateAtCentre(string id)
        {
            var button=Find(id);var centre=button.worldBound.center;
            var hit=button.panel.Pick(centre);
            Check(hit==button || (hit!=null && button.Contains(hit)),
                id+" centre obscured by "+hit?.name+" at "+centre);
            // Submit through the native control after hit testing its visible centre.
            // The off-screen display panel has no operating-system mouse cursor.
            Tap(id);
        }
        IEnumerable TapHomeControl(string id)
        {
            var button=Find(id);
            var viewport=player.Cabin.Root.Q<VisualElement>("Home pages");
            var point=button.worldBound.center;
            var hit=button.panel.Pick(point);
            Check(viewport!=null && viewport.Contains(button) && (hit==button || (hit!=null && button.Contains(hit))),
                id+" is under the contact");
            Pointer(hit,EventType.MouseDown,point);
            yield return null;
            Pointer(viewport,EventType.MouseUp,point);
            yield return new WaitForSecondsRealtime(.2f);
            yield return new WaitForEndOfFrame();
        }
        IEnumerator TouchJourney()
        {
            var model=player.State;
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
            yield return new WaitForEndOfFrame();yield return null;
            CheckMapFrame(player.Cabin.Root.Q<VisualElement>("Home content Overview"), true);
            ActivateAtCentre("Home page Journey");
            for(int i=0;i<18;i++)yield return null;
            var widgets=player.Cabin.Root.Q<VisualElement>("Home pages");
            Check(widgets.Q<VisualElement>("Home content Journey")!=null,"Journey is a full Home page");
            yield return new WaitForEndOfFrame();
            CheckMapFrame(widgets.Q<VisualElement>("Home content Journey"), true);
            Shot(1,"25 Home Journey");
            var centre=widgets.worldBound.center;var left=widgets.LocalToWorld(new Vector2(110,150));
            var origin=widgets.panel.Pick(centre);
            Pointer(origin,EventType.MouseDown,centre);Pointer(origin,EventType.MouseDrag,left);Pointer(widgets,EventType.MouseUp,left);
            for(int i=0;i<24;i++)yield return null;
            Check(model.Scene=="home" && player.Cabin.Root.Q<VisualElement>("Home content Cabin")!=null,
                "Swipe from "+origin?.name+" must open Cabin; scene "+model.Scene+", selected "+
                player.Cabin.Root.Query<VisualElement>().ToList().Find(e=>e.name!=null && e.name.StartsWith("Home content "))?.name);
            yield return new WaitForEndOfFrame();Shot(1,"26 Home Cabin");
            foreach(var frame in TapHomeControl("Widget Now playing"))yield return frame;
            Check(model.Scene=="media","Cabin's Now Playing tile opens the player");
            Tap("Cockpit back");
            Check(model.Scene=="home" && player.Cabin.Root.Q<VisualElement>("Home content Cabin")!=null,"Back restores the same Home page");
            yield return new WaitForEndOfFrame();
            foreach(var frame in TapHomeControl("Home music library"))yield return frame;
            Check(model.Scene=="collection","A direct finger tap opens the native music browser");
            Tap("Cockpit back");
            Check(model.Scene=="home" && player.Cabin.Root.Q<VisualElement>("Home content Cabin")!=null,
                "One Back returns from the music shortcut to its widget page");
            Tap("Widget Climate");Check(model.Scene=="climate" && player.Cabin.Root.Q<Button>("Warmer")!=null,"Home cabin tile opens Climate comfort");
            PathThrough("Air settings","Open apps","Climate");
            Check(player.Cabin.Root.Q<Button>("Warmer")!=null,"An explicit app visit reopens Comfort after a prior Airflow visit");
            Tap("Cockpit back");Check(model.Scene=="apps","Back returns to the launcher that opened Climate");
            PathThrough("Climate","Air settings","Home","Home page Cabin","Widget Climate");
            Check(player.Cabin.Root.Q<Button>("Warmer")!=null,"An explicit Home visit reopens Comfort");
            Tap("Cockpit back");Check(model.Scene=="home","Climate returns to the cabin tile");
            Tap("Home page Overview");Tap("Dock · Open media");
            PathThrough("APEX Sessions","Night Vector","Next");
            Check(model.Get("song")=="Coastline","Next skips to the next local recording");
            Tap("Previous");Check(model.Get("song")=="Night Vector","Previous returns to the preceding recording");
            PathThrough("APEX Sessions","Coastline");
            yield return new WaitForEndOfFrame();
            Check(model.Scene=="media"&&model.Get("song")=="Coastline"&&model.Flag("playing"),"Playing selected local recording");
            var slider=player.Cabin.Root.Q<VisualElement>("Dock volume slider");
            var low=slider.LocalToWorld(new Vector2(12,36));
            var high=slider.LocalToWorld(new Vector2(12+(slider.contentRect.width-80)*.75f,36));
            Pointer(slider,EventType.MouseDown,low);Pointer(slider,EventType.MouseDrag,high);Pointer(slider,EventType.MouseUp,high);
            Check(model.Get("volume")=="75%","Continuous finger volume, got "+model.Get("volume"));
            yield return new WaitForEndOfFrame();Shot(1,"18 APEX Sessions");
            Tap("FM radio");Check(model.Flag("playing") && model.Get("song")=="Coastline","Browsing stations preserves playing media");
            Tap("Cockpit back");Check(model.Scene=="media","Entering FM from the player returns to the player");
            PathThrough("FM radio","Back to Now Playing");
            Check(model.Get("volume")=="75%" && model.Get("song")=="Coastline","Source browsing is reversible");
            Tap("Dock · Mute media");Check(model.Get("volume")=="0%","Mute zeroes output");
            Tap("Dock · Mute media");Check(model.Get("volume")=="75%","Unmute restores the chosen volume");
            yield return new WaitForEndOfFrame();
            var scrub=player.Cabin.Root.Q<VisualElement>("Audio scrubber");
            var at=scrub.LocalToWorld(new Vector2(6+(scrub.contentRect.width-12)*.57f,22));
            Pointer(scrub,EventType.MouseDown,at);Pointer(scrub,EventType.MouseUp,at);
            yield return new WaitForSecondsRealtime(.16f);
            Check(model.PlaybackPosition>.5f && model.PlaybackPosition<.8f,"Scrubbing moves the actual playhead");
            PathThrough("FM radio","93.9 FM","Next");
            Check(model.Get("song")=="98.7 FM","Next tunes the next preset");
            Tap("Previous");Check(model.Get("song")=="93.9 FM","Previous tunes the preceding preset");
            PathThrough("FM radio","104.3 FM","Home","Dock · ›","Dock · Open media");
            Check(model.Get("song")=="93.9 FM","The Home dock wraps through FM presets");
            Tap("Play or pause");Check(!model.Flag("playing"),"Radio power turns audio off");
            Tap("Play or pause");Check(model.Flag("playing"),"Player power enables the current station");
            PathThrough("FM radio","98.7 FM");yield return new WaitForEndOfFrame();Shot(1,"19 FM tuner");
            PathThrough("APEX Sessions","Afterglow","Home","Engine control");
            while(model.Starting)yield return null;
            yield return new WaitForEndOfFrame();Shot(1,"20 Music on Home");
            PathThrough("Plan route","Search places","Destination query","Find R","Find I");
            yield return new WaitForEndOfFrame();Shot(1,"21 Destination search");
            PathThrough("Place Ridge Overlook","Route back to results","Place Ridge Overlook","Route details");
            yield return new WaitForEndOfFrame();Shot(1,"27 Route itinerary");
            PathThrough("Close route details","Start route");
            Check(model.Flag("driverNav")&&model.Get("routeDistance")=="0.9 km","Search selects alternate route");
            Tap("Simulation strip");yield return new WaitForEndOfFrame();
            ActivateAtCentre("Sim Drive");yield return new WaitForEndOfFrame();
            Check(model.LiveDrive,"Touch selects Drive");
            Pedal(true,"Sim Throttle");Check(model.ThrottleHeld,"Strip accelerator captures touch");
            for(int i=0;i<22;i++)yield return null;
            var engineSpeaker=player.transform.Find("Simulated V8")?.GetComponent<AudioSource>();
            Check(engineSpeaker && engineSpeaker.isPlaying, "The independent engine channel follows the live drive");
            var throttleButton=Find("Sim Throttle");
            var lighterTouch=throttleButton.LocalToWorld(throttleButton.layout.size*.5f+new Vector2(0,71));
            Pointer(throttleButton,EventType.MouseDrag,lighterTouch);
            model.StepDrive(.15);
            Check(Math.Abs(model.AppliedThrottle-.4)<.025,"A captured drag feathers the actual accelerator to 40 percent");
            Pointer(throttleButton,EventType.MouseUp,lighterTouch);
            Check(!model.ThrottleHeld,"Releasing beyond the strip clears the pedal");
            PathThrough("Sim Gearbox","Sim Shift up");Check(model.Get("transmission")=="Manual"&&model.Get("gear")=="2","Manual gear from strip");
            PathThrough("Sim Gearbox","Sim Faster","Sim Faster","Dock · Open climate");
            Check(model.LiveDrive&&model.SpeedTarget>15&&model.Get("transmission")=="Automatic","Target survives app change");
            Pedal(true,"Sim Brake");Check(model.BrakeHeld&&!model.SpeedTarget.HasValue,"Brake overrides speed hold");
            yield return null;Pedal(false,"Sim Brake");
            PathThrough("Sim Faster","Sim Faster","Sim Signals","Sim Oil temp 132°C","Sim Signals","Sim Oil pressure low");
            Check(model.Scene=="climate"&&model.Flag("redFault")&&model.Flag("caution"),"Critical and advisory retained on Climate");
            yield return new WaitForEndOfFrame();Shot(0,"22 Oil warning instruments");Shot(1,"23 Driving controls over Climate");
            PathThrough("Air settings","Read warning details");Check(model.Scene=="alerts","Warning inspection from a live cabin task");
            Tap("Cockpit back");Check(model.Scene=="climate" && player.Cabin.Root.Q<Button>("Fan level 4")!=null,"Back restores the airflow subpage");
            PathThrough("Sim Signals","Sim Restore oil signals","Sim Signals","Sim Rain · 12°C","Sim Close","Outside conditions");
            yield return new WaitForEndOfFrame();
            Check(model.Scene=="weather"&&model.Get("weather").Contains("Rain"),"Rain fixture reaches weather");Shot(1,"24 Wet test grounds");
            Tap("Simulation strip");PathThrough("Sim Faster","Sim Signals","Sim Approach");
            float deadline=Time.realtimeSinceStartup+32;
            while((!model.Flag("arrived")||!model.CanPark)&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(model.Flag("arrived")&&model.CanPark,"Touch approach stops at Ridge Overlook; speed "+model.Get("speed"));
            PathThrough("Sim Drive","Sim Close","Home");yield return new WaitForEndOfFrame();
            Check(model.Flag("park")&&model.Get("homeAction")=="View trip","Parked alternate arrival has trip summary");
            Tap("Plan route");Check(model.Scene=="tripReport","Trip summary opens");
            PathThrough("Navigation","New destination");
            yield return new WaitForEndOfFrame();
            Find("Place APEX Test Circuit");
            PathThrough("Place APEX Test Circuit","Home","Engine control","Stop engine");
            Check(!model.Flag("engine"),"Touch drive ends shut down");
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
        IEnumerator AudioJourney()
        {
            var model = player.State;
            bool Visible(string name) => player.Instruments.Root.Q<VisualElement>(name).style.display.value == DisplayStyle.Flex;
            PathThrough("Dock · Open media", "Audio sound settings");
            Check(model.Scene == "audio", "Sound opens the equalizer from the player in Park");
            PathThrough("Cockpit back", "APEX Sessions", "Coastline");
            Check(model.Scene == "media" && model.Flag("playing"), "Selecting a recording opens Now Playing");
            yield return new WaitForEndOfFrame();
            Shot(1, "Audio menu");
            ActivateAtCentre("Play next recording");
            Check(model.Get("song") == "Afterglow", "Up next plays the displayed recording");
            Tap("Repeat recording");
            player.SeekLocalRecording(.99f);
            yield return new WaitForSecondsRealtime(.7f);
            Check(model.Get("song") == "Afterglow" && model.PlaybackPosition < .5f, "Repeat one loops the real clip");
            Tap("Repeat recording");
            player.SeekLocalRecording(.99f);
            Tap("FM radio");
            float timeout = Time.realtimeSinceStartup + 4;
            while (model.Get("song") == "Afterglow" && Time.realtimeSinceStartup < timeout) yield return null;
            Check(model.Get("song") == SessionRecording.Following("Afterglow").Title && model.Scene == "radio", "Natural completion advances the local programme while browsing FM");
            PathThrough("98.7 FM", "Home", "Engine control");
            while (model.Starting) yield return null;
            Check(Visible("Driver outside weather") && !Visible("Driver now playing"), "Park keeps weather");
            PathThrough("Simulation strip", "Sim Drive", "Sim Faster", "Sim Faster", "Sim Close");
            Check(Visible("Driver now playing") && !Visible("Driver outside weather") &&
                player.Instruments.Root.Q<VisualElement>("Driver now playing").Query<Label>().ToList().Exists(label => label.text == "98.7 FM"),
                "Drive with FM displays the selected frequency");
            var interrupted=model.LibraryBookmark;
            Check(interrupted!=null,"The FM switch kept the last local master");
            PathThrough("Dock · Open media","APEX Sessions",interrupted.Title);
            Check(model.Get("song")==interrupted.Title && model.Flag("playing"),"Quick play resumes the recording actually shown while driving");
            timeout = Time.realtimeSinceStartup + 5;
            while (!model.Flag("moving") && Time.realtimeSinceStartup < timeout) yield return null;
            Check(model.Flag("moving"), "Road simulation is moving during playback");
            yield return new WaitForSecondsRealtime(.8f);
            yield return new WaitForEndOfFrame();
            Shot(0, "Driver now playing");
            Tap("Play or pause");
            Check(Visible("Driver outside weather") && !Visible("Driver now playing"), "Pausing restores weather");
            PathThrough("Dock · Open climate", "Dock · Play or pause");
            Check(Visible("Driver now playing"), "Music remains on the cluster in Climate");
            PathThrough("Simulation strip", "Sim Signals", "Sim Oil pressure low");
            Check(Visible("Driver warning") && !Visible("Driver now playing"), "Warning has priority over audio");
            PathThrough("Sim Signals", "Sim Restore oil signals", "Sim Close");
            Check(Visible("Driver now playing"), "Clearing the fault restores the playing session");
        }

        IEnumerator CallPlaybackJourney()
        {
            var model=player.State;
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset",
                "Open apps","Phone","Manage devices","Pair new device","R1 demo phone","Codes match");
            PathThrough("Dock · Open media","APEX Sessions","Coastline","Repeat recording");
            player.SeekLocalRecording(.25f);
            yield return new WaitForSecondsRealtime(.2f);
            PathThrough("APEX Sessions","Open apps","Phone","Call circuit desk");
            yield return new WaitForSecondsRealtime(.18f);
            float pausedAt=model.PlaybackSeconds;
            Check(model.Flag("wasPlaying")&&!model.Flag("playing")&&pausedAt>0,"Call holds the interrupted recording's playhead");

            PathThrough("Open apps","Media");
            Check(model.Scene=="media" && player.Cabin.Root.Q<Button>("Audio view call")!=null &&
                player.Cabin.Root.Q<Button>("Next")==null,"Audio explains its interruption without exposing music transport");
            Tap("Cockpit back");
            Check(model.Scene=="apps","Back returns to Apps after opening its paused Audio tile");
            Tap("Cockpit back");
            Check(model.Scene!="collection" && model.Scene!="media","History keeps interrupted audio behind the call");
            PathThrough("Home","Dock · Open media");
            Check(model.Scene=="media" && player.Cabin.Root.Q<Button>("Dock · ›")==null,"The audio rail shows its held source without skip transport");
            PathThrough("Navigation");
            Check(model.Scene=="nav" && model.Flag("callActive"),"Map remains available from Audio during a call");
            PathThrough("Settings","Wireless devices","Manage phone");
            Check(!player.Cabin.Root.Q<Button>("Use for audio").enabledInHierarchy,"An active hands-free call owns the Bluetooth audio route");
            Tap("Dock · Play or pause");
            Check(model.Scene=="call","The dock returns to Call from device settings");
            foreach(string action in new[]{"Next","Dock · ›","Repeat recording","Play next recording","Afterglow","104.3 FM"})model.Press(action);
            yield return new WaitForSecondsRealtime(.25f);
            Check(model.Get("source")=="Library" && model.Get("song")=="Coastline" && model.Flag("repeatOne") &&
                !model.Flag("playing") && Mathf.Abs(model.PlaybackSeconds-pausedAt)<.1f,"Call keeps source, queue policy and real playback position");
            Tap("End call");
            yield return new WaitForSecondsRealtime(.35f);
            Check(model.Flag("playing") && model.Get("song")=="Coastline" && model.PlaybackSeconds>pausedAt,
                "Hanging up resumes the original clip from its interrupted position");
            PathThrough("Dock · Play or pause","Call circuit desk","End call");
            Check(!model.Flag("playing"),"Ending a call preserves music that was already paused");
            PathThrough("Call circuit desk","Settings","Wireless devices","Manage phone","Connect / disconnect");
            Check(!model.Flag("phone") && !model.Flag("callActive") && !model.Flag("playing"),
                "Disconnecting the phone ends the call and leaves the cabin quiet");
        }

        IEnumerator SavedProfile(bool save)
        {
            if(save){
                PathThrough("Settings","System information","Demo controls","Reset simulation","Reset","Open apps","Cabin lighting","Ambient preset Ultraviolet","Ambient doors",
                    "Open driver profile","Home start Journey","Home");
            }
            yield return new WaitForEndOfFrame();
            Check(player.State.HomeStartupPage=="Journey" && player.Cabin.Root.Q<VisualElement>("Home content Journey")!=null,
                save ? "Choosing Journey applies it to Home" : "Relaunch opens the owner's chosen Home page");
            Check(player.State.Get("ambientPreset")=="Ultraviolet" && !player.State.Flag("ambientDoors"),
                "The owner's cabin palette and zones persist across player launches");
            if(save)PathThrough("Dock · Open media","APEX Sessions","Recording options Blue Hour","Save to favourites","Save to my mix","Home");
            Check(player.State.Get("musicFavourites")=="Blue Hour" && player.State.Get("musicMix")=="Blue Hour",
                "Both personal music lists persist with the owner across player launches");
            if(save)
            {
                PathThrough("Home","Settings","Wireless devices","Pair new device","R1 demo phone","Codes match");
                PathThrough("Open apps","Phone","Phone contacts","Favourite contact ridge","Call contact ridge");
                player.State.Advance(4);player.Cabin.Refresh();Tap("End call");
                PathThrough("Navigation","Search places","Place Ridge Overlook","Save road destination","Home","Engine control");
                yield return new WaitForSecondsRealtime(.9f);
                PathThrough("Settings","System information","Demo controls","Road scenario","Drive · 60 km/h");
                player.State.Advance(3);
                PathThrough("Settings","System information","Demo controls","Road scenario","Park vehicle","Home","Engine control","Stop engine");
            }
            Check(player.State.Flag("paired") && (save || !player.State.Flag("phone")) && player.State.PreviousTrip.HasValue &&
                player.State.PreviousTrip.Value.Distance>0 && player.State.PreviousTrip.Value.EndedUtc>0,
                "The owner's paired phone and last drive persist; a relaunch requires a fresh device connection");
            VerifyOwnerDirectories(save);
            if(!save)PathThrough("Open driver profile","Home start Overview");
        }
        IEnumerator Run()
        {
            Directory.CreateDirectory(directory);yield return null;
            player=FindAnyObjectByType<CockpitPlayer>();Check(player!=null&&player.Panels.Count==2,"Two independent native panels");
            for(int i=0;i<2;i++){var rt=new RenderTexture(1920,720,24,RenderTextureFormat.ARGB32);rt.Create();displayTargets[i]=rt;player.Panels[i].targetTexture=rt;}
            float readyDeadline=Time.realtimeSinceStartup+10;
            while(player.State.Scene=="startup" && Time.realtimeSinceStartup<readyDeadline)yield return null;
            yield return new WaitForEndOfFrame();
            string flow=Array.Find(Environment.GetCommandLineArgs(),arg=>arg.StartsWith("-r1-flow="));
            if(flow!=null){
                player.FilmClock=true;
                IEnumerator selected=flow.Substring(9) switch {
                    "phone-road"=>PhoneNavigationJourney(),
                    "presentation-review"=>PresentationReview(),
                    "booth-special"=>BoothVehicleJourney(),
                    "booth-consistency"=>BoothConsistency(),
                    "cluster-material"=>ClusterMaterialJourney(),
                    "cockpit-film"=>PairedCockpitFilm(),
                    "audio"=>AudioJourney(),"calls"=>CallPlaybackJourney(),"conditions"=>ConditionsJourney(),"navigation"=>MapJourney(),"home"=>TouchJourney(),"services"=>ServiceJourney(),"track"=>TrackJourney(),"parking"=>ParkingJourney(),
                    "interaction"=>InteractionJourney(),
                    "music-library"=>MusicLibraryJourney(),
                    "listening-drive"=>ListeningDriveJourney(),
                    "soundstage"=>SoundstageJourney(),
                    "presentation"=>PresentationDriveJourney(),
                    "fit"=>DisplayFitJourney(),"trip"=>TripJourney(),
                    "lighting"=>CabinLightJourney(),
                    "profile-save"=>SavedProfile(true),"profile-load"=>SavedProfile(false),
                    _=>throw new ArgumentException("Unknown cockpit flow "+flow)
                };
                while(selected.MoveNext())yield return selected.Current;
                player.FilmClock=false;yield break;
            }
            if(!player.State.TouchWorkshop)
            {
                player.FilmClock=true;
                foreach(Func<IEnumerator> journey in new Func<IEnumerator>[] {ListeningDriveJourney,PhoneNavigationJourney,ClusterMaterialJourney})
                {
                    player.enabled=true;
                    player.State.Reset();player.State.Ready();player.Cabin.ResetPresentationView();
                    player.Dispatch("Home");player.Cabin.Refresh();player.Instruments.Refresh();
                    var run=journey();
                    while(run.MoveNext())yield return run.Current;
                }
                player.enabled=true;player.FilmClock=false;
                Debug.Log("APEX CLEAN COCKPIT GALLERY VERIFIED");yield break;
            }
            Check(player.State.Scene=="home","Parked home");Shot(1,"01 Parked home");Shot(0,"02 Parked instruments");
            PathThrough("Engine control","Open apps");yield return new WaitForSecondsRealtime(.23f);yield return new WaitForEndOfFrame();
            CheckAppGrid();Shot(1,"03 App library");
            PathThrough("Climate","Warmer","Auto");Check(player.State.Get("cabin")=="22"&&player.State.Get("automatic")=="Auto","Climate temperature and Auto");
            yield return new WaitForSecondsRealtime(.24f);yield return new WaitForEndOfFrame();Shot(1,"04 Climate");
            PathThrough("Air settings","Fan level 3","Feet");Check(player.State.Get("vent")=="Feet","Air direction");
            Tap("Dock · Toggle front max defrost");Check(player.State.Flag("defrost")&&!player.Cabin.Root.Q<Button>("Fan level 3").enabledInHierarchy,"MAX defrost holds fan controls");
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
                if(f==142){Pedal(false);Check(!player.State.ThrottleHeld,"Released throttle");}
                yield return new WaitForEndOfFrame();
                WriteFrame(47+f);
                if(!crossed && player.State.Get("gear")=="1" && player.State.Get("rpm")=="8,000" &&
                    player.State.EngineSpeedRpm>=CockpitState.LimiterRpm-1 && player.State.ExactSpeedKph>63.99){
                    crossed=true;before=player.State.EngineSpeedRpm;
                    Shot(0,"10 Redline");Tap("Shift up");
                }else if(crossed && !drop && player.State.Get("gear")=="2" && player.State.CanShiftUp &&
                    player.State.ExactSpeedKph>0 && player.State.EngineSpeedRpm<before-450)drop=true;
            }
            Check(crossed&&drop&&player.State.Get("gear")=="2","Limiter and post-shift speed response");
            Shot(0,"11 Track instruments");
            Tap("Stop driving simulator");
            if(player.State.LiveDrive){
                var start=Time.realtimeSinceStartup;
                while(!player.State.CanPark&&Time.realtimeSinceStartup-start<12)yield return null;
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
            yield return new WaitForEndOfFrame();
            CheckMapFrame(player.Cabin.Root.Q<VisualElement>("Home content Overview"), false);
            Shot(1,"14 Driving home");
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
            var touch=TouchJourney();
            while(touch.MoveNext())yield return touch.Current;
            foreach(IEnumerator journey in new[]{ServiceJourney(),TrackJourney(),CabinLightJourney(),ParkingJourney(),CallPlaybackJourney(),ConditionsJourney(),MapJourney(),InteractionJourney(),DisplayFitJourney(),TripJourney(),MusicLibraryJourney(),SoundstageJourney(),PresentationDriveJourney()})
                while(journey.MoveNext())yield return journey.Current;
            player.FilmClock=false;small.Release();Destroy(small);
        }
    }
}
