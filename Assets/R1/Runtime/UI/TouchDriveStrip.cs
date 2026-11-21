using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // This layer survives page rebuilds so a held pedal keeps its captured pointer.
    internal sealed partial class StudioSurface
    {
        VisualElement simLayer, simDrawer;
        Button simDrive, simThrottle, simBrake, simGearbox, simDown, simUp, simLess, simMore, simHold;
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
            simLayer=Box(Root,146,0,1774,274);
            var bar=Panel(simLayer,0,0,1774,69,C("#10191b"));
            bar.pickingMode=PickingMode.Position;
            Panel(bar,0,66,1774,3,Aqua);
            void Send(string cmd) => dispatch("Sim/"+cmd);
            simDrive=StripButton(bar,20,9,168,"Drive","Start engine",()=>Send(!F("engine")?"Start":F("park")?"Drive":"Park"));
            simThrottle=StripButton(bar,198,9,162,"Throttle","Accelerate",null);
            simBrake=StripButton(bar,370,9,124,"Brake","Brake",null);
            void WirePedal(Button b, bool gas)
            {
                int active=-1;
                void Hold(bool down)
                {
                    if(gas)stripThrottle=down;else stripBrake=down;
                    state.SetPedals(AcceleratorHeld,ServiceBrakeHeld);
                }
                b.RegisterCallback<PointerDownEvent>(e=>{
                    if(e.button!=0 || active!=-1 || !state.LiveDrive)return;
                    active=e.pointerId;b.CapturePointer(active);Hold(true);
                },TrickleDown.TrickleDown);
                b.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId==active){active=-1;Hold(false);if(b.HasPointerCapture(e.pointerId))b.ReleasePointer(e.pointerId);}},TrickleDown.TrickleDown);
                b.RegisterCallback<PointerCancelEvent>(e=>{if(e.pointerId==active){active=-1;Hold(false);}});
                b.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.pointerId==active){active=-1;Hold(false);}});
            }
            WirePedal(simThrottle,true);WirePedal(simBrake,false);
            simLess=StripButton(bar,510,9,86,"Slower","−10",()=>Send("Slower"));
            simHold=StripButton(bar,605,9,194,"Hold","Hold speed",()=>Send("Hold"));
            simMore=StripButton(bar,808,9,86,"Faster","+10",()=>Send("Faster"));
            simGearbox=StripButton(bar,916,9,192,"Gearbox","Automatic",()=>Send("Gearbox"));
            simDown=StripButton(bar,1118,9,114,"Shift down","Gear −",()=>Send("Shift down"));
            simUp=StripButton(bar,1242,9,114,"Shift up","Gear +",()=>Send("Shift up"));
            StripButton(bar,1390,9,210,"Signals","Test signals",()=>{faultDrawer=!faultDrawer;SyncStrip();});
            StripButton(bar,1613,9,138,"Close","Close",()=>SetSimOpen(false));
            simDrawer=Panel(simLayer,0,69,1774,198,C("#142023"));simDrawer.pickingMode=PickingMode.Position;
            Text(simDrawer,22,2,1610,40,"Vehicle inputs",24,Ink,true);
            string[,] groups={
                {"Oil temp 132°C","Hot oil"},{"Oil pressure low","Low oil pressure"},{"Restore oil signals","Restore oil"},
                {"Left","Signal left"},{"Right","Signal right"},{"Off","Signals off"},{"High beam","High beam"},
                {"Command test","Lamp test"},{"Release lamps","Release lamps"},{"GPS unavailable","Lose GPS"},
                {"Restore GPS","Restore GPS"},{"Rain · 12°C","Rain"},{"Clear · 18°C","Clear sky"},{"Approach","Approach stop"}
            };
            for(int i=0;i<groups.GetLength(0);i++)
            {
                string cmd=groups[i,0];
                StripButton(simDrawer,20+(i%7)*249,48+(i/7)*63,237,cmd,groups[i,1],()=>{
                    Send(cmd);faultDrawer=false;SyncStrip();
                });
            }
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
            simDrawer.style.display=faultDrawer?DisplayStyle.Flex:DisplayStyle.None;
            bool live=state.LiveDrive, manual=V("transmission")=="Manual";
            simDrive.text=state.Starting?"Starting…":!F("engine")?"Start engine":F("park")?"Drive":"Park";
            Available(simDrive,F("core")&&!state.Starting&&(F("park")?!F("redFault"):state.CanPark));
            Available(simThrottle,live&&!F("redFault"));Available(simBrake,live);
            Available(simLess,live&&!F("redFault"));Available(simMore,live&&!F("redFault"));Available(simHold,live&&!F("redFault"));
            simHold.text=state.SpeedTarget.HasValue?"Hold "+Math.Round(state.SpeedTarget.Value)+" km/h":"Hold speed";
            Available(simGearbox,live);simGearbox.text=live?V("transmission"):"Gearbox";
            Available(simDown,live&&manual);Available(simUp,live&&manual);
            if(faultDrawer){
                Available(simDrawer.Q<Button>("Sim Command test"),F("park")&&F("core")&&!F("lampTest"));
                Available(simDrawer.Q<Button>("Sim Release lamps"),F("lampTest"));
                Available(simDrawer.Q<Button>("Sim Approach"),live&&F("guide")&&F("nav")&&!F("redFault"));
            }
        }
    }
}

