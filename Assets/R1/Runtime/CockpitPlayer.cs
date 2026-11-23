using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer : MonoBehaviour
    {
        readonly List<StudioSurface> surfaces = new List<StudioSurface>();
        readonly List<PanelSettings> panels = new List<PanelSettings>();
        static readonly string[] Preferences = new[] { "cabin", "cabinF", "motion", "bright", "clockMode", "distanceUnit", "balance", "stereoPan", "bass", "lowMid", "mid", "highMid", "treble", "volume", "homeStartup" }
            .Concat(CockpitState.LightingPreferences).Concat(CockpitState.MusicPreferences).ToArray();
        CockpitState state;
        AudioSource media;
        CabinEqualizer tone;
        string audibleSource, audibleTitle;
        int lastPlaybackRevision;
        bool playbackRequested, recordingStarted;
        float elapsed, reveal;
        bool proofRun;
        string preferencePrefix;
        internal bool FilmClock;
        Action<int> previewLayout;
        InteriorPreview desktopInterior;
        public CockpitState State => state;
        internal IReadOnlyList<PanelSettings> Panels => panels;
        internal StudioSurface Cabin => surfaces.Find(s => !s.Instrument);
        internal StudioSurface Instruments => surfaces.Find(s => s.Instrument);
        static bool Argument(string value) => Array.IndexOf(Environment.GetCommandLineArgs(),value)>=0;
        const int PreviewGap=20, PreviewBarHeight=54;
        bool deskSized;

        static void SizeDeskWindow(int mode)
        {
            int availableWidth=Mathf.Max(500,Display.main.systemWidth-80);
            int availableHeight=Mathf.Max(250,Display.main.systemHeight-110-PreviewBarHeight);
            float ratio=mode==0 ? (3840+PreviewGap)/720f : mode==3 ? InteriorPreview.Width/(float)InteriorPreview.Height : 1920f/720;
            int width=Mathf.Min(1720,availableWidth,Mathf.RoundToInt(availableHeight*ratio));
            Screen.SetResolution(width,Mathf.RoundToInt(width/ratio)+PreviewBarHeight,FullScreenMode.Windowed);
        }

        void Start()
        {
            proofRun=Argument("-r1-gallery")||Argument("-r1-verify-output");
            deskSized=!Application.isEditor && !proofRun && Argument("-r1-side-by-side");
            if (deskSized) SizeDeskWindow(0);
            // Cross-launch verification uses disposable keys so a demo run preserves the owner's settings.
            bool profileProof=proofRun && (Argument("-r1-flow=profile-save") || Argument("-r1-flow=profile-load"));
            preferencePrefix=profileProof ? "R1.JourneyProof." : proofRun ? null : "R1.";
            state=new CockpitState(JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text));
            if(preferencePrefix!=null)
                foreach(var key in Preferences)
                    if(PlayerPrefs.HasKey(preferencePrefix+key))state.Set(key,PlayerPrefs.GetString(preferencePrefix+key));
            state.Set("tempUnit",state.Flag("cabinF")?"°F":"°C");state.Refresh();
            if(FindAnyObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            var musicBus=new GameObject("Cabin media");
            musicBus.transform.SetParent(transform,false);
            media=musicBus.AddComponent<AudioSource>();media.playOnAwake=false;media.loop=true;media.spatialBlend=0;
            tone=musicBus.AddComponent<CabinEqualizer>();tone.Apply(state);
            if(Argument("-r1-gallery") || (!Application.isEditor && Display.displays.Length>1 &&
                !Argument("-r1-window") && !Argument("-r1-verify-output")))
            {
                if(Display.displays.Length>1 && !Argument("-r1-gallery"))Display.displays[1].Activate();
                MakePanel(0,true,false);MakePanel(1,false,true);
            }
            else MakePanel(0,true,true);
            Cabin?.UseStartupHomePage(state.HomeStartupPage);
            reveal=state.Get("motion")=="Reduced"?0.05f:1.35f;
            Refresh();
        }
        static AudioClip MediaClip(string source, string title)
        {
            if (source == "FM radio")
            {
                string recording = title switch { "98.7 FM" => "Coastline", "104.3 FM" => "Afterglow", _ => "Night Vector" };
                return SessionRecording.For(recording).Clip;
            }
            return SessionRecording.For(title)?.Clip;
        }
        void MakePanel(int display,bool driver,bool cabin)
        {
            var obj=new GameObject(driver?"Driver instrument display":"Companion touch display");obj.transform.SetParent(transform);
            var panel=ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("R1/CockpitTheme");
            panel.targetDisplay=display;panel.scaleMode=PanelScaleMode.ConstantPixelSize;panel.clearColor=true;panel.colorClearValue=Color.black;panels.Add(panel);
            var doc=obj.AddComponent<UIDocument>();doc.panelSettings=panel;
            var root=doc.rootVisualElement;root.style.flexGrow=1;root.style.backgroundColor=Color.black;
            var wall=StudioSurface.Box(root,0,0,1920,720);
            wall.style.transformOrigin=new TransformOrigin(Length.Percent(0),Length.Percent(0));
            bool paired=driver&&cabin;
            if (paired) desktopInterior = new InteriorPreview(wall, state);
            VisualElement instruments=null,companion=null;
            if(driver){instruments=StudioSurface.Box(wall,0,0,1920,720);surfaces.Add(new StudioSurface(instruments,state,true,Dispatch,SetVolume));}
            if(cabin){
                companion=StudioSurface.Box(wall,0,0,1920,720);
                var screen=new StudioSurface(companion,state,false,Dispatch,SetVolume);
                screen.SeekRecording=SeekLocalRecording;
                screen.UpdateSound=UpdateSound;
                surfaces.Add(screen);
            }
            int mode=paired && Argument("-r1-interior") ? 3 : 0;
            const int gap=PreviewGap, controlsHeight=PreviewBarHeight;
            Label previewTitle=null;
            var buttons=new List<Button>();
            void Arrange(float w,float h){
                if(w<=1||h<=1||float.IsNaN(w)||float.IsNaN(h))return;
                float usable=Mathf.Max(1,h-(paired?controlsHeight:0));
                bool inCar=paired&&mode==3;
                if (paired) desktopInterior.Show(inCar);
                bool both=paired&&mode==0;
                float wide=inCar ? InteriorPreview.Width : both ? 3840+gap : 1920;
                float high=inCar ? InteriorPreview.Height : 720;
                wall.style.width=wide;wall.style.height=high;
                if(instruments!=null){
                    instruments.style.display=paired&&mode==2?DisplayStyle.None:DisplayStyle.Flex;
                    if(inCar)InteriorPreview.FitGlass(instruments,true);
                    else InteriorPreview.PlaceSurface(instruments,0,0);
                }
                if(companion!=null){
                    companion.style.display=paired&&mode==1?DisplayStyle.None:DisplayStyle.Flex;
                    if(inCar)InteriorPreview.FitGlass(companion,false);
                    else InteriorPreview.PlaceSurface(companion,both?1920+gap:0,0);
                }
                if(previewTitle!=null)previewTitle.style.display=w<710?DisplayStyle.None:DisplayStyle.Flex;
                float scale=Mathf.Min(w/wide,usable/high);
                wall.style.scale=new Scale(new Vector3(scale,scale,1));wall.style.left=(w-wide*scale)/2;wall.style.top=(usable-high*scale)/2;
                for(int i=0;i<buttons.Count;i++){buttons[i].style.backgroundColor=i==mode?new Color(.21f,.27f,.21f):Color.clear;buttons[i].style.color=i==mode?new Color(.84f,.93f,.57f):Color.white;}
            }
            root.RegisterCallback<GeometryChangedEvent>(e=>Arrange(e.newRect.width,e.newRect.height));
            if(paired){
                previewLayout=pick=>{
                    if(deskSized && mode!=pick)SizeDeskWindow(pick);
                    mode=pick;Arrange(root.contentRect.width,root.contentRect.height);
                };
                var bar=new VisualElement();bar.name="Desktop preview controls";bar.style.position=Position.Absolute;bar.style.bottom=0;bar.style.left=0;bar.style.right=0;bar.style.height=controlsHeight;
                bar.style.flexDirection=FlexDirection.Row;bar.style.justifyContent=Justify.Center;bar.style.alignItems=Align.Center;bar.style.backgroundColor=new Color(.055f,.074f,.078f);root.Add(bar);
                previewTitle=new Label("Desktop preview");previewTitle.style.fontSize=14;previewTitle.style.color=new Color(.66f,.72f,.72f);previewTitle.style.marginRight=18;bar.Add(previewTitle);
                string[] labels={"Both displays  ·  F3","Instruments  ·  F1","Companion  ·  F2","In car  ·  F4"};
                for(int i=0;i<labels.Length;i++){
                    int pick=i;var b=new Button(()=>previewLayout(pick)){text=labels[i],name="Preview "+pick};b.style.height=36;b.style.paddingLeft=14;b.style.paddingRight=14;b.style.fontSize=15;
                    b.style.backgroundImage=new StyleBackground(StyleKeyword.None);b.style.borderBottomWidth=b.style.borderTopWidth=b.style.borderLeftWidth=b.style.borderRightWidth=0;
                    b.style.borderBottomLeftRadius=b.style.borderBottomRightRadius=b.style.borderTopLeftRadius=b.style.borderTopRightRadius=7;buttons.Add(b);bar.Add(b);
                }
            }
        }
        internal void Dispatch(string action)
        {
            string before=state.Scene;
            string previousHome=state.HomeStartupPage;
            bool wasStarting=state.Starting;
            if(action.StartsWith("Sim/",StringComparison.Ordinal)) {
                if(!state.Operate(action.Substring(4)))return;
            } else state.Press(action);
            if (state.Scene == "climate" && CockpitState.OpensClimate(action))
                Cabin?.SetClimateTab(false);
            if(action=="Reset" && before=="reset")Cabin?.ResetPresentationView();
            if(previousHome!=state.HomeStartupPage)Cabin?.UseStartupHomePage(state.HomeStartupPage);
            if(!wasStarting&&state.Starting)PlayIgnitionCue();

            if (state.Scene != before)
                Cabin?.SetPageDirection(action is "Cockpit back" or "Keep route" or "Keep engine running" or "Cancel" ? -1 : 1);
            SyncOutput(action,before);
        }
        void SyncOutput(string action,string before,bool rebuildCabin=true)
        {
            tone.Apply(state);
            string source = state.Get("source"), title = state.Get("song");
            bool changedClip = !media.clip || source != audibleSource || title != audibleTitle || state.PlaybackRevision != lastPlaybackRevision;
            if (changedClip)
            {
                media.Stop();
                media.clip = MediaClip(source, title);
                audibleSource = source;
                audibleTitle = title;
                lastPlaybackRevision = state.PlaybackRevision;
            }
            media.loop = !state.QueuesRecordings;
            if(int.TryParse(state.Get("volume").TrimEnd('%'),out var level))media.volume=level/100f;
            media.panStereo=state.BalancePercent/100f;
            bool play = state.Flag("playing") && !state.Flag("callActive");
            if (play && (changedClip || !playbackRequested))
            {
                media.UnPause();
                if (!media.isPlaying && media.clip) media.Play();
            }
            else if (!play && playbackRequested) media.Pause();
            if (changedClip || !play) recordingStarted = false;
            playbackRequested = play;
            if(action=="Replay startup"&&state.Scene=="startup")reveal=1.35f;
            if(preferencePrefix!=null&&!state.Flag("guest")&&!state.Flag("valet")&&(before=="screen"||before=="profile"||before=="audio"||before=="climate"||before=="cabinLighting"||action=="Toggle music sync"||CockpitState.EditsMusicPreference(action)||action.StartsWith("Dock ·")||action=="Reset"))
            {
                foreach(var key in Preferences)PlayerPrefs.SetString(preferencePrefix+key,state.Get(key));
                PlayerPrefs.Save();
            }
            // UITK must finish dispatching pointer-up before a pressed element is replaced.
            bool preservePedal = state.LiveDrive && (action=="Shift up" || action=="Shift down") ||
                before == "reverse" && state.ParkingActive && (action.StartsWith("Park ",StringComparison.Ordinal) ||
                    action == "Camera signal");
            if (rebuildCabin && !preservePedal) Cabin?.RequestLayout();
        }
        void SetVolume(float value,bool commit)
        {
            int percent=Mathf.RoundToInt(Mathf.Clamp01(value)*100);
            state.Set("volume",percent+"%");media.volume=percent/100f;
            if(commit && preferencePrefix!=null && !state.Flag("guest") && !state.Flag("valet")) {
                PlayerPrefs.SetString(preferencePrefix+"volume",state.Get("volume"));PlayerPrefs.Save();
            }
        }
        void UpdateSound(int band,int value,bool commit)
        {
            if (!state.CanTuneSound) return;
            if (band < 0) state.SetStereoBalance(value); else state.SetBandLevel(band,value);
            tone.Apply(state);
            media.panStereo = state.BalancePercent / 100f;
            if (!commit || preferencePrefix==null || state.Flag("guest") || state.Flag("valet")) return;
            foreach (var key in band<0 ? new[] {"stereoPan","balance"} : new[] {CockpitState.ToneFields[band]})
                PlayerPrefs.SetString(preferencePrefix+key,state.Get(key));
            PlayerPrefs.Save();
        }
        void Refresh()
        {
            state.PlaybackSeconds=media&&media.clip?media.time:0;
            state.ClipSeconds=media&&media.clip?media.clip.length:0;
            state.PlaybackPosition=media&&media.clip&&media.clip.length>0 ? media.time/media.clip.length : 0;
            state.Set("time",DateTime.Now.ToString(state.Get("clockMode")=="12 hour"?"h:mm tt":"HH:mm"));
            foreach(var s in surfaces)s.Refresh();
        }
        void Update()
        {
            if(state==null)return;
            if (playbackRequested && media.isPlaying) recordingStarted = true;
            if (recordingStarted && !media.loop && !media.isPlaying && !AudioListener.pause)
            {
                recordingStarted = false;
                state.AdvanceSession();
                SyncOutput("Recording finished", null, state.Scene == "home" || CockpitState.IsMusicPage(state.Scene));
            }
            float dt=FilmClock?1f/24:Time.unscaledDeltaTime;
            state.SetMusicLevels(tone.BassPulse, tone.BodyPulse, media.isPlaying, dt);
            desktopInterior?.Animate(dt);
            if(previewLayout!=null&&!proofRun){
                if(Input.GetKeyDown(KeyCode.F1))previewLayout(1);
                if(Input.GetKeyDown(KeyCode.F2))previewLayout(2);
                if(Input.GetKeyDown(KeyCode.F3))previewLayout(0);
                if(Input.GetKeyDown(KeyCode.F4))previewLayout(3);
            }
            if(!proofRun&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))){
                if(Input.GetKeyDown(KeyCode.Alpha1))Presenter(CockpitState.PresentationStep.Drive);
                else if(Input.GetKeyDown(KeyCode.Alpha2))Presenter(CockpitState.PresentationStep.Arrive);
                else if(Input.GetKeyDown(KeyCode.Alpha3))Presenter(CockpitState.PresentationStep.Park);
                else if(Input.GetKeyDown(KeyCode.Backspace))Presenter(CockpitState.PresentationStep.Reset);
            }
            if((state.LiveDrive||state.ParkingActive)&&!proofRun){
                bool w=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow),b=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow);
                state.SetPedalDemand(w ? 1 : Cabin.AcceleratorDemand,b ? 1 : Cabin.ServiceBrakeDemand);
                if(Input.GetKeyDown(KeyCode.E))Dispatch("Sim/Shift up");
                if(Input.GetKeyDown(KeyCode.Q))Dispatch("Sim/Shift down");
            }
            state.StepDrive(dt);
            UpdateParkingChime(dt);
            UpdateDriveSound(dt);
            if(state.Scene=="startup"&&(reveal-=dt)<=0)state.Ready();
            elapsed+=dt;
            if(elapsed>=(state.LiveDrive?.032f:.1f)){state.Advance(elapsed);elapsed=0;Refresh();}
            foreach(var s in surfaces)s.Animate(dt);
        }
        void Presenter(CockpitState.PresentationStep step)
        {
            if(!state.Present(step))return;
            if(step==CockpitState.PresentationStep.Reset){
                media.Stop();
                Cabin?.ResetPresentationView();
            }
            SyncOutput("Presenter","demo");
            Refresh();
        }
        void OnDestroy(){foreach(var p in panels) if(p)Destroy(p);if(starterClip)Destroy(starterClip);if(parkingClip)Destroy(parkingClip);if(driveClip)Destroy(driveClip);}
        void OnApplicationFocus(bool focused){if(!focused){Cabin?.ReleaseOperatorPedals();state?.SetPedals(false,false);}}
    }
}
