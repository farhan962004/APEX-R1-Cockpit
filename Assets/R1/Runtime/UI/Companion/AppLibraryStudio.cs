using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DriverViews(VisualElement p)
        {
            Text(p,199,83,1190,73,"Driver display",57,Ink,true);
            string current=V("driverView");
            void Choice(int i,string action,string glyph,string label,Func<string> sample){
                bool selected=current==action;
                var card=SurfaceCard(p,198+i*560,171,535,348,selected);
                var icon=Glyph(card,27,26,39,glyph,selected?Accent:Muted);
                if(selected)Glyph(card,460,27,35,"check",Accent);
                Text(card,25,85,483,60,action,44,Ink,true,TextAnchor.MiddleLeft,true);
                Text(card,27,152,476,39,label,23,Muted);
                Panel(card,27,215,476,1,Line);
                Live(card,27,231,480,76,sample,35,selected?Ink:Muted,true,TextAnchor.MiddleLeft,true);
                var hit=Touch(card,0,0,532,345,action,()=>dispatch(action),Control.Overlay);
                hit.tooltip="Show "+action+" on the driver display";
                if(selected)animation.Add(_=>icon.tintColor=Accent);
            }
            Choice(0,"Drive","trip","Trip distance",()=>V("tripDistance"));
            Choice(1,"Navigate","nav","Next manoeuvre",()=>F("guide")?V("nextTurn"):"No active route");
            Choice(2,"Powertrain","driver","Pinned vehicle reading",()=>V("pinMetric")+"   "+V("pinned"));
        }

        void SettingsOverview(VisualElement p)
        {
            Text(p,198,82,1300,77,"Settings",58,Ink,true);
            var cabin=SurfaceCard(p,194,171,810,361,true);
            var vehicle=SurfaceCard(p,1024,171,838,361);
            Kicker(cabin,27,11,741,"CABIN");Kicker(vehicle,27,11,762,"VEHICLE");
            void Row(VisualElement parent,int index,float w,string action,string title,string value,string glyph){
                float y=53+index*99;
                var b=Touch(parent,13,y,w-26,92,action,()=>dispatch(action),Control.Overlay);
                Glyph(b,20,26,36,glyph,Muted);Text(b,78,4,w-208,43,title,29,Ink,true);
                Text(b,79,49,w-212,32,value,22,Muted);
                Glyph(b,w-100,33,22,"chevron",Quiet);
                if(index<2)Panel(parent,90,y+94,w-128,1,Line);
            }
            Row(cabin,0,810,"Display & units","Display & units",V("tempUnit")+"    ·    "+V("distanceUnit")+"    ·    "+V("clockMode"),"driver");
            Row(cabin,1,810,"Sound","Sound","Tone and balance","volume");
            Row(cabin,2,810,"Wireless devices","Wireless devices",F("valet")?"Valet privacy active":V("phoneState"),"bluetooth");
            Row(vehicle,0,838,"Driver profile","Driver profile",V("account"),"user");
            Row(vehicle,1,838,"Vehicle & valet","Valet mode",V("valetState"),"lock");
            Row(vehicle,2,838,"System information","System information","Software and simulation controls","settings");
        }

        void Apps(VisualElement p)
        {
            Text(p,199,81,720,74,"App library",57,Ink,true);
            Key(p,1570,88,289,62,"Simulation","Simulation","demo",Control.Soft,()=>SetSimOpen(true));
            void Feature(int index,string id,string title,string sub,string art,Action<VisualElement> preview){
                const float w=400,h=168;
                var card=SurfaceCard(p,194+index*422,165,w,h,true);
                var previewArea=Box(card,190,9,183,100);previewArea.style.overflow=Overflow.Hidden;
                preview(previewArea);
                Glyph(card,21,18,36,art,index==3?Track:Aqua);
                Text(card,19,66,246,50,title,33,Ink,true);
                Panel(card,20,118,354,1,Line);Text(card,20,124,301,34,sub,21,Muted);
                Glyph(card,351,136,17,"chevron",Quiet);
                Touch(card,0,0,w-1,h-1,id,()=>dispatch(id),Control.Overlay);
            }
            Feature(0,"Navigation","Navigation",F("guide")?V("dRoute")+" remaining":"Test grounds","map",
                host=>GroundMap(host,0,0,183,100,F("guide"),false,false,true));
            bool onCall=F("callActive");
            Feature(1,"Media","Audio",onCall?"Call in progress":V("song"),"audio",host=>{
                if(onCall)Glyph(host,110,32,49,"phone",Aqua);
                else AlbumCover(host,78,3,92,V("song"),V("source")=="FM radio");
            });
            Feature(2,"Climate","Climate",V("tempDisplay")+" · "+ClimateSummary(),"fan",
                host=>Picture(host,0,0,181,99,"Studio/cabin",Color.white));
            Feature(3,"Track","Track",V("session")=="Idle"?"Lap timing":V("session"),"track",
                host=>CircuitTrace(host,0,0,183,99,false));

            Kicker(p,200,351,1060,"VEHICLE & SERVICES");
            void Service(int index,string id,string title,string glyph,Action action=null){
                const float w=225;
                var tile=SurfaceCard(p,194+index*241,400,w,117);
                Glyph(tile,17,13,36,glyph,Muted);
                Text(tile,17,59,w-31,43,title,24,Ink,true);
                Touch(tile,0,0,w-2,114,id,action??(()=>dispatch(id)),Control.Overlay);
            }
            Service(0,"Phone","Phone","phone");Service(1,"Vehicle","Vehicle","vehicle");
            Service(2,"Driver view","Driver display","driver");Service(3,"Trip summary","Trip","trip");
            Service(4,"Weather app","Conditions",state.WeatherFresh ? (state.Raining ? "rain" : "light") : "signal",()=>dispatch("Outside conditions"));
            Service(5,"Assistance","Roadside","help");Service(6,"Settings","Settings","settings");
        }
    }
}
