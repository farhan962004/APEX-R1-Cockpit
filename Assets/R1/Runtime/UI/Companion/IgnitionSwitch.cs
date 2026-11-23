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
            float hold = 0, submitWindow = 0;
            int pointer = -1;
            bool keyDown = false, fired = false;
            string NormalCaption() => state.Starting ? "Starter engaged" : !F("core") ? "Signal unavailable" :
                running ? (state.VerifiedPark ? "Engine running" : "Park to stop") :
                F("redFault") ? "Start inhibited" : state.VerifiedPark ? "Hold to start" : "Select Park";
            string NormalTitle() => running && state.VerifiedPark ? "Engine stop" : running ? "Ignition" : "Engine start";
            var cap = Drawing(control,1,1,72,72,pen=>{
                const float c=36;
                Arc(pen,c,c+2,29,0,360,C("#090f11"),5);
                Arc(pen,c,c,28,0,360,C("#39494c"),3);
                Arc(pen,c,c,28,210,310,C("#a8b4b1"),1.8f);
                Arc(pen,c,c,23.8f,0,360,C("#1c292c"),6);
                Arc(pen,c,c,23.8f,32,142,C("#10191c"),3);
                Color signal = available ? (running ? Aqua : Accent) : Quiet;
                Arc(pen,c,c,32,226,254,signal,2.5f);
                if (hold>0) Arc(pen,c,c,31,-90,-90+360*Mathf.Clamp01(hold/IgnitionHoldSeconds),signal,4);
                Arc(pen,c,c+1.5f,10,-53,233,signal,2.5f);
                Stroke(pen,signal,2.7f,P(c,c-12),P(c,c-1));
            });
            Text(control,88,2,width-94,40,NormalTitle(),29,Ink,true,TextAnchor.MiddleLeft,true);
            var caption = Text(control,89,40,width-95,27,NormalCaption(),19,available?Muted:Quiet);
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
            animation.Add(dt=>{
                if(submitWindow>0 && (submitWindow=Mathf.Max(0,submitWindow-dt))==0)caption.text=NormalCaption();
                if(running || fired || pointer<0 && !keyDown)return;
                if(!CanAct()){Cancel();return;}
                hold=Mathf.Min(IgnitionHoldSeconds,hold+dt);
                if(!Reduced)cap.MarkDirtyRepaint();
                if(hold>=IgnitionHoldSeconds)Fire();
            });
        }
    }
}
