using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool DrawOperatorPage(VisualElement p,string id)
        {
            switch(id){
                case "demo": SimulationMenu(p);return true;
                case "lighting": case "faults": case "lampTest": case "roadBench": case "trackBench":
                    BenchControls(p,id);return true;
                case "reverse": RearCamera(p);return true;
                case "reset": case "startupFailed": case "parkOnly": case "routeBlocked": case "demistInfo": case "trackGate":
                case "warningRules": case "arrivalGate": case "selectorGate": case "speedGate":
                    OperatingNotice(p,id);return true;
                default:return false;
            }
        }
        void SimulationMenu(VisualElement p)
        {
            Text(p,197,82,880,74,"Simulation",57,Ink,true,TextAnchor.MiddleLeft,true);
            Key(p,1110,89,309,59,"Display fit","Display fit","expand",Control.Soft,
                () => state.SetDisplayFit(true),state.CanCheckDisplayFit);
            Key(p,1443,89,417,59,"Open compact controls","Show drive controls","demo",Control.Soft,()=>SetSimOpen(true));
            var choices=new[]{
                ("Vehicle inputs","Drive controls","Pedals, selector and transmission","driver"),
                ("Road scenario","Road conditions","Route, weather and trip position","map"),
                ("Signals & lamps","Signals and lamps","Indicators, high beams and lamp test","light"),
                ("Inject a fault","Faults and recovery","Powertrain, instruments and GPS","vehicle"),
                ("Track timing","Track timing","Circuit setup and lap timing","track"),
                ("Reset simulation","Reset simulation","Return the cockpit to its starting state","reset")
            };
            for(int i=0;i<choices.Length;i++){
                var item=choices[i];var card=SurfaceCard(p,195+(i%3)*558,174+(i/3)*180,536,161,i==0);
                Glyph(card,20,19,38,item.Item4,i==3?Amber:Muted);
                Text(card,18,64,500,53,item.Item2,32,Ink,true);
                Text(card,20,119,497,31,item.Item3,21,Muted);
                Touch(card,0,0,533,158,item.Item1,()=>dispatch(item.Item1),Control.Overlay);
            }
        }
        void BenchControls(VisualElement p,string id)
        {
            string title=id switch {"lighting"=>"Signals and lamps","faults"=>"Faults and recovery","lampTest"=>"Lamp check","roadBench"=>"Road conditions",_=>"Track timing"};
            Text(p,197,82,1180,74,title,57,Ink,true,TextAnchor.MiddleLeft,true);
            var sample=SurfaceCard(p,194,171,487,356,true);
            Kicker(sample,24,21,437,"SIMULATED INPUT");
            string reading=id switch {"lighting"=>V("signal"),"faults"=>F("redFault")?"Low oil pressure":F("caution")?"High oil temperature":!F("core")?"No instrument feed":F("gpsLost")?"GPS unavailable":"Nominal","lampTest"=>F("lampTest")?"Lamps on":"Ready","roadBench"=>state.SkyText,_=>V("session")};
            string sub=id switch {"lighting"=>F("high")?"High beams on":"High beams off","faults"=>"Oil temperature  "+V("oilTemp"),"lampTest"=>F("park")?"In Park":"Available in Park","roadBench"=>V("gearLabel")+"   ·   "+V("speed")+" km/h",_=>F("trackMode")?"Track preset":"Road preset"};
            Glyph(sample,25,89,55,id=="lighting"||id=="lampTest"?"light":id=="trackBench"?"track":id=="faults"?"driver":"map",id=="faults"&&F("redFault")?Danger:Aqua);
            Text(sample,23,162,438,73,reading,40,Ink,true,TextAnchor.MiddleLeft,true);
            Text(sample,26,245,429,48,sub,24,Muted);
            var panel=SurfaceCard(p,702,171,1159,356);
            Kicker(panel,23,19,1090,"TEST CONTROLS");
            void ButtonAt(int i,string cmd,string label,bool enabled=true,bool selected=false){
                float x=24+(i%3)*373,y=72+(i/3)*86;
                Key(panel,x,y,354,67,cmd,label,null,selected?Control.Selected:Control.Soft,null,enabled);
            }
            if(id=="lighting"){
                ButtonAt(0,"Left","Left indicator",true,F("left")&&!F("hazard"));ButtonAt(1,"Off","Indicators off");ButtonAt(2,"Right","Right indicator",true,F("right")&&!F("hazard"));
                ButtonAt(3,"Hazards","Hazard flashers",true,F("hazard"));ButtonAt(4,"High beam","High beams",true,F("high"));ButtonAt(5,"Seat belt","Seat belt",true,F("belt"));
                ButtonAt(6,"Parking brake","Parking brake",true,F("parkLamp"));ButtonAt(7,"Lamp test","Open lamp check");
                ButtonAt(8,"Toggle driver door",F("door")?"Close driver door":"Open driver door",state.VerifiedPark || F("door"),F("door"));
            }else if(id=="faults"){
                ButtonAt(0,"Oil temp 132°C","Hot oil · 132°C");ButtonAt(1,"Oil pressure low","Low oil pressure");ButtonAt(2,"Oil sensor lost","Lose oil signal");
                ButtonAt(3,"Oil temp 125°C","Oil at 125°C");ButtonAt(4,"Restore oil signals","Restore oil");ButtonAt(5,"Core data lost","Lose instrument feed");
                ButtonAt(6,"Restore parked data","Restore parked data");ButtonAt(7,"GPS unavailable","Lose GPS");ButtonAt(8,"Restore GPS","Restore GPS");
            }else if(id=="roadBench"){
                ButtonAt(0,"Drive · 60 km/h","Driving sample · 60");ButtonAt(1,"Reach destination","Approach destination",F("guide")&&F("nav"));ButtonAt(2,"Park vehicle","Select Park",!state.LiveDrive||state.CanPark);
                ButtonAt(3,"Clear · 18°C","Clear · 18°C",true,state.WeatherFresh&&!state.Raining);ButtonAt(4,"Rain · 12°C","Rain · 12°C",true,IsRain);ButtonAt(5,"Pause / resume",F("pause")?"Resume simulation":"Pause simulation");
                ButtonAt(6,"Age weather report","Age station report",state.WeatherFresh);
                ButtonAt(7,"Station offline","Station offline",state.WeatherOnline);
                ButtonAt(8,"Marshal surface report",state.SurfaceReportFresh?"Clear surface report":"Report wet surface");
            }else if(id=="lampTest"){
                ButtonAt(0,"Command test","Illuminate lamps",F("core")&&F("park")&&!F("lampTest"));ButtonAt(1,"Release lamps","Release lamps",F("lampTest"));ButtonAt(2,"Simulate startup failure","Simulate feed failure");
                Text(panel,27,211,1087,59,"Releasing the lamp check restores the prior vehicle signals.",24,Muted);
            }else{
                bool stage = state.CanStageCircuitPosition;
                ButtonAt(0,"Load track setup","Load APEX session",stage);
                ButtonAt(1,"Open current session","View session");
                ButtonAt(3,"Position on public road","Public road",stage,state.PositionAvailable && state.NearbyCircuit == null);
                ButtonAt(4,"Position at APEX","APEX paddock",stage,state.NearbyCircuit == CircuitDirectory.Apex);
                ButtonAt(5,"Position at Quarry","Quarry paddock",stage,state.NearbyCircuit == CircuitDirectory.Quarry);
                Text(panel,26,259,1100,44,"The position fixture moves the parked car. Choose the survey separately in Track.",22,Muted);
            }
        }
        void OperatingNotice(VisualElement p,string id)
        {
            var layers=state.View(id).nodes;
            var headline=Array.Find(layers,n=>n.t=="text"&&n.y>=105&&n.y<220&&n.size>=37);
            var explanation=Array.Find(layers,n=>n.t=="text"&&n.y>=150&&n.y<414&&string.IsNullOrEmpty(n.bind)&&n.size>=23&&n.size<40);
            var actions=Array.FindAll(layers,n=>n.t=="hit" && n.y>=81 && n.y<545 &&
                (state.TouchWorkshop || n.id is not ("Demo controls" or "Vehicle inputs" or "Road scenario" or "Signals & lamps" or "Track timing" or "Inject a fault")));
            var card=SurfaceCard(p,279,143,1510,366,true);
            if(id=="startupFailed")
            {
                bool available=state.InstrumentFeedAvailable, retried=state.InstrumentRetryRequested;
                Glyph(card,34,35,46,"driver",available?Aqua:Amber);
                Text(card,103,18,1350,82,available?"Instrument feed restored":"Instrument feed unavailable",53,Ink,true);
                var status=Text(card,37,111,1435,105,available
                    ?"A valid gear and speed sample is available. Retry to resume the cockpit."
                    :retried?"Still waiting for valid speed and gear. Retry once the instrument signal returns."
                    :"Speed and gear are unavailable. Check again when the instrument signal returns.",30,Muted);
                status.name="Instrument recovery status";
                status.style.whiteSpace=WhiteSpace.Normal;
                Key(card,37,258,418,72,"Retry initialization",available?"Return to cockpit":"Check again","reset",Control.Primary);
                if(!state.TouchWorkshop)return;
                Key(card,475,258,529,72,"Sim/Restore parked data","Sim · Restore parked sample","demo",Control.Soft,null,!available);
                Key(card,1024,258,442,72,"Demo controls","Open simulator","demo");
                return;
            }
            (string title,string note) Guidance()
            {
                if(id=="reset")return ("Reset this demonstration?","Clears the drive, route, timing results, saved phone, last trip and local cockpit preferences. The car returns to Park with its engine off.");
                if(id=="parkOnly")return !F("core")?("Vehicle state unavailable","Restore the instrument feed before changing parked settings."):
                    ("Available in Park","Stop and select Park to use this control. Your current route and cabin settings are retained.");
                if(id=="selectorGate" || id=="speedGate")
                {
                    if(!F("core"))return ("Vehicle signal unavailable","Wait for a valid speed and gear reading before changing gear.");
                    if(F("pause"))return ("Vehicle inputs paused","Speed and selector readings are held.");
                    if(!F("engine"))return ("Start the engine in Park","Use the ignition control, wait for idle, then select Drive or Reverse.");
                    if(!state.CanPark && (F("moving") || state.ParkingActive || state.LiveDrive))
                        return ("Brake to a stop","Hold the service brake until the speed reaches zero, then select the new gear.");
                    if(state.CanTakeOverDrivingSample)return ("Drive available","Select Drive to take control at the current speed.");
                    return ("Select a driving gear","Select Drive for the accelerator or Reverse for low-speed parking.");
                }
                if(id=="arrivalGate")
                {
                    if(!state.PositionAvailable) return ("Waiting for GPS","Guidance resumes when the car’s position is available.");
                    if(!F("guide")) return ("Choose a destination","Open Map, choose a place and start guidance.");
                    return ("Route in progress","Follow the route. Arrival appears when the car reaches its destination.");
                }
                if(id=="routeBlocked")return ("Finish timing first","End the current track session before starting road guidance.");
                if(id=="trackGate")
                {
                    if(state.ClusterInterruption is VehicleWarning warning && warning.Level==WarningLevel.Stop)
                        return (state.WarningName(warning),state.WarningAdvice(warning));
                    if(!state.VerifiedPark)return ("Park to prepare timing","Bring the car to a stop and select Park before arming a session.");
                    if(!F("engine"))return ("Start the engine","Timing requires a running engine. Return to the cockpit and start the car in Park.");
                    if(!F("trackMode"))return ("Select Track mode","Open Drive mode and select Track, then return to timing.");
                    if(!state.PositionAvailable)return ("Waiting for position","Restore GPS to locate the timing line for the selected circuit.");
                    if(!state.AtSelectedCircuit)return ("Outside the selected circuit","Choose a circuit at the current position or follow a route to its paddock.");
                    if(!state.PerformanceThermallyReady)return (state.ThermalStatus,"Check the oil reading before starting a performance session.");
                }
                if(id=="warningRules")return ("Warning remains active","Acknowledging the message keeps the underlying warning visible until the vehicle signal recovers.");
                return (headline?.value??"Vehicle status",explanation?.value??"");
            }
            Glyph(card,34,35,46,id=="reset"?"reset":id=="demistInfo"?"air":id=="warningRules"?"driver":"lock",Aqua);
            var title=Live(card,103,18,1350,82,()=>Guidance().title,57,Ink,true,TextAnchor.MiddleLeft,true);
            var copy=Live(card,37,117,1420,102,()=>Guidance().note,28,Muted);
            copy.style.whiteSpace=WhiteSpace.Normal;
            bool contextual=id is "parkOnly" or "selectorGate" or "speedGate" or "routeBlocked" or "arrivalGate" or "trackGate";
            if(!state.TouchWorkshop && id is "arrivalGate" or "routeBlocked" or "trackGate")
            {
                string target, label;
                if(id=="arrivalGate"){target="Navigation";label="Open Map";}
                else if(id=="trackGate" && state.ClusterInterruption?.Level==WarningLevel.Stop){target="Read warning details";label="View warning";}
                else if(id=="trackGate" && !F("engine") && state.VerifiedPark){target="Home";label="Go to ignition";}
                else if(id=="trackGate" && state.VerifiedPark && !F("trackMode")){target="Choose drive preset";label="Choose drive mode";}
                else {target="Track preparation";label="Open Track";}
                Key(card,37,258,418,72,"Gate next step",label,null,Control.Primary,()=>dispatch(target));
                Key(card,477,258,300,72,"Return to task","Go back","back",Control.Soft,()=>dispatch("Cockpit back"));
                return;
            }
            if(contextual)Key(card,37,258,380,72,"Return to task","Go back","back",Control.Primary,()=>dispatch("Cockpit back"));
            for(int i=0;i<Math.Min(actions.Length,contextual?2:3);i++){
                string cmd=actions[i].id;
                Key(card,(contextual?445:37)+i*450,258,426,72,cmd,cmd,null,i==0&&!contextual?Control.Primary:Control.Soft);
            }
        }
    }
}
