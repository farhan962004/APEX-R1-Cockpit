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
                case "home": Home(p);break;
                case "climate": Climate(p);break;
                case "apps": Apps(p);break;
                case "nav":case "navActive":case "follow":case "gps":case "arrived": Navigation(p,id);break;
                case "media": Media(p);break;
                case "track":case "trackArmed":case "trackLive":case "results": TrackSession(p,id);break;
                case "preset": Presets(p);break;
                case "vehicleBench": DriveBench(p);break;
                default: LegacyBody(p,id);break;
            }
        }
        static bool In(string id,params string[] group)=>Array.IndexOf(group,id)>=0;
        void Shell(VisualElement p,string id)
        {
            Panel(p,0,0,146,720,C("#111719"));Panel(p,145,0,1,720,Line);
            Original(p,17,29,115,22,"a001");
            bool map=In(id,"nav","navActive","follow","gps","arrived","endRoute"),audio=In(id,"media","collection","radio");
            bool settings=In(id,"settings","screen","audio","devices","discover","noDevices","pairCode","pairFail","managePhone","forget","profile","valet","valetEnd","system");
            void Rail(float y,string action,string title,string icon,bool selected)
            {
                var b=Touch(p,12,y,122,102,action,()=>dispatch(action),selected?Control.Selected:Control.Rail,true,13);
                var g=Glyph(b,44,15,34,icon,selected?Accent:Muted);
                Text(b,1,55,117,35,title,20,selected?Ink:Muted,selected,TextAnchor.MiddleCenter);
                if(selected)animation.Add(_=>g.tintColor=Accent);
            }
            Rail(100,"Home","Home","house",id=="home");Rail(212,"Navigation","Map","map",map);
            Rail(324,"Dock · Open media","Audio","audio",audio);Rail(436,"Open apps","Apps","apps",id!="home"&&!map&&!audio&&!settings);
            var gear=Touch(p,13,612,119,94,"Settings",()=>dispatch("Settings"),settings?Control.Selected:Control.Rail);
            Glyph(gear,44,12,31,"settings",Muted);Text(gear,0,50,119,31,"Settings",17,Muted,false,TextAnchor.MiddleCenter);
            Panel(p,146,0,1774,69,C("#101618"));Panel(p,146,68,1774,1,Line);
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
            Glyph(now,13,22,30,"audio",Aqua);Text(now,64,3,245,33,V("song"),23,Ink,true);Text(now,65,38,240,29,V("mediaStatus"),18,Muted);
            Round(p,493,631,64,"Dock · Play or pause",F("playing")?"pause":"play");Round(p,572,631,64,"Dock · ›","next");
            Panel(p,672,629,1,68,Line);
            if(id=="climate"){
                FooterSwitch(p,700,235,"Seat heat","Seat heat","a058",V("seatHeat")!="Off",V("seatHeat"));
                FooterSwitch(p,948,265,"Rear glass","Rear glass","a057",V("rear")=="On",V("rear"));
            }else{
                var cc=Touch(p,695,620,229,86,"Dock · Open climate",()=>dispatch("Dock · Open climate"));
                Glyph(cc,8,26,31,"fan",Aqua);Text(cc,57,0,170,84,"Climate",25,Ink,true);
                Round(p,934,631,64,"Dock · −","minus",null,Reading(V("cabin"))>16);
                var temp=Touch(p,1000,625,123,74,"Cabin temperature",()=>dispatch("Dock · Open climate"));Text(temp,0,2,122,68,V("tempDisplay"),37,Ink,true,TextAnchor.MiddleCenter,true);
                Round(p,1130,631,64,"Dock · +","plus",null,Reading(V("cabin"))<28);
            }
            Panel(p,1232,629,1,68,Line);
            FooterSwitch(p,1264,342,"Dock · Toggle front max defrost","Front defrost","a034",F("defrost"),F("defrost")?"MAX":"Off");
            Panel(p,1635,629,1,68,Line);
            FooterSwitch(p,1657,235,"Dock · Hazard flashers","Hazards","a035",F("hazard"),F("hazard")?"On":"Off");
        }
        void FooterSwitch(VisualElement p,float x,float w,string id,string title,string art,bool on,string value)
        {
            var b=Touch(p,x,622,w,85,id,()=>dispatch(id),on?Control.Selected:Control.Ghost);
            Original(b,13,23,37,37,art);Text(b,64,6,w-68,38,title,24,Ink,true);
            Text(b,65,47,w-70,28,value,18,on?Aqua:Muted,on);
        }
        void Home(VisualElement p)
        {
            if(F("homeCritical"))
            {
                Panel(p,146,70,1774,482,C("#1c1518"));Original(p,264,150,95,85,"a024");Kicker(p,405,153,800,"POWERTRAIN WARNING");
                Text(p,398,203,1370,108,"Low oil pressure",87,Ink,true,TextAnchor.MiddleLeft,true);
                Text(p,405,323,1290,69,"Stop safely, then switch off the engine.",37,Muted);
                Key(p,405,435,363,78,"Open critical warning","Warning details","right",Control.Soft);return;
            }
            if(!F("core")){
                Kicker(p,233,139,1240,"VEHICLE STATUS");Text(p,224,201,1560,120,"Instrument data unavailable",85,Ink,true,TextAnchor.MiddleLeft,true);
                Text(p,234,340,1384,62,"Wait for a valid vehicle signal before starting.",33,Muted);
                Key(p,234,443,410,79,"Vehicle","Vehicle status","vehicle",Control.Soft);return;
            }
            if(F("homeMap")){Navigation(p,"homeGuidance");return;}
            Panel(p,146,69,1774,534,Color.black);
            Picture(p,814,81,1073,479,"Studio/coupe",Color.white,ScaleMode.ScaleToFit);
            Kicker(p,233,125,544,"APEX R1   /   MID-ENGINE V8");
            Text(p,226,169,656,113,F("engine")?"Ready to drive":"Ready to start",86,Ink,true,TextAnchor.MiddleLeft,true);
            Text(p,234,301,630,61,F("core")?(F("engine")?"Engine running   ·   Park selected":"Engine off   ·   Park selected"):"Vehicle data unavailable",29,Muted);
            if(F("homeStartPriority")){
                Key(p,233,419,320,86,"Engine control","Start engine","power",Control.Primary);
                Key(p,573,419,242,86,"Plan route","Plan route","nav",Control.Ghost);
            }else{
                Key(p,233,419,325,86,"Plan route",V("homeAction"),"nav",Control.Primary);
                Key(p,571,419,250,86,"Engine control",V("ignition"),"power",Control.Ghost);
            }
        }
        void Apps(VisualElement p)
        {
            Text(p,203,82,810,82,"Apps",58,Ink,true);
            Key(p,1570,90,263,62,"Demo","Simulation","demo",Control.Ghost);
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
            Panel(p,215,376,1595,1,Line);Kicker(p,217,385,900,"VEHICLE & OWNERSHIP");
            Entry(0,0,"Navigation","Navigation",F("guide")?"Guidance active":"Route planning","map",Aqua);
            Entry(1,0,"Media","Audio",V("song"),"audio",C("#ceb8dc"));Entry(2,0,"Climate","Climate",V("tempDisplay")+"   ·   "+V("automatic"),"fan",Aqua);
            Entry(3,0,"Phone","Phone",F("valet")?"Valet privacy":F("phone")?"Connected":"Pair a phone","phone",C("#accaab"));Entry(4,0,"Track","Track",V("session")=="Idle"?"Lap timing":V("session"),"track",Track);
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
                Kicker(p,231,203,501,"CABIN TEMPERATURE");
                Live(p,219,223,560,154,()=>V("tempDisplay"),133,Ink,true,TextAnchor.MiddleLeft,true);
                Round(p,233,401,82,"Cooler","minus",null,Reading(V("cabin"))>16);
                Round(p,340,401,82,"Warmer","plus",null,Reading(V("cabin"))<28);
                Key(p,460,401,241,82,"Auto",V("automatic")=="Auto"?"Auto on":"Auto",V("automatic")=="Auto"?"check":"fan",V("automatic")=="Auto"?Control.Selected:Control.Soft,null,!F("defrost"));
                CabinDiagram(p,815,155,691,382);
                Kicker(p,1548,267,296,"AIRFLOW");
                Live(p,1546,305,320,67,()=>F("defrost")?"Front glass":V("vent")=="Windshield"?"Glass":V("vent"),41,Ink,true);
                Live(p,1548,379,288,51,()=>F("defrost")?"MAX defrost":V("fan")=="0"?"Fan off":"Fan  "+V("fan")+" / 5",25,Muted);
                return;
            }
            bool unlocked=!F("defrost");
            Kicker(p,235,183,710,unlocked?"FAN SPEED":"MAX DEFROST ACTIVE");
            Round(p,235,233,72,"Fan −","minus",null,unlocked&&Reading(V("fan"))>0);
            for(int i=0;i<5;i++)Panel(p,344+i*55,264,39,10,i<Reading(V("fan"))?Aqua:Line,3);
            Round(p,659,233,72,"Fan +","plus",null,unlocked&&Reading(V("fan"))<5);
            Kicker(p,236,342,700,"AIR DISTRIBUTION");
            int iDir=0;foreach(var opt in new[]{("Face","Face","a050"),("Feet","Feet","a052"),("Glass","Windshield","a034")}){
                bool selected=V("vent")==opt.Item2;
                var b=Touch(p,235+177*iDir++,396,163,88,opt.Item1,()=>dispatch(opt.Item1),selected?Control.Selected:Control.Soft,unlocked);
                Original(b,14,23,36,36,opt.Item3);Text(b,64,0,94,86,opt.Item1,24,Ink,true);
            }
            Panel(p,873,180,1,326,Line);
            SwitchLine(p,941,181,800,"A/C","Air conditioning",V("ac")=="On",V("ac"),"snow",unlocked);
            SwitchLine(p,941,299,800,"Intake","Recirculate air",V("recirc")=="Recirculate",V("recirc"),"loop",unlocked);
            if(!unlocked)Text(p,944,433,822,55,"Turn off front defrost to adjust airflow.",23,Muted);
        }
        void SwitchLine(VisualElement p,float x,float y,float w,string id,string title,bool on,string value,string glyph,bool enabled)
        {
            var b=Touch(p,x,y,w,96,id,()=>dispatch(id),Control.Ghost,enabled);
            Glyph(b,5,27,33,glyph,Aqua);Text(b,65,2,w-218,47,title,30,Ink,true);Text(b,68,51,w-218,32,value,21,Muted);
            var track=Panel(b,w-99,27,76,39,on?Aqua:C("#3c494a"),20);Panel(track,on?42:5,5,29,29,on?Base:Ink,15);
            Panel(p,x,y+99,w,1,Line);
        }
        void CabinDiagram(VisualElement p,float x,float y,float w,float h)
        {
            // Image and flow share a 3:2 coordinate space. Resizing the surrounding surface cannot separate them.
            float iw=Mathf.Min(w,h*1.5f),ih=iw/1.5f,left=x+(w-iw)/2,top=y+(h-ih)/2;
            Picture(p,left,top,iw,ih,"Studio/cabin",Color.white);
            float phase=0;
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
            animation.Add(dt=>{if(!Reduced&&V("fan")!="0"){phase=(phase+dt*(.24f+.07f*Reading(V("fan"))))%1;flow.MarkDirtyRepaint();}});
        }
    }
}
