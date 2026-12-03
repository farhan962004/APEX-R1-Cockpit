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
        readonly ClusterIllumination illumination = new();
        readonly List<PanelSettings> panels = new List<PanelSettings>();
        static readonly string[] Preferences = new[] { "cabin", "cabinF", "motion", "bright", "clockMode", "distanceUnit", "balance", "stereoPan", "bass", "lowMid", "mid", "highMid", "treble", "volume", "homeStartup" }
            .Concat(CockpitState.LightingPreferences).Concat(CockpitState.MusicPreferences).ToArray();
        CockpitState state;
        AudioSource media;
        CabinEqualizer tone;
        string audibleSource, audibleTitle;
        int lastPlaybackRevision;
        bool playbackRequested, recordingStarted;
        float elapsed;
        bool proofRun,monitorProof,galleryRun;
        string ownerPreferencePrefix;
        string preferencePrefix => state?.TransientVisitor==true ? null : ownerPreferencePrefix;
        internal bool FilmClock;
        internal enum PreviewMode { SideBySide, Instruments, Companion, InCar, Stacked }
        PreviewMode currentPreview;
        internal bool UsesMonitorDesk => previewLayout!=null && currentPreview==PreviewMode.SideBySide;
        DesktopDriveDesk driveDesk;
        Action<PreviewMode> previewLayout;
        InteriorPreview desktopInterior;
        public CockpitState State => state;
        internal IReadOnlyList<PanelSettings> Panels => panels;
        internal StudioSurface Cabin => surfaces.Find(s => !s.Instrument);
        internal StudioSurface Instruments => surfaces.Find(s => s.Instrument);
        static bool Argument(string value) => Array.IndexOf(Environment.GetCommandLineArgs(),value)>=0;
        const int ScreenWidth=1920, ScreenHeight=720, PreviewGap=12;

        void Start()
        {
            proofRun=Argument("-r1-gallery")||Argument("-r1-verify-output");
            galleryRun=Argument("-r1-gallery");
            monitorProof=Argument("-r1-monitor-proof");
            // Cross-launch verification uses disposable keys so a demo run preserves the owner's settings.
            bool profileProof=proofRun && (Argument("-r1-flow=profile-save") || Argument("-r1-flow=profile-load"));
            ownerPreferencePrefix=profileProof ? "R1.JourneyProof." : proofRun ? null : "R1.";
            state=new CockpitState(JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text));
            state.TouchWorkshop=Argument("-r1-touch-workshop");
            if(preferencePrefix!=null)
                foreach(var key in Preferences)
                    if(PlayerPrefs.HasKey(preferencePrefix+key))state.Set(key,PlayerPrefs.GetString(preferencePrefix+key));
            InitializeOwnerMemory();
            state.Set("tempUnit",state.Flag("cabinF")?"°F":"°C");state.Refresh();
            if(FindAnyObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            var musicBus=new GameObject("Cabin media");
            musicBus.transform.SetParent(transform,false);
            media=musicBus.AddComponent<AudioSource>();media.playOnAwake=false;media.loop=true;media.spatialBlend=0;
            tone=musicBus.AddComponent<CabinEqualizer>();tone.Apply(state);
            bool gallery=galleryRun;
            bool dual=!Application.isEditor && Display.displays.Length>1 && Argument("-r1-dual") && !Argument("-r1-window");
            if(!Application.isEditor && Application.platform==RuntimePlatform.WindowsPlayer && !gallery && !proofRun)
            {
                Screen.fullScreenMode=dual?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            }
            if(gallery || dual)
            {
                if(dual && !gallery)Display.displays[1].Activate();
                MakePanel(0,true,false);MakePanel(1,false,true,dual && !gallery);
            }
            else
            {
                MakePanel(0,true,true);
                if(!proofRun && !Argument("-screen-width") && !Argument("-screen-height"))FitMonitorWindow();
            }
            Cabin?.UseStartupHomePage(state.HomeStartupPage);
            InitializeMonitorWelcome();
            Refresh();
        }
        static AudioClip MediaClip(string source, string title)
        {
            if (source == "FM radio")
            {
                return SessionRecording.Broadcast(title).Clip;
            }
            return SessionRecording.For(title)?.Clip;
        }
        void MakePanel(int display,bool driver,bool cabin,bool separateOperator=false)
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
            if(driver){instruments=StudioSurface.Box(wall,0,0,ScreenWidth,ScreenHeight);surfaces.Add(new StudioSurface(instruments,state,true,Dispatch,SetVolume,illumination));}
            if(cabin){
                companion=StudioSurface.Box(wall,0,0,ScreenWidth,ScreenHeight);
                var screen=new StudioSurface(companion,state,false,Dispatch,SetVolume,illumination);
                screen.SeekRecording=SeekLocalRecording;
                screen.UpdateSound=UpdateSound;
                surfaces.Add(screen);
            }
            BindMonitorKeyboard(root);
            if(paired) ConfigureDesktopPreview(root,wall,instruments,companion);
            else if(separateOperator)ConfigureDedicatedCompanion(root,wall);
            else root.RegisterCallback<GeometryChangedEvent>(e=>{
                if(e.newRect.width<=1 || e.newRect.height<=1)return;
                float scale=Mathf.Min(e.newRect.width/ScreenWidth,e.newRect.height/ScreenHeight);
                wall.style.scale=new Scale(new Vector3(scale,scale,1));
                wall.style.left=(e.newRect.width-ScreenWidth*scale)/2;
                wall.style.top=(e.newRect.height-ScreenHeight*scale)/2;
            });
        }
        internal void Dispatch(string action)
        {
            if(HandleMonitorWelcomeAction(action))return;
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
            {
                bool returning = action is "Cockpit back" or "Keep route" or "Keep engine running" or "Keep timing" or "Keep results" or "Keep phone" or "Keep valet on" or "Cancel";
                bool sectionShortcut = action is "Home" or "Open apps" or "Navigation" or "Dock · Open media" or "Open phone" or "Settings";
                Cabin?.SetPageDirection(returning ? -1 : sectionShortcut ? 0 : 1);
            }
            SyncOutput(action,before);
        }
        void SyncOutput(string action,string before,bool rebuildCabin=true)
        {
            RememberPairing(action);
            tone.Apply(state);
            string source = state.Get("source"), title = state.Get("song");
            bool changedClip = !media.clip || source != audibleSource || title != audibleTitle || state.PlaybackRevision != lastPlaybackRevision;
            if (changedClip)
            {
                if (audibleSource == "Library" && source != "Library" && media.clip)
                    state.RecordDepartureSample(audibleTitle,media.timeSamples);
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
            if (changedClip && source == "Library" && media.clip)
            {
                int sample = state.TakeListeningPosition();
                if (sample >= 0) media.timeSamples = Mathf.Clamp(sample,0,media.clip.samples-1);
            }
            if (changedClip || !play) recordingStarted = false;
            playbackRequested = play;
            SyncPlaybackPosition();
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
            UpdateMonitorInput();
            driveDesk?.Refresh();
            state.StepDrive(dt);
            UpdateParkingChime(dt);
            UpdateDriveSound(dt);
            TickMonitorWelcome(dt);
            elapsed+=dt;
            if(elapsed>=(state.LiveDrive?.032f:.1f)){
                state.Advance(elapsed);elapsed=0;
                if(playbackRequested!=(state.Flag("playing") && !state.Flag("callActive")))SyncOutput("Phone audio handoff",null,false);
                Refresh();
            }
            illumination.Advance(state,dt);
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
        void OnApplicationFocus(bool focused) => SetMonitorFocus(focused);
    }
}
