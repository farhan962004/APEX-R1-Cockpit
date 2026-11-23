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
            Text(p, 184, 80, 675, 73, "Apps", 58, Ink, true, TextAnchor.MiddleLeft, true);
            var library = Box(p, 177, 158, 1710, 385);
            library.name = "App launcher";
            Panel(library, 11, 190, 1679, 1, C("#2b383b"));

            void App(int column, int row, string action, string title, string glyph, Color color)
            {
                const float step = 284, width = 256, height = 174, plate = 96;
                var target = Touch(library, 12 + column * step, row * 192 + 1, width, height, action,
                    () => dispatch(action == "Weather app" ? "Outside conditions" : action), Control.Overlay, true, 18);
                target.tooltip = title;
                float x = (width - plate) / 2;
                var socket = Panel(target, x, 13, plate, plate, Color.Lerp(Base, color, .21f), 21);
                socket.style.overflow = Overflow.Hidden;
                Border(socket, A(color, .55f));
                Drawing(socket, 0, 0, plate, plate, pen => {
                    Shape(pen, A(color, .10f), P(0, 0), P(95, 0), P(95, 23), P(0, 74));
                    Stroke(pen, A(color, .5f), 1.3f, P(16, 2), P(80, 2));
                    Stroke(pen, A(Color.black, .37f), 2, P(18, 93), P(78, 93));
                });
                if (action == "Cabin lighting") AmbientMark(socket, 21, 21, 54, color);
                else Glyph(socket, 23, 23, 50, glyph, color);
                if (action == "Warnings" && F("alerts"))
                {
                    var alert = Panel(target, x + 78, 8, 23, 23, F("redFault") ? Danger : Amber, 12);
                    Border(alert, Base, 3);
                }
                Text(target, 2, 119, width - 4, 47, title, 28, Ink, true, TextAnchor.MiddleCenter);
            }

            App(0, 0, "Navigation", "Navigation", "nav", C("#8fd7ec"));
            App(1, 0, "Media", "Audio", "audio", C("#c7c0f2"));
            App(2, 0, "Phone", "Phone", "phone", C("#a4d8b5"));
            App(3, 0, "Climate", "Climate", "fan", C("#92d7d4"));
            App(4, 0, "Weather app", "Weather", "light", C("#edcf88"));
            App(5, 0, "Track", "Track", "flag", Track);
            App(0, 1, "Vehicle", "Vehicle", "vehicle", C("#d0dbb8"));
            App(1, 1, "Driver view", "Instruments", "driver", C("#bbcbd6"));
            App(2, 1, "Trip summary", "Trip", "trip", C("#a5cbce"));
            App(3, 1, "Warnings", "Warnings", "hazard", C("#e9c78a"));
            App(4, 1, "Assistance", "Roadside", "help", C("#c5bed4"));
            App(5, 1, "Cabin lighting", "Lighting", "light", C("#f2b3a4"));
        }
    }
}
