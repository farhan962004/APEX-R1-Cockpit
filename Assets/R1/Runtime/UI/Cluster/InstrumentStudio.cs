using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static VisualElement Drawing(VisualElement parent,float x,float y,float w,float h,Action<Painter2D> paint)
        {
            var element=Box(parent,x,y,w,h);element.generateVisualContent+=ctx=>paint(ctx.painter2D);return element;
        }
        static Vector2 P(float x,float y)=>new Vector2(x,y);
        static void Stroke(Painter2D p,Color c,float width,params Vector2[] points)
        {
            p.strokeColor=c;p.lineWidth=width;p.lineJoin=LineJoin.Round;p.lineCap=LineCap.Round;p.BeginPath();p.MoveTo(points[0]);
            for(int i=1;i<points.Length;i++)p.LineTo(points[i]);p.Stroke();
        }
        static void Shape(Painter2D p,Color c,params Vector2[] points)
        {
            p.fillColor=c;p.BeginPath();p.MoveTo(points[0]);for(int i=1;i<points.Length;i++)p.LineTo(points[i]);p.ClosePath();p.Fill();
        }
        static void Arc(Painter2D p,float x,float y,float r,float from,float to,Color c,float thickness)
        {
            if(Mathf.Abs(to-from)<.02f)return;
            p.lineWidth=thickness;p.strokeColor=c;p.lineCap=LineCap.Round;p.BeginPath();
            int n=Mathf.Max(2,Mathf.CeilToInt(Mathf.Abs(to-from)/3));
            for(int i=0;i<=n;i++){float a=Mathf.Lerp(from,to,i/(float)n)*Mathf.Deg2Rad;var pt=P(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a));if(i==0)p.MoveTo(pt);else p.LineTo(pt);}p.Stroke();
        }
        static float Reading(string input,float fallback=-1)
        {
            return float.TryParse((input??"").Replace(",","").Replace("%",""),NumberStyles.Float,CultureInfo.InvariantCulture,out float result)?result:fallback;
        }
        void InstrumentHousing(VisualElement p)
        {
            // Open cutlines frame the two authoritative numbers without giving them a second dial.
            Drawing(p,0,0,1920,720,pen=>{
                // The woven flange is confined to the edge of the binnacle, as on the original Figma fascia.
                Shape(pen,C("#121e22"),P(0,0),P(458,0),P(198,83),P(0,83));
                Shape(pen,C("#131e23"),P(1488,0),P(1920,0),P(1920,82),P(1752,82));
                for(int i=0;i<24;i++){
                    float x=8+i*14;
                    Stroke(pen,C("#223136"),1,P(x,3),P(x-13,16));
                    Stroke(pen,C("#263439"),1,P(1570+x,3),P(1584+x,17));
                }
                Shape(pen,C("#11191c"),P(44,98),P(1845,98),P(1884,124),P(1860,246),P(1828,261),P(70,261),P(44,239));
                Shape(pen,C("#101619"),P(48,103),P(1836,103),P(1876,128),P(1852,241),P(1824,254),P(75,254),P(48,235));
                Stroke(pen,C("#344044"),1.2f,P(71,260),P(1828,260),P(1858,245));
                Stroke(pen,C("#243338"),1.5f,P(44,104),P(44,234),P(69,256));
                // The side readouts sit in shallow castings; the speed and selector share a deeper aperture.
                Shape(pen,C("#111b1f"),P(49,291),P(522,291),P(547,312),P(506,354),P(506,477),P(473,507),P(48,507));
                Shape(pen,C("#111b1f"),P(1355,292),P(1831,292),P(1868,310),P(1868,474),P(1836,486),P(1347,486),P(1347,326));
                Stroke(pen,C("#3a484c"),1.6f,P(53,290),P(199,290),P(212,286),P(395,286));
                Stroke(pen,C("#344348"),1.5f,P(1374,286),P(1623,286),P(1636,290),P(1831,290));
                Stroke(pen,C("#253439"),1.3f,P(53,511),P(469,511),P(506,480));
                Shape(pen,C("#1d292d"),P(653,280),P(1241,280),P(1292,318),P(1292,537),P(1250,563),P(618,563),P(584,540),P(584,346));
                Shape(pen,C("#111a1e"),P(654,285),P(1239,285),P(1284,321),P(1284,535),P(1250,557),P(618,557),P(590,535),P(590,349));
                Shape(pen,C("#172226"),P(1064,311),P(1235,311),P(1262,332),P(1262,493),P(1243,516),P(1064,516));
                Stroke(pen,C("#445155"),1.3f,P(1065,311),P(1235,311),P(1261,332));
                Stroke(pen,C("#354347"),1.5f,P(538,384),P(652,285),P(803,285));
                Stroke(pen,C("#2c3a3e"),1.5f,P(1084,285),P(1239,285),P(1327,357));
                Stroke(pen,C("#273439"),1.5f,P(473,539),P(595,539),P(630,566),P(739,566));
                Stroke(pen,C("#29363a"),1.5f,P(1157,567),P(1250,567),P(1289,539),P(1333,539));
                Shape(pen,C("#0e1517"),P(48,607),P(1872,607),P(1872,702),P(47,702));
                Stroke(pen,C("#222f33"),1,P(568,619),P(568,686));
                Stroke(pen,C("#222f33"),1,P(1268,619),P(1268,686));
            });
        }

        VisualElement DriverAudio(VisualElement p)
        {
            var card = Box(p, 1347, 310, 513, 168);
            card.name = "Driver now playing";
            Drawing(card, 0, 0, 513, 160, pen => {
                Shape(pen, C("#101d22"), P(23, 0), P(513, 0), P(496, 135), P(469, 159), P(0, 159));
                Shape(pen, C("#16282c"), P(22, 0), P(137, 0), P(115, 159), P(0, 159));
                Stroke(pen, C("#52757a"), 1.5f, P(24, 1), P(511, 1), P(495, 134));
                Stroke(pen, Aqua, 3, P(2, 156), P(22, 16));
            });
            var art = Picture(card, 35, 39, 80, 80, "Art/a009", Color.white, ScaleMode.ScaleAndCrop);
            Kicker(card, 145, 15, 342, "NOW PLAYING");
            Live(card, 142, 48, 344, 58, () => V("song"), 42, Ink, true, TextAnchor.MiddleLeft, true);
            Live(card, 145, 107, 326, 35, () => V("source") switch {
                "FM radio" => "Windsor FM",
                "Bluetooth" => "Bluetooth audio",
                _ => SessionRecording.For(V("song"))?.Artist ?? V("artist")
            }, 24, Muted);
            string previousResource = null;
            readings.Add(() => {
                string resource = V("source") == "FM radio" ? "Studio/signal" : CoverResource(V("song"));
                if (previousResource == resource) return;
                previousResource = resource;
                art.image = Load(resource);
                art.scaleMode = resource == "Studio/signal" ? ScaleMode.ScaleToFit : ScaleMode.ScaleAndCrop;
            });
            return card;
        }

        VisualElement DriverGuidanceProgress(VisualElement p)
        {
            var box = Box(p, 1380, 311, 468, 166);
            box.name = "Driver route progress";
            Kicker(box, 0, 0, 453, "TO DESTINATION");
            Live(box, -2, 32, 442, 64, () => state.PositionAvailable ? V("dRoute") : "Waiting for GPS",
                43, Ink, true, TextAnchor.MiddleLeft, true);
            Live(box, 0, 98, 445, 37, () => state.Destination.Name, 24, Muted);
            var rail = Panel(box, 0, 149, 430, 5, Line, 2);
            var progress = Panel(rail, 0, 0, 0, 5, Aqua, 2);
            readings.Add(() => {
                progress.style.width = 430 * state.RouteProgress;
                progress.style.backgroundColor = state.PositionAvailable ? Aqua : Quiet;
            });
            return box;
        }

        VisualElement DriverParkingSectors(VisualElement p)
        {
            var card=Box(p,1370,309,484,172);
            card.name="Driver parking sectors";
            const float cx=249,cy=88;
            int Level(ParkingSide side)
            {
                float range=state.ParkingClearance(side);
                if (float.IsNaN(range)||float.IsPositiveInfinity(range)) return 0;
                return range<CockpitState.ParkingStopRange ? 3 : range<=CockpitState.ParkingChimeRange ? 2 : 1;
            }
            var diagram=Drawing(card,0,0,484,172,pen=>{
                Shape(pen,C("#101b20"),P(16,1),P(482,1),P(482,143),P(459,169),P(1,169),P(1,19));
                Stroke(pen,C("#35464a"),1.5f,P(16,1),P(482,1),P(482,142));
                // Driver's view: the nose is up. The windshield, headlamps and each sensing sector stay fixed.
                Vector2 At(float x,float y)=>P(cx+x,cy+y);
                DrawVehiclePlan(pen,(x,z)=>At(19*x,-19*z),19);
                foreach(var side in ParkingViews)
                {
                    int level=Level(side);
                    float sign=side is ParkingSide.Front or ParkingSide.Left ? -1 : 1;
                    if(!state.ParkingSectorAvailable(side))
                    {
                        Vector2 center=side is ParkingSide.Front or ParkingSide.Rear ? At(0,sign*52) : At(sign*42,0);
                        Stroke(pen,Amber,2,center+P(-4,-4),center+P(4,4));
                        Stroke(pen,Amber,2,center+P(-4,4),center+P(4,-4));
                        continue;
                    }
                    Color active=level==3?Danger:level==2?Amber:Aqua;
                    for(int band=0;band<3;band++)
                    {
                        bool lit=band>=3-level;
                        Color color=lit?active:C("#34464b");
                        float width=lit?4.6f:1.6f;
                        if(side is ParkingSide.Front or ParkingSide.Rear){
                            float y=sign*(48+band*6);
                            Stroke(pen,color,width,At(-32,y-5*sign),At(-20,y),At(20,y),At(32,y-5*sign));
                        }else{
                            float x=sign*(30+band*7);
                            Stroke(pen,color,width,At(x-5*sign,-29),At(x,-20),At(x,20),At(x-5*sign,29));
                        }
                    }
                }
            });
            Text(card,16,9,138,29,"SURROUND",19,Muted,true);
            Live(card,16,82,135,48,()=>state.ParkingSensorFaults==ParkingDirections.None?"":"Limited coverage",17,Amber,true);
            Text(card,cx-54,1,108,24,"FRONT",16,Muted,true,TextAnchor.MiddleCenter);
            int previous=-1;
            readings.Add(()=>{
                int sectors=Level(ParkingSide.Front)|(Level(ParkingSide.Rear)<<2)|(Level(ParkingSide.Left)<<4)|(Level(ParkingSide.Right)<<6)|((int)state.ParkingSensorFaults<<8);
                if(sectors!=previous){previous=sectors;diagram.MarkDirtyRepaint();}
            });
            return card;
        }

        void DrawInstruments(VisualElement p,bool withLamps=true)
        {
            VehicleWarning? attention=state.ClusterInterruption;
            readings.Add(()=>attention=state.ClusterInterruption);
            InstrumentHousing(p);
            DriverModeFascia(p);
            Original(p,66,32,245,36,"a001");
            var mode=Live(p,1470,22,342,54,()=>F("trackMode")?"TRACK":"ROAD",32,Accent,true,TextAnchor.MiddleRight,true);
            var modeLine=Panel(p,1831,35,8,31,Accent);animation.Add(_=>{mode.style.color=Accent;modeLine.style.backgroundColor=Accent;});
            var modeRegister=Drawing(p,1500,73,343,7,pen=>{
                Stroke(pen,C("#2f3c40"),1.5f,P(125,5),P(236,5),P(245,1),P(340,1));
                if(Illumination.ModeLight>.005f)
                    Stroke(pen,A(Accent,Illumination.ModeLight*.85f),3,P(125,5),P(236,5),P(245,1),P(340,1));
            });
            float previousMode=Illumination.ModeLight;
            animation.Add(_=>{
                if(previousMode==Illumination.ModeLight)return;
                previousMode=Illumination.ModeLight;modeRegister.MarkDirtyRepaint();
            });
            if(withLamps)DriverIndicatorLamps(p);
            string EngineStatus()
            {
                if (!F("core")) return "INSTRUMENT FEED LOST";
                float rpm = Reading(V("rpm"));
                if (!F("redFault") && !state.CanShiftUp && rpm >= CockpitState.RedlineRpm)
                    return rpm >= CockpitState.LimiterRpm ? "RPM LIMIT" : "HIGH ENGINE SPEED";
                if (state.Scene=="startup") return "INSTRUMENTS ONLINE";
                return state.Starting ? "V8   /   IGNITION" : F("engine") ? "V8   /   ENGINE RUNNING" : "V8   /   ENGINE OFF";
            }
            var engineLine=Live(p,737,26,445,40,EngineStatus,20,Muted,true,TextAnchor.MiddleCenter);
            engineLine.name="Driver engine status";
            readings.Add(()=>engineLine.style.color=F("core")&&!F("redFault")&&!state.CanShiftUp&&Reading(V("rpm"))>=CockpitState.RedlineRpm?Danger:Muted);
            Panel(p,65,85,1790,1,Line);
            Kicker(p,206,100,680,"ENGINE SPEED    /    RPM × 1,000");Live(p,1380,95,350,41,()=>F("core")?V("rpm")+" rpm":"— rpm",25,Muted,true,TextAnchor.MiddleRight,true);
            Ribbon(p);
            // Fine engraved ticks align with the eight flag cells, independent of the active theme.
            Drawing(p,211,131,1490,8,pen=>{
                for(int i=0;i<=32;i++){
                    float x=1+1486*i/32f;
                    Stroke(pen,i%4==0?C("#728181"):C("#283536"),1,P(x,7),P(x,i%4==0?1:4));
                }
            });
            // Numeric speed always displays the latest authoritative sample. Only the peripheral index eases.
            float currentSpeed=Mathf.Max(0,Reading(V("speed"))),displayFuel=Mathf.Max(0,Reading(V("fuel")));
            var dial=Drawing(p,662,496,348,17,pen=>{
                float fill=F("core") ? Mathf.Clamp01(currentSpeed/V8Longitudinal.TopSpeedKph)*8 : 0;
                for(int i=0;i<8;i++){
                    float x=2+43*i, f=Mathf.Clamp01(fill-i);
                    Shape(pen,C("#394749"),P(x+4,3),P(x+39,3),P(x+35,10),P(x,10));
                    if(f>0)Shape(pen,C("#c7d2cb"),P(x+4,3),P(x+4+35*f,3),P(x+35*f,10),P(x,10));
                }
            });
            dial.name="Driver graduated speed index";
            Text(p,681,286,304,39,"ROAD SPEED",20,Quiet,true,TextAnchor.MiddleCenter,false,1.2f);
            Live(p,647,306,376,204,()=>F("core")?V("speed"):"—",192,Ink,true,TextAnchor.MiddleCenter,true).name="Cluster road speed";
            Text(p,686,514,296,37,"km/h",29,Muted,true,TextAnchor.MiddleCenter,true);
            var secondary=Live(p,680,546,308,42,()=>V("secondarySpeed"),23,Muted,false,TextAnchor.MiddleCenter);
            Show(secondary,()=>F("core")&&!string.IsNullOrWhiteSpace(V("secondarySpeed")));
            Panel(p,1044,334,1,177,C("#354247"));
            var shiftLights=Drawing(p,1090,315,154,15,pen=>{
                float value=Reading(V("rpm"),0);
                if(!state.CanShiftUp||F("redFault"))return;
                for(int i=0;i<5;i++){
                    float x=i*29;
                    Color c=value>=CockpitState.RedlineRpm-800+i*200?(i>=3?Danger:Amber):C("#344145");
                    Shape(pen,c,P(x+3,2),P(x+25,2),P(x+22,7),P(x,7));
                }
            });
            int lastShiftLevel=-2;
            readings.Add(()=>{
                bool canShift=state.CanShiftUp&&!F("redFault");
                int level=canShift?Mathf.Clamp(Mathf.FloorToInt((Reading(V("rpm"))-CockpitState.RedlineRpm+800)/200)+1,0,5):-1;
                if(level!=lastShiftLevel){lastShiftLevel=level;shiftLights.MarkDirtyRepaint();}
            });
            Live(p,1095,328,163,146,()=>F("core")?V("gear"):"—",113,Ink,true,TextAnchor.MiddleCenter,true).name="Cluster selected gear";
            bool ShiftNow()=>state.CanShiftUp && !F("redFault") && Reading(V("rpm"))>=CockpitState.RedlineRpm;
            var gearHint=Live(p,1059,467,254,45,()=>ShiftNow()?"UPSHIFT":!F("core")?"GEAR":V("gearLabel")=="DRIVE"?(V("transmission")=="Manual"?"MANUAL   ·   D":"AUTO   ·   D"):V("gearLabel"),24,Muted,true,TextAnchor.MiddleCenter);
            readings.Add(()=>{gearHint.style.color=ShiftNow()?Danger:Muted;gearHint.style.fontSize=ShiftNow()?32:24;});
            var context=Box(p,68,313,490,227);
            Show(context,()=>F("core") || state.ShowRoadGuidance && state.PositionAvailable);
            var icon=Glyph(context,0,0,49,"trip",Aqua);
            var contextTitle=Text(context,70,2,401,44,"",20,Quiet,true);
            var contextValue=Text(context,0,57,512,74,"",49,Ink,true,TextAnchor.MiddleLeft,true);
            var contextDetail=Text(context,1,133,509,55,"",25,Muted);
            contextTitle.name="Driver context title"; contextValue.name="Driver context value"; contextDetail.name="Driver context detail";
            bool WarningOwnsSlot()=>attention.HasValue;
            bool HasDrivingCue()=>F("trackMode") && state.TrackStartCue.Length>0 && !WarningOwnsSlot() && !state.ShowRoadGuidance && !state.ParkingActive;
            var cueLine=Panel(context,1,201,221,4,Track,2);
            Show(cueLine,HasDrivingCue);
            readings.Add(()=>cueLine.style.opacity=Reduced?1:.45f+.55f*state.TrackCueStrength);
            (string title,string value,string detail,string glyph) Context()
            {
                if (state.Scene=="reverse") return ("PARKING ASSIST",ParkingHeadline(),ParkingDetail(),"locate");
                if (state.ShowRoadGuidance || (!F("trackMode") && F("driverNav")))
                {
                    if(!F("guide") && !F("arrived"))return ("NAVIGATION",state.PositionAvailable?"No active route":"Waiting for GPS",
                        state.PositionAvailable?"Select a destination on the companion.":"Position unavailable.","nav");
                    string turn=V("nextTurn");
                    string glyph=turn.StartsWith("Left") ? "routeLeft" : turn.StartsWith("Right") ? "routeRight" : "nav";
                    return (F("guide")&&!F("gpsLost") ? "NEXT TURN" : "NAVIGATION",turn,V("leg"),glyph);
                }
                if (HasDrivingCue())
                {
                    if (state.TrackStartCue is "3" or "2" or "1" or "GO")
                        return ("STANDING START",state.TrackStartCue,state.TrackStartCue=="GO"?"Timer running":"Hold at zero","timer");
                    string cue=state.TrackStartCue switch {
                        "ROLLING START ARMED"=>"Rolling start armed",
                        "TIMER STARTED"=>"Timer started",
                        "START LINE CROSSED"=>"Start line crossed",
                        "LAP RECORDED"=>"Lap recorded",
                        _=>state.TrackStartCue
                    };
                    return ("CIRCUIT TIMING",cue,state.SelectedCircuit.Name,"timer");
                }
                if (F("trackInstrument")) return ("LAP TIMING",V("trackReading"),V("trackSub"),"timer");
                if (F("trackMode") && state.LiveDrive)
                {
                    string distance=state.RunMetres<1000 && V("distanceUnit")!="Miles"
                        ? Math.Floor(state.RunMetres).ToString(CultureInfo.InvariantCulture)+" m" : state.RouteDistance(state.RunMetres);
                    return ("RUN DISTANCE",distance,"Untimed run","track");
                }
                if (F("trackMode")) return ("LAP TIMING","Standby",state.AtSelectedCircuit?state.SelectedCircuit.Name:"Away from selected circuit","timer");
                if (F("powerView")) return ("POWERTRAIN",F("core") ? V("pressure") : "—","Oil pressure","driver");
                bool live=F("engine");
                var trip=live?state.CurrentTrip:state.PreviousTrip.GetValueOrDefault();
                string subtitle=trip.HasSpeed ? CockpitState.TripDuration(trip.DisplaySeconds.Moving)+" moving   ·   "+state.TripSpeed(trip.AverageKph)+" avg" :
                    live?"Since ignition":"Starts at ignition";
                return (live?"THIS DRIVE":state.PreviousTrip.HasValue?"LAST DRIVE":"TRIP DISTANCE",
                    live||state.PreviousTrip.HasValue?state.TripDistanceText(trip.Distance):"—",subtitle,"trip");
            }
            string currentGlyph=null;
            readings.Add(()=>{
                var info=Context();
                contextTitle.text=info.title; contextValue.text=info.value; contextDetail.text=info.detail;
                contextValue.style.color=state.Scene=="reverse" && state.ParkingBlocked ? Danger : Ink;
                icon.tintColor=state.Scene=="reverse" || state.ShowRoadGuidance || F("driverNav")?Aqua:F("trackMode")?Track:F("powerView")?Muted:Road;
                contextValue.style.fontSize=HasDrivingCue() && info.title=="STANDING START"?72:HasDrivingCue()?42:49;
                if(currentGlyph!=info.glyph){currentGlyph=info.glyph;icon.image=Load("Studio/"+currentGlyph);}
            });
            bool TrackPedals()=>F("trackMode") && state.LiveDrive && !state.ShowRoadGuidance;
            bool RightSlotAvailable() => !WarningOwnsSlot() && state.Scene!="reverse" && !TrackPedals() && !state.ShowRoadGuidance;
            bool ShowTemperatures()=>RightSlotAvailable() && F("powerView") && !F("trackMode");
            bool DrivingWithMusic() => !F("park") && V("gearLabel") == "DRIVE" && F("playing") && !F("callActive");
            var nowPlaying = DriverAudio(p);
            Show(nowPlaying, () => RightSlotAvailable() && !ShowTemperatures() && DrivingWithMusic());
            var temperatures=DriverEngineTemperatures(p);
            Show(temperatures,ShowTemperatures);
            var routeProgress=DriverGuidanceProgress(p);
            Show(routeProgress,()=>state.ShowRoadGuidance && state.Scene!="reverse" && !WarningOwnsSlot());
            var ambient=Box(p,1380,312,466,172);
            ambient.name = "Driver outside weather";
            Show(ambient,()=>RightSlotAvailable() && !ShowTemperatures() && !DrivingWithMusic());
            string SkyGlyph()=>!state.WeatherFresh ? "signal" : state.Raining ? "rain" : "light";
            string currentSky=SkyGlyph();
            var weatherGlyph=Glyph(ambient,0,0,39,currentSky,Muted);
            Kicker(ambient,55,2,331,"OUTSIDE");
            Live(ambient,0,61,443,68,()=>state.AmbientText,48,Ink,true,TextAnchor.MiddleLeft,true);
            Live(ambient,0,137,440,39,()=>state.SkyText,23,Muted);
            readings.Add(()=>{
                string glyph=SkyGlyph();
                if(glyph!=currentSky){currentSky=glyph;weatherGlyph.image=Load("Studio/"+glyph);}
            });
            var sectors=DriverParkingSectors(p);
            Show(sectors,()=>state.ParkingActive&&!WarningOwnsSlot());
            var warning=Box(p,1370,305,485,284);warning.name="Driver warning";Show(warning,WarningOwnsSlot);
            var severityFace=Panel(warning,-15,-8,498,197,C("#251b1e"),10);
            var stripe=Panel(warning,0,5,4,178,Danger);
            var severity=Live(warning,26,1,444,41,()=>attention?.Level==WarningLevel.Stop?"STOP SAFELY":attention?.Level==WarningLevel.Unavailable?"DATA UNAVAILABLE":"CAUTION",20,Danger,true);
            var headline=Live(warning,24,53,456,71,()=>attention.HasValue?state.WarningName(attention.Value):"",43,Ink,true,TextAnchor.MiddleLeft,true);
            headline.name="Cluster warning headline";
            Live(warning,24,132,459,49,()=>attention?.Key switch {
                "oil"=>"Switch off engine when stopped.", "hot"=>"Allow the engine to cool.", "brake"=>"Stop and check the braking system.",
                "coreLost"=>"Speed and gear unavailable.", "oilUnknown"=>"Oil temperature cannot be verified.",
                "caution"=>F("oilUnknown")?"Last reading high. Ease engine load.":"Reduce engine load.", _=>""
            },24,Muted);
            readings.Add(()=>{
                bool red=attention?.Level==WarningLevel.Stop;stripe.style.backgroundColor=severity.style.color=red?Danger:Amber;
                headline.style.fontSize=headline.text.Length>22?35:43;
                severityFace.style.backgroundColor=red?C("#281c20"):C("#241f17");
            });
            var pedals=Box(p,1380,312,470,168);
            pedals.name="Driver track pedals";
            Show(pedals,()=>state.Scene!="reverse"&&TrackPedals()&&!WarningOwnsSlot());
            Live(pedals,0,0,224,30,()=>V("session")=="Timing"?"SESSION":"PEDAL INPUT",20,Quiet,true);
            var timer=Live(pedals,0,32,210,49,()=>CockpitState.TripDuration(state.TrackElapsedSeconds),32,Ink,true,TextAnchor.MiddleLeft,true);
            timer.name="Driver session elapsed";
            Show(timer,()=>V("session")=="Timing");
            var peakLabel=Text(pedals,240,0,210,30,"PEAK SPEED",20,Quiet,true);
            var peak=Live(pedals,240,32,214,49,()=>state.TrackTopText,32,Ink,true,TextAnchor.MiddleLeft,true);
            peak.name="Driver session top speed";
            Show(peakLabel,()=>V("session")=="Timing"); Show(peak,()=>V("session")=="Timing");
            var input=Live(pedals,0,32,439,49,()=>V("transmission")+"   ·   "+(V("session")=="Armed"?"Start line ahead":"Untimed run"),
                27,Muted,false);
            Show(input,()=>V("session")!="Timing");
            Text(pedals,0,87,151,34,"Throttle",22,Muted);Text(pedals,0,125,151,34,"Brake",22,Muted);
            var th=Panel(pedals,145,102,263,8,Line,3);var br=Panel(pedals,145,140,263,8,Line,3);
            var thFill=Panel(th,0,0,0,8,Track,3);var brFill=Panel(br,0,0,0,8,Aqua,3);
            readings.Add(()=>{thFill.style.width=263*(float)state.AppliedThrottle;brFill.style.width=263*(float)state.AppliedBrake;});
            if(withLamps)DriverWarningLamps(p);
            Panel(p,66,594,1788,1,Line);
            Kicker(p,69,610,460,"ODOMETER");Live(p,66,642,460,59,()=>V("odo"),40,Ink,true,TextAnchor.MiddleLeft,true);
            bool FuelPinned()=>V("pinMetric")=="Fuel level";
            Live(p,688,610,484,32,()=>state.OilWarming?"OIL WARM-UP":FuelPinned()?"POWERTRAIN":"DRIVER METRIC",21,Quiet,true);
            Live(p,687,643,160,57,()=>state.OilWarming?V("oilTemp"):FuelPinned()?(F("core")?V("oilTemp"):"—"):state.PinnedReading,41,Ink,true,TextAnchor.MiddleLeft,true);
            Live(p,855,650,392,45,()=>state.OilWarming?(F("engine")?"Drive gently":"Cold engine"):FuelPinned()?"Oil temperature":V("pinMetric"),23,Muted);
            var thermal=Drawing(p,688,697,525,13,pen=>{
                if(!state.OilWarming)return;
                float ready=Mathf.Clamp01((float)state.WarmupFraction), end=4+505*ready;
                Stroke(pen,C("#39494c"),3,P(4,5),P(509,5));
                if(end>4.1f)Stroke(pen,Aqua,4,P(4,5),P(end,5));
                Stroke(pen,Road,2,P(509,0),P(509,11));
                Shape(pen,Ink,P(end-3,4),P(end,0),P(end+3,4),P(end,10));
            });
            thermal.name="Measured oil warmup scale";
            double lastWarm=-1;
            readings.Add(()=>{double now=state.OilWarming?state.WarmupFraction:-1;if(now!=lastWarm){thermal.MarkDirtyRepaint();lastWarm=now;}});
            Glyph(p,1336,623,36,"fuel",Muted);
            var pinnedFuel=Text(p,1505,605,345,30,"PINNED  /  FUEL LEVEL",18,Quiet,true);
            Show(pinnedFuel,FuelPinned);
            Live(p,1384,615,105,63,()=>F("core")?V("fuel"):"—",39,Ink,true,TextAnchor.MiddleLeft,true);
            var fuel=Drawing(p,1506,638,349,25,pen=>{
                for(int i=0;i<16;i++){float x=i*21;float amount=F("core")?Mathf.Clamp01(displayFuel/100f*16-i):0;Shape(pen,C("#374043"),P(x,4),P(x+16,4),P(x+13,15),P(x-2,15));if(amount>0)Shape(pen,F("lowFuel")?Amber:Accent,P(x,4),P(x+16*amount,4),P(x+16*amount-2,15),P(x-2,15));}
            });
            float lastBlend=-1;
            animation.Add(dt=>{
                float oldSpeed=currentSpeed,oldFuel=displayFuel;
                float t=Reduced?1:1-Mathf.Exp(-dt*17),target=F("core")?Mathf.Max(0,Reading(V("speed"))):0;
                currentSpeed=Mathf.Lerp(currentSpeed,target,t);displayFuel=Mathf.Lerp(displayFuel,Mathf.Max(0,Reading(V("fuel"))),t);
                if(!Mathf.Approximately(oldSpeed,currentSpeed)||lastBlend!=modeBlend)dial.MarkDirtyRepaint();
                if(!Mathf.Approximately(oldFuel,displayFuel)||lastBlend!=modeBlend)fuel.MarkDirtyRepaint();lastBlend=modeBlend;
            });
            readings.Add(()=>{if(!F("core")){dial.MarkDirtyRepaint();fuel.MarkDirtyRepaint();}});
        }
        void OriginalLamp(VisualElement p,string key,float x,float y,float size,bool blinks)
        {
            var art=Array.Find(state.View("driver").nodes,n=>n.t=="art"&&n.show==key);
            if(art==null)return;
            var image=Original(p,x,y,size,size,art.texture);
            image.name="Cluster telltale "+key;
            Show(image,()=>state.IsTelltaleLit(key));if(blinks)animation.Add(_=>image.style.opacity=Time.unscaledTime%1f<.5f?1:0);
        }
        void DriverIndicatorLamps(VisualElement p)
        {
            OriginalLamp(p,"left",581,32,52,true);OriginalLamp(p,"right",1291,32,52,true);OriginalLamp(p,"high",1217,33,48,false);
        }
        void DriverWarningLamps(VisualElement p)
        {
            string[] lamps={"belt","brake","parkLamp","abs","esc","airbag","passenger","tpms","battery","oil","mil","door","hot","lowFuel","caution"};
            for(int i=0;i<lamps.Length;i++)OriginalLamp(p,lamps[i],1390+i%8*55,490+i/8*51,42,false);
        }
        void Ribbon(VisualElement p)
        {
            const float w=1490,step=w/8f;
            Color baseCell=C("#354447"),redCell=C("#714047");
            Color darkBaseCell=Color.Lerp(baseCell,Base,.36f),darkRedCell=Color.Lerp(redCell,Base,.36f);
            Color darkRed=Color.Lerp(Danger,Base,.45f);
            float rpm=Mathf.Max(0,Reading(V("rpm"))),blend=-1;bool valid=F("core");
            var strip=Drawing(p,211,142,w+22,86,pen=>{
                bool hasSignal=F("core");
                Color litCell=Accent,darkCell=Color.Lerp(litCell,Base,.45f);
                for(int i=0;i<8;i++)
                {
                    float x=i*step;
                    Shape(pen,C("#10171a"),P(x+16,6),P(x+step,6),P(x+step-18,68),P(x-2,68));
                    Shape(pen,C("#1c2629"),P(x+15,2),P(x+step-2,2),P(x+step-19,64),P(x-2,64));
                    Stroke(pen,C("#435055"),1.3f,P(x+16,2),P(x+step-3,2));
                    for(int j=0;j<6;j++)for(int row=0;row<3;row++)
                    {
                        float l=x+24+j*24-row*3,top=12+row*14;
                        float cellStart=(i+j/6f)*1000;
                        bool red=cellStart+.1f>=CockpitState.RedlineRpm;
                        float energy=hasSignal?Mathf.Clamp01((rpm-cellStart)*.006f):0;
                        bool bright=(j+row)%2==0;
                        Color unlit=red?(bright?redCell:darkRedCell):(bright?baseCell:darkBaseCell);
                        Color lit=red?(bright?Danger:darkRed):(bright?litCell:darkCell);
                        Color c=Color.Lerp(unlit,lit,energy);
                        Shape(pen,c,P(l+3,top),P(l+21,top),P(l+18,top+10),P(l,top+10));
                    }
                }
                float threshold=w*CockpitState.RedlineRpm/CockpitState.LimiterRpm;
                Stroke(pen,C("#de6b70"),3,P(threshold,65),P(w-14,65));
                if(hasSignal){float x=Mathf.Clamp01(rpm/CockpitState.LimiterRpm)*w;var edge=rpm>=CockpitState.RedlineRpm?Danger:Ink;
                    Stroke(pen,A(edge,.55f),2,P(x+6,12),P(x-6,58));Shape(pen,edge,P(x,67),P(x-5,78),P(x+5,78));}
            });
            strip.name="APEX chequered rev ribbon";
            for(int i=0;i<=8;i++)Text(p,195+i*step,227,39,37,i.ToString(),24,i<7?Muted:Ink,false,TextAnchor.MiddleCenter,true);
            Text(p,211+w*CockpitState.RedlineRpm/CockpitState.LimiterRpm-28,228,56,31,"7.5",19,Danger,true,TextAnchor.MiddleCenter,true);
            readings.Add(()=>{
                if(valid==F("core"))return;
                valid=F("core");rpm=valid?Mathf.Max(0,Reading(V("rpm"))):0;strip.MarkDirtyRepaint();
            });
            animation.Add(dt=>{float before=rpm;float goal=valid?Mathf.Max(0,Reading(V("rpm"))):0;rpm=Reduced?goal:Mathf.Lerp(rpm,goal,1-Mathf.Exp(-dt*18));if(!Mathf.Approximately(rpm,before)||blend!=modeBlend)strip.MarkDirtyRepaint();blend=modeBlend;});
        }
    }
}
