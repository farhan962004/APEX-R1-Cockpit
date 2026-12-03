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
            int warningCount=state.ActiveWarnings().Count;
            ServiceChoice(p,1218,89,288,61,"Warnings",warningCount>0?"Warnings  ·  "+warningCount:"Warnings","list",warningCount>0?Control.Selected:Control.Ghost);
            ServiceChoice(p,1522,89,328,61,"Drive preset","Drive mode","vehicle",Control.Soft);
            var wheels=SurfaceCard(p,ServiceX,ServiceTop,743,287,true);
            Kicker(wheels,28,17,680,"TYRE PRESSURE");
            bool tyreWarning=F("tpms") && F("core");
            Text(wheels,258,14,459,41,!F("core")?"Vehicle data unavailable":tyreWarning?"Check tyres · wheel unknown":"",
                21,Amber,true,TextAnchor.MiddleRight).name="Tyre pressure status";
            Drawing(wheels,244,49,255,215,pen=>DrawVehiclePlan(pen,(x,z)=>P(127.5f+44*x,107.5f-44*z),44));
            void Wheel(float x,float y,float width,string name,string kPa,TextAnchor align)
            {
                Text(wheels,x,y,width,34,name,20,Muted,false,align);
                // The fixture provides a single TPMS fault bit. It cannot identify a wheel or its fault pressure.
                Live(wheels,x,y+32,width,54,()=>F("core")&&!F("tpms")?kPa+" kPa":"—",34,Ink,true,align,true).name="Tyre reading "+name;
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
            string warningKey=oil?"caution":pressure?"oil":coolant?"hot":"lowFuel";
            var warning=state.ActiveWarnings().Find(w=>w.Key==warningKey);
            bool issue=warning.Key!=null;
            int warningSignature=state.WarningDisplaySignature;
            readings.Add(()=>{if(warningSignature!=state.WarningDisplaySignature)RequestLayout();});
            Color tone=issue&&warning.Level==WarningLevel.Stop?Danger:issue||lost?Amber:Muted;
            ServiceHeading(p,label);
            var value=SurfaceCard(p,ServiceX,ServiceTop,799,ServiceHeight,true);
            Kicker(value,33,27,730,"CURRENT READING");
            Live(value,28,76,735,143,()=>lost?"—":V(field),105,Ink,true,TextAnchor.MiddleLeft,true).name="Vehicle measurement";
            if(fuel)
            {
                var track=Panel(value,35,249,698,13,C("#293638"),5);
                var fill=Panel(track,0,0,1,13,issue?Amber:Accent,5);
                readings.Add(()=>fill.style.width=F("core")?698*Mathf.Clamp01(Reading(V("fuel"),0)/100f):0);
            }
            else Text(value,35,246,720,54,lost?"Signal unavailable":coolant&&issue&&V(field)=="—"?"Temperature unavailable":
                issue?"Warning active":pressure&&!F("engine")?"Engine off":"Vehicle signal",26,tone,true);
            var context=SurfaceCard(p,1035,ServiceTop,818,ServiceHeight);
            Kicker(context,30,26,740,issue?warning.Level==WarningLevel.Stop?"STOP SAFELY":"VEHICLE WARNING":pressure?"POWERTRAIN STATUS":"DRIVER DISPLAY");
            string line=issue?state.WarningName(warning):pressure?(F("engine")?"Engine running":"Awaiting engine start"):
                V("pinMetric")==label?"Pinned to instruments":"Available on instruments";
            Text(context,29,70,751,72,line,43,issue?tone:Ink,true,TextAnchor.MiddleLeft,true).name="Vehicle reading status";
            string note=issue?state.WarningAdvice(warning):lost?"The measurement is unavailable.":
                pressure?"Oil pressure is reported while the engine is running.":
                !CanConfigure?"Select Park to change the pinned measurement.":"The pinned measurement appears along the bottom of the driver display.";
            ServiceNote(context,32,167,739,72,note);
            if(issue && warning.Level==WarningLevel.Stop)
                Text(context,32,251,741,61,"Warning shown on driver display",24,Muted);
            else if(pressure)ServiceChoice(context,30,251,330,70,"Back to vehicle","Vehicle status","back");
            else if(V("pinMetric")==label)
            {
                Glyph(context,33,270,31,"pin",Muted);
                Text(context,86,253,330,65,"Pinned to driver",26,Muted,true).name="Pinned reading confirmation";
            }
            else ServiceChoice(context,30,251,368,70,"Pin to driver","Pin to driver","pin",Control.Primary,CanConfigure);
        }

        void AlertPage(VisualElement p)
        {
            ServiceHeading(p,"Warnings");
            var active=state.ActiveWarnings();
            bool hasWarning=active.Count>0;
            VehicleWarning first=hasWarning?active[0]:default;
            var primary=SurfaceCard(p,ServiceX,ServiceTop,870,ServiceHeight,true);
            Color color=!hasWarning?Muted:first.Level==WarningLevel.Stop?Danger:first.Level==WarningLevel.Reminder?Ink:Amber;
            Panel(primary,0,27,5,308,color,2);
            if(hasWarning && first.Symbol!=null) Original(primary,30,27,58,54,first.Symbol);
            else Glyph(primary,34,30,48,hasWarning?"signal":"check",color);
            string level=!hasWarning?"Vehicle status":first.Level switch {
                WarningLevel.Stop=>"Stop safely", WarningLevel.Unavailable=>"Signal unavailable", WarningLevel.Reminder=>"Driver reminder",
                _=>first.Key=="caution" && F("cautionSeen")?"Caution acknowledged":"Caution"
            };
            Text(primary,105,24,728,53,level,27,color,true);
            Text(primary,30,91,811,76,hasWarning?state.WarningName(first):"No active warnings",51,Ink,true,TextAnchor.MiddleLeft,true).name="Primary warning";
            var advice=Live(primary,32,172,802,82,()=>hasWarning?state.WarningAdvice(first):"The instrument feed is available.",27,Muted);
            advice.name="Primary warning advice";
            advice.style.whiteSpace=WhiteSpace.Normal;
            advice.style.unityTextAlign=TextAnchor.UpperLeft;
            if(first.Key=="caution")
                ServiceChoice(primary,30,274,380,63,"Acknowledge caution",F("cautionSeen")?"Acknowledged":"Acknowledge caution","check",Control.Soft,!F("cautionSeen"));
            else ServiceChoice(primary,30,274,380,63,"Open vehicle","Vehicle status","vehicle");
            ServiceChoice(primary,432,274,403,63,"Warning lamp guide",state.VerifiedPark?"Indicator guide":"Park for indicator guide","list",Control.Soft,state.VerifiedPark);

            var side=SurfaceCard(p,1106,ServiceTop,747,ServiceHeight);
            int additional=Math.Max(0,active.Count-1);
            if(detail.StartsWith("warning/",StringComparison.Ordinal))
            {
                int index=state.VerifiedPark?active.FindIndex(w=>detail=="warning/"+w.Key):-1;
                if(index>0){SecondaryWarning(side,active[index]);return;}
                // A cleared warning or one promoted to primary leaves no stale secondary detail.
                detail="";
            }
            Kicker(side,27,19,530,"ALSO ACTIVE");
            Text(side,584,17,132,41,additional.ToString(),27,additional>0?Ink:Muted,true,TextAnchor.MiddleRight);
            if(additional==0)
            {
                Text(side,30,91,687,68,first.Key=="coreLost"?"Further signals unavailable":"No additional warnings",32,Muted,true);
                return;
            }
            const int perPage=4;
            int pages=(additional+perPage-1)/perPage;
            warningListPage=Math.Min(warningListPage,pages-1);
            int start=1+warningListPage*perPage;
            for(int i=start;i<Math.Min(active.Count,start+perPage);i++)
            {
                var warning=active[i];
                float y=64+(i-start)*54;
                Panel(side,26,y-2,694,1,Line);
                if(warning.Symbol!=null)Original(side,29,y+8,39,36,warning.Symbol);
                else Glyph(side,31,y+9,33,"signal",Amber);
                Text(side,83,y,475,50,state.WarningName(warning),28,Ink,true).name="Warning row "+warning.Key;
                Live(side,530,y,state.VerifiedPark?147:186,50,()=>state.WarningReading(warning),24,Muted,true,TextAnchor.MiddleRight,true);
                if(state.VerifiedPark)
                {
                    Glyph(side,695,y+16,16,"chevron",Muted);
                    var hit=Touch(side,23,y-1,696,53,"Inspect warning "+warning.Key,()=>SelectWarningDetail(warning.Key),Control.Overlay);
                    hit.tooltip="Read "+state.WarningName(warning);
                }
            }
            if(pages>1)
            {
                Text(side,29,293,236,52,"Page "+(warningListPage+1)+" of "+pages,22,Muted);
                Key(side,305,284,191,61,"Previous warnings","Previous","back",Control.Soft,
                    ()=>{warningListPage--;RequestLayout();},warningListPage>0);
                Key(side,508,284,206,61,"Next warnings","Next","chevron",Control.Soft,
                    ()=>{warningListPage++;RequestLayout();},warningListPage<pages-1);
            }
        }

        void SelectWarningDetail(string key)
        {
            if(key!=null&&!state.VerifiedPark)return;
            string focus=key!=null?"All active warnings":detail.StartsWith("warning/",StringComparison.Ordinal)?"Inspect warning "+detail.Substring(8):null;
            detail=key==null?"":"warning/"+key;
            RequestLayout();
            if(focus!=null)Root.schedule.Execute(()=>Root.Q<Button>(focus)?.Focus());
        }

        void SecondaryWarning(VisualElement panel,VehicleWarning warning)
        {
            Color tone=warning.Level==WarningLevel.Stop?Danger:warning.Level==WarningLevel.Reminder?Ink:Amber;
            string priority=warning.Level switch {
                WarningLevel.Stop=>"STOP SAFELY",WarningLevel.Caution=>"CAUTION",
                WarningLevel.Unavailable=>"SIGNAL UNAVAILABLE",_=>"DRIVER REMINDER"
            };
            if(warning.Symbol!=null)Original(panel,28,28,42,40,warning.Symbol);
            else Glyph(panel,31,31,34,"signal",tone);
            Text(panel,84,22,367,48,priority,21,tone,true);
            Key(panel,470,15,248,58,"All active warnings","All warnings","back",Control.Ghost,()=>SelectWarningDetail(null));
            Panel(panel,28,80,688,1,Line);
            Text(panel,27,93,689,71,state.WarningName(warning),44,Ink,true,TextAnchor.MiddleLeft,true).name="Secondary warning name";
            var note=Live(panel,31,181,680,151,()=>state.WarningAdvice(warning),28,Muted);
            note.name="Secondary warning advice";
            note.style.whiteSpace=WhiteSpace.Normal;
            note.style.unityTextAlign=TextAnchor.UpperLeft;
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
            ServiceHeading(p, "Trip computer");
            bool current = F("engine"), previous = state.PreviousTrip.HasValue;
            bool last = previous && (!current || detail == "trip/previous");
            bool hasDrive = current || last;
            readings.Add(() => {
                if (current != F("engine") || previous != state.PreviousTrip.HasValue) RequestLayout();
            });
            DriveReadings Read() => last ? state.PreviousTrip.GetValueOrDefault() : current ? state.CurrentTrip : default;
            Key(p, 1318, 88, 250, 60, "Trip current drive", "Current drive", null,
                last ? Control.Ghost : Control.Selected, () => OpenDetail(""), current);
            Key(p, 1582, 88, 269, 60, "Trip previous drive", "Last drive", null,
                last ? Control.Selected : Control.Ghost, () => OpenDetail("trip/previous"), previous);

            var primary = SurfaceCard(p, ServiceX, ServiceTop, 635, ServiceHeight, true);
            Kicker(primary, 31, 21, 567, "DISTANCE TRAVELLED");
            Live(primary, 28, 54, 579, 100, () => hasDrive ? state.TripDistanceText(Read().Distance) : "—",
                77, Ink, true, TextAnchor.MiddleLeft, true).name = "Trip total distance";
            Panel(primary, 31, 165, 568, 1, Line);
            bool guided = current && !last && F("guide");
            var arrival = !F("guest") && !F("valet") ? Read().LastArrival : null;
            string title = guided ? state.Destination.Name : arrival != null ? arrival.Name :
                last ? "Completed drive" : current ? "Drive in progress" : "Ready for a drive";
            Text(primary, 30, 180, 572, 58, title, 38, Ink, true, TextAnchor.MiddleLeft, true).name = "Trip destination";
            Live(primary, 32, 241, 570, 34, () => guided ? !state.PositionAvailable ? "Waiting for GPS" : V("dRoute") + " remaining" :
                last ? state.ParkedAt(Read().EndedUtc) : arrival != null ? "Destination reached" : current ?
                "Recording since ignition" : "Start the engine to record a drive.", 23, Muted);
            ServiceChoice(primary, 30, 289, 334, 54, "Open navigation", guided ? "View route" : "Open navigation", "map");

            var dashboard = SurfaceCard(p, 870, ServiceTop, 983, ServiceHeight);
            void Metric(float x, float y, string label, Func<DriveReadings,string> format, Func<string> caption = null)
            {
                if (caption == null) Text(dashboard, x, y, 283, 30, label, 22, Muted);
                else Live(dashboard, x, y, 283, 30, caption, 22, Muted).name = "Trip distance reference label";
                Live(dashboard, x - 1, y + 32, 290, 55, () => hasDrive ? format(Read()) : "—",
                    39, Ink, true, TextAnchor.MiddleLeft, true).name = "Trip " + label;
            }
            Metric(32, 23, "Elapsed", r => CockpitState.TripDuration(r.ElapsedSeconds));
            Metric(358, 23, "Moving", r => CockpitState.TripDuration(r.DisplaySeconds.Moving));
            Metric(680, 23, "Stopped", r => CockpitState.TripDuration(r.DisplaySeconds.Stopped));
            // The band is proportional to this drive's observed moving, stopped and missing time.
            var band = Panel(dashboard, 32, 129, 918, 7, Line, 3);
            Panel(band, 0, 0, 918, 7, C("#59676a"), 3);
            var sampled = Panel(band, 0, 0, 0, 7, C("#7f9091"), 3);
            var moving = Panel(band, 0, 0, 0, 7, Aqua, 3);
            readings.Add(() => {
                var r = Read();
                float Fraction(double time) => r.ElapsedSeconds > 0 ? (float)(time / r.ElapsedSeconds) : 0;
                band.style.display = hasDrive && r.ElapsedSeconds > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                sampled.style.width = 918 * Fraction(r.ObservedSeconds);
                moving.style.width = 918 * Fraction(r.MovingSeconds);
            });
            Metric(32, 166, "Average speed", r => state.TripSpeed(r.AverageKph));
            Metric(358, 166, "Top speed", r => state.TripSpeed(r.HasSpeed ? r.PeakKph : (double?)null));
            Metric(680, 166, "Distance reference", r => r.StagedDistance >= 5 ? state.TripDistanceText(r.SampledDistance) : state.TripOdometerText(r.OdometerKm),
                () => Read().StagedDistance >= 5 ? "Measured distance" : "Odometer");
            Panel(dashboard, 32, 271, 918, 1, Line);
            var note = Live(dashboard, 32, 286, 918, 57, () => {
                var r = Read();
                if (!hasDrive) return "Your last completed drive appears here after you park and switch off.";
                if (r.UnknownSeconds >= .01) {
                    long lost = r.DisplaySeconds.Unavailable;
                    string duration = lost > 0 ? CockpitState.TripDuration(lost) : "under 1 s";
                    return "Vehicle data unavailable for " + duration + (r.StagedDistance >= 5 ?
                        "   ·   Route advanced " + state.TripDistanceText(r.StagedDistance) : "   ·   Speeds use recorded time.");
                }
                if (r.StagedDistance >= 5) return "Route advanced " + state.TripDistanceText(r.StagedDistance) + " in the simulator. Speeds use measured travel.";
                return r.HasSpeed ? "Average speed includes time stopped." : "Speed readings begin when the vehicle moves.";
            }, 22, Muted);
            note.name = "Trip sampling note";
        }

        void AssistancePage(VisualElement p,string id)
        {
            bool hazards=F("hazard");
            ServiceHeading(p,"Roadside assistance");
            var location=SurfaceCard(p,ServiceX,ServiceTop,895,ServiceHeight,true);
            bool fix=state.PositionAvailable;
            var circuit=state.NearbyCircuit;
            Glyph(location,34,30,49,"locate",fix?Aqua:Amber);
            Kicker(location,102,36,730,fix?"SIMULATED LOCATION":"GPS UNAVAILABLE");
            Text(location,31,101,826,88,fix?(circuit?.Name??"APEX Test Grounds"):"Position unavailable",52,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(location,34,211,801,91,fix?(circuit?.Locality??(F("guide")||F("arrived")?V("leg"):"Grounds access road")):"The current location cannot be read.");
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
