using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DrawCabin(VisualElement p,string id)
        {
            switch(id)
            {
                case "home": case "stop": Home(p);break;
                case "climate": Climate(p);break;
                case "apps": Apps(p);break;
                case "settings": SettingsOverview(p);break;
                case "nav":case "navActive":case "follow":case "gps":case "arrived": Navigation(p,id);break;
                case "media": Media(p);break;
                case "radio": case "collection": AudioLibrary(p,id);break;
                case "view": DriverViews(p);break;
                case "endRoute": EndGuidance(p);break;
                case "track":case "trackArmed":case "trackLive":case "results": TrackSession(p,id);break;
                case "preset": Presets(p);break;
                case "vehicleBench": DriveBench(p);break;
                case "demo":
                    LegacyBody(p,id);
                    Text(p,600,116,1250,53,"Shift + 1   Drive       Shift + 2   Arrive       Shift + 3   Park       Shift + Delete   Reset",24,Muted,false,TextAnchor.MiddleRight);
                    break;
                default: LegacyBody(p,id);break;
            }
        }
        static bool In(string id,params string[] group)=>Array.IndexOf(group,id)>=0;
        void Shell(VisualElement p,string id)
        {
            Panel(p,0,0,146,720,C("#111719"));Panel(p,145,0,1,720,Line);
            if(!In(id,"home","stop"))Original(p,17,29,115,22,"a001");
            bool map=In(id,"nav","navActive","follow","gps","arrived","endRoute"),audio=In(id,"media","collection","radio");
            bool settings=In(id,"settings","screen","audio","devices","discover","noDevices","pairCode","pairFail","managePhone","forget","profile","valet","valetEnd","system");
            void Rail(float y,string action,string title,string icon,bool selected)
            {
                var b=Touch(p,12,y,122,102,action,()=>dispatch(action),Control.Rail,true,10);
                var g=Glyph(b,41,10,40,icon,selected?Accent:Muted);
                Text(b,1,52,117,39,title,25,selected?Ink:Muted,selected,TextAnchor.MiddleCenter);
                if(selected){var mark=Panel(b,0,26,3,46,Accent);animation.Add(_=>{g.tintColor=Accent;mark.style.backgroundColor=Accent;});}
            }
            Rail(100,"Home","Home","house",In(id,"home","stop"));Rail(212,"Navigation","Map","map",map);
            Rail(324,"Dock · Open media","Audio","audio",audio);Rail(436,"Open apps","Apps","apps",!In(id,"home","stop")&&!map&&!audio&&!settings);
            var gear=Touch(p,13,612,119,94,"Settings",()=>dispatch("Settings"),settings?Control.Selected:Control.Rail);
            Glyph(gear,44,12,31,"settings",Muted);Text(gear,0,50,119,31,"Settings",20,Muted,false,TextAnchor.MiddleCenter);
            Panel(p,146,0,1774,69,C("#101618"));
            Glyph(p,187,22,27,"user",Muted);Live(p,233,13,395,44,()=>F("valet")?"Valet":V("account"),23,Muted);
            var modes=Touch(p,701,5,347,57,"Drive modes",()=>{dispatch("Vehicle");dispatch("Drive preset");},Control.Ghost);
            var iconMode=Glyph(modes,56,15,24,F("trackMode")?"track":"vehicle",Accent);
            Text(modes,96,0,222,55,F("trackMode")?"Track mode":"Road mode",23,Ink,true);Glyph(modes,248,20,16,"chevron",Quiet);
            animation.Add(_=>iconMode.tintColor=Accent);
            if(F("passenger")){
                var occupant=Touch(p,1245,3,349,61,"Passenger airbag status",()=>dispatch("Passenger airbag status"));
                Original(occupant,3,10,43,40,"a183");Text(occupant,55,0,291,59,"Passenger airbag OFF",21,Amber,true);
            }else{
                var outside=Touch(p,1358,5,250,55,"Outside conditions",()=>dispatch("Outside conditions"));
                Glyph(outside,7,15,26,"light",Muted);Live(outside,49,0,185,53,()=>V("weather"),21,Muted);
            }
            Live(p,1632,5,230,54,()=>V("time"),31,Ink,true,TextAnchor.MiddleRight,true);
            if(F("alerts")){
                Panel(p,146,552,1774,56,F("redFault")?C("#49252a"):C("#3c3420"));
                var warn=Touch(p,146,552,1774,56,"Read warning details",()=>dispatch("Read warning details"),Control.Overlay,true,0);
                var sym=F("redFault")?"a024":"a029";Original(warn,50,8,40,37,sym);
                Text(warn,111,0,1270,55,V("banner"),25,Ink,true);Text(warn,1410,0,295,55,"Warning details   ›",23,Ink,true,TextAnchor.MiddleRight);
            }
            Panel(p,146,608,1774,112,C("#121a1c"));Panel(p,146,608,1774,1,Line);
            var now=Touch(p,172,624,315,77,"Audio source",()=>dispatch("Dock · Open media"));
            Glyph(now,13,22,30,"audio",Muted);Text(now,64,3,245,33,V("song"),25,Ink,true);Text(now,65,38,240,29,V("mediaStatus"),21,Muted);
            Round(p,493,631,64,"Dock · Play or pause",F("playing")?"pause":"play");Round(p,572,631,64,"Dock · ›","next");
            Panel(p,672,641,1,44,Line);
            {
                var cc=Touch(p,695,620,229,86,"Dock · Open climate",()=>dispatch("Dock · Open climate"));
                Glyph(cc,8,26,31,"fan",Muted);Text(cc,57,0,170,84,"Climate",25,Ink,true);
                Round(p,934,631,64,"Dock · −","minus",null,Reading(V("cabin"))>16);
                var temp=Touch(p,1000,625,123,74,"Cabin temperature",()=>dispatch("Dock · Open climate"));Text(temp,0,2,122,68,V("tempDisplay"),37,Ink,true,TextAnchor.MiddleCenter,true);
                Round(p,1130,631,64,"Dock · +","plus",null,Reading(V("cabin"))<28);
            }
            Panel(p,1232,641,1,44,Line);
            FooterSwitch(p,1264,342,"Dock · Toggle front max defrost","Front defrost","a034",F("defrost"),F("defrost")?"MAX":"Off");

            FooterSwitch(p,1657,235,"Dock · Hazard flashers","Hazards","a035",F("hazard"),F("hazard")?"On":"Off");
        }
        void FooterSwitch(VisualElement p,float x,float w,string id,string title,string art,bool on,string value)
        {
            var b=Touch(p,x,622,w,85,id,()=>dispatch(id),on?Control.Selected:Control.Ghost);
            Original(b,13,23,37,37,art);
            Text(b,64,on?6:0,w-68,on?38:83,title,25,on?Ink:Muted,on);
            if(on)Text(b,65,47,w-70,28,value,21,Ink,true);
        }
        void Home(VisualElement p)
        {
            bool valid=F("core"), running=F("engine"), parked=F("park"), critical=F("homeCritical");
            bool confirm=state.Scene=="stop", busy=F("guide")||F("arrived")||F("gpsLost");
            bool canSwitch=!state.Starting&&valid&&parked&&(running||!critical);
            // The car, status and ignition share an anchor in every Home state.
            Original(p,218,103,212,40,"a001");
            Text(p,451,99,105,51,"R1",39,Muted,false,TextAnchor.MiddleLeft,true);
            Picture(p,202,151,968,266,"Studio/r1-profile",Color.white);
            var lamps=Picture(p,202,151,968,266,"Studio/r1-lights",Color.white);
            animation.Add(_=>lamps.style.opacity=running?1:state.Starting&&!Reduced?state.IgnitionProgress:0);
            string headline=!valid?"Status unavailable":state.Starting?"Starting engine":running?"Engine running":"Engine off";
            var indicator=Panel(p,220,446,9,9,running?Road:state.Starting?Amber:Quiet,5);
            if(state.Starting&&!Reduced)animation.Add(_=>indicator.style.opacity=.35f+.65f*state.IgnitionProgress);
            Text(p,246,415,431,68,headline,48,Ink,true,TextAnchor.MiddleLeft,true);
            Live(p,247,482,430,44,()=>!valid?"Instrument data unavailable":critical?"Low oil pressure":parked?(running?"Park   ·   "+V("rpm")+" rpm":"Park selected"):V("gearLabel"),26,critical?Danger:Muted);
            if(valid&&(running||state.Starting)){
                var rail=Panel(p,248,533,330,4,Line,2);
                var fill=Panel(rail,0,0,0,4,Road,2);
                float level=0;
                animation.Add(dt=>{
                    float target=state.Starting?state.IgnitionProgress:Mathf.Clamp01(Reading(V("rpm"),0)/CockpitState.LimiterRpm);
                    level=Reduced?target:Mathf.Lerp(level,target,1-Mathf.Exp(-dt*11));
                    fill.style.width=330*level;
                    fill.style.backgroundColor=state.Starting?Muted:Accent;
                });
            }
            if(confirm){
                Key(p,686,434,267,81,"Stop engine","Confirm stop","power",Control.Primary);
                Key(p,964,434,184,81,"Keep engine running","Keep running",null,Control.Soft);
            }else{
                Key(p,686,434,267,81,"Engine control",state.Starting?"Starting…":running?"Stop engine":"Start engine","power",canSwitch?Control.Primary:Control.Soft,null,canSwitch);
                if(!state.Starting&&!canSwitch)Text(p,687,516,460,35,!valid?"Await vehicle data":!parked?"Select Park first":"Check warning",24,Muted);
            }
            GroundMap(p,1196,99,672,300,busy,F("guide")&&!F("gpsLost"),false,true);
            string destination=busy?"APEX Test Circuit":"APEX Test Grounds";
            Text(p,1196,412,672,55,F("gpsLost")?"Guidance paused":destination,40,Ink,true);
            Live(p,1198,480,334,42,()=>F("gpsLost")?"Waiting for GPS":F("guide")?V("dRoute")+" remaining":F("arrived")?"North paddock":"No active route",25,Muted);
            if(critical)Key(p,1540,468,328,63,"Read warning details","Warning details","right");
            else if(!confirm)Key(p,1540,468,328,63,"Plan route",V("homeAction"),"map");
        }
        void DriverViews(VisualElement p)
        {
            Text(p,211,89,1350,85,"Driver display",62,Ink,true);
            string current=V("driverView");
            void Choice(float x,string action,string icon,string description){
                bool active=current==action;
                var button=Touch(p,x,221,516,237,action,()=>dispatch(action),active?Control.Selected:Control.Soft);
                Glyph(button,31,27,47,icon,active?Accent:Muted);
                if(active)Glyph(button,444,35,28,"check",Accent);
                Text(button,29,93,461,66,action,46,Ink,true,TextAnchor.MiddleLeft,true);
                Text(button,31,161,455,49,description,25,Muted);
            }
            Choice(215,"Drive","trip","Trip distance");
            Choice(768,"Navigate","nav","Next turn and road name");
            Choice(1321,"Powertrain","driver","Pinned vehicle reading");
        }
        void SettingsOverview(VisualElement p)
        {
            Text(p,210,86,900,89,"Settings",62,Ink,true);
            void Row(float x,float y,string action,string label,string value,string icon)
            {
                var row=Touch(p,x,y,780,107,action,()=>dispatch(action),Control.Ghost);
                Glyph(row,6,34,36,icon,Muted);
                Text(row,67,6,635,52,label,32,Ink,true);
                Text(row,69,59,633,39,value,24,Muted);
                Glyph(row,727,42,19,"chevron",Muted);
                Panel(row,67,106,691,1,Line);
            }
            Row(218,182,"Display & units","Display & units",V("motion")+" motion","driver");
            Row(218,304,"Sound","Sound","Balance · "+V("balance"),"audio");
            Row(218,426,"Wireless devices","Wireless devices",V("valetPhone"),"bluetooth");
            Row(1050,182,"Driver profile","Driver profile",V("account"),"user");
            Row(1050,304,"Vehicle & valet","Vehicle & valet","Valet · "+V("valetState"),"vehicle");
            Row(1050,426,"System information","System","Information and presenter controls","settings");
        }
        void Apps(VisualElement p)
        {
            Text(p,210,82,810,82,"Apps",62,Ink,true);
            void Entry(int col,int row,string key,string title,string info,string glyph,Color tint)
            {
                float x=209+col*326;
                if(row==0){
                    var b=Touch(p,x,169,303,191,key,()=>dispatch(key),Control.Ghost);
                    Drawing(b,91,1,122,112,pen=>{
                        var tone=Color.Lerp(Base,tint,.16f);
                        Shape(pen,tone,P(2,19),P(20,1),P(119,1),P(119,88),P(99,107),P(2,107));
                        Stroke(pen,Color.Lerp(Base,tint,.45f),1.6f,P(2,38),P(2,19),P(20,1),P(67,1));
                        Stroke(pen,A(tint,.24f),1.6f,P(67,106),P(99,106),P(119,87));
                    });
                    Glyph(b,121,23,62,glyph,tint);
                    Text(b,0,119,303,41,title,29,Ink,true,TextAnchor.MiddleCenter);
                    Text(b,0,161,303,28,info,19,Muted,false,TextAnchor.MiddleCenter);
                }else{
                    var b=Touch(p,x,420,307,95,key,()=>dispatch(key),Control.Ghost);
                    Glyph(b,12,24,38,glyph,Muted);Text(b,71,3,231,46,title,26,Ink,true);Text(b,72,51,230,31,info,17,Muted);
                }
            }
            Kicker(p,217,375,900,"Vehicle controls");
            Entry(0,0,"Navigation","Navigation",F("guide")?"Guidance active":"Route planning","map",Aqua);
            Entry(1,0,"Media","Audio",V("song"),"audio",Muted);Entry(2,0,"Climate","Climate",V("tempDisplay")+"   ·   "+V("automatic"),"fan",Aqua);
            Entry(3,0,"Phone","Phone",F("valet")?"Valet privacy":F("phone")?"Connected":"Pair a phone","phone",Muted);Entry(4,0,"Track","Track",V("session")=="Idle"?"Lap timing":V("session"),"track",Track);
            Entry(0,1,"Vehicle","Vehicle",V("engineText"),"vehicle",Muted);Entry(1,1,"Driver view","Driver display",V("driverView"),"driver",Muted);
            Entry(2,1,"Trip summary","Trip",V("tripDistance"),"trip",Muted);Entry(3,1,"Assistance","Assistance","Roadside support","help",Muted);
            Entry(4,1,"Settings","Settings","Devices & preferences","settings",Muted);
        }
        void Climate(VisualElement p)
        {
            bool air=detail=="air";
            Text(p,213,81,630,87,air?"Air settings":"Climate",61,Ink,true);
            Key(p,1518,92,328,65,air?"Climate overview":"Air settings",air?"Climate overview":"Air settings",air?"back":"settings",Control.Ghost,()=>OpenDetail(air?"":"air"));
            if(!air){


                Kicker(p,231,203,501,"Cabin temperature");
                Live(p,219,223,560,154,()=>V("tempDisplay"),133,Ink,true,TextAnchor.MiddleLeft,true);
                Round(p,233,401,82,"Cooler","minus",null,Reading(V("cabin"))>16);
                Round(p,340,401,82,"Warmer","plus",null,Reading(V("cabin"))<28);
                Key(p,460,401,241,82,"Auto",V("automatic")=="Auto"?"Auto on":"Auto",V("automatic")=="Auto"?"check":"fan",V("automatic")=="Auto"?Control.Selected:Control.Soft,null,!F("defrost"));
                CabinDiagram(p,729,136,788,411);
                Kicker(p,1548,267,296,"Airflow");
                Live(p,1546,305,320,67,()=>F("defrost")?"Front glass":V("vent")=="Windshield"?"Glass":V("vent"),41,Ink,true);
                Live(p,1548,379,288,51,()=>F("defrost")?"MAX defrost":V("fan")=="0"?"Fan off":"Fan  "+V("fan")+" / 5",25,Muted);
                return;
            }
            bool unlocked=!F("defrost");
            Kicker(p,235,183,710,unlocked?"FAN SPEED":"MAX DEFROST ACTIVE");
            Round(p,235,233,72,"Fan −","minus",null,unlocked&&Reading(V("fan"))>0);
            for(int i=0;i<5;i++)Panel(p,344+i*55,264,39,10,i<Reading(V("fan"))?Aqua:Line,3);
            Round(p,659,233,72,"Fan +","plus",null,unlocked&&Reading(V("fan"))<5);
            Kicker(p,236,342,700,"Air distribution");
            int iDir=0;foreach(var opt in new[]{("Face","Face","a050"),("Feet","Feet","a052"),("Glass","Windshield","a034")}){
                bool selected=V("vent")==opt.Item2;
                var b=Touch(p,235+177*iDir++,396,163,88,opt.Item1,()=>dispatch(opt.Item1),selected?Control.Selected:Control.Soft,unlocked);
                Original(b,14,23,36,36,opt.Item3);Text(b,64,0,94,86,opt.Item1,24,Ink,true);
            }
            Panel(p,873,180,1,326,Line);
            SwitchLine(p,941,181,800,"A/C","Air conditioning",V("ac")=="On",V("ac"),"snow",unlocked);
            SwitchLine(p,941,299,800,"Intake","Recirculate air",V("recirc")=="Recirculate",V("recirc"),"loop",unlocked);
            Key(p,938,420,292,69,"Seat heat","Seat heat · "+V("seatHeat"),null);
            Key(p,1246,420,302,69,"Rear glass","Rear glass · "+V("rear"),null);
            if(!unlocked)Text(p,941,493,822,50,"Turn off front defrost to adjust airflow.",23,Muted);
        }
        void SwitchLine(VisualElement p,float x,float y,float w,string id,string title,bool on,string value,string glyph,bool enabled)
        {
            var b=Touch(p,x,y,w,96,id,()=>dispatch(id),Control.Ghost,enabled);
            Glyph(b,5,27,33,glyph,Aqua);Text(b,65,2,w-218,47,title,30,Ink,true);Text(b,68,51,w-218,32,value,21,Muted);
            var track=Panel(b,w-99,27,76,39,on?Aqua:C("#3c494a"),20);Panel(track,on?42:5,5,29,29,on?Base:Ink,15);
            Panel(p,x,y+99,w,1,Line);
        }
        float airflowPhase;
        void CabinDiagram(VisualElement p,float x,float y,float w,float h)
        {
            // Image and flow share a 3:2 coordinate space. Resizing the surrounding surface cannot separate them.
            float iw=Mathf.Min(w,h*1.5f),ih=iw/1.5f,left=x+(w-iw)/2,top=y+(h-ih)/2;
            Picture(p,left,top,iw,ih,"Studio/cabin",Color.white);
            float phase=airflowPhase;
            var flow=Drawing(p,left,top,iw,ih,pen=>{
                if(V("fan")=="0")return;
                bool glass=V("vent")=="Windshield",feet=V("vent")=="Feet";
                for(int i=0;i<3;i++){
                    float offset=(i-1)*.027f;
                    Vector2 a=glass?P(.22f,.48f):feet?P(.29f,.66f):P(.31f,.55f);
                    Vector2 b=glass?P(.28f,.38f):feet?P(.30f,.79f):P(.44f,.50f);
                    Vector2 c=glass?P(.37f,.26f):feet?P(.39f,.80f):P(.58f,.50f);
                    Vector2 d=glass?P(.435f,.20f):feet?P(.46f,.80f):P(.69f,.46f);
                    Vector2 At(float t){float j=1-t;var pt=j*j*j*a+3*j*j*t*b+3*j*t*t*c+t*t*t*d;return P(pt.x*iw,(pt.y+offset)*ih);}
                    pen.strokeColor=A(Aqua,.52f);pen.lineWidth=2.6f;pen.lineCap=LineCap.Round;pen.BeginPath();pen.MoveTo(At(0));
                    for(int k=1;k<=24;k++)pen.LineTo(At(k/24f));pen.Stroke();
                    float position=Reduced?.84f:(phase+i*.22f)%1;
                    Stroke(pen,A(Aqua,.92f),3.8f,At(Mathf.Max(0,position-.09f)),At(position));
                    var end=At(1);var dir=(end-At(.96f)).normalized;var side=P(-dir.y,dir.x);Stroke(pen,Aqua,2.4f,end-dir*8+side*4,end,end-dir*8-side*4);
                }
            });
            animation.Add(dt=>{if(!Reduced&&V("fan")!="0"){phase=(phase+dt*(.24f+.07f*Reading(V("fan"))))%1;airflowPhase=phase;flow.MarkDirtyRepaint();}});
        }
    }
}
