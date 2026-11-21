using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        int widgetIndex;
        string widgetContext="";
        void Home(VisualElement p)
        {
            bool critical=F("redFault"), valid=F("core"), running=F("engine"), parked=F("park");
            bool guidance=F("guide"), audio=F("playing"), confirm=state.Scene=="stop";
            bool canIgnite=!state.Starting && valid && parked && (running || !critical);
            var main=Panel(p,177,86,1045,449,Base,10);
            if(critical || !valid)
            {
                Panel(main,0,14,4,310,critical?Danger:Amber);
                Original(main,33,28,68,58,critical?"a024":"a029");
                Kicker(main,122,42,800,critical?"POWERTRAIN WARNING":"VEHICLE SIGNAL");
                Text(main,35,115,980,102,critical?"Low oil pressure":"Instrument data unavailable",critical?75:57,Ink,true,TextAnchor.MiddleLeft,true);
                Text(main,40,235,950,68,critical?"Stop safely. Switch off the engine once parked.":"Waiting for a valid vehicle signal.",31,Muted);
            }
            else if(guidance || F("arrived") || F("gpsLost"))
            {
                GroundMap(main,0,0,1036,201,true,guidance,false,true);
                Kicker(main,34,213,920,F("gpsLost")?"GUIDANCE PAUSED":guidance?"NEXT MANOEUVRE":"ARRIVAL");
                Live(main,30,245,966,83,()=>F("gpsLost")?"GPS unavailable":guidance?V("nextTurn"):state.Destination.Name,65,Ink,true,TextAnchor.MiddleLeft,true);
                Live(main,36,324,960,43,()=>guidance?V("leg")+"   ·   "+V("dRoute")+" remaining":state.Destination.Area,26,Muted);
            }
            else if(audio && running && !confirm)
            {
                AlbumCover(main,48,32,290,V("song"),V("source")=="FM radio");
                Kicker(main,379,57,620,V("source"));
                Live(main,372,100,629,96,()=>V("song"),62,Ink,true,TextAnchor.MiddleLeft,true);
                Live(main,380,207,620,58,()=>V("artist"),27,Muted);
                Key(main,381,282,235,60,"Audio source","Open audio","audio",Control.Soft,()=>dispatch("Dock · Open media"));
            }
            else
            {
                Kicker(main,35,1,940,"APEX R1   /   MID-ENGINE V8");
                Text(main,31,30,996,91,state.Starting?"Firing the V8":running?"Ready to drive":"Ready to start",75,Ink,true,TextAnchor.MiddleLeft,true);
                Picture(main,40,113,975,226,"Studio/coupe",Color.white);
                IgnitionTrace(main,36,330);
            }
            // The ignition stays at the same coordinates in every Home composition.
            if(confirm){
                Key(main,34,369,298,70,"Stop engine","Confirm stop","power",Control.Primary);
                Key(main,349,369,270,70,"Keep engine running","Keep running",null);
            } else {
                Key(main,34,369,298,70,"Engine control",state.Starting?"Starting…":running?"Stop engine":"Start engine","power",canIgnite&&!running?Control.Primary:Control.Soft,null,canIgnite);
                if(critical)Key(main,350,369,300,70,"Read warning details","Warning details","right");
                else if(valid)Key(main,350,369,294,70,"Plan route",V("homeAction"),"nav",running?Control.Primary:Control.Ghost);
                else Key(main,350,369,260,70,"Vehicle","Vehicle status","vehicle");
            }
            string context=critical || !valid ? "attention" : guidance || F("arrived") || F("gpsLost") ? "route" : audio && running && !confirm ? "media" : "departure";
            if(context!=widgetContext){
                if(context=="route" && widgetIndex==0)widgetIndex=audio?1:2;
                if(context=="media" && widgetIndex==1)widgetIndex=0;
                widgetContext=context;
            }
            HomeWidgets(p);
        }
        void IgnitionTrace(VisualElement host,float x,float y)
        {
            var trace=Drawing(host,x,y+8,238,17,pen=>{
                int cells=state.Starting?Mathf.CeilToInt(state.IgnitionProgress*8):F("engine")?8:0;
                for(int i=0;i<8;i++){
                    float left=i*28;
                    Shape(pen,i<cells?Road:Line,P(left+4,2),P(left+24,2),P(left+20,10),P(left,10));
                }
            });
            float previousPhase=-1;
            animation.Add(_=>{
                float phase=state.Starting?state.IgnitionProgress:F("engine")?1:0;
                if(phase!=previousPhase){trace.MarkDirtyRepaint();previousPhase=phase;}
            });
            Live(host,x+246,y-10,720,49,()=>state.Starting?"Ignition":F("engine")?"Engine running   ·   "+V("rpm")+" rpm":"Engine off   ·   Park selected",23,Muted);
        }
        void HomeWidgets(VisualElement p)
        {
            const float x=1256, width=590, stride=603;
            Kicker(p,x,98,414,"WIDGETS");
            var window=Box(p,x,158,width,350); window.name="Home widgets";
            window.style.overflow=Overflow.Hidden;window.pickingMode=PickingMode.Position;
            var row=Box(window,0,0,4*stride,335);row.name="Widget cards";
            float position=widgetIndex*stride;
            void Position(float value){position=Mathf.Clamp(value,0,3*stride);row.style.left=-position;}
            void Go(int index){widgetIndex=Mathf.Clamp(index,0,3);if(Reduced)Position(widgetIndex*stride);}
            Position(position);
            var previous=Round(p,x+452,88,53,"Previous widget","back",()=>Go(widgetIndex-1));
            var next=Round(p,x+521,88,53,"Next widget","right",()=>Go(widgetIndex+1));
            readings.Add(()=>{Available(previous,widgetIndex>0);Available(next,widgetIndex<3);});
            int pointer=-1;float down=0, origin=0;bool dragging=false;
            window.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0||pointer!=-1)return;
                pointer=e.pointerId;down=window.WorldToLocal(e.position).x;origin=position;dragging=false;
            },TrickleDown.TrickleDown);
            window.RegisterCallback<PointerMoveEvent>(e=>{
                if(e.pointerId!=pointer)return;
                float delta=window.WorldToLocal(e.position).x-down;
                if(!dragging&&Mathf.Abs(delta)>12){dragging=true;window.CapturePointer(pointer);}
                if(dragging){Position(origin-delta);e.StopImmediatePropagation();}
            },TrickleDown.TrickleDown);
            void Finish(int id,float delta,bool cancelled){
                if(id!=pointer)return;
                bool moved=dragging;pointer=-1;dragging=false;
                if(moved&&!cancelled){
                    int page=Mathf.RoundToInt(origin/stride);
                    Go(Mathf.Abs(delta)>stride*.12f?page+(delta<0?1:-1):Mathf.RoundToInt(position/stride));
                }
                if(window.HasPointerCapture(id))window.ReleasePointer(id);
            }
            window.RegisterCallback<PointerUpEvent>(e=>{
                if(e.pointerId!=pointer)return;
                bool moved=dragging;Finish(e.pointerId,window.WorldToLocal(e.position).x-down,false);
                if(moved)e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            window.RegisterCallback<PointerCancelEvent>(e=>Finish(e.pointerId,0,true));
            window.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.target==window)Finish(e.pointerId,0,true);});
            window.RegisterCallback<WheelEvent>(e=>{
                float wheel=Mathf.Abs(e.delta.x)>Mathf.Abs(e.delta.y)?e.delta.x:e.delta.y;
                if(Mathf.Abs(wheel)>.01f){Go(widgetIndex+(wheel>0?1:-1));e.StopPropagation();}
            });
            animation.Add(dt=>{
                if(dragging)return;
                float target=widgetIndex*stride;
                if(position!=target)Position(Reduced||Mathf.Abs(position-target)<1?target:Mathf.Lerp(position,target,1-Mathf.Exp(-dt*18)));
            });
            string[] names={"Navigation","Now playing","Weather","Climate"};
            string[] art={"nav","audio","light","climate"};
            string[] actions={"Navigation","Dock · Open media","Outside conditions","Dock · Open climate"};
            for(int i=0;i<names.Length;i++)
            {
                int index=i;
                var card=Box(row,i*stride,0,width,335);
                card.style.backgroundColor=Surface;Corners(card,12);card.style.overflow=Overflow.Hidden;
                if(i==0)GroundMap(card,0,0,width,165,F("guide")||F("arrived"),false,false,true);
                else if(i==1){AlbumCover(card,24,12,140,V("song"),V("source")=="FM radio");Glyph(card,445,40,64,"audio",Aqua);}
                else if(i==2)WeatherSky(card,0,0,width,165,IsRain);
                else Picture(card,4,3,width-8,161,"Studio/cabin",Color.white);
                Glyph(card,23,193,30,art[i],Aqua);Text(card,68,180,width-85,50,names[i],26,Muted,true);
                Live(card,24,226,width-68,84,()=>index==0?(F("guide")?V("nextTurn"):state.Destination.Name):index==1?V("song"):index==2?V("weather"):V("tempDisplay")+"   ·   "+V("vent"),34,Ink,true);
                var hit=Touch(card,0,0,width,331,"Widget "+names[i],()=>dispatch(actions[index]),Control.Overlay);
                hit.tooltip=names[i];
            }
            Live(p,x,508,width,41,()=>names[widgetIndex]+"   ·   "+(widgetIndex+1)+" / 4",19,Muted);
        }
    }
}

