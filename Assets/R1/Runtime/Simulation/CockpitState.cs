using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Apex.R1
{
    [Serializable] public sealed class StateField { public string key, value; }
    [Serializable] public sealed class CockpitLayer
    {
        public string t, id, bind, show, value, texture, fill, color, align, style;
        public float x, y, w, h, size, spacing;
        public bool condensed, chart, blink;
        public int command;
    }
    [Serializable] public sealed class CockpitView { public string id; public CockpitLayer[] nodes; }
    [Serializable] public sealed class CockpitDocument { public StateField[] defaults; public CockpitView[] scenes; }

    // Both display surfaces read this instance. The simulator owns time and vehicle inputs.
    public sealed partial class CockpitState
    {
        private readonly CockpitDocument document;
        private readonly Dictionary<string,string> fields = new Dictionary<string,string>();
        private readonly Dictionary<string,CockpitView> views;
        private readonly List<double> completedLaps = new List<double>();
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private double odometer, lapSeconds;
        private double ignitionRemaining;
        private double ignitionCatch;
        private const double CatchDuration=1.15;
        public enum PresentationStep { Drive, Arrive, Park, Reset }
        private int ignitionCommand;
        public bool Starting => ignitionRemaining > 0;
        public float IgnitionProgress => (float)(1 - ignitionRemaining / .6);
        private string driverViewBeforeHandoff;
        private string guidanceBeforeConfirmation;
        private string taskBeforeReverse;
        private bool startNewTripOnIgnition;
        public string Scene { get; private set; }
        public double RouteMetres { get; private set; }
        public double MapMetres { get; private set; }
        internal DateTime? LastValidFixUtc { get; private set; }
        internal string LastFixTime => ObservationTime(LastValidFixUtc);
        internal bool PositionAvailable => Flag("nav") && !Flag("gpsLost");
        public bool VerifiedPark => Flag("core") && !Flag("coreLost") && Flag("park") && Get("gear") == "P" &&
            Get("speed") == "0" && !Flag("moving");
        internal bool InstrumentRetryRequested { get; private set; }
        internal bool InstrumentFeedAvailable
        {
            get
            {
                if (!Flag("core") || Flag("coreLost") ||
                    !int.TryParse(Get("speed"), NumberStyles.None, Invariant, out int speed)) return false;
                string gear = Get("gear");
                if (gear == "P") return VerifiedPark;
                if (Flag("park") || speed > 0 && !Flag("moving")) return false;
                return gear is "N" or "R" or "D" || int.TryParse(gear, NumberStyles.None, Invariant, out int selected) && selected >= 1 && selected <= 8;
            }
        }
        void RetryInstrumentFeed()
        {
            // The simulator (or a future vehicle adapter) owns every instrument sample.
            InstrumentRetryRequested = !InstrumentFeedAvailable;
            if (!InstrumentRetryRequested) Scene = "home";
        }
        bool fitRequested, presenterFit;
        internal bool CanUseAlignment => VerifiedPark && Scene != "startup" && !Starting &&
            !ClusterInterruption.HasValue && !Flag("alerts");
        internal bool CanCheckDisplayFit => (Scene == "demo" || presenterFit) && CanUseAlignment;
        internal bool DisplayFitOpen => fitRequested && CanCheckDisplayFit;
        internal void SetDisplayFit(bool open)
        {
            fitRequested = open && CanCheckDisplayFit;
            if (!fitRequested) presenterFit = false;
        }
        internal void OpenPresenterAlignment() { presenterFit = CanUseAlignment; SetDisplayFit(true); }
        public bool ShowRoadGuidance => Flag("guide") && Flag("driverNav");
        internal bool CanPrepareTiming => VerifiedPark && CanStartTrackTimer;
        internal bool RouteToTimingConfirmation => Scene == "endRoute" && guidanceBeforeConfirmation == "track";
        internal float PlaybackPosition { get; set; }
        internal float PlaybackSeconds, ClipSeconds;
        // Native-only cabin pages share the utility screen's global rail and dock actions.
        public CockpitView View(string key) => views[key == "cabinLighting" ? "weather" : IsMusicPage(key) && key.StartsWith("music", StringComparison.Ordinal) ? "collection" : key];
        public string Get(string key) => key != null && fields.TryGetValue(key, out var value) ? value : "";
        public bool Flag(string key) => Get(key) == "true";
        public void Set(string key, string value)
        {
            if (key == "engine" && value == "true" && !Flag("engine") && startNewTripOnIgnition)
            {
                trip = default;
                sampledSinceAdvance = 0;
                startNewTripOnIgnition = false;
            }
            if (value == "true" && ((key == "guest" || key == "valet") && Flag("engine") ||
                key == "engine" && (Flag("guest") || Flag("valet"))))
                trip.Private = true;
            fields[key] = value;
            if (key == "weather") RecordWeatherSample(value);
        }
        private void Flag(string key, bool value) => Set(key, value ? "true" : "false");
        public bool IsTelltaleLit(string key)
        {
            if(!InstrumentFeedAvailable)
                return key is "brake" or "hot" ? Flag(key) : key=="oil" && (Flag("oil")||Flag("redFault"));
            if (Flag(key)) return true;
            bool check = Flag("lampTest");
            return key switch {
                // This V8 simulator proves these five warning lamps during ignition.
                "abs" or "airbag" or "battery" or "oil" or "mil" => check || Starting,
                "left" or "right" or "high" or "parkLamp" or "belt" or "brake" or "esc" or
                "passenger" or "tpms" or "door" or "hot" or "lowFuel" => check,
                _ => false
            };
        }

        void RecordTravel(double metres)
        {
            if (metres <= 0) return;
            AddTripDistance(metres);
            // The simulated car keeps travelling while the receiver holds its last fix.
            // A car running a closed-circuit session no longer follows the surveyed road.
            bool guiding=Flag("guide");
            if (Get("gearLabel")=="DRIVE" && OnMappedRoadNetwork && (guiding || Get("session") is not ("Armed" or "Timing")))
            {
                double end=guiding?Destination.Metres:CircuitDirectory.Apex.RoadDestination.Metres;
                roadPoseMetres=Math.Min(end,roadPoseMetres+metres);
                if(guiding && PositionAvailable) RouteMetres=roadPoseMetres;
            }
        }

        void AddTripDistance(double metres)
        {
            trip.Distance += metres;
            odometer += metres / 1000;
        }

        void SamplePosition()
        {
            if (!PositionAvailable) return;
            if(OnMappedRoadNetwork)
            {
                MapMetres=roadPoseMetres;
                if(Flag("guide"))RouteMetres=MapMetres;
                LocateOnRoadRoute();
            }
            LastValidFixUtc = DateTime.UtcNow;
        }
        private int Number(string key) => int.TryParse(Get(key), out var n) ? n : 0;
        public CockpitState(CockpitDocument doc)
        {
            document = doc;
            views = doc.scenes.ToDictionary(view => view.id);
            Reset();
        }
        internal bool TransientVisitor { get; private set; }

        internal void PrepareNextVisitor()
        {
            // Keep the display accessible at the stand. Personal, trip and test state starts fresh.
            string motion=Get("motion"), brightness=Get("bright");
            TransientVisitor=true;
            Reset();
            Set("motion",motion);Set("ownerMotion",motion);Set("bright",brightness);
            Refresh();
        }
        public void Reset()
        {
            fitRequested=presenterFit=false;
            if (!TransientVisitor && !Flag("guest") && !Flag("valet")) OwnerHistoryReset?.Invoke();
            ExitDrive();ResetParking(true);returnPages.Clear();ResetServiceIntent();
            previousTrip = null; trip = default; sampledSinceAdvance = 0; startNewTripOnIgnition = false; taskBeforeReverse = null;
            ignitionRemaining=ignitionCatch=0;
            InstrumentRetryRequested=false;
            FuelPercent=65;RunMetres=0;Destination=GroundsStop.Places[0];lastCompletedStop=null;
            fields.Clear();
            foreach (var field in document.defaults) Set(field.key, field.value);
            ResetMusicLibrary();
            ResetConditions();
            ResetThermals();
            ResetCabinLighting();
            ResetDirectory();
            Set("homeStartup","Overview");
            guestDisplayDefaults=CurrentDisplayAndSound();
            Scene = "startup";
            beforeWelcome = null;
            PrepareWelcome(false);
            driverViewBeforeHandoff = null;
            guidanceBeforeConfirmation = null;
            odometer = 12480; roadPoseMetres=routeOriginMetres=lastRouteLength=MapMetres=RouteMetres=lapSeconds=0; completedLaps.Clear();ResetTimingLine();
            positionCircuit = null;
            SelectedCircuit = CircuitDirectory.Apex;
            ClearTimingMeasurements();
            ManualTimingStart = false;
            LastValidFixUtc = null;
            SamplePosition();
            Refresh();
        }
        public void Ready() { if (Scene=="startup") Scene="home"; }
        void ApplyInteraction(string name)
        {
            const string homeChoice="Home start ";
            if(name.StartsWith(homeChoice,StringComparison.Ordinal)){
                SelectHomeStartupPage(name.Substring(homeChoice.Length));
                return;
            }
            if (Scene == "track" && (name == "Arm timing" || name == "Start manual timer"))
            {
                if (!CanStartTrackTimer) { Scene = TrackStopWarning!=null ? "alerts" :
                    !InstrumentFeedAvailable || !AtSelectedCircuit || Flag("guide") || !PerformanceThermallyReady || Flag("pause") ? "track" : "trackGate"; return; }
                ManualTimingStart = name == "Start manual timer";
                if (Flag("guide")) { guidanceBeforeConfirmation = "track"; Scene = "endRoute"; return; }
            }
            if (Scene == "endRoute" && RouteToTimingConfirmation && name == "End route" && !CanPrepareTiming)
            {
                guidanceBeforeConfirmation = null;
                Scene = TrackStopWarning!=null ? "alerts" : "track";
                return;
            }
            if (DirectoryAction(name) || CabinLightCommand(name) || SoundCommand(name)) return;
            if (Scene == "roadBench" && TryConditionsFixture(name)) return;
            if (OpenWeatherCircuit(name)) return;
            if (Scene == "apps" && name == "Warnings") { Scene = "alerts"; return; }
            if (Scene == "home" && name == "Home trip summary")
            {
                Scene = VerifiedPark ? "tripReport" : "parkOnly";
                Refresh();
                return;
            }
            if(ParkingAction(name) || TryBrowseAudio(name) || TryCrossTimingLine(name))return;
            if(Scene=="home" && (name=="Home music library" || name=="Home FM presets" || name=="Home phone")){
                if(name=="Home phone"){ApplyInteraction("Open apps");if(Scene=="apps")ApplyInteraction("Phone");}
                else{ApplyInteraction("Dock · Open media");if(Scene=="media")ApplyInteraction(name=="Home music library"?"APEX Sessions":"FM radio");}
                return;
            }
            if(name=="Choose drive preset"){Scene="preset";Refresh();return;}
            if(name=="Open driver profile"){Scene=VerifiedPark?"profile":"parkOnly";Refresh();return;}
            if (Scene=="climate" && name.StartsWith("Cabin target ",StringComparison.Ordinal) &&
                int.TryParse(name.Substring(12),out int targetCelsius) && targetCelsius>=16 && targetCelsius<=28)
            {
                Set("cabin",targetCelsius.ToString(Invariant)); Refresh(); return;
            }
            if(Scene=="climate" && (name=="Seat Off"||name=="Seat Low"||name=="Seat High")){
                Set("seatHeat",name.Substring(5));Refresh();return;
            }
            if(Scene=="climate" && name.StartsWith("Fan level ",StringComparison.Ordinal) && !Flag("defrost") &&
                int.TryParse(name.Substring(10),out int level) && level>=0 && level<=5){
                Set("fan",level.ToString(Invariant));Set("automatic","Manual");Refresh();return;
            }
            if(name=="New destination" && Flag("arrived") && VerifiedPark){
                Flag("arrived",false); RouteMetres=0; Set("routeState","No route"); Scene="nav"; Refresh(); return;
            }
            if((name=="Plan route" || name=="View completed trip") && Flag("arrived") && VerifiedPark &&
                (name=="View completed trip" || Get("homeAction")=="View trip")){
                Scene="tripReport"; Refresh(); return;
            }
            if(Scene=="vehicleBench"&&DriveAction(name))return;
            if(name=="Auto" && Scene=="climate" && !Flag("defrost"))
            {
                string memory="manualFan"+CurrentListener;
                bool automatic=Get("automatic")=="Auto";
                if(!automatic) Set(memory,Get("fan"));
                Set("automatic",automatic?"Manual":"Auto");
                if(automatic && Get(memory).Length!=0) Set("fan",Get(memory));
                Refresh();
                return;
            }
            var hit = View(Scene).nodes.FirstOrDefault(n => n.t=="hit" && n.id==name && (string.IsNullOrEmpty(n.show)||Flag(n.show)));
            if(name=="End route" && Scene=="gps" && Flag("guide")){
                guidanceBeforeConfirmation=Scene; Scene="endRoute"; return;
            }
            if (hit==null) return;
            if ((name is "Engine control" or "Stop engine" or "Start route" or "Apply Road" or "Apply Track" or "Command test") && !VerifiedPark)
            { Scene = "parkOnly"; return; }
            if ((name is "Start route" or "Drive · 60 km/h") && !PositionAvailable)
            { Scene = "gps"; return; }
            if ((name=="Start route" || name=="Drive · 60 km/h" && !Flag("guide")) && ForwardRouteIssue.Length!=0) return;
            if(name=="Engine control" && !Flag("engine") && VerifiedPark){
                if(!Starting&&!HasStopWarning){ ignitionRemaining=.6; ignitionCommand=hit.command; }
                return;
            }
            var previousScene = Scene;
            var previousSession = Get("session");
            bool hadGuidance=Flag("guide");
            if (ParkingActive && name == "Select Park" && !CanPark) return;
            if (LiveDrive && (name=="Park vehicle" || name=="P" || name=="R" || name=="N") && !CanPark) return;
            if (LiveDrive && name=="Reach destination") { Operate("Approach"); return; }
            if(name is "Core data lost" or "Simulate startup failure")
            {
                InstrumentRetryRequested=false;
                ignitionRemaining=ignitionCatch=0;
                ExitDrive();
            }
            if(name=="Park vehicle"||name=="Drive · 60 km/h"||name=="Load track setup"||name=="P"||name=="R"||name=="N"||name=="D"||name=="Reach destination")ExitDrive();
            if ((name=="R"||name=="D") && !Flag("engine")) { Scene="selectorGate"; return; }
            if (name=="Reset" && Scene=="reset") { Reset(); Ready(); return; }
            if ((name=="Use for audio"||name=="Bluetooth audio"||name=="Wireless devices") && Flag("valet")) { Scene="valetBlock"; return; }
            var previousDriverView = Get("driverView");
            var leavingRecording = Get("source") == "Library" ? SessionRecording.For(Get("song")) : null;
            ApplyCommand(hit.command);
            ObserveThermalFixture(name);
            if (name == "R" && Scene == "reverse") RememberReverseTask(previousScene);
            if (previousScene == "reverse" && name == "Select Park" && VerifiedPark) ReturnFromReverse();
            if (previousScene == "stop" && name == "Stop engine" && !Flag("engine"))
            {
                CloseDrive();
            }
            if (Get("source") == "Bluetooth" && (name=="Previous" || name=="Next" || name=="Dock · ›"))
                Set("artist","R1 demo phone");
            if (previousScene != "reverse" && ParkingActive) ResetParking();
            if (name == "Show on driver" && Flag("guide") && previousDriverView != "Navigate" && Get("driverView") == "Navigate")
                driverViewBeforeHandoff = previousDriverView;
            else if (previousDriverView != Get("driverView") || previousScene == "view" && name == "Navigate")
                driverViewBeforeHandoff = null;

            if (Scene == "endRoute" && previousScene != "endRoute")
                guidanceBeforeConfirmation = previousScene;
            if (previousScene == "endRoute")
            {
                bool armTiming = guidanceBeforeConfirmation == "track";
                guidanceBeforeConfirmation = null;
                if (name == "Keep route") Scene = armTiming ? "track" : CurrentVersionOf("nav");
                if (name == "End route" && Scene == "nav")
                {
                    if (driverViewBeforeHandoff != null && Get("driverView") == "Navigate")
                        Set("driverView", driverViewBeforeHandoff);
                    driverViewBeforeHandoff = null;
                    RouteMetres = 0;
                    if (armTiming)
                    {
                        Scene = "track";
                        ApplyInteraction(ManualTimingStart ? "Start manual timer" : "Arm timing");
                        return;
                    }
                    Scene = CurrentVersionOf("nav");
                }
            }
            if(name=="Navigation"&&Scene=="navActive"&&Flag("mapFollow"))Scene="follow";
            if(previousScene=="vehicleBench"&&Scene!="vehicleBench")SetPedals(false,false);
            if (name=="Start route" && Scene=="navActive") { BeginRoadGuidance();
                if(previousDriverView!="Navigate"){ driverViewBeforeHandoff=previousDriverView; Set("driverView","Navigate"); } }
            if (name=="Drive · 60 km/h")
            {
                if(!hadGuidance)BeginRoadGuidance();
                Set("trip",Destination.Name);
                StageRouteAt(routeOriginMetres+600);
            }
            if (name=="Reach destination" && Scene=="arrived") FinishRoute();
            if (name == "Restore GPS") SamplePosition();
            if ((name=="Park vehicle"||name=="Select Park") && previousSession=="Timing") { Set("session","Finished");Flag("runningLap",false); }
            if (name.StartsWith("Speed ",StringComparison.Ordinal) && Flag("moving") && Get("gearLabel")=="DRIVE" && Get("transmission")=="Automatic")
            {
                int speed=Number("speed");Set("gear",Math.Min(8,1+speed/22).ToString());
                Set("rpm",(Math.Round((1500+(speed%22)*85)/100.0)*100).ToString("N0",Invariant));
            }
            if (name=="Manual gear +" && Flag("moving") && Get("gearLabel")=="DRIVE") Set("gear",Math.Clamp(Number("gear"),1,Math.Min(8,2+Number("speed")/22)).ToString());
            if(previousScene=="climate" && !Flag("defrost") && (name=="Face"||name=="Feet"||name=="Glass"))
                Set("automatic","Manual");
            CompleteServiceAction(previousScene,name);
            RememberAudioSource(leavingRecording);
            Refresh();
        }
        public bool Present(PresentationStep step)
        {
            if(step==PresentationStep.Reset){Reset();Ready();return true;}
            switch (step)
            {
                case PresentationStep.Drive:
                    if (!Flag("guide") || !Flag("nav") || Flag("pause") || !Operate("Drive")) return false;
                    SpeedTarget = 60; Scene = "follow"; Refresh(); return true;
                case PresentationStep.Arrive: return Operate("Approach");
                case PresentationStep.Park:
                    bool returningFromReverse = ParkingActive;
                    if (!Operate("Park")) return false;
                    if (!returningFromReverse) Scene = "home";
                    Refresh(); return true;
                default: return false;
            }
        }
        public void Advance(double seconds)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds)) return;
            AdvancePhoneSession(seconds);
            AdvanceThermals(seconds);
            double tripSeconds = Starting ? Math.Max(0, seconds - ignitionRemaining) : seconds;
            if(ignitionCatch>0 && seconds>0){
                if(!Flag("core")||!Flag("engine")||Get("gearLabel")=="DRIVE"||LiveDrive)ignitionCatch=0;
                else{
                    ignitionCatch=Math.Max(0,ignitionCatch-seconds);
                    double t=ignitionCatch/CatchDuration;
                    Set("rpm",(Math.Round((900+1900*t*t)/50)*50).ToString("N0",Invariant));
                    Flag("rpmIdle",ignitionCatch==0);
                }
            }
            if(Starting && seconds>0){
                if(!VerifiedPark||HasStopWarning||Flag("engine"))ignitionRemaining=0;
                else{
                    ignitionRemaining=Math.Max(0,ignitionRemaining-seconds);
                    if(!Starting){
                        string currentPage=Scene;
                        ApplyCommand(ignitionCommand);
                        Scene=currentPage;
                        ignitionCatch=CatchDuration;
                        Set("rpm","2,800");
                        Flag("rpmIdle",false);
                        Refresh();
                    }
                }
            }
            if (TrackCountdownActive && (Flag("pause") || !Flag("core") || !Flag("engine"))) Refresh();
            if (seconds <= 0 || Flag("pause")) return;
            AdvanceTripClock(tripSeconds);
            if (!Flag("core") || !Flag("engine")) { SamplePosition(); return; }
            if (Flag("guide") && PositionAvailable && Get("gearLabel") == "DRIVE" &&
                RouteMetres >= Destination.Metres - 3 && !Flag("moving")) FinishRoute();
            SamplePosition();
            AdvanceTimingLine(seconds);
            Refresh();
        }
        public static string TimeText(double t)
        {
            long hundredths=(long)Math.Floor(Math.Max(0,t)*100+1e-8);
            return (hundredths/6000).ToString("00",Invariant)+":"+(hundredths/100%60).ToString("00",Invariant)+"."+
                (hundredths%100).ToString("00",Invariant);
        }
        internal VehicleWarning? CompanionWarning { get; private set; }

        public void Refresh()
        {
            Set("time",DateTime.Now.ToString(Get("clockMode")=="12 hour"?"h:mm tt":"HH:mm",Invariant));
            RefreshMusicAccess();
            RefreshAutomaticFan();
            if(!VerifiedPark)PhoneSection="Favourites";
            if (!CanCheckDisplayFit) fitRequested = false;
            if (!VerifiedPark)
            {
                Flag("lampTest",false);
                if (Scene == "stop") Scene = "home";
                else if (Scene == "lamps") Scene = "alerts";
                else if (ParkedSetup(Scene)) Scene = "parkOnly";
            }
            SyncLightingProfile();
            RefreshTimingValidity();
            if (RouteToTimingConfirmation && !CanPrepareTiming)
            {
                guidanceBeforeConfirmation = null;
                Scene = Flag("redFault") ? "alerts" : "track";
            }
            CompanionWarning = ClusterInterruption;
            Flag("alerts",CompanionWarning.HasValue);
            bool critical=CompanionWarning?.Level==WarningLevel.Stop, guide=Flag("guide"), parked=Flag("park"), engine=Flag("engine");
            bool map=!critical && (guide || Flag("moving") || Flag("arrived"));
            Flag("homeCritical",critical);Flag("homeMap",map);Flag("homeParked",!critical&&!map);
            Flag("homeStartPriority",!engine&&Flag("core")&&!critical);Flag("homeRoutePriority",!Flag("homeStartPriority"));
            if (guide && PositionAvailable)
            {
                double end=RouteMetres<900?900:RouteMetres<1700?1700:2400;
                end=Math.Min(end,Destination.Metres);
                Set("nextTurn",(end==Destination.Metres?"Arrive in ":RouteMetres<900?"Right in ":RouteMetres<1700?"Left in ":"Arrive in ")+NavigationDistance(Math.Max(10,end-RouteMetres)));
                Set("leg",RouteMetres<900?"Ridge Road":RouteMetres<1700?"Circuit Approach":"APEX Test Circuit");
                Set("dRoute",RouteDistance(Math.Max(0,Destination.Metres-RouteMetres)));
            }
            if (Flag("gpsLost")) { Set("nextTurn",guide?"Guidance paused":"Position unavailable");Set("leg","GPS unavailable");Set("dRoute","—"); }
            else if (!guide && !Flag("arrived")) { Set("nextTurn","Plan on companion");Set("leg","APEX Test Grounds");Set("dRoute","—"); }
            Set("satelliteLocation",Math.Round(MapMetres).ToString(Invariant));
            Set("tripDistance",RouteDistance(TripMetres));
            Set("odo",Math.Floor(odometer).ToString("N0",Invariant)+" km");
            Set("homeStage",critical?"DRIVER ACTION":Get("session")=="Timing"?"CLOSED COURSE":Flag("arrived")?"ARRIVAL":guide?"ROUTE GUIDANCE":"DEPARTURE");
            Set("homeHeadline",critical?"Stop safely":Get("session")=="Timing"?"Session in progress":Flag("arrived")?"Arrived at "+Destination.Name:guide?Destination.Name:parked?"Before you drive":"On the road");
            Set("homeStatus",!Flag("core")?"Vehicle data unavailable":guide?Get("nextTurn"):Get("engineText"));
            Set("homeStatusDetail",!Flag("core")?"Wait for instrument data":guide?Get("leg"):parked?"Park selected":Get("gearLabel")=="DRIVE"?"Drive selected":Get("gearLabel"));
            Set("homeMapTitle",Flag("gpsLost")?"Last known position":Flag("arrived")?"Arrived at "+Destination.Name:guide?"Route to "+Destination.Name:"Vehicle position");
            Set("homeCaption",Flag("valet")?"Valet privacy active":Get("account")+" · Driver profile");
            Set("homeAction",Get("session")=="Timing"||Get("session")=="Armed"?"View session":Get("session")=="Finished"&&parked?"View results":guide?"View route":Flag("arrived")&&parked?(Destination==GroundsStop.Places[0]?"Prepare track":"View trip"):"Plan route");
            Flag("driveView",Get("driverView")=="Drive");Flag("driverNav",Get("driverView")=="Navigate");Flag("powerView",Get("driverView")=="Powertrain");
            Flag("faceFlow",Get("vent")=="Face");Flag("feetFlow",Get("vent")=="Feet");Flag("glassFlow",Get("vent")=="Windshield");
            Set("phoneLabel",Flag("valet")?"Private":Flag("callActive")?"Call active":Flag("phone")?"R1 demo phone":"Connect a phone");
            Set("valetPhone",Flag("valet")?"Private while in valet":Get("phoneState"));
            if (CompanionWarning is VehicleWarning warning)
            {
                string name = WarningName(warning);
                string instruction = warning.Level == WarningLevel.Stop ? "Stop safely" :
                    warning.Key == "caution" ? (Flag("oilUnknown") ? "Reading unavailable" : Flag("cautionSeen") ? "Acknowledged" : "Reduce engine load") :
                    warning.Key == "coreLost" ? "Speed and gear unavailable" : "Check vehicle status";
                Set("alertTitle",name);
                Set("alertAdvice",WarningAdvice(warning));
                Set("banner",(IsLastReportedStop(warning)?"Last reported  ·  ":"")+name+"  ·  "+instruction);
            }
            else Set("banner","");
            if (!Flag("redFault") && !Flag("oil")) Set("pressure",engine?"325 kPa":"—");
            if (Flag("hasTrip") && lastCompletedStop!=null) Set("driveSummary",RouteDistance(lastRouteLength)+" to "+lastCompletedStop.Name);
            if (Flag("runningLap")) Set("lap",TimeText(lapSeconds));
            string session=Get("session");
            Flag("trackInstrument",Flag("trackMode")&&(session=="Timing"||session=="Finished"||session=="Armed"));
            Set("trackLabel",TrackCountdownActive?"STANDING START":ManualOutLap?"OUT LAP":session=="Timing"?(RehearsalLap?"REHEARSAL CLOCK":"CURRENT LAP"):session=="Finished"?"BEST COMPLETED LAP":"START / FINISH");
            Set("trackReading",TrackCountdownActive?TrackCountdownDisplay:ManualOutLap?TimeText(TrackElapsedSeconds):session=="Timing"?Get("lap"):session=="Finished"?Get("best"):session=="Armed"?"Armed":"—");
            Set("trackSub",TrackCountdownActive?"Hold stationary until GO":ManualOutLap?"Approaching start / finish":session=="Timing"?(RehearsalLap?"Operator crossing · practice only":"Lap "+(Number("laps")+1).ToString("00")+"  ·  S"+(CurrentSector+1)):
                session=="Finished"?Get("sessionReport"):session=="Armed"?"Waiting for the line":"");
            Set("tempDisplay",Flag("cabinF")?Math.Round(Number("cabin")*9.0/5+32).ToString(Invariant)+"°F":Get("cabin")+"°C");
            Set("routeDistance",RouteDistance(PlannedMetres));
        }
    }
}
