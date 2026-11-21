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
        void DrawInstruments(VisualElement p)
        {
            Original(p,66,32,245,36,"a001");
            var mode=Live(p,1470,22,342,54,()=>F("trackMode")?"TRACK":"ROAD",32,Accent,true,TextAnchor.MiddleRight,true);
            var modeLine=Panel(p,1831,35,8,31,Accent);animation.Add(_=>{mode.style.color=Accent;modeLine.style.backgroundColor=Accent;});
            OriginalLamp(p,"left",581,32,52,true);OriginalLamp(p,"right",1291,32,52,true);OriginalLamp(p,"high",1217,33,48,false);
            var engineLine=Live(p,737,26,445,40,()=>!F("core")?"INSTRUMENT FEED LOST":Reading(V("rpm"))>=CockpitState.RedlineRpm?(V("transmission")=="Manual"?"UPSHIFT":"HIGH ENGINE SPEED"):state.Starting?"IGNITION   /   STARTING":F("engine")?"V8   /   ENGINE RUNNING":"V8   /   ENGINE OFF",22,Muted,true,TextAnchor.MiddleCenter);
            readings.Add(()=>engineLine.style.color=F("core")&&Reading(V("rpm"))>=CockpitState.RedlineRpm?Danger:Muted);
            Panel(p,65,85,1790,1,Line);
            Kicker(p,447,102,510,"RPM × 1,000");Live(p,1120,95,350,41,()=>F("core")?V("rpm")+" rpm":"— rpm",25,Muted,true,TextAnchor.MiddleRight,true);
            Ribbon(p);
            float displayFuel=Mathf.Max(0,Reading(V("fuel")));
            SpeedDial(p);
            Live(p,764,329,286,136,()=>F("core")?V("speed"):"—",124,Ink,true,TextAnchor.MiddleCenter,true);
            Text(p,805,463,204,41,"km/h",29,Muted,true,TextAnchor.MiddleCenter,true);
            var secondary=Live(p,787,512,240,36,()=>V("secondarySpeed"),23,Muted,false,TextAnchor.MiddleCenter);
            Show(secondary,()=>F("core")&&!string.IsNullOrWhiteSpace(V("secondarySpeed")));
            Panel(p,1100,360,1,116,Line);
            Live(p,1119,345,145,107,()=>F("core")?V("gear"):"—",88,Ink,true,TextAnchor.MiddleCenter,true);
            Live(p,1080,460,225,44,()=>!F("core")?"GEAR":V("gearLabel")=="DRIVE"?(V("transmission")=="Manual"?"MANUAL   ·   D":"AUTO   ·   D"):V("gearLabel"),22,Muted,true,TextAnchor.MiddleCenter);
            var context=Box(p,68,313,490,227);
            var icon=Glyph(context,0,0,49,"trip",Aqua);
            bool Untimed()=>F("trackMode")&&state.LiveDrive&&!F("trackInstrument");
            string Distance()=>state.RunMetres<1000?Math.Floor(state.RunMetres)+" m":(state.RunMetres/1000).ToString("0.0",CultureInfo.InvariantCulture)+" km";
            Live(context,70,2,401,44,()=>Untimed()?"RUN DISTANCE":F("trackMode")?"LAP TIMING":F("driverNav")?"NEXT TURN":F("powerView")?"POWERTRAIN":"TRIP DISTANCE",23,Quiet,true);
            Live(context,0,66,548,67,()=>Untimed()?Distance():F("trackMode")?(F("trackInstrument")?V("trackReading"):"Standby"):F("driverNav")?V("nextTurn"):F("powerView")?V("pinned"):V("tripDistance"),49,Ink,true,TextAnchor.MiddleLeft,true);
            Live(context,1,143,520,51,()=>Untimed()?"Untimed run":F("trackMode")?(F("trackInstrument")?V("trackSub"):"Session not armed"):F("driverNav")?V("leg"):F("powerView")?V("pinMetric"):V("trip"),28,Muted);
            readings.Add(()=>{string id=Untimed()?"track":F("trackMode")?"timer":F("driverNav")?(V("nextTurn").StartsWith("Left")?"routeLeft":V("nextTurn").StartsWith("Right")?"routeRight":"nav"):F("powerView")?"driver":"trip";icon.image=Load("Studio/"+id);});
            bool wasTrack=F("trackMode");
            float settle=1;
            animation.Add(dt=>{
                if(wasTrack!=F("trackMode")){wasTrack=!wasTrack;settle=0;}
                settle=Reduced?1:Mathf.Min(1,settle+dt/.24f);
                float remaining=(1-settle)*(1-settle);
                context.style.translate=new Translate(0,12*remaining);
                context.style.opacity=1-.45f*remaining;
            });
            var warning=Box(p,1370,305,485,284);Show(warning,()=>F("redFault")||F("caution")||!F("core"));
            var stripe=Panel(warning,0,5,4,181,Danger);
            var severity=Live(warning,26,1,444,41,()=>F("redFault")?"STOP SAFELY":!F("core")?"DATA UNAVAILABLE":"CAUTION",20,Danger,true);
            Live(warning,24,53,456,71,()=>F("redFault")?"Low oil pressure":!F("core")?"Instrument feed":"Oil temperature high",45,Ink,true,TextAnchor.MiddleLeft,true);
            Live(warning,24,132,459,49,()=>F("redFault")?"Switch off engine when stopped.":!F("core")?"Wait for vehicle data.":"Reduce engine load.",24,Muted);
            readings.Add(()=>{stripe.style.backgroundColor=severity.style.color=F("redFault")?Danger:Amber;});
            var pedals=Box(p,1380,312,470,168);
            Show(pedals,()=>F("trackMode")&&F("core")&&state.LiveDrive&&!F("redFault")&&!F("caution"));
            Kicker(pedals,0,0,460,"PEDAL INPUT");
            Text(pedals,0,52,155,34,"Throttle",23,Muted);Text(pedals,0,101,155,34,"Brake",23,Muted);
            var th=Panel(pedals,163,66,263,9,Line,3);var br=Panel(pedals,163,114,263,9,Line,3);
            var thFill=Panel(th,0,0,0,9,Track,3);var brFill=Panel(br,0,0,0,9,Aqua,3);
            readings.Add(()=>{thFill.style.width=state.ThrottleHeld?263:0;brFill.style.width=state.BrakeHeld?263:0;});
            string[] lamps={"belt","brake","parkLamp","abs","esc","airbag","passenger","tpms","battery","oil","mil","door","hot","lowFuel","caution"};
            for(int i=0;i<lamps.Length;i++)OriginalLamp(p,lamps[i],1390+i%8*55,490+i/8*51,42,false);
            Panel(p,66,594,1788,1,Line);
            Kicker(p,69,610,460,"ODOMETER");Live(p,66,642,460,59,()=>V("odo"),40,Ink,true,TextAnchor.MiddleLeft,true);
            Kicker(p,688,610,484,"PINNED READING");
            Live(p,687,643,160,57,()=>F("core")?V("pinned"):"—",41,Ink,true,TextAnchor.MiddleLeft,true);
            Live(p,855,650,376,45,()=>V("pinMetric"),23,Muted);
            Glyph(p,1336,623,36,"fuel",Muted);
            Live(p,1384,615,105,63,()=>F("core")?V("fuel"):"—",39,Ink,true,TextAnchor.MiddleLeft,true);
            var fuel=Drawing(p,1506,638,349,25,pen=>{
                for(int i=0;i<16;i++){float x=i*21;float amount=F("core")?Mathf.Clamp01(displayFuel/100f*16-i):0;Shape(pen,C("#374043"),P(x,4),P(x+16,4),P(x+13,15),P(x-2,15));if(amount>0)Shape(pen,F("lowFuel")?Amber:Accent,P(x,4),P(x+16*amount,4),P(x+16*amount-2,15),P(x-2,15));}
            });
            float lastBlend=-1;
            animation.Add(dt=>{
                float oldFuel=displayFuel;
                displayFuel=Mathf.Lerp(displayFuel,Mathf.Max(0,Reading(V("fuel"))),Reduced?1:1-Mathf.Exp(-dt*17));
                if(!Mathf.Approximately(oldFuel,displayFuel)||lastBlend!=modeBlend)fuel.MarkDirtyRepaint();lastBlend=modeBlend;
            });
            readings.Add(()=>{if(!F("core")){fuel.MarkDirtyRepaint();}});
        }
        void SpeedDial(VisualElement p)
        {
            const float centre=156, radius=142, start=136, sweep=268;
            float pointer=0, lastBlend=-1;
            bool valid=F("core");
            Vector2 Radial(float fraction,float length){
                float angle=(start+sweep*fraction)*Mathf.Deg2Rad;
                return P(centre+Mathf.Cos(angle)*length,centre+Mathf.Sin(angle)*length);
            }
            var dial=Drawing(p,751,265,312,312,pen=>{
                Arc(pen,centre,centre,radius,start,start+sweep,C("#304042"),5);
                for(int i=0;i<=32;i++){
                    bool major=i%8==0;
                    float t=i/32f;
                    Stroke(pen,major?Muted:Line,major?2.6f:1.4f,Radial(t,radius-5),Radial(t,radius-(major?16:10)));
                }
                if(!valid)return;
                Arc(pen,centre,centre,radius,start,start+sweep*pointer,Accent,5);
                Stroke(pen,Ink,4,Radial(pointer,radius-18),Radial(pointer,radius+3));
            });
            for(int i=0;i<=4;i++){
                var anchor=Radial(i/4f,radius+17);
                Text(p,751+anchor.x-21,265+anchor.y-11,42,23,(i*80).ToString(),18,Muted,false,TextAnchor.MiddleCenter,true);
            }
            animation.Add(dt=>{
                bool hasData=F("core");
                float target=Mathf.Clamp01(Reading(V("speed"),0)/320f);
                float next=Reduced?target:Mathf.Lerp(pointer,target,1-Mathf.Exp(-dt*12));
                if(Mathf.Abs(next-target)<.0001f)next=target;
                if(next!=pointer||lastBlend!=modeBlend||valid!=hasData){
                    pointer=next;valid=hasData;lastBlend=modeBlend;dial.MarkDirtyRepaint();
                }
            });
        }
        void OriginalLamp(VisualElement p,string key,float x,float y,float size,bool blinks)
        {
            var art=Array.Find(state.View("driver").nodes,n=>n.t=="art"&&n.show==key);
            if(art==null)return;
            var image=Original(p,x,y,size,size,art.texture);
            Show(image,()=>F(key));if(blinks)animation.Add(_=>image.style.opacity=Time.unscaledTime%1f<.5f?1:0);
        }
        void Ribbon(VisualElement p)
        {
            const float w=1024,step=w/8f;
            float rpm=Mathf.Max(0,Reading(V("rpm"))),blend=-1;bool valid=F("core");
            var strip=Drawing(p,448,150,w+22,86,pen=>{
                for(int i=0;i<8;i++)
                {
                    float x=i*step;
                    Shape(pen,C("#1d282a"),P(x+15,2),P(x+step-2,2),P(x+step-19,64),P(x-2,64));
                    Stroke(pen,C("#3d4b4b"),1.3f,P(x+16,2),P(x+step-2,2));
                    for(int j=0;j<6;j++)for(int row=0;row<3;row++)
                    {
                        float l=x+17+j*15.5f-row*1.8f,top=15+row*12;
                        bool lit=valid&&rpm>=(i+(j+.5f)/6f)*1000;
                        bool red=(i+(j+.5f)/6f)*1000>=CockpitState.RedlineRpm;
                        bool check=(i+j+row)%2==0;
                        Color c=lit?(red?Danger:Accent):(red?C("#733f41"):C("#354445"));
                        if(!check)c=Color.Lerp(c,Base,lit?.17f:.27f);
                        Shape(pen,c,P(l+2,top),P(l+12,top),P(l+10,top+8),P(l,top+8));
                    }
                }
                float threshold=w*CockpitState.RedlineRpm/CockpitState.LimiterRpm;
                Stroke(pen,C("#de6b70"),3,P(threshold,65),P(w-14,65));
                if(valid){float x=Mathf.Clamp01(rpm/CockpitState.LimiterRpm)*w;var edge=rpm>=CockpitState.RedlineRpm?Danger:Ink;
                    Stroke(pen,A(edge,.55f),2,P(x+6,12),P(x-6,58));Shape(pen,edge,P(x,67),P(x-5,78),P(x+5,78));}
            });
            for(int i=0;i<=8;i++)Text(p,430+i*step,217,39,37,i.ToString(),24,i<7?Muted:Ink,false,TextAnchor.MiddleCenter,true);
            animation.Add(dt=>{float before=rpm;float goal=F("core")?Mathf.Max(0,Reading(V("rpm"))):0;rpm=Reduced?goal:Mathf.Lerp(rpm,goal,1-Mathf.Exp(-dt*(goal<=900?6:18)));if(!Mathf.Approximately(rpm,before)||blend!=modeBlend||valid!=F("core")){valid=F("core");strip.MarkDirtyRepaint();}blend=modeBlend;});
        }
    }
}
