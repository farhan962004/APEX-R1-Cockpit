using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        const float IgnitionHoldSeconds = .58f;

        void IgnitionSwitch(VisualElement parent, bool confirming, float x, float y, float width, float height)
        {
            if (confirming)
            {
                Key(parent, x, y + 4, width, height - 8, "Stop engine", "Confirm stop", "power", Control.Primary);
                Key(parent, x + width + 15, y + 4, 252, height - 8, "Keep engine running", "Keep running", null, Control.Soft);
                return;
            }
            bool running = F("engine");
            bool available = state.VerifiedPark && !state.Starting && (running || !F("redFault"));
            var control = Touch(parent,x,y,width,height,"Engine control",()=>{},Control.Ghost,available,14);
            if (!available) control.style.opacity = state.Starting ? 1f : .68f;
            float hold = 0, submitWindow = 0;
            int pointer = -1;
            bool keyDown = false, fired = false;
            string NormalCaption() => state.Starting ? "Starter engaged" : !F("core") ? "Signal unavailable" :
                running ? (state.VerifiedPark ? "Engine running" : "Park to stop") :
                F("redFault") ? "Start inhibited" : state.VerifiedPark ? "Hold to start" : "Select Park";
            string NormalTitle() => state.Starting ? "Cranking V8" : running && state.VerifiedPark ? "Engine stop" : running ? "Ignition" : "Engine start";
            var cap = Drawing(control,0,0,width,height,pen=>{
                float end=width-2, baseY=height-3;
                Color enamel=running?Aqua:Road;
                Color signal=state.Starting||available?enamel:Quiet;
                Shape(pen,C("#121c20"),P(12,3),P(end-14,3),P(end,17),P(end,baseY-14),P(end-14,baseY),P(12,baseY),P(2,baseY-10),P(2,13));
                Stroke(pen,C("#586669"),1.7f,P(2,baseY-10),P(2,13),P(12,3),P(end-14,3),P(end,17));
                Stroke(pen,C("#344145"),1.5f,P(end,17),P(end,baseY-14),P(end-14,baseY),P(12,baseY),P(2,baseY-10));
                // The machined finger guard follows the original Cutline ignition master.
                float press=Reduced?0:Mathf.Clamp01(hold/IgnitionHoldSeconds)*5;
                float nose=state.Starting?Illumination.CrankTravel*8:Illumination.CatchLight*4;
                Shape(pen,C("#283438"),P(13,8),P(58,8),P(79+press+nose,35),P(58,baseY-5),P(14,baseY-5),P(7,baseY-12),P(7,14));
                Stroke(pen,A(signal,.82f),2.5f,P(57,10),P(76+press+nose,35),P(58,baseY-7));
                Arc(pen,37+press,36,10,-54,234,signal,2.8f);
                Stroke(pen,signal,3,P(37+press,22),P(37+press,34));
                for(int tooth=0;tooth<3;tooth++){
                    float tx=end-29+tooth*6;
                    Stroke(pen,C("#4a585a"),1.8f,P(tx,25-tooth*2),P(tx,43+tooth*2));
                }
                float stroke=state.Starting?Illumination.CrankTravel:Mathf.Clamp01(hold/IgnitionHoldSeconds);
                if(stroke>0 && !Reduced)Stroke(pen,signal,3.5f,P(92,baseY-4),P(92+(end-132)*stroke,baseY-4));
            });
            cap.name="Ignition guarded starter";
            Text(control,92,4,width-132,36,NormalTitle(),28,Ink,true,TextAnchor.MiddleLeft,true);
            var caption = Text(control,93,37,width-129,27,NormalCaption(),19,available||state.Starting?Muted:Quiet);
            HomeThermalReadings(parent,x+width+15,y,302,height);
            control.tooltip = running ? "Review engine shutdown in Park" : "Hold to start the V8. With a navigation switch, select twice.";
            bool CanAct() => available && state.VerifiedPark && !state.Starting && state.Flag("engine")==running &&
                (running || !state.Flag("redFault")) && state.Scene=="home";
            void Cancel()
            {
                int captured = pointer;
                pointer = -1; keyDown = false; fired = false; hold = 0; submitWindow = 0;
                if (captured>=0 && control.HasPointerCapture(captured)) control.ReleasePointer(captured);
                caption.text = NormalCaption();
                cap.MarkDirtyRepaint();
            }
            void Fire()
            {
                if (fired || !CanAct()) return;
                fired = true; submitWindow=0;
                dispatch("Engine control");
                caption.text = running ? "Confirm shutdown" : "Starter engaged";
            }
            control.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0 || pointer>=0 || !CanAct())return;
                Cancel(); pointer=e.pointerId; control.CapturePointer(pointer); control.Focus();
                caption.text=running?"Release to review":"Hold to start";
                e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            control.RegisterCallback<PointerMoveEvent>(e=>{
                if(e.pointerId==pointer && !control.worldBound.Contains(e.position))Cancel();
            });
            control.RegisterCallback<PointerUpEvent>(e=>{
                if(e.pointerId!=pointer)return;
                if(running && control.worldBound.Contains(e.position))Fire();
                Cancel(); e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            control.RegisterCallback<PointerCancelEvent>(_=>Cancel());
            control.RegisterCallback<PointerCaptureOutEvent>(e=>{ if(e.pointerId==pointer)Cancel(); });
            control.RegisterCallback<DetachFromPanelEvent>(_=>Cancel());
            control.RegisterCallback<FocusOutEvent>(_=>Cancel());
            control.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode is not (KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space) || !CanAct())return;
                keyDown=true; e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            control.RegisterCallback<KeyUpEvent>(e=>{
                if(!keyDown || e.keyCode is not (KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space))return;
                if(running)Fire();
                Cancel(); e.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            control.RegisterCallback<NavigationSubmitEvent>(e=>{
                e.StopImmediatePropagation();
                if(keyDown || pointer>=0 || !CanAct())return;
                if(running || submitWindow>0)Fire();
                else { submitWindow=3; caption.text="Select again to start"; }
            },TrickleDown.TrickleDown);
            float previousCrank=-1, previousCatch=-1;
            animation.Add(dt=>{
                if(previousCrank!=Illumination.CrankTravel || previousCatch!=Illumination.CatchLight){
                    previousCrank=Illumination.CrankTravel;previousCatch=Illumination.CatchLight;
                    cap.MarkDirtyRepaint();
                }
                if(submitWindow>0 && (submitWindow=Mathf.Max(0,submitWindow-dt))==0)caption.text=NormalCaption();
                if(running || fired || pointer<0 && !keyDown)return;
                if(!CanAct()){Cancel();return;}
                hold=Mathf.Min(IgnitionHoldSeconds,hold+dt);
                if(!Reduced)cap.MarkDirtyRepaint();
                if(hold>=IgnitionHoldSeconds)Fire();
            });
        }

        bool HomeShowsOilSequence() => F("engine") && !state.Starting && !state.ClusterInterruption.HasValue &&
            state.InstrumentFeedAvailable && !state.ParkingActive && !F("lampTest") &&
            (state.OilWarming || Illumination.ReadyIndication);

        void HomeThermalReadings(VisualElement parent,float x,float y,float width,float height)
        {
            var gauge=Box(parent,x,y,width,height);
            gauge.name="Home thermal readings";
            Panel(gauge,1,6,1,height-12,Line);
            var title=Text(gauge,14,3,width-19,25,"",20,Muted,true);
            var oil=Live(gauge,14,27,130,36,()=>V("oilTemp")+" oil",27,Ink,true,TextAnchor.MiddleLeft,true);
            var coolant=Live(gauge,140,27,160,36,()=>V("coolant")+" coolant",27,Ink,true,TextAnchor.MiddleLeft,true);
            oil.name="Home thermal oil";coolant.name="Home thermal coolant";
            var scale=Drawing(gauge,14,66,width-26,8,pen=>PaintMeasuredHeat(pen,width-32,4));
            scale.name="Home measured thermal rail";
            float priorFraction=-1,priorFlow=-1,priorReady=-1;
            void Present()
            {
                // Status and visibility must sample the same tick as the earned cold-to-ready event.
                // Vehicle readings are published just before the shared visual clock runs.
                bool showing=HomeShowsOilSequence();
                DisplayStyle display=showing?DisplayStyle.Flex:DisplayStyle.None;
                if(gauge.style.display.value!=display)gauge.style.display=display;
                if(!showing)return;
                string phase=state.OilWarming?"OIL WARM-UP":"OIL IN RANGE";
                if(title.text!=phase){title.text=phase;title.style.color=state.OilWarming?Muted:Road;}
                float fraction=state.OilWarming?(float)state.WarmupFraction:1;
                if(priorFraction==fraction && priorFlow==Illumination.WarmFlow && priorReady==Illumination.ReadyLight)return;
                priorFraction=fraction;priorFlow=Illumination.WarmFlow;priorReady=Illumination.ReadyLight;
                scale.MarkDirtyRepaint();
            }
            Present();
            animation.Add(_=>Present());
        }
    }
}
