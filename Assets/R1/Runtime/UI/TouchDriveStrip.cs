using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // This layer survives page rebuilds so a held pedal keeps its captured pointer.
    internal sealed partial class StudioSurface
    {
        VisualElement simLayer, simDrawer, parkingDrawer, simDrawerGroup, parkingDrawerGroup;
        Label autoReadout, parkingStripMessage, driveInstructions;
        Button simSignals, parkingFeed, parkingFreeze, parkingReset, parkingCourse;
        readonly Button[] parkingSteeringKeys=new Button[3], parkingSensorKeys=new Button[4];
        Button simDrive, simParking, simThrottle, simBrake, simGearbox, simDown, simUp, simLess, simMore, simHold;
        bool simOpen, faultDrawer;
        Button throttleOwner, brakeOwner;
        VisualElement stripThrottleMeter, stripBrakeMeter;
        internal float AcceleratorDemand { get; private set; }
        internal float ServiceBrakeDemand { get; private set; }
        internal bool OperatorVisible => simOpen;
        internal void ReleaseOperatorPedals()
        {
            throttleOwner = brakeOwner = null;
            AcceleratorDemand = ServiceBrakeDemand = 0;
            state.SetPedals(false, false);
        }

        Button StripButton(VisualElement host, float x, float y, float w, string name, string label, Action action)
        {
            var b=new Button {name="Sim "+name,text=label};
            Place(b,x,y,w,56);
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
            if(!state.TouchWorkshop)return;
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
            simDrive=StripButton(bar,20,6,168,"Drive","Start engine",()=>Send(F("pause")?"Resume simulation":state.CanTakeOverDrivingSample?"Take control":!F("engine")?"Start":F("park")?"Drive":"Park"));
            simThrottle=StripButton(bar,198,9,162,"Throttle","Accelerate",null);
            simBrake=StripButton(bar,370,9,124,"Brake","Brake",null);
            stripThrottleMeter = Panel(simThrottle, 8, 47, 0, 3, Road, 1);
            stripBrakeMeter = Panel(simBrake, 8, 47, 0, 3, Danger, 1);
            WirePedal(simThrottle,true);WirePedal(simBrake,false);
            simLess=StripButton(bar,510,9,86,"Slower","−10",()=>Send("Slower"));
            simHold=StripButton(bar,605,9,194,"Hold","Hold speed",()=>Send("Hold"));
            simMore=StripButton(bar,808,9,86,"Faster","+10",()=>Send("Faster"));
            simGearbox=StripButton(bar,916,9,192,"Gearbox","Automatic",()=>Send("Gearbox"));
            simDown=StripButton(bar,1118,9,114,"Shift down","Gear −",()=>Send("Shift down"));
            simUp=StripButton(bar,1242,9,114,"Shift up","Gear +",()=>Send("Shift up"));
            autoReadout=Text(bar,1113,9,248,48,"",23,Muted,true,TextAnchor.MiddleCenter);
            driveInstructions=Text(bar,211,7,883,54,"",24,Ink,false);
            simParking=StripButton(bar,1120,9,230,"Parking","Select Reverse",()=>Send("Reverse"));
            simSignals=StripButton(bar,1390,9,210,"Signals","Test signals",()=>{faultDrawer=!faultDrawer;SyncStrip();});
            parkingStripMessage=Text(bar,22,6,163,54,"Reverse",23,Ink,true);
            for(int i=0;i<3;i++)
            {
                string direction=i==0?"left":i==1?"centre":"right";
                var key=StripButton(bar,513+i*207,9,192,"Steering "+direction,i==1?"Centre steering":"Steer "+direction,()=>dispatch("Park steering "+direction));
                key.name="Park steering "+direction; parkingSteeringKeys[i]=key;
            }
            StripButton(bar,1613,9,138,"Close","Hide Sim",()=>SetSimOpen(false));
            // Own the raised face and its shadow together so a hidden drawer leaves the app clear.
            simDrawerGroup=Box(simLayer,0,69,1774,252);
            simDrawer=SurfaceCard(simDrawerGroup,0,0,1774,248,true);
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
            Group(0,"POWERTRAIN",new[]{("Oil temp 132°C","Hot oil"),("Oil pressure low","Low oil pressure"),("Restore oil signals","Restore oil"),("Reverse","Select reverse"),("Stage cold start","Cold start setup"),("Stage warm restart","Warm restart")});
            Group(1,"SIGNALS & LAMPS",new[]{("Left","Left"),("Right","Right"),("Off","Signals off"),("High beam","High beams"),("Command test","Lamp check"),("Release lamps","Release lamps")});
            Group(2,"GUIDANCE",new[]{("GPS unavailable","Lose GPS"),("Restore GPS","Restore GPS"),("Approach","Approach stop"),("Timing pulse","Rehearsal line")});
            Group(3,"ENVIRONMENT",new[]{("Clear · 18°C","Clear 18°C"),("Rain · 12°C","Rain 12°C"),("Toggle driver door","Open driver door"),("Full simulator","All test controls")});
            parkingDrawerGroup=Box(simLayer,0,69,1774,210);
            parkingDrawer=SurfaceCard(parkingDrawerGroup,0,0,1774,205,true);
            parkingDrawer.pickingMode=PickingMode.Position;
            Kicker(parkingDrawer,22,8,730,"PARKING TEST CONTROLS");
            parkingFeed=StripButton(parkingDrawer,21,57,270,"Parking camera","Cut camera feed",()=>dispatch("Camera signal"));
            parkingReset=StripButton(parkingDrawer,313,57,250,"Parking reset","Reset position",()=>dispatch("Park reset"));
            parkingCourse=StripButton(parkingDrawer,583,57,300,"Parking course","Load offset cones",()=>
                dispatch(state.ParkingOffsetCourse ? "Park lined bay" : "Park offset cones"));
            StripButton(parkingDrawer,922,57,255,"Parking oil low","Low oil pressure",()=>Send("Oil pressure low"));
            StripButton(parkingDrawer,1198,57,265,"Parking oil restore","Restore oil signals",()=>Send("Restore oil signals"));
            parkingFreeze=StripButton(parkingDrawer,1485,57,260,"Parking freeze","Freeze frames",()=>dispatch("Park freeze camera"));
            for(int i=0;i<ParkingViews.Length;i++)
            {
                ParkingSide side=ParkingViews[i];
                parkingSensorKeys[i]=StripButton(parkingDrawer,21+i*400,128,377,"Sensor "+side,"",()=>dispatch("Park sensor "+side));
            }
        }
        void WirePedal(Button b, bool gas)
        {
            int active=-1;
            bool keyboardHeld=false;
            float pressY=0;
            Button Owner() => gas ? throttleOwner : brakeOwner;
            bool CanHold() => b.enabledInHierarchy && (state.LiveDrive || state.ParkingActive) &&
                Owner()==null && (state.ParkingActive ? !gas || state.CanCreepInReverse : true);
            void Apply(float pressure)
            {
                if (pressure == 0 && Owner() != b) return;
                if (gas) { throttleOwner=pressure>0 ? b : null; AcceleratorDemand=pressure; }
                else { brakeOwner=pressure>0 ? b : null; ServiceBrakeDemand=pressure; }
                state.SetPedalDemand(AcceleratorDemand,ServiceBrakeDemand);
            }
            b.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0 || active!=-1 || keyboardHeld || !CanHold())return;
                active=e.pointerId;pressY=b.WorldToLocal(e.position).y;
                b.CapturePointer(active);Apply(1);
            },TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(e=>
            {
                if (e.pointerId!=active || Owner()!=b || !state.LiveDrive) return;
                // A straight hold uses the full pedal. Travel down from the original contact eases it.
                float travel=Mathf.Max(0,b.WorldToLocal(e.position).y-pressY-5);
                Apply(Mathf.Clamp(1-travel/110f,.08f,1));
            },TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId==active){active=-1;Apply(0);if(b.HasPointerCapture(e.pointerId))b.ReleasePointer(e.pointerId);}},TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(e=>{if(e.pointerId==active){active=-1;Apply(0);}});
            b.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.pointerId==active){active=-1;Apply(0);}});
            void CancelKeyboard()
            {
                if (!keyboardHeld) return;
                keyboardHeld = false;
                Apply(0);
            }
            b.RegisterCallback<KeyDownEvent>(e=>
            {
                if ((e.keyCode!=KeyCode.Space && e.keyCode!=KeyCode.Return) || active!=-1 || !CanHold()) return;
                keyboardHeld = true;Apply(1);e.StopPropagation();
            },TrickleDown.TrickleDown);
            b.RegisterCallback<KeyUpEvent>(e=>{if(e.keyCode==KeyCode.Space || e.keyCode==KeyCode.Return)CancelKeyboard();},TrickleDown.TrickleDown);
            b.RegisterCallback<FocusOutEvent>(_=>CancelKeyboard());
            b.RegisterCallback<DetachFromPanelEvent>(_=>
            {
                CancelKeyboard();
                if(active!=-1){active=-1;Apply(0);}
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
            bool reversing=state.Scene=="reverse";
            simDrawerGroup.style.display=faultDrawer&&!reversing?DisplayStyle.Flex:DisplayStyle.None;
            parkingDrawerGroup.style.display=faultDrawer&&reversing?DisplayStyle.Flex:DisplayStyle.None;
            parkingStripMessage.style.display=reversing?DisplayStyle.Flex:DisplayStyle.None;
            if(reversing)
            {
                parkingFeed.text=F("cameraOK")?"Cut camera feed":"Restore camera feed";
                parkingFreeze.text=state.CameraFramesHeld?"Resume frames":"Freeze frames";
                parkingCourse.text=state.ParkingOffsetCourse?"Load lined bay":"Load offset cones";
                Available(parkingFeed,state.InstrumentFeedAvailable);
                Available(parkingFreeze,state.InstrumentFeedAvailable&&F("cameraOK"));
                for(int i=0;i<parkingSensorKeys.Length;i++)
                {
                    var side=ParkingViews[i];
                    bool failed=((int)state.ParkingSensorFaults & (1<<i))!=0;
                    parkingSensorKeys[i].text=(failed?"Restore ":"Disable ")+side.ToString().ToLowerInvariant()+" sensor";
                    Available(parkingSensorKeys[i],state.InstrumentFeedAvailable);
                }
                Available(parkingReset,state.CanPark); Available(parkingCourse,state.CanPark);
            }
            simSignals.text=faultDrawer?"Close tests":reversing?"Parking tests":"Test signals";
            bool live=state.LiveDrive, manual=V("transmission")=="Manual";
            bool paused=F("pause"), operating=live&&!paused;
            if(paused && (throttleOwner!=null || brakeOwner!=null))ReleaseOperatorPedals();
            var drivingControls=operating&&!reversing?DisplayStyle.Flex:DisplayStyle.None;
            for(int i=0;i<parkingSteeringKeys.Length;i++)
            {
                var steering=parkingSteeringKeys[i];
                steering.style.display=reversing?DisplayStyle.Flex:DisplayStyle.None;
                if(reversing){Available(steering,state.InstrumentFeedAvailable);steering.style.borderBottomColor=state.ParkingSteering==i-1?Aqua:Line;}
            }
            simDrive.style.display=reversing?DisplayStyle.None:DisplayStyle.Flex;
            simLess.style.display=simMore.style.display=simHold.style.display=simGearbox.style.display=drivingControls;
            simThrottle.name=reversing?"Parking creep":"Sim Throttle";
            simBrake.name=reversing?"Parking brake":"Sim Brake";
            simThrottle.style.display=simBrake.style.display=reversing?DisplayStyle.Flex:drivingControls;
            driveInstructions.style.display=!reversing&&!operating?DisplayStyle.Flex:DisplayStyle.None;
            driveInstructions.text=paused?"Simulation paused":state.CanTakeOverDrivingSample?"Speed sample  ·  Take control to use the pedals":!state.InstrumentFeedAvailable?"Vehicle data unavailable":state.Starting?"Starter engaged":!F("engine")?"Engine off  ·  Start in Park":state.HasStopWarning?"Critical warning  ·  Check the instruments":"Park  ·  Select Drive to use the pedals";
            simDrive.text=paused?"Resume":state.CanTakeOverDrivingSample?"Take control":state.Starting?"Starting…":!F("engine")?"Start engine":F("park")?"Drive":"Park";
            Available(simDrive,paused||state.CanTakeOverDrivingSample||(state.InstrumentFeedAvailable&&!state.Starting&&(F("park")?!state.HasStopWarning:state.CanPark)));
            Available(simThrottle,reversing?state.CanCreepInReverse:operating&&!state.HasStopWarning&&state.InstrumentFeedAvailable);
            Available(simBrake,reversing?state.InstrumentFeedAvailable:operating);
            simThrottle.text=state.ParkingActive?"Hold to reverse":"Accelerate";
            stripThrottleMeter.style.width=(float)state.AppliedThrottle*142;
            stripBrakeMeter.style.width=(float)state.AppliedBrake*104;
            Available(simLess,operating&&!state.HasStopWarning);Available(simMore,operating&&!state.HasStopWarning);Available(simHold,operating&&!state.HasStopWarning);
            simHold.text=state.SpeedTarget.HasValue?Math.Round(state.SpeedTarget.Value)+" km/h · Release":"Hold speed";
            Available(simGearbox,operating);simGearbox.text=live?V("transmission"):"Gearbox";
            bool paddles=operating&&manual;
            simDown.style.display=paddles?DisplayStyle.Flex:DisplayStyle.None;
            simUp.style.display=paddles?DisplayStyle.Flex:DisplayStyle.None;
            Available(simDown,state.CanShiftDown);Available(simUp,state.CanShiftUp);
            simDown.tooltip=state.DownshiftHint;
            simUp.tooltip=state.UpshiftHint;
            bool parkingShortcut=F("park")&&F("engine")&&state.InstrumentFeedAvailable&&!state.HasStopWarning&&!paused&&!state.Starting;
            simParking.style.display=parkingShortcut?DisplayStyle.Flex:DisplayStyle.None;
            autoReadout.style.display=reversing||paddles||parkingShortcut?DisplayStyle.None:DisplayStyle.Flex;
            if(!paddles && !parkingShortcut)autoReadout.text=state.InstrumentFeedAvailable?(F("park")?"P  ·  Park":V("gear")+"   ·   "+V("speed")+" km/h"):"Vehicle data lost";
            if(faultDrawer&&!reversing){
                Available(simDrawer.Q<Button>("Sim Stage cold start"),state.CanStageColdStart);
                Available(simDrawer.Q<Button>("Sim Stage warm restart"),state.CanStageColdStart);
                Available(simDrawer.Q<Button>("Sim Reverse"),F("park")&&state.InstrumentFeedAvailable&&F("engine")&&!state.HasStopWarning&&!state.Starting);
                Available(simDrawer.Q<Button>("Sim Full simulator"),state.Scene!="reverse");
                Available(simDrawer.Q<Button>("Sim Command test"),F("park")&&state.InstrumentFeedAvailable&&!F("lampTest"));
                Available(simDrawer.Q<Button>("Sim Release lamps"),F("lampTest"));
                Available(simDrawer.Q<Button>("Sim Timing pulse"),state.TimingPulseAvailable);
                var doorSignal=simDrawer.Q<Button>("Sim Toggle driver door");
                doorSignal.text=F("door")?"Close driver door":"Open driver door";
                Available(doorSignal,state.VerifiedPark||F("door"));
                Available(simDrawer.Q<Button>("Sim Approach"),live&&F("guide")&&F("nav")&&!state.HasStopWarning&&!F("pause"));
                Available(simDrawer.Q<Button>("Sim GPS unavailable"),F("nav")&&!F("gpsLost"));
                Available(simDrawer.Q<Button>("Sim Restore GPS"),!F("nav")||F("gpsLost"));
            }
        }
    }
}

