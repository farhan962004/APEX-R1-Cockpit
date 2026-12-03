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
        enum PreviewMode { SideBySide, Instruments, Companion, InCar, Stacked }
        Action<PreviewMode> previewLayout;
        InteriorPreview desktopInterior;
        public CockpitState State => state;
        internal IReadOnlyList<PanelSettings> Panels => panels;
        internal StudioSurface Cabin => surfaces.Find(s => !s.Instrument);
        internal StudioSurface Instruments => surfaces.Find(s => s.Instrument);
        static bool Argument(string value) => Array.IndexOf(Environment.GetCommandLineArgs(),value)>=0;
        const int ScreenWidth=1920, ScreenHeight=720, PreviewGap=20, PreviewBarHeight=54;
        static readonly string[] PreviewLabels = { "Side by side  ·  F3", "Instruments  ·  F1", "Companion  ·  F2", "In car  ·  F4", "Stacked  ·  F5" };
        static readonly string[] CompactPreviewLabels = { "Side by side", "Driver", "Companion", "In car", "Stacked" };

        void Start()
        {
            proofRun=Argument("-r1-gallery")||Argument("-r1-verify-output");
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
            reveal=state.Get("motion")=="Reduced"?.8f:StudioSurface.WelcomeDuration;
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
            var wall=StudioSurface.Box(root,0,0,ScreenWidth,ScreenHeight);
            wall.style.transformOrigin=new TransformOrigin(Length.Percent(0),Length.Percent(0));
            bool paired=driver&&cabin;
            if (paired) desktopInterior = new InteriorPreview(wall, state);
            VisualElement instruments=null,companion=null;
            if(driver){instruments=StudioSurface.Box(wall,0,0,ScreenWidth,ScreenHeight);surfaces.Add(new StudioSurface(instruments,state,true,Dispatch,SetVolume));}
            if(cabin){
                companion=StudioSurface.Box(wall,0,0,ScreenWidth,ScreenHeight);
                var screen=new StudioSurface(companion,state,false,Dispatch,SetVolume);
                screen.SeekRecording=SeekLocalRecording;
                screen.UpdateSound=UpdateSound;
                surfaces.Add(screen);
            }
            var mode=PreviewMode.SideBySide;
            if (paired && Argument("-r1-interior")) mode=PreviewMode.InCar;
            else if (paired && Argument("-r1-stacked")) mode=PreviewMode.Stacked;
            Label previewTitle=null;
            var buttons=new List<Button>();
            void Arrange(float w,float h){
                if(w<=1||h<=1||float.IsNaN(w)||float.IsNaN(h))return;
                float usable=Mathf.Max(1,h-(paired?PreviewBarHeight:0));
                bool inCar=paired && mode==PreviewMode.InCar;
                if (paired) desktopInterior.Show(inCar);
                bool sideBySide=paired && mode==PreviewMode.SideBySide;
                bool stacked=paired && mode==PreviewMode.Stacked;
                float wide=inCar ? InteriorPreview.Width : sideBySide ? 2*ScreenWidth+PreviewGap : ScreenWidth;
                float high=inCar ? InteriorPreview.Height : stacked ? 2*ScreenHeight+PreviewGap : ScreenHeight;
                wall.style.width=wide;wall.style.height=high;
                if(instruments!=null){
                    instruments.style.display=paired&&mode==PreviewMode.Companion?DisplayStyle.None:DisplayStyle.Flex;
                    if(inCar)InteriorPreview.FitGlass(instruments,true);
                    else InteriorPreview.PlaceSurface(instruments,0,0);
                }
                if(companion!=null){
                    companion.style.display=paired&&mode==PreviewMode.Instruments?DisplayStyle.None:DisplayStyle.Flex;
                    if(inCar)InteriorPreview.FitGlass(companion,false);
                    else InteriorPreview.PlaceSurface(companion,sideBySide?ScreenWidth+PreviewGap:0,stacked?ScreenHeight+PreviewGap:0);
                }
                if(previewTitle!=null)previewTitle.style.display=w<860?DisplayStyle.None:DisplayStyle.Flex;
                float scale=Mathf.Min(w/wide,usable/high);
                wall.style.scale=new Scale(new Vector3(scale,scale,1));wall.style.left=(w-wide*scale)/2;wall.style.top=(usable-high*scale)/2;
                bool compact=w<710;
                for(int i=0;i<buttons.Count;i++){
                    var button=buttons[i];
                    button.text=compact?CompactPreviewLabels[i]:PreviewLabels[i];
                    button.style.paddingLeft=button.style.paddingRight=compact?4:14;
                    button.style.backgroundColor=i==(int)mode?new Color(.21f,.27f,.21f):Color.clear;
                    button.style.color=i==(int)mode?new Color(.84f,.93f,.57f):Color.white;
                }
            }
            root.RegisterCallback<GeometryChangedEvent>(e=>Arrange(e.newRect.width,e.newRect.height));
            if(paired){
                previewLayout=pick=>{
                    mode=pick;Arrange(root.contentRect.width,root.contentRect.height);
                };
                var bar=new VisualElement();bar.name="Desktop preview controls";bar.style.position=Position.Absolute;bar.style.bottom=0;bar.style.left=0;bar.style.right=0;bar.style.height=PreviewBarHeight;
                bar.style.flexDirection=FlexDirection.Row;bar.style.justifyContent=Justify.Center;bar.style.alignItems=Align.Center;bar.style.backgroundColor=new Color(.055f,.074f,.078f);root.Add(bar);
                previewTitle=new Label("Desktop preview");previewTitle.style.fontSize=14;previewTitle.style.color=new Color(.66f,.72f,.72f);previewTitle.style.marginRight=18;bar.Add(previewTitle);
                for(int i=0;i<PreviewLabels.Length;i++){
                    var pick=(PreviewMode)i;var b=new Button(()=>previewLayout(pick)){text=PreviewLabels[i],name="Preview "+i,tooltip=PreviewLabels[i]};b.style.height=36;b.style.fontSize=15;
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
            SyncPlaybackPosition();
            if(action=="Replay startup"&&state.Scene=="startup")
                reveal=state.Get("motion")=="Reduced"?.8f:StudioSurface.WelcomeDuration;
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
        void SyncPlaybackPosition()
        {
            state.ClipSeconds=media&&media.clip?media.clip.length:0;
            state.PlaybackSeconds=state.Get("source")=="Library" && state.QueueFinished ? state.ClipSeconds : media&&media.clip?media.time:0;
            state.PlaybackPosition=state.ClipSeconds>0 ? state.PlaybackSeconds/state.ClipSeconds : 0;
        }
        void Refresh()
        {
            SyncPlaybackPosition();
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
                if(Input.GetKeyDown(KeyCode.F1))previewLayout(PreviewMode.Instruments);
                if(Input.GetKeyDown(KeyCode.F2))previewLayout(PreviewMode.Companion);
                if(Input.GetKeyDown(KeyCode.F3))previewLayout(PreviewMode.SideBySide);
                if(Input.GetKeyDown(KeyCode.F4))previewLayout(PreviewMode.InCar);
                if(Input.GetKeyDown(KeyCode.F5))previewLayout(PreviewMode.Stacked);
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
            if(state.Scene=="startup"&&((reveal-=dt)<=0 || !state.VerifiedPark || state.Flag("redFault") || state.Flag("caution")))state.Ready();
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
