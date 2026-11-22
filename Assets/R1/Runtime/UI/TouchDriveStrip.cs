using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // This layer survives page rebuilds so a held pedal keeps its captured pointer.
    internal sealed partial class StudioSurface
    {
        VisualElement simLayer, simDrawer;
        Label autoReadout, parkingStripMessage;
        Button simSignals;
        Button simDrive, simParking, simThrottle, simBrake, simGearbox, simDown, simUp, simLess, simMore, simHold;
        bool simOpen, faultDrawer, stripThrottle, stripBrake;
        internal bool OperatorVisible => simOpen;
        internal bool AcceleratorHeld => ThrottleTouch || stripThrottle;
        internal bool ServiceBrakeHeld => BrakeTouch || stripBrake;
        internal void ReleaseOperatorPedals() { stripThrottle=false; stripBrake=false; ReleasePedals(); }

        Button StripButton(VisualElement host, float x, float y, float w, string name, string label, Action action)
        {
            var b=new Button {name="Sim "+name,text=label};
            Place(b,x,y,w,48);
            b.style.marginLeft=0;b.style.marginRight=0;b.style.marginTop=0;b.style.marginBottom=0;
            b.style.paddingLeft=4;b.style.paddingRight=4;
            b.style.backgroundImage=new StyleBackground(StyleKeyword.None);
            b.style.unityFontDefinition=FontDefinition.FromFont(ui);b.style.fontSize=22;
            b.style.color=Ink;b.style.backgroundColor=Surface;Border(b,Line);Corners(b,6);
            b.RegisterCallback<PointerDownEvent>(_=>b.style.backgroundColor=C("#425046"));
            b.RegisterCallback<PointerUpEvent>(_=>b.style.backgroundColor=Surface);
            b.RegisterCallback<PointerCaptureOutEvent>(_=>b.style.backgroundColor=Surface);
            if(action!=null)b.clicked+=action;
            host.Add(b);return b;
        }
        void SetSimOpen(bool open)
        {
            if(simLayer==null)BuildStrip();
            simOpen=open;faultDrawer=false;ReleaseOperatorPedals();
            SyncStrip();
        }
        void BuildStrip()
        {
            simLayer=Box(Root,146,0,1774,340);
            var bar=Panel(simLayer,0,0,1774,69,C("#10191b"));
            bar.pickingMode=PickingMode.Position;
            Panel(bar,0,66,1774,3,Aqua);
            void Send(string cmd) => dispatch("Sim/"+cmd);
            simDrive=StripButton(bar,20,9,168,"Drive","Start engine",()=>Send(!F("engine")?"Start":F("park")?"Drive":"Park"));
            simThrottle=StripButton(bar,198,9,162,"Throttle","Accelerate",null);
            simBrake=StripButton(bar,370,9,124,"Brake","Brake",null);
            WirePedal(simThrottle,true);WirePedal(simBrake,false);
            simLess=StripButton(bar,510,9,86,"Slower","−10",()=>Send("Slower"));
            simHold=StripButton(bar,605,9,194,"Hold","Hold speed",()=>Send("Hold"));
            simMore=StripButton(bar,808,9,86,"Faster","+10",()=>Send("Faster"));
            simGearbox=StripButton(bar,916,9,192,"Gearbox","Automatic",()=>Send("Gearbox"));
            simDown=StripButton(bar,1118,9,114,"Shift down","Gear −",()=>Send("Shift down"));
            simUp=StripButton(bar,1242,9,114,"Shift up","Gear +",()=>Send("Shift up"));
            autoReadout=Text(bar,1113,9,248,48,"",23,Muted,true,TextAnchor.MiddleCenter);
            simParking=StripButton(bar,1120,9,230,"Parking","Select Reverse",()=>Send("Reverse"));
            simSignals=StripButton(bar,1390,9,210,"Signals","Test signals",()=>{faultDrawer=!faultDrawer;SyncStrip();});
            parkingStripMessage=Text(bar,22,6,1540,54,"PARKING SIMULATION     ·     Use the pedals, cameras and bay controls below",23,Muted,true);
            StripButton(bar,1613,9,138,"Close","Close",()=>SetSimOpen(false));
            simDrawer=SurfaceCard(simLayer,0,69,1774,248,true);
            simDrawer.pickingMode=PickingMode.Position;
            void Group(int col,string name,(string cmd,string label)[] options){
                float x=18+col*439;
                Kicker(simDrawer,x+4,9,417,name);
                if(col>0)Panel(simDrawer,x-11,18,1,210,Line);
                for(int i=0;i<options.Length;i++){
                    var option=options[i];
                    StripButton(simDrawer,x+(i%2)*211,49+(i/2)*59,201,option.cmd,option.label,()=>{
                        if(option.cmd=="Full simulator"){
                            SetSimOpen(false);dispatch("Demo");return;
                        }
                        Send(option.cmd);faultDrawer=false;SyncStrip();
                    });
                }
            }
            Group(0,"POWERTRAIN",new[]{("Oil temp 132°C","Hot oil"),("Oil pressure low","Low oil pressure"),("Restore oil signals","Restore oil"),("Reverse","Select reverse")});
            Group(1,"SIGNALS & LAMPS",new[]{("Left","Left"),("Right","Right"),("Off","Signals off"),("High beam","High beams"),("Command test","Lamp check"),("Release lamps","Release lamps")});
            Group(2,"GUIDANCE",new[]{("GPS unavailable","Lose GPS"),("Restore GPS","Restore GPS"),("Approach","Approach stop"),("Timing pulse","Timing line")});
            Group(3,"ENVIRONMENT",new[]{("Clear · 18°C","Clear 18°C"),("Rain · 12°C","Rain 12°C"),("Full simulator","All test controls")});
        }
        void WirePedal(Button b, bool gas)
        {
            int active=-1;
            bool keyboardHeld=false;
            bool CanHold() => b.enabledInHierarchy && (state.LiveDrive || state.ParkingActive) &&
                (state.ParkingActive ? !gas || state.CanCreepInReverse : true);
            void Hold(bool down)
            {
                if(gas)stripThrottle=down;else stripBrake=down;
                state.SetPedals(AcceleratorHeld,ServiceBrakeHeld);
            }
            b.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0 || active!=-1 || keyboardHeld || !CanHold())return;
                active=e.pointerId;b.CapturePointer(active);Hold(true);
            },TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId==active){active=-1;Hold(false);if(b.HasPointerCapture(e.pointerId))b.ReleasePointer(e.pointerId);}},TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(e=>{if(e.pointerId==active){active=-1;Hold(false);}});
            b.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.pointerId==active){active=-1;Hold(false);}});
            void CancelKeyboard()
            {
                if (!keyboardHeld) return;
                keyboardHeld = false;
                Hold(false);
            }
            b.RegisterCallback<KeyDownEvent>(e=>
            {
                if (e.keyCode!=KeyCode.Space || active!=-1 || !CanHold()) return;
                keyboardHeld = true;Hold(true);e.StopPropagation();
            },TrickleDown.TrickleDown);
            b.RegisterCallback<KeyUpEvent>(e=>{if(e.keyCode==KeyCode.Space)CancelKeyboard();},TrickleDown.TrickleDown);
            b.RegisterCallback<FocusOutEvent>(_=>CancelKeyboard());
            b.RegisterCallback<DetachFromPanelEvent>(_=>
            {
                CancelKeyboard();
                if(active!=-1){active=-1;Hold(false);}
            });
        }
        static void Available(Button b,bool enabled)
        {
            if(b.enabledSelf!=enabled){b.SetEnabled(enabled);b.style.opacity=enabled?1:.43f;}
        }
        void SyncStrip()
        {
            if(simLayer==null)return;
            simLayer.style.display=simOpen && state.Scene!="startup"?DisplayStyle.Flex:DisplayStyle.None;
            if(!simOpen)return;
            bool reversing=state.ParkingActive;
            if (reversing) faultDrawer=false;
            simDrawer.style.display=faultDrawer?DisplayStyle.Flex:DisplayStyle.None;
            parkingStripMessage.style.display=reversing?DisplayStyle.Flex:DisplayStyle.None;
            var stripMode=reversing ? DisplayStyle.None : DisplayStyle.Flex;
            simDrive.style.display=simThrottle.style.display=simBrake.style.display=stripMode;
            simLess.style.display=simMore.style.display=simHold.style.display=stripMode;
            simGearbox.style.display=simSignals.style.display=stripMode;
            bool live=state.LiveDrive, manual=V("transmission")=="Manual";
            simDrive.text=state.Starting?"Starting…":!F("engine")?"Start engine":F("park")?"Drive":"Park";
            Available(simDrive,F("core")&&!state.Starting&&(F("park")?!F("redFault"):state.CanPark));
            Available(simThrottle,(live||state.ParkingActive)&&!F("redFault")&&F("core"));Available(simBrake,live||state.ParkingActive);
            simThrottle.text=state.ParkingActive?"Reverse creep":"Accelerate";
            Available(simLess,live&&!F("redFault"));Available(simMore,live&&!F("redFault"));Available(simHold,live&&!F("redFault"));
            simHold.text=state.SpeedTarget.HasValue?Math.Round(state.SpeedTarget.Value)+" km/h · Release":"Hold speed";
            Available(simGearbox,live);simGearbox.text=live?V("transmission"):"Gearbox";
            bool paddles=live&&manual;
            simDown.style.display=paddles?DisplayStyle.Flex:DisplayStyle.None;
            simUp.style.display=paddles?DisplayStyle.Flex:DisplayStyle.None;
            Available(simDown,paddles);Available(simUp,paddles);
            bool parkingShortcut=F("park")&&F("engine")&&F("core")&&!F("redFault")&&!state.Starting;
            simParking.style.display=parkingShortcut?DisplayStyle.Flex:DisplayStyle.None;
            autoReadout.style.display=reversing||paddles||parkingShortcut?DisplayStyle.None:DisplayStyle.Flex;
            if(!paddles && !parkingShortcut)autoReadout.text=F("core")?(F("park")?"P  ·  Park":V("gear")+"   ·   "+V("speed")+" km/h"):"Vehicle data lost";
            if(faultDrawer){
                Available(simDrawer.Q<Button>("Sim Reverse"),F("park")&&F("core")&&F("engine")&&!F("redFault")&&!state.Starting);
                Available(simDrawer.Q<Button>("Sim Full simulator"),state.Scene!="reverse");
                Available(simDrawer.Q<Button>("Sim Command test"),F("park")&&F("core")&&!F("lampTest"));
                Available(simDrawer.Q<Button>("Sim Release lamps"),F("lampTest"));
                Available(simDrawer.Q<Button>("Sim Timing pulse"),state.TimingPulseAvailable);
                Available(simDrawer.Q<Button>("Sim Approach"),live&&F("guide")&&F("nav")&&!F("redFault")&&!F("pause"));
                Available(simDrawer.Q<Button>("Sim GPS unavailable"),F("nav")&&!F("gpsLost"));
                Available(simDrawer.Q<Button>("Sim Restore GPS"),!F("nav")||F("gpsLost"));
            }
        }
    }
}

