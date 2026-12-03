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
            Text(p,184,78,726,78,"Apps",62,Ink,true,TextAnchor.MiddleLeft,true);
            var library=Box(p,177,160,1710,F("alerts")?382:419);
            library.name="App launcher";
            bool parked=state.VerifiedPark;
            Color drive=Aqua,cabin=C("#cac2a2"),vehicle=C("#bdcfb3");
            float groupW=552,rowH=F("alerts")?79:88;

            VisualElement Group(int column,string title,Color tone)
            {
                float left=column*576;
                var group=Box(library,left,0,groupW,54+4*rowH);
                group.name="App group "+title;
                Panel(group,0,0,groupW,2,C("#46554f"));
                Panel(group,0,0,65,3,tone);
                Text(group,0,8,groupW,38,title,24,tone,true);
                return group;
            }

            void Row(VisualElement group,int index,string action,string name,string glyph,Func<string> detail,Color tone,bool locked=false)
            {
                var button=Touch(group,0,51+index*rowH,groupW,rowH-3,action,
                    ()=>dispatch(action=="Weather app"?"Outside conditions":action),Control.Ghost,!locked,8);
                // The reason remains legible when an interlock disables the target.
                if(locked)button.style.opacity=1;
                var mark=Panel(button,8,(rowH-51)*.5f,51,51,Color.Lerp(C("#192223"),tone,locked?.06f:.13f),12);
                if(action=="Weather app" && state.WeatherFresh)
                {
                    var report=state.WeatherAt(state.WeatherRegion);
                    WeatherSymbol(mark,9,9,33,report.Sky,WeatherNight(report.ObservedUtc??DateTime.UtcNow),tone);
                }
                else if(action=="Cabin lighting")AmbientMark(mark,11,11,29,locked?Muted:tone);
                else Glyph(mark,11,11,29,glyph,locked?Muted:tone);
                Text(button,78,5,groupW-133,rowH*.47f,name,29,locked?Muted:Ink,true);
                Live(button,79,rowH*.49f,groupW-136,rowH*.38f,detail,21,locked?Amber:Muted);
                Glyph(button,groupW-38,(rowH-23)*.5f,locked?20:15,locked?"lock":"chevron",locked?Amber:Quiet);
                Panel(group,76,50+(index+1)*rowH,groupW-80,1,C("#34413f"));
                button.tooltip=locked?name+" · Select Park":name;
            }

            var road=Group(0,"Driving",drive);
            Row(road,0,"Navigation","Navigation","nav",()=>F("guide")?V("nextTurn"):F("arrived")?"Destination reached":"Map and saved places",drive);
            Row(road,1,"Track","Track","flag",()=>V("session")=="Idle"?"Circuits and lap timing":state.SelectedCircuit.Name+"  ·  "+V("session"),drive);
            Row(road,2,"Weather app","Weather","light",()=>state.WeatherFresh?state.AmbientText+"  ·  "+state.SkyText:state.SkyText,drive);
            Row(road,3,"Trip summary","Trip","trip",()=>parked?V("tripDistance")+"  ·  Trip computer":"Select Park for the trip report",drive,!parked);
            var room=Group(1,"Cabin",cabin);
            Row(room,0,"Media","Audio","audio",()=>F("callActive")?"Call in progress":V("song"),cabin);
            Row(room,1,"Phone","Phone","phone",()=>F("callActive")?"Call in progress":F("valet")?"Personal devices hidden":F("phone")?"R1 demo phone":parked?"Connect a phone":"Park to pair a phone",cabin);
            Row(room,2,"Climate","Climate","fan",()=>V("tempDisplay")+"  ·  "+ClimateSummary(),cabin);
            Row(room,3,"Cabin lighting","Lighting","light",()=>state.AmbientSummary,cabin);
            var car=Group(2,"Vehicle",vehicle);
            Row(car,0,"Warnings","Warnings","hazard",()=>F("alerts")?V("alertTitle"):"Vehicle warnings and telltales",F("redFault")?Danger:F("caution")?Amber:vehicle);
            Row(car,1,"Vehicle","Vehicle status","vehicle",()=>F("core")?"Fuel  "+V("fuel")+"  ·  "+state.ThermalStatus:"Vehicle data unavailable",vehicle);
            Row(car,2,"Driver view","Instruments","driver",()=>V("driverView")+" view",vehicle);
            Row(car,3,"Assistance","Roadside","help",()=>parked?"Assistance and vehicle location":"Select Park for assistance",vehicle,!parked);
        }
    }
}
