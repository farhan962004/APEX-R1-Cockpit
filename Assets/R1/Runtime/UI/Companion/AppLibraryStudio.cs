using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DriverViews(VisualElement p)
        {
            Text(p,199,83,1190,73,"Driver display",57,Ink,true,TextAnchor.MiddleLeft,true);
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
            Text(p,198,82,1300,77,"Settings",58,Ink,true,TextAnchor.MiddleLeft,true);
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
            Row(vehicle,2,838,"System information","System information","Software and device details","settings");
        }

        void Apps(VisualElement parent)
        {
            Text(parent,184,78,730,77,"Apps",60,Ink,true,TextAnchor.MiddleLeft,true);
            const float gridWidth=1680, pitch=gridWidth/6, hitWidth=252;
            float rowHeight=F("alerts")?186:207;
            var grid=Box(parent,189,157,gridWidth,2*rowHeight);
            grid.name="App launcher";
            var first=Box(grid,0,0,gridWidth,rowHeight);first.name="App row 1";
            var second=Box(grid,0,rowHeight,gridWidth,rowHeight);second.name="App row 2";
            bool parked=state.VerifiedPark;
            var warnings=state.ActiveWarnings();
            Color warningTone=warnings.Count==0?Amber:warnings[0].Level switch {
                WarningLevel.Stop=>Danger, WarningLevel.Reminder=>Ink, _=>Amber
            };

            void App(VisualElement row,int column,string action,string title,string symbol,Color ink,bool parkOnly=false)
            {
                bool locked=parkOnly&&!parked;
                var button=Touch(row,column*pitch+(pitch-hitWidth)/2,1,hitWidth,rowHeight-8,action,
                    ()=>dispatch(action=="Weather app"?"Outside conditions":action),Control.Overlay,!locked,18);
                button.tooltip=locked?title+" · Select Park":title;
                if(locked)button.style.opacity=1;
                float size=F("alerts")?93:103, x=(hitWidth-size)/2, y=(rowHeight-size-53)/2;
                Color tone=locked?C("#83918d"):ink;
                var icon=Box(button,x,y,size,size);
                AppIconFinish(icon,size,tone,locked);
                if(action=="Weather app" && state.WeatherFresh)
                {
                    var report=state.WeatherAt(state.WeatherRegion);
                    WeatherSymbol(icon,size*.20f,size*.20f,size*.60f,report.Sky,WeatherNight(report.ObservedUtc??DateTime.UtcNow),tone);
                }
                else if(action=="Cabin lighting")AmbientMark(icon,size*.21f,size*.21f,size*.58f,tone);
                else Glyph(icon,size*.235f,size*.235f,size*.53f,symbol,tone);
                Text(button,0,y+size+9,hitWidth,44,title,29,locked?Muted:Ink,true,TextAnchor.MiddleCenter);
                if(locked)
                {
                    var lockMark=Panel(button,x+size-24,y-3,89,33,C("#202727"),10);
                    lockMark.name="Park required for "+action;
                    Border(lockMark,C("#8a7959"));
                    Glyph(lockMark,8,8,17,"lock",Amber);
                    Text(lockMark,32,0,52,31,"Park",19,Ink,true).name="Launcher Park label "+action;
                }
                else if(action=="Warnings" && warnings.Count>0)
                {
                    button.tooltip=title+" · "+state.WarningName(warnings[0]);
                    var mark=Panel(button,x+size-15,y-4,36,32,warningTone,15);
                    Text(mark,0,0,36,30,warnings.Count.ToString(),20,Base,true,TextAnchor.MiddleCenter).name="Launcher warning count";
                }
            }

            App(first,0,"Navigation","Map","nav",C("#9adae9"));
            App(first,1,"Media","Audio","audio",C("#c6c5e6"));
            App(first,2,"Phone","Phone","phone",C("#a9d2b6"));
            App(first,3,"Climate","Climate","fan",C("#9ad3ca"));
            App(first,4,"Weather app","Weather","light",C("#e8d29d"));
            App(first,5,"Track","Track","flag",C("#e5b68d"));
            App(second,0,"Vehicle","Vehicle","vehicle",C("#c7d1b7"));
            App(second,1,"Driver view","Instruments","driver",C("#b5c9d4"));
            App(second,2,"Trip summary","Trip","trip",C("#adcccb"),true);
            App(second,3,"Warnings","Warnings","hazard",warnings.Count>0?warningTone:C("#dfc48f"));
            App(second,4,"Assistance","Roadside","help",C("#c6bfd8"),true);
            App(second,5,"Cabin lighting","Lighting","light",C("#d6b4a4"));
        }

        static void AppIconFinish(VisualElement parent,float size,Color tint,bool locked)
        {
            Drawing(parent,0,0,size,size,pen=>{
                Vector2 At(float x,float y)=>P(1+x*(size-2),1+y*(size-2));
                pen.fillColor=Color.Lerp(C("#1a2225"),tint,locked?.055f:.16f);
                pen.strokeColor=Color.Lerp(C("#293336"),tint,locked?.17f:.37f);
                pen.lineWidth=1.4f;
                pen.BeginPath();pen.MoveTo(At(.45f,0));pen.LineTo(At(.55f,0));
                pen.BezierCurveTo(At(.94f,0),At(1,.06f),At(1,.45f));pen.LineTo(At(1,.55f));
                pen.BezierCurveTo(At(1,.94f),At(.94f,1),At(.55f,1));pen.LineTo(At(.45f,1));
                pen.BezierCurveTo(At(.06f,1),At(0,.94f),At(0,.55f));pen.LineTo(At(0,.45f));
                pen.BezierCurveTo(At(0,.06f),At(.06f,0),At(.45f,0));
                pen.ClosePath();pen.Fill();pen.Stroke();
            });
        }
    }
}
