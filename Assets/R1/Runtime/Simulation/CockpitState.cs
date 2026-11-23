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
        public string Scene { get; private set; }
        public double RouteMetres { get; private set; }
        internal float PlaybackPosition { get; set; }
        internal float PlaybackSeconds, ClipSeconds;
        public CockpitView View(string key) => views[key];
        public string Get(string key) => key != null && fields.TryGetValue(key, out var value) ? value : "";
        public bool Flag(string key) => Get(key) == "true";
        public void Set(string key, string value) => fields[key] = value;
        private void Flag(string key, bool value) => Set(key, value ? "true" : "false");
        private int Number(string key) => int.TryParse(Get(key), out var n) ? n : 0;
        public CockpitState(CockpitDocument doc)
        {
            document = doc;
            views = doc.scenes.ToDictionary(view => view.id);
            Reset();
        }
        public void Reset()
        {
            ExitDrive();ResetParking(true);returnPages.Clear();ResetServiceIntent();
            ignitionRemaining=ignitionCatch=0;
            FuelPercent=65;RunMetres=0;Destination=GroundsStop.Places[0];lastCompletedStop=null;
            fields.Clear();
            foreach (var field in document.defaults) Set(field.key, field.value);
            Set("homeStartup","Overview");
            Scene = "startup";
            driverViewBeforeHandoff = null;
            guidanceBeforeConfirmation = null;
            odometer = 12480; RouteMetres = lapSeconds = 0; completedLaps.Clear();ResetTimingLine();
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
            if(ParkingAction(name) || TryBrowseAudio(name) || TryCrossTimingLine(name))return;
            if(Scene=="home" && (name=="Home music library" || name=="Home FM presets" || name=="Home phone")){
                if(name=="Home phone"){ApplyInteraction("Open apps");if(Scene=="apps")ApplyInteraction("Phone");}
                else{ApplyInteraction("Dock · Open media");if(Scene=="media")ApplyInteraction(name=="Home music library"?"APEX Sessions":"FM radio");}
                return;
            }
            if(name=="Choose drive preset"){Scene="preset";Refresh();return;}
            if(name=="Open driver profile"){Scene=Flag("park")&&Flag("core")?"profile":"parkOnly";Refresh();return;}
            if(Scene=="climate" && (name=="Seat Off"||name=="Seat Low"||name=="Seat High")){
                Set("seatHeat",name.Substring(5));Refresh();return;
            }
            if(Scene=="climate" && name.StartsWith("Fan level ",StringComparison.Ordinal) && !Flag("defrost") &&
                int.TryParse(name.Substring(10),out int level) && level>=0 && level<=5){
                Set("fan",level.ToString(Invariant));Set("automatic","Manual");Refresh();return;
            }
            if(name=="New destination" && Flag("arrived") && Flag("park")){
                Flag("arrived",false); RouteMetres=0; Set("routeState","No route"); Scene="nav"; Refresh(); return;
            }
            if((name=="Plan route" || name=="View completed trip") && Flag("arrived") && Flag("park") &&
                (name=="View completed trip" || Get("homeAction")=="View trip")){
                Scene="tripReport"; Refresh(); return;
            }
            if(Scene=="vehicleBench"&&DriveAction(name))return;
            if(name=="Auto"&&Scene=="climate"&&Get("automatic")=="Auto"&&!Flag("defrost")){Set("automatic","Manual");Refresh();return;}
            var hit = View(Scene).nodes.FirstOrDefault(n => n.t=="hit" && n.id==name && (string.IsNullOrEmpty(n.show)||Flag(n.show)));
            if(name=="End route" && Scene=="gps" && Flag("guide")){
                guidanceBeforeConfirmation=Scene; Scene="endRoute"; return;
            }
            if (hit==null) return;
            if(name=="Engine control" && !Flag("engine") && Flag("core") && Flag("park")){
                if(!Starting&&!Flag("redFault")){ ignitionRemaining=.6; ignitionCommand=hit.command; }
                return;
            }
            var previousScene = Scene;
            var previousSession = Get("session");
            if (ParkingActive && name == "Select Park" && !CanPark) return;
            if (LiveDrive && (name=="Park vehicle" || name=="P" || name=="R" || name=="N") && !CanPark) return;
            if (LiveDrive && name=="Reach destination") { Operate("Approach"); return; }
            if(name=="Park vehicle"||name=="Drive · 60 km/h"||name=="Load track setup"||name=="Core data lost"||name=="P"||name=="R"||name=="N"||name=="D"||name=="Reach destination")ExitDrive();
            if ((name=="R"||name=="D") && !Flag("engine")) { Scene="selectorGate"; return; }
            if (name=="Reset" && Scene=="reset") { Reset(); Ready(); return; }
            if ((name=="Use for audio"||name=="Bluetooth audio"||name=="Wireless devices") && Flag("valet")) { Scene="valetBlock"; return; }
            if (Flag("callActive") && (name=="Phone"||name=="Dock · Open media"||name=="Dock · Play or pause"||name=="Play or pause")) { Scene="call"; return; }
            var previousDriverView = Get("driverView");
            if (Flag("callActive") && (name=="Previous" || name=="Next" || name=="Dock · ›")) return;
            ApplyCommand(hit.command);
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
                if (name == "Keep route" && (guidanceBeforeConfirmation=="follow" || guidanceBeforeConfirmation=="gps"))
                    Scene = guidanceBeforeConfirmation;
                if (name == "End route" && Scene == "nav")
                {
                    if (driverViewBeforeHandoff != null && Get("driverView") == "Navigate")
                        Set("driverView", driverViewBeforeHandoff);
                    driverViewBeforeHandoff = null;
                }
                guidanceBeforeConfirmation = null;
            }
            if(name=="Navigation"&&Scene=="navActive"&&Flag("mapFollow"))Scene="follow";
            if(previousScene=="vehicleBench"&&Scene!="vehicleBench")SetPedals(false,false);
            if (name=="Start route" && Scene=="navActive") { RouteMetres=0; Set("leg","Ridge Road");
                if(previousDriverView!="Navigate"){ driverViewBeforeHandoff=previousDriverView; Set("driverView","Navigate"); } }
            if (name=="Drive · 60 km/h") RouteMetres=Math.Min(600, Destination.Metres);
            if (name=="Reach destination" && Scene=="arrived") { odometer+=Math.Max(0,Destination.Metres-RouteMetres)/1000; FinishRoute(); }
            if (name=="End route" && Scene=="nav") { Flag("gpsLost",false); Flag("nav",true); RouteMetres=0; }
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
                    if (!Operate("Park")) return false;
                    Scene = "home"; Refresh(); return true;
                default: return false;
            }
        }
        public void Advance(double seconds)
        {
            if(ignitionCatch>0 && seconds>0){
                if(!Flag("core")||!Flag("engine")||!Flag("park")||LiveDrive)ignitionCatch=0;
                else{
                    ignitionCatch=Math.Max(0,ignitionCatch-seconds);
                    double t=ignitionCatch/CatchDuration;
                    Set("rpm",(Math.Round((900+1900*t*t)/50)*50).ToString("N0",Invariant));
                    Flag("rpmIdle",ignitionCatch==0);
                }
            }
            if(Starting && seconds>0){
                if(!Flag("core")||!Flag("park")||Flag("redFault")||Flag("engine"))ignitionRemaining=0;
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
            if (seconds <= 0 || Flag("pause") || !Flag("core") || !Flag("engine")) return;
            double distance = Flag("moving") ? Number("speed") * seconds / 3.6 : 0;
            odometer += distance / 1000;
            if (Flag("guide") && Flag("nav") && Get("gearLabel") == "DRIVE")
            {
                RouteMetres = Math.Min(Destination.Metres, RouteMetres + distance);
                if (RouteMetres >= Destination.Metres - 3 && !Flag("moving")) FinishRoute();
            }
            AdvanceTimingLine(seconds);
            Refresh();
        }
        public static string TimeText(double t) => ((int)(t/60)).ToString("00")+":"+((int)t%60).ToString("00")+"."+((int)(t*100)%100).ToString("00");
        public void Refresh()
        {
            if(ParkedSetup(Scene) && (!Flag("park") || !Flag("core")))Scene="parkOnly";
            bool critical=Flag("redFault"), guide=Flag("guide"), parked=Flag("park"), engine=Flag("engine");
            bool map=!critical && (guide || Flag("moving") || Flag("arrived"));
            Flag("homeCritical",critical);Flag("homeMap",map);Flag("homeParked",!critical&&!map);
            Flag("homeStartPriority",!engine&&Flag("core")&&!critical);Flag("homeRoutePriority",!Flag("homeStartPriority"));
            if (guide && Flag("nav"))
            {
                double end=RouteMetres<900?900:RouteMetres<1700?1700:2400;
                end=Math.Min(end,Destination.Metres);
                Set("nextTurn",(end==Destination.Metres?"Arrive in ":RouteMetres<900?"Right in ":RouteMetres<1700?"Left in ":"Arrive in ")+Math.Max(10,Math.Round((end-RouteMetres)/10)*10)+" m");
                Set("leg",RouteMetres<900?"Ridge Road":RouteMetres<1700?"Circuit Approach":"APEX Test Circuit");
                Set("dRoute",RouteDistance(Math.Max(0,Destination.Metres-RouteMetres)));
            }
            if (Flag("gpsLost")) { Set("nextTurn","Guidance paused");Set("leg","GPS unavailable");Set("dRoute","—"); }
            Set("satelliteLocation",Math.Round(RouteMetres).ToString(Invariant));
            Set("tripDistance",(RouteMetres/1000).ToString("0.0",Invariant)+" km");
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
            if (critical) {Set("alertTitle","Low oil pressure");Set("alertAdvice","Stop safely and switch off the engine.");Set("banner","Low oil pressure  ·  Stop safely");}
            else if (Flag("caution")&&Flag("oilUnknown")) {Set("alertAdvice","Temperature signal lost. Reduce engine load.");Set("banner","Oil temperature high  ·  Reading unavailable");}
            if (!critical) Set("pressure",engine?"325 kPa":"—");
            if (Flag("hasTrip") && lastCompletedStop!=null) Set("driveSummary",RouteDistance(lastCompletedStop.Metres)+" to "+lastCompletedStop.Name);
            if (Flag("runningLap")) Set("lap",TimeText(lapSeconds));
            string session=Get("session");
            Flag("trackInstrument",Flag("trackMode")&&(session=="Timing"||session=="Finished"||session=="Armed"));
            Set("trackLabel",session=="Timing"?"CURRENT LAP":session=="Finished"?"BEST COMPLETED LAP":"START / FINISH");
            Set("trackReading",session=="Timing"?Get("lap"):session=="Finished"?Get("best"):"Armed");
            Set("trackSub",session=="Timing"?"Lap "+(Number("laps")+1).ToString("00"):session=="Finished"?Get("sessionReport"):"Waiting for the line");
            Set("tempDisplay",Flag("cabinF")?Math.Round(Number("cabin")*9.0/5+32).ToString(Invariant)+"°F":Get("cabin")+"°C");
            Set("routeDistance",RouteDistance(Destination.Metres));
        }
    }
}
