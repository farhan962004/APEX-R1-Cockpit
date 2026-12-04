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
            DriverIntakeSurface(p);
            // A quiet ledge divides the fixed tachometer from the changing information below it.
            Panel(p,68,268,1784,1,C("#293338"));
            Panel(p,66,605,1788,96,C("#0e1517"));
            Panel(p,565,623,1,58,C("#263034"));
            Panel(p,1264,623,1,58,C("#263034"));
        }

        VisualElement DriverAudio(VisualElement p)
        {
            var card = Box(p, 1347, 310, 513, 168);
            card.name = "Driver now playing";
            var art = Picture(card, 31, 39, 83, 83, "Art/a009", Color.white, ScaleMode.ScaleAndCrop);
            Panel(card, 31, 132, 83, 2, C("#49585a"));
            Kicker(card, 139, 14, 350, "NOW PLAYING");
            Live(card, 137, 48, 352, 58, () => V("song"), 42, Ink, true, TextAnchor.MiddleLeft, true);
            Live(card, 139, 107, 340, 35, () => V("source") switch {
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
                if (!state.InstrumentFeedAvailable) return "INSTRUMENT FEED LOST";
                float rpm = Reading(V("rpm"));
                if (!state.HasStopWarning && !state.CanShiftUp && rpm >= CockpitState.RedlineRpm)
                    return rpm >= CockpitState.LimiterRpm ? "RPM LIMIT" : "HIGH ENGINE SPEED";
                return state.Starting ? "V8   /   IGNITION" : F("engine") ? "V8   /   ENGINE RUNNING" : "V8   /   ENGINE OFF";
            }
            var engineLine=Live(p,737,26,445,40,EngineStatus,20,Muted,true,TextAnchor.MiddleCenter);
            engineLine.name="Driver engine status";
            readings.Add(()=>engineLine.style.color=state.InstrumentFeedAvailable&&!state.HasStopWarning&&!state.CanShiftUp&&Reading(V("rpm"))>=CockpitState.RedlineRpm?Danger:Muted);
            Panel(p,65,85,1790,1,Line);
            Kicker(p,206,100,680,"ENGINE SPEED    /    RPM × 1,000");Live(p,1380,95,350,41,()=>state.InstrumentFeedAvailable?V("rpm")+" rpm":"— rpm",25,Muted,true,TextAnchor.MiddleRight,true);
            Ribbon(p);
            // Fine engraved ticks align with the eight flag cells, independent of the active theme.
            Drawing(p,211,131,1490,8,pen=>{
                for(int i=0;i<=32;i++){
                    float x=1+1486*i/32f;
                    Stroke(pen,i%4==0?C("#728181"):C("#283536"),1,P(x,7),P(x,i%4==0?1:4));
                }
            });
            var primary=Box(p,0,0,1920,720);
            primary.name="Driver primary instruments";
            // The needle and the instantaneous digits share one calibrated road-speed sample.
            bool speedValid=state.InstrumentFeedAvailable;
            float currentSpeed=speedValid ? Mathf.Max(0,Reading(V("speed"))) : 0;
            float displayFuel=Mathf.Max(0,Reading(V("fuel")));
            const float cx=836, cy=432;
            var center=P(160,160);
            var dial=Drawing(primary,cx-160,cy-160,320,320,pen=>{
                // Continuous bezel, with an open graduated scale so the units have room at six o'clock.
                Arc(pen,160,160,157,0,360,C("#2b383b"),2);
                Arc(pen,160,160,154,194,314,C("#485355"),1.1f);
                Arc(pen,160,160,149,153,387,C("#4a595b"),3);
                for(int tick=0;tick<=32;tick++){
                    float angle=SpeedDialAngle(tick*10)*Mathf.Deg2Rad;
                    var direction=P(Mathf.Cos(angle),Mathf.Sin(angle));
                    bool major=tick%4==0;
                    Stroke(pen,major?C("#a2aeac"):C("#657678"),major?2.7f:1.4f,
                        center+direction*(major?137:142),center+direction*147);
                }
                if(!state.InstrumentFeedAvailable)return;
                float end=SpeedDialAngle(currentSpeed);
                Arc(pen,160,160,149,153,end,Accent,3.5f);
                float theta=end*Mathf.Deg2Rad;
                var axis=P(Mathf.Cos(theta),Mathf.Sin(theta));
                var normal=P(-axis.y,axis.x);
                var heel=center+axis*151;
                Shape(pen,Accent,heel+normal*5.2f,heel-normal*5.2f,center+axis*126);
                Stroke(pen,Ink,1.3f,heel-normal*3.5f,heel+normal*3.5f);
            });
            dial.name="Driver classic speed dial";
            for(int mark=0;mark<=4;mark++){
                int speed=mark*80;
                float angle=SpeedDialAngle(speed)*Mathf.Deg2Rad;
                // The endpoint numerals sit below their engraved ticks, outside the three-digit reading.
                float x=cx+122*Mathf.Cos(angle),y=cy+124*Mathf.Sin(angle);
                if(mark==0||mark==4)y+=18;
                Text(primary,x-24,y-12,48,24,speed.ToString(),18,Muted,false,TextAnchor.MiddleCenter,true);
            }
            Live(primary,648,343,376,174,()=>state.InstrumentFeedAvailable?V("speed"):"—",156,Ink,true,TextAnchor.MiddleCenter,true).name="Cluster road speed";
            Text(primary,719,500,234,39,"km/h",31,Muted,true,TextAnchor.MiddleCenter,true);
            var secondary=Live(primary,718,533,236,34,()=>V("secondarySpeed"),21,Muted,false,TextAnchor.MiddleCenter);
            Show(secondary,()=>state.InstrumentFeedAvailable&&!string.IsNullOrWhiteSpace(V("secondarySpeed")));
            Panel(primary,1044,346,1,151,C("#354247"));
            var shiftLights=Drawing(primary,1090,315,154,15,pen=>{
                float value=Reading(V("rpm"),0);
                if(!state.CanShiftUp||state.HasStopWarning)return;
                for(int i=0;i<5;i++){
                    float x=i*29;
                    Color c=value>=CockpitState.RedlineRpm-800+i*200?(i>=3?Danger:Amber):C("#344145");
                    Shape(pen,c,P(x+3,2),P(x+25,2),P(x+22,7),P(x,7));
                }
            });
            int lastShiftLevel=-2;
            readings.Add(()=>{
                bool canShift=state.CanShiftUp&&!state.HasStopWarning;
                int level=canShift?Mathf.Clamp(Mathf.FloorToInt((Reading(V("rpm"))-CockpitState.RedlineRpm+800)/200)+1,0,5):-1;
                if(level!=lastShiftLevel){lastShiftLevel=level;shiftLights.MarkDirtyRepaint();}
            });
            Live(primary,1095,328,163,146,()=>state.InstrumentFeedAvailable?V("gear"):"—",113,Ink,true,TextAnchor.MiddleCenter,true).name="Cluster selected gear";
            bool ShiftNow()=>state.CanShiftUp && !state.HasStopWarning && Reading(V("rpm"))>=CockpitState.RedlineRpm;
            string TransmissionStatus()
            {
                if(!state.InstrumentFeedAvailable)return "GEAR";
                if(DriverShowsOpeningPlate)return F("engine")?"ENGINE RUNNING":"ENGINE OFF";
                if(ShiftNow())return "UPSHIFT";
                if(V("gearLabel")!="DRIVE")return V("gearLabel");
                return V("transmission")=="Manual"?"MANUAL   ·   D":"AUTO   ·   D";
            }
            var gearHint=Live(primary,1059,467,254,45,TransmissionStatus,24,Muted,true,TextAnchor.MiddleCenter);
            gearHint.name="Cluster transmission status";
            readings.Add(()=>{gearHint.style.color=ShiftNow()?Danger:Muted;gearHint.style.fontSize=ShiftNow()?32:24;});
            var context=Box(p,68,313,490,227);
            Show(context,()=>state.InstrumentFeedAvailable || state.ShowRoadGuidance && state.PositionAvailable);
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
                if (state.ParkingActive) return ("PARKING ASSIST",ParkingHeadline(),ParkingDetail(),"locate");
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
                if (F("powerView")) return ("POWERTRAIN",state.InstrumentFeedAvailable ? V("pressure") : "—","Oil pressure","driver");
                bool live=F("engine");
                var trip=live?state.CurrentTrip:state.PreviousTrip.GetValueOrDefault();
                string subtitle=trip.HasSpeed ? CockpitState.TripDuration(trip.DisplaySeconds.Moving)+" moving   ·   "+state.TripSpeed(trip.AverageKph)+" avg" :
                    live?"Since ignition":state.PreviousTrip.HasValue?"Previous ignition cycle":"Starts at ignition";
                return (live?"THIS DRIVE":state.PreviousTrip.HasValue?"LAST DRIVE":"TRIP DISTANCE",
                    live||state.PreviousTrip.HasValue?state.TripDistanceText(trip.Distance):"No trip yet",subtitle,"trip");
            }
            string currentGlyph=null;
            readings.Add(()=>{
                var info=Context();
                contextTitle.text=info.title; contextValue.text=info.value; contextDetail.text=info.detail;
                contextValue.style.color=state.ParkingActive && state.ParkingBlocked ? Danger : Ink;
                icon.tintColor=state.ParkingActive || state.ShowRoadGuidance || F("driverNav")?Aqua:F("trackMode")?Track:F("powerView")?Muted:Road;
                contextValue.style.fontSize=HasDrivingCue() && info.title=="STANDING START"?72:HasDrivingCue()?42:49;
                if(currentGlyph!=info.glyph){currentGlyph=info.glyph;icon.image=Load("Studio/"+currentGlyph);}
            });
            bool TrackPedals()=>F("trackMode") && state.LiveDrive && !state.ShowRoadGuidance;
            bool RightSlotAvailable() => !WarningOwnsSlot() && !state.ParkingActive && !TrackPedals() && !state.ShowRoadGuidance;
            bool ShowTemperatures()=>RightSlotAvailable() && F("powerView") && !F("trackMode");
            bool DrivingWithMusic() => !F("park") && V("gearLabel") == "DRIVE" && F("playing") && !F("callActive");
            var nowPlaying = DriverAudio(p);
            Show(nowPlaying, () => RightSlotAvailable() && !ShowTemperatures() && DrivingWithMusic());
            var temperatures=DriverEngineTemperatures(p);
            Show(temperatures,ShowTemperatures);
            var routeProgress=DriverGuidanceProgress(p);
            Show(routeProgress,()=>state.ShowRoadGuidance && !state.ParkingActive && !WarningOwnsSlot());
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
            bool LastStop()=>attention.HasValue && state.IsLastReportedStop(attention.Value);
            var severity=Live(warning,26,1,444,41,()=>LastStop()?"LAST REPORTED   ·   STOP SAFELY":attention?.Level==WarningLevel.Stop?"STOP SAFELY":attention?.Level==WarningLevel.Unavailable?"DATA UNAVAILABLE":"CAUTION",20,Danger,true);
            severity.name="Cluster warning severity";
            var headline=Live(warning,24,53,456,71,()=>attention.HasValue?state.WarningName(attention.Value):"",43,Ink,true,TextAnchor.MiddleLeft,true);
            headline.name="Cluster warning headline";
            Live(warning,24,132,459,49,()=>LastStop()?"Speed and gear unavailable.":attention?.Key switch {
                "oil"=>"Switch off engine when stopped.", "hot"=>"Allow the engine to cool.", "brake"=>"Stop and check the braking system.",
                "coreLost"=>"Speed and gear unavailable.", "oilUnknown"=>"Oil temperature cannot be verified.",
                "caution"=>F("oilUnknown")?"Last reading high. Ease engine load.":"Reduce engine load.", _=>""
            },24,Muted).name="Cluster warning advice";
            readings.Add(()=>{
                bool red=attention?.Level==WarningLevel.Stop;stripe.style.backgroundColor=severity.style.color=red?Danger:Amber;
                headline.style.fontSize=headline.text.Length>22?35:43;
                severityFace.style.backgroundColor=red?C("#281c20"):C("#241f17");
            });
            var pedals=Box(p,1380,312,470,168);
            pedals.name="Driver track pedals";
            Show(pedals,()=>!state.ParkingActive&&TrackPedals()&&!WarningOwnsSlot());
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
            Kicker(p,69,610,460,"ODOMETER");Live(p,66,642,460,59,()=>state.InstrumentFeedAvailable?V("odo"):"—",40,Ink,true,TextAnchor.MiddleLeft,true);
            bool FuelPinned()=>V("pinMetric")=="Fuel level";
            bool OilMetric()=>FuelPinned()||V("pinMetric")!="Coolant temperature";
            bool InOilSequence()=>state.OilWarming||Illumination.ReadyIndication;
            string ThermalTitle()=>state.OilWarming?"OIL WARM-UP":Illumination.ReadyIndication?"OIL IN RANGE":
                OilMetric()?"OIL TEMPERATURE":"COOLANT TEMPERATURE";
            string ThermalNumber()=>!state.InstrumentFeedAvailable || (InOilSequence()||OilMetric()) && F("oilUnknown")?"—":
                InOilSequence()||OilMetric()?V("oilTemp"):V("coolant");
            string ThermalAdvice()=>!state.InstrumentFeedAvailable?"":state.OilWarming?(F("engine")?"Drive gently":"Cold engine"):
                Illumination.ReadyIndication?"Oil ready":"";
            var thermalTitle=Live(p,688,610,510,32,ThermalTitle,21,Quiet,true);
            var thermalNumber=Live(p,687,643,167,57,ThermalNumber,41,Ink,true,TextAnchor.MiddleLeft,true);
            var thermalAdvice=Live(p,855,650,393,45,ThermalAdvice,23,Muted);
            thermalAdvice.name="Driver thermal advisory";
            var thermal=Drawing(p,688,696,525,15,pen=>PaintMeasuredHeat(pen,505,7));
            thermal.name="Measured oil warmup scale";
            (double fraction,float flow,float readyLight,bool ready) priorThermal=default;
            animation.Add(_=>{
                var now=(state.OilWarming?state.WarmupFraction:-1,Illumination.WarmFlow,Illumination.ReadyLight,Illumination.ReadyIndication);
                if(priorThermal.ready!=Illumination.ReadyIndication)
                {
                    thermalTitle.text=ThermalTitle();thermalNumber.text=ThermalNumber();thermalAdvice.text=ThermalAdvice();
                }
                if(now==priorThermal)return;
                priorThermal=now;thermal.MarkDirtyRepaint();
            });
            Glyph(p,1336,615,25,"fuel",Quiet);
            Live(p,1371,610,405,32,()=>FuelPinned()?"FUEL LEVEL   ·   PINNED":"FUEL LEVEL",21,Quiet,true);
            Live(p,1334,642,157,57,()=>state.InstrumentFeedAvailable?V("fuel"):"—",41,Ink,true,TextAnchor.MiddleLeft,true).name="Driver fuel reading";
            var fuel=Drawing(p,1506,662,349,25,pen=>{
                for(int i=0;i<16;i++){float x=i*21;float amount=state.InstrumentFeedAvailable?Mathf.Clamp01(displayFuel/100f*16-i):0;Shape(pen,C("#374043"),P(x,4),P(x+16,4),P(x+13,15),P(x-2,15));if(amount>0)Shape(pen,F("lowFuel")?Amber:Accent,P(x,4),P(x+16*amount,4),P(x+16*amount-2,15),P(x-2,15));}
            });
            float lastBlend=-1;
            animation.Add(dt=>{
                bool valid=state.InstrumentFeedAvailable;
                float oldSpeed=currentSpeed,oldFuel=displayFuel;
                float t=Reduced?1:1-Mathf.Exp(-Mathf.Max(0,dt)*17);
                float target=valid?Mathf.Max(0,Reading(V("speed"))):0;
                currentSpeed=speedValid&&valid?Mathf.Lerp(currentSpeed,target,t):target;
                displayFuel=Mathf.Lerp(displayFuel,Mathf.Max(0,Reading(V("fuel"))),t);
                if(Mathf.Abs(oldSpeed-currentSpeed)>.001f||lastBlend!=modeBlend||valid!=speedValid)dial.MarkDirtyRepaint();
                if(!Mathf.Approximately(oldFuel,displayFuel)||lastBlend!=modeBlend||valid!=speedValid)fuel.MarkDirtyRepaint();
                speedValid=valid;lastBlend=modeBlend;
            });
        }

        internal static float SpeedDialAngle(float kph) =>
            153f + 234f*Mathf.Clamp01(kph/V8Longitudinal.TopSpeedKph);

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
            float rpm=Mathf.Max(0,Reading(V("rpm"))),blend=-1;bool valid=state.InstrumentFeedAvailable;
            var strip=Drawing(p,211,142,w+22,86,pen=>{
                bool hasSignal=state.InstrumentFeedAvailable;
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
                if(valid==state.InstrumentFeedAvailable)return;
                valid=state.InstrumentFeedAvailable;rpm=valid?Mathf.Max(0,Reading(V("rpm"))):0;strip.MarkDirtyRepaint();
            });
            animation.Add(dt=>{float before=rpm;float goal=valid?Mathf.Max(0,Reading(V("rpm"))):0;rpm=Reduced?goal:Mathf.Lerp(rpm,goal,1-Mathf.Exp(-dt*18));if(!Mathf.Approximately(rpm,before)||blend!=modeBlend)strip.MarkDirtyRepaint();blend=modeBlend;});
        }
    }
}
