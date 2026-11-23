using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void VehiclePage(VisualElement p)
        {
            ServiceHeading(p,"Vehicle");
            ServiceChoice(p,1218,89,288,61,"Warnings",F("alerts")?"Active warnings":"Warnings","list",F("alerts")?Control.Selected:Control.Ghost);
            ServiceChoice(p,1522,89,328,61,"Drive preset","Drive mode","vehicle",Control.Soft);
            var wheels=SurfaceCard(p,ServiceX,ServiceTop,743,287,true);
            Kicker(wheels,28,17,680,"TYRE PRESSURE");
            Original(wheels,244,49,255,215,"a006");
            void Wheel(float x,float y,float width,string name,string kPa,TextAnchor align)
            {
                Text(wheels,x,y,width,34,name,20,Muted,false,align);
                Live(wheels,x,y+32,width,54,()=>F("core")?kPa+" kPa":"—",34,Ink,true,align,true);
            }
            Wheel(26,55,199,"Front left","228",TextAnchor.MiddleLeft);
            Wheel(26,165,199,"Rear left","241",TextAnchor.MiddleLeft);
            Wheel(520,55,197,"Front right","230",TextAnchor.MiddleRight);
            Wheel(520,165,197,"Rear right","240",TextAnchor.MiddleRight);
            ServiceChoice(p,ServiceX,474,333,59,"Trip summary","Trip summary","trip",Control.Soft,CanConfigure);
            ServiceChoice(p,561,474,394,59,"Roadside assistance","Roadside assistance","help",Control.Soft,CanConfigure);

            var readingsCard=SurfaceCard(p,979,ServiceTop,874,ServiceHeight);
            Kicker(readingsCard,30,20,788,"POWERTRAIN");
            string[] fields={"oilTemp","coolant","fuel","pressure"};
            string[] title={"Oil temperature","Coolant","Fuel level","Oil pressure"};
            for(int i=0;i<fields.Length;i++)
            {
                float y=58+i*74;
                string field=fields[i];
                var row=ServiceRow(readingsCard,y,874,title[i],title[i],"");
                Live(row,407,0,361,67,()=>F("core")?V(field):"—",30,Ink,true,TextAnchor.MiddleRight,true);
                if(i!=3)Panel(readingsCard,31,y+69,812,1,Line);
            }
        }

        void VehicleReadout(VisualElement p,string id)
        {
            bool oil=id=="oilDetail",coolant=id=="coolantDetail",fuel=id=="fuelDetail",pressure=id=="pressureDetail";
            string label=oil?"Oil temperature":coolant?"Coolant temperature":fuel?"Fuel level":"Oil pressure";
            string field=oil?"oilTemp":coolant?"coolant":fuel?"fuel":"pressure";
            bool lost=!F("core") || (oil&&F("oilUnknown"));
            bool issue=oil&&F("caution") || pressure&&F("redFault") || fuel&&F("lowFuel") || coolant&&F("hot");
            Color tone=pressure&&issue?Danger:issue||lost?Amber:Muted;
            ServiceHeading(p,label);
            var value=SurfaceCard(p,ServiceX,ServiceTop,799,ServiceHeight,true);
            Kicker(value,33,27,730,"CURRENT READING");
            Live(value,28,76,735,143,()=>!F("core")?"—":V(field),105,Ink,true,TextAnchor.MiddleLeft,true);
            if(fuel)
            {
                var track=Panel(value,35,249,698,13,C("#293638"),5);
                var fill=Panel(track,0,0,1,13,issue?Amber:Accent,5);
                readings.Add(()=>fill.style.width=F("core")?698*Mathf.Clamp01(Reading(V("fuel"),0)/100f):0);
            }
            else Text(value,35,246,720,54,lost?"Signal unavailable":pressure&&!F("engine")?"Engine off":issue?"Warning active":"Vehicle signal",26,tone,true);
            var context=SurfaceCard(p,1035,ServiceTop,818,ServiceHeight);
            Kicker(context,30,26,740,pressure?"POWERTRAIN STATUS":"DRIVER DISPLAY");
            string line=pressure?(F("redFault")?"Low oil pressure":F("engine")?"Engine running":"Awaiting engine start"):
                V("pinMetric")==label?"Pinned to instruments":"Available on instruments";
            Text(context,29,70,751,72,line,43,Ink,true,TextAnchor.MiddleLeft,true);
            string note=lost?"This signal is unavailable. The cluster shows a dash for the missing measurement.":
                pressure?(F("redFault")?"Stop safely. Once parked, switch off the engine.":"Oil pressure is reported while the engine is running."):
                !CanConfigure?"Select Park to change the pinned measurement.":"The pinned measurement appears along the bottom of the driver display.";
            ServiceNote(context,32,167,739,72,note);
            if(pressure)ServiceChoice(context,30,251,330,70,"Back to vehicle","Vehicle status","back");
            else ServiceChoice(context,30,251,368,70,"Pin to driver",V("pinMetric")==label?"Pinned to driver":"Pin to driver","pin",
                V("pinMetric")==label?Control.Selected:Control.Primary,CanConfigure);
        }

        void AlertPage(VisualElement p)
        {
            ServiceHeading(p,"Warnings");
            bool critical=F("redFault"),hot=F("caution"),active=critical||hot;
            var primary=SurfaceCard(p,ServiceX,ServiceTop,1009,ServiceHeight,true);
            Color color=critical?Danger:hot?Amber:Muted;
            Panel(primary,0,28,5,301,color,2);
            if(active)Original(primary,33,27,60,58,critical?"a024":"a029");else Glyph(primary,36,32,48,"check",Muted);
            Text(primary,113,31,841,52,critical?"Stop safely":hot?(F("cautionSeen")?"Caution acknowledged":"Caution"):"Vehicle status",27,color,true);
            Text(primary,31,101,929,89,active?V("alertTitle"):F("core")?"No active warnings":"Vehicle data unavailable",57,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(primary,34,214,923,95,active?V("alertAdvice"):F("core")?"Current oil temperature and oil pressure warnings appear here.":"Warning status cannot be confirmed until the vehicle feed returns.");
            var side=SurfaceCard(p,1244,ServiceTop,609,ServiceHeight);
            if(critical&&hot)
            {
                Kicker(side,29,22,553,"ALSO ACTIVE");
                Original(side,28,87,43,43,"a029");Text(side,89,78,485,65,F("oilUnknown") ? "Last temperature high" : "Oil temperature high",32,Ink,true);
                Text(side,32,158,545,50,F("oilUnknown")?"Reading unavailable":V("oilTemp"),30,Amber,true,TextAnchor.MiddleLeft,true);
            }
            else if(hot)
            {
                Kicker(side,28,22,550,"DRIVER ACTION");
                ServiceChoice(side,27,76,548,71,"Acknowledge caution",F("cautionSeen")?"Acknowledged":"Acknowledge caution","check",Control.Soft,!F("cautionSeen"));
                ServiceNote(side,31,169,543,64,"The warning remains visible while the condition is active.");
            }
            else
            {
                Kicker(side,29,22,542,"VEHICLE INFORMATION");
                ServiceChoice(side,27,86,551,69,"Open vehicle","View powertrain","vehicle");
            }
            ServiceChoice(side,27,251,551,70,"Warning lamp guide","Indicator guide","list",Control.Soft);
        }

        readonly struct LampEntry
        {
            internal readonly string Key,Name,Art,Meaning;
            internal LampEntry(string key,string name,string art,string meaning){Key=key;Name=name;Art=art;Meaning=meaning;}
        }
        static readonly LampEntry[][] IndicatorGroups={
            new[]{
                new LampEntry("left","Left turn","a012","Left direction indicator."),
                new LampEntry("right","Right turn","a013","Right direction indicator."),
                new LampEntry("high","High beam","a014","The high-beam headlights are on."),
                new LampEntry("hazard","Hazard lights","a035","Both direction indicators flash together."),
                new LampEntry("parkLamp","Parking brake","a017","The parking brake is applied."),
                new LampEntry("door","Door open","a026","A door is open."),
                new LampEntry("belt","Seat belt","a015","A seat-belt reminder is active.")
            },
            new[]{
                new LampEntry("brake","Brake warning","a016","The brake system is reporting a warning."),
                new LampEntry("abs","ABS","a018","An anti-lock braking system warning is active."),
                new LampEntry("esc","Stability control","a019","The stability-control indicator is active."),
                new LampEntry("tpms","Tyre pressure","a022","A tyre pressure warning is active."),
                new LampEntry("airbag","Airbag","a020","An airbag system warning is active."),
                new LampEntry("passenger","Passenger airbag","a021","The passenger airbag is switched off.")
            },
            new[]{
                new LampEntry("oil","Oil pressure","a024","Engine oil pressure warning."),
                new LampEntry("caution","General caution","a029","Open Warnings to read the accompanying vehicle message."),
                new LampEntry("mil","Check engine","a025","The engine management system reports a fault."),
                new LampEntry("hot","Coolant","a027","The engine coolant temperature warning is active."),
                new LampEntry("battery","Charging","a023","The charging system warning is active."),
                new LampEntry("lowFuel","Low fuel","a028","The fuel level is low.")
            }
        };

        void LampDirectory(VisualElement p)
        {
            ServiceHeading(p,"Indicator guide");
            int group=0,selected=0;
            for(int i=0;i<IndicatorGroups.Length;i++)
            {
                int found=Array.FindIndex(IndicatorGroups[i],lamp=>detail=="lamp/"+lamp.Key);
                if(found>=0){group=i;selected=found;break;}
            }
            string[] names={"Lighting & status","Safety","Powertrain"};
            for(int i=0;i<names.Length;i++)
            {
                string key=IndicatorGroups[i][0].Key;
                Key(p,ServiceX+i*367,160,350,58,"Lamps "+names[i],names[i],null,group==i?Control.Selected:Control.Soft,()=>OpenDetail("lamp/"+key));
            }
            var groupCard=SurfaceCard(p,ServiceX,234,1090,299);
            var items=IndicatorGroups[group];
            for(int i=0;i<items.Length;i++)
            {
                var lamp=items[i];float x=15+(i%2)*535,y=10+(i/2)*70;
                var b=Touch(groupCard,x,y,525,64,"Inspect "+lamp.Name,()=>OpenDetail("lamp/"+lamp.Key),i==selected?Control.Selected:Control.Ghost);
                Original(b,12,11,45,41,lamp.Art);Text(b,72,2,434,59,lamp.Name,24,Ink,true);
            }
            var readout=SurfaceCard(p,1324,234,529,299,true);
            var item=items[selected];
            Original(readout,28,24,67,60,item.Art);
            Live(readout,111,29,377,53,()=>F(item.Key)?"Illuminated":state.IsTelltaleLit(item.Key) ? (state.Starting ? "Startup check" : "Lamp test") : "Off",24,Muted,true);
            Text(readout,29,102,470,70,item.Name,42,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(readout,30,186,456,92,item.Meaning);
        }

        void TripPage(VisualElement p)
        {
            ServiceHeading(p, "Trip summary");
            bool active = F("guide"), lost = !F("nav") || F("gpsLost");
            // Route history belongs to the owner. The current odometer is always vehicle data.
            bool owner = !F("guest") && !F("valet");
            var last = owner ? state.LastFinishedStop : null;
            var primary = SurfaceCard(p, ServiceX, ServiceTop, 995, ServiceHeight, true);
            Kicker(primary, 30, 24, 928, active ? "CURRENT ROUTE" : last != null ? "LAST COMPLETED ROUTE" : "THIS DRIVE");
            string title = active ? state.Destination.Name : last != null ? last.Name : V("tripDistance");
            Text(primary, 26, 77, 934, 95, title, 65, Ink, true, TextAnchor.MiddleLeft, true).name = "Trip destination";
            string note = active ? (lost ? "Guidance paused · waiting for GPS" : V("dRoute") + " remaining") :
                last != null ? last.Area + "  ·  " + state.RouteDistance(last.Metres) + " route" :
                "Distance travelled since starting the engine";
            ServiceNote(primary, 32, 195, 910, 73, note);
            ServiceChoice(primary, 31, 262, 352, 66, "Open navigation", active ? "View route" : "Open navigation", "map", Control.Primary);

            var summary = SurfaceCard(p, 1228, ServiceTop, 625, ServiceHeight);
            Kicker(summary, 29, 25, 555, "TRIP READINGS");
            ServiceFact(summary, 31, 78, 558, "This drive", V("tripDistance"));
            Panel(summary, 30, 133, 561, 1, Line);
            ServiceFact(summary, 31, 148, 558, "Odometer", V("odo"));
            if (owner && (active && last != null || state.PreviousDriveMetres.HasValue))
            {
                Panel(summary, 30, 221, 561, 1, Line);
                string label = active && last != null ? "Previous route" : "Previous drive";
                string value = active && last != null ? last.Name : state.RouteDistance(state.PreviousDriveMetres.Value);
                ServiceFact(summary, 31, 237, 558, label, value);
            }
        }

        void AssistancePage(VisualElement p,string id)
        {
            bool hazards=F("hazard");
            ServiceHeading(p,"Roadside assistance");
            var location=SurfaceCard(p,ServiceX,ServiceTop,895,ServiceHeight,true);
            Glyph(location,34,30,49,"locate",F("nav")?Aqua:Amber);
            Kicker(location,102,36,730,F("nav")?"SIMULATED LOCATION":"GPS UNAVAILABLE");
            Text(location,31,101,826,88,F("nav")?"APEX Test Grounds":"Position unavailable",52,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(location,34,211,801,91,F("nav")?(F("guide")||F("arrived")?V("leg"):"Grounds access road"):"The current location cannot be read.");
            var help=SurfaceCard(p,1131,ServiceTop,722,ServiceHeight);
            Kicker(help,29,23,660,"VISIBILITY");
            Text(help,28,71,661,72,hazards?"Hazard lights on":"Hazard lights off",45,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(help,31,159,656,72,"This local demonstration operates the flashers. It does not place an emergency call.");
            if(id=="assistanceOn"&&hazards)ServiceChoice(help,29,251,366,68,"Turn hazards off","Turn hazards off","hazard");
            else if(!hazards&&id=="assistance")ServiceChoice(help,29,251,392,68,"Activate hazards","Turn hazards on","hazard",Control.Primary);
            else ServiceChoice(help,29,251,353,68,"Dock · Hazard flashers",hazards?"Turn hazards off":"Turn hazards on","hazard");
            if(id=="assistanceOn")ServiceChoice(help,415,251,279,68,"Leave hazards on","Return Home",null,Control.Ghost);
        }
    }
}
