using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal enum DeskControl { Ignition, Drive, Reverse, Park, Throttle, Brake, Gearbox, Downshift, Upshift, Home, Navigation, Audio, Apps, Back, Replay, WelcomePlay, WelcomeEnter, WelcomeRestart, WelcomeEarlier, WelcomeLater, ProjectCompanion }

    public sealed partial class CockpitPlayer
    {
        bool monitorFocused=true, needsPedalRelease;
        float deskThrottle,deskBrake;
        readonly HashSet<KeyCode> eventPedals=new();
        readonly HashSet<KeyCode> eventCommands=new();
        readonly Dictionary<KeyCode,int> dispatchedKeyFrame=new();
        static readonly KeyCode[] MonitorKeys={KeyCode.F1,KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F5,KeyCode.F6,KeyCode.I,KeyCode.Y,KeyCode.D,KeyCode.R,KeyCode.P,KeyCode.M,KeyCode.Q,KeyCode.E,KeyCode.H,KeyCode.N,KeyCode.A,KeyCode.G,KeyCode.Escape,KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Backspace};

        bool EditingMonitorText
        {
            get
            {
                foreach(var surface in surfaces)
                {
                    var focused=surface.Root.panel?.focusController?.focusedElement as VisualElement;
                    if(focused is TextField || focused?.GetFirstAncestorOfType<TextField>()!=null)return true;
                }
                return false;
            }
        }
        bool MonitorModal=>state.DisplayFitOpen || state.Scene is "stop" or "endRoute" or "finish" or "newSession" or "reset" or "forget" or "valetEnd" or "pairCode" or "startupFailed" or "parkOnly" or "routeBlocked" or "demistInfo" or "trackGate" or "warningRules" or "arrivalGate" or "selectorGate" or "speedGate" or "valetBlock";
        internal bool HeadsUpDesktopInputBlocked=>state==null || EditingMonitorText || MonitorModal;
        bool MonitorLiveInput=>!proofRun || monitorProof;
        static bool AcceleratorKey(KeyCode key)=>key is KeyCode.W or KeyCode.UpArrow;
        static bool BrakeKey(KeyCode key)=>key is KeyCode.S or KeyCode.DownArrow;
        static bool PreviewKey(KeyCode key)=>key>=KeyCode.F1 && key<=KeyCode.F6;

        internal bool DeskAvailable(DeskControl action)
        {
            if(state==null)return false;
            if(action>=DeskControl.WelcomePlay)return MonitorWelcomeShowing;
            if(action==DeskControl.Replay)return !MonitorWelcomeShowing && CanReplayMonitorWelcome;
            if(MonitorWelcomeShowing || state.Scene=="startup")return false;
            if(action==DeskControl.Back && state.DisplayFitOpen)return true;
            if(MonitorModal)return action==DeskControl.Back && state.Scene!="startupFailed" || action==DeskControl.Ignition && state.Scene=="stop" && state.VerifiedPark;
            bool paused=state.Flag("pause"), engine=state.Flag("engine"), fault=state.Flag("redFault");
            bool selector=state.VerifiedPark && !paused && engine && !state.Starting && !fault;
            return action switch {
                DeskControl.Ignition=>state.VerifiedPark && !state.Starting && !paused && (engine || !fault),
                DeskControl.Drive=>state.CanTakeOverDrivingSample || selector,
                DeskControl.Reverse=>selector,
                DeskControl.Park=>state.CanPark && !paused,
                DeskControl.Throttle=>!paused && !fault && (state.LiveDrive || state.CanCreepInReverse),
                DeskControl.Brake=>!paused && (state.LiveDrive || state.ParkingActive),
                DeskControl.Gearbox=>state.LiveDrive && !paused,
                DeskControl.Upshift=>state.CanShiftUp,
                DeskControl.Downshift=>state.CanShiftDown,
                DeskControl.Back=>!state.ParkingActive && state.Scene!="home",
                _=>!state.ParkingActive
            };
        }

        internal void UseDeskControl(DeskControl action)
        {
            if(!DeskAvailable(action))return;
            switch(action)
            {
                case DeskControl.WelcomePlay: ToggleMonitorWelcomePause();break;
                case DeskControl.WelcomeEnter: SkipMonitorWelcome();break;
                case DeskControl.WelcomeRestart: ReplayMonitorWelcome();break;
                case DeskControl.WelcomeEarlier: HandleMonitorWelcomeKey(KeyCode.LeftArrow);break;
                case DeskControl.WelcomeLater: HandleMonitorWelcomeKey(KeyCode.RightArrow);break;
                case DeskControl.ProjectCompanion: previewLayout?.Invoke(PreviewMode.Companion);break;
                case DeskControl.Replay: ReplayMonitorWelcome();break;
                case DeskControl.Ignition:
                    if(state.Scene=="stop")Dispatch("Stop engine");
                    else if(!state.Flag("engine"))Dispatch("Sim/Start");
                    else{if(state.Scene!="home")Dispatch("Home");Dispatch("Engine control");}
                    break;
                case DeskControl.Drive: Dispatch(state.CanTakeOverDrivingSample?"Sim/Take control":"Sim/Drive");break;
                case DeskControl.Park: Dispatch("Sim/Park");break;
                case DeskControl.Reverse: Dispatch("Sim/Reverse");break;
                case DeskControl.Gearbox: Dispatch("Sim/Gearbox");break;
                case DeskControl.Downshift: Dispatch("Sim/Shift down");break;
                case DeskControl.Upshift: Dispatch("Sim/Shift up");break;
                case DeskControl.Home: Dispatch("Home");break;
                case DeskControl.Navigation: Dispatch("Navigation");break;
                case DeskControl.Audio: Dispatch("Dock · Open media");break;
                case DeskControl.Apps: Dispatch("Open apps");break;
                case DeskControl.Back:
                    if(state.DisplayFitOpen)state.SetDisplayFit(false);
                    else if(Cabin!=null)Cabin.NavigateBack();
                    else Dispatch("Cockpit back");
                    break;
            }
            driveDesk?.Refresh();
        }

        internal string DeskStatus
        {
            get
            {
                if(MonitorWelcomeShowing || state.Scene=="startup")return state.WelcomeState switch {
                    WelcomeTransport.Playing=>"Opening playing",WelcomeTransport.Paused=>"Opening paused",
                    WelcomeTransport.Finished=>"Welcome complete  ·  Enter the cockpit",_=>"Opening ready  ·  Press Space to play"
                };
                if(!state.Flag("core"))return "Instrument feed unavailable";
                if(state.Flag("redFault"))return "Low oil pressure  ·  Stop safely";
                if(state.Scene=="stop")return "Confirm shutdown or choose Back";
                if(MonitorModal)return "Complete the prompt on the companion";
                if(state.Flag("pause"))return "Simulation paused  ·  Resume in Sim";
                if(state.Starting)return "Starter engaged";
                if(state.CanTakeOverDrivingSample)return state.Get("speed")+" km/h sample  ·  Select Drive to take control";
                if(state.ParkingActive)return "Reverse  ·  Hold the brake to stop";
                if(state.LiveDrive)return (state.Get("transmission")=="Manual"?"Manual":"Automatic")+"  ·  Brake to stop";
                return state.Flag("engine")?"Engine running  ·  Select Drive or Reverse":"Park  ·  Start the engine";
            }
        }

        void BindMonitorKeyboard(VisualElement root)
        {
            root.RegisterCallback<KeyDownEvent>(ev=>{
                if(galleryRun || !monitorFocused || EditingMonitorText || ev.altKey || ev.ctrlKey || ev.commandKey)return;
                if(MonitorWelcomeShowing)
                {
                    if(eventCommands.Contains(ev.keyCode) || HandleMonitorWelcomeKey(ev.keyCode) ||
                        PreviewKey(ev.keyCode) && RunMonitorKey(ev.keyCode,ev.shiftKey))
                    {
                        eventCommands.Add(ev.keyCode);
#pragma warning disable CS0618
                        ev.PreventDefault();
#pragma warning restore CS0618
                        ev.StopImmediatePropagation();
                    }
                    return;
                }
                if(AcceleratorKey(ev.keyCode) || BrakeKey(ev.keyCode))
                {
                    if(needsPedalRelease || !DeskAvailable(AcceleratorKey(ev.keyCode)?DeskControl.Throttle:DeskControl.Brake))return;
                    eventPedals.Add(ev.keyCode);ApplyDeskPedals();ev.StopImmediatePropagation();return;
                }
                if(eventCommands.Contains(ev.keyCode)){ev.StopImmediatePropagation();return;}
                if(RunMonitorKey(ev.keyCode,ev.shiftKey)){eventCommands.Add(ev.keyCode);ev.StopImmediatePropagation();}
            },TrickleDown.TrickleDown);
            root.RegisterCallback<KeyUpEvent>(ev=>{
                if(eventPedals.Remove(ev.keyCode)){ApplyDeskPedals();ev.StopImmediatePropagation();}
                eventCommands.Remove(ev.keyCode);
            },TrickleDown.TrickleDown);
        }

        bool RunMonitorKey(KeyCode key,bool shift)
        {
            if(!monitorFocused || EditingMonitorText || MonitorWelcomeShowing && (!PreviewKey(key) || shift))return false;
            if(dispatchedKeyFrame.TryGetValue(key,out int frame) && frame==Time.frameCount)return true;
            void Consumed()=>dispatchedKeyFrame[key]=Time.frameCount;
            if(shift)
            {
                if(MonitorModal)return false;
                CockpitState.PresentationStep step;
                switch(key){
                    case KeyCode.Alpha1:step=CockpitState.PresentationStep.Drive;break;
                    case KeyCode.Alpha2:step=CockpitState.PresentationStep.Arrive;break;
                    case KeyCode.Alpha3:step=CockpitState.PresentationStep.Park;break;
                    case KeyCode.Backspace:step=CockpitState.PresentationStep.Reset;break;
                    default:return false;
                }
                Consumed();Presenter(step);return true;
            }
            if(PreviewKey(key))
            {
                if(MonitorModal || previewLayout==null)return false;
                var mode=key switch {KeyCode.F1=>PreviewMode.Instruments,KeyCode.F2=>PreviewMode.Companion,KeyCode.F3=>PreviewMode.SideBySide,KeyCode.F4=>PreviewMode.InCar,KeyCode.F5=>PreviewMode.Stacked,_=>PreviewMode.DriveDesk};
                Consumed();previewLayout(mode);return true;
            }
            DeskControl action;
            switch(key)
            {
                case KeyCode.I: if(state.Scene=="stop")return false;action=DeskControl.Ignition;break;
                case KeyCode.Y: if(state.Scene!="stop")return false;action=DeskControl.Ignition;break;
                case KeyCode.D:action=DeskControl.Drive;break; case KeyCode.P:action=DeskControl.Park;break; case KeyCode.R:action=DeskControl.Reverse;break;
                case KeyCode.M:action=DeskControl.Gearbox;break; case KeyCode.Q:action=DeskControl.Downshift;break; case KeyCode.E:action=DeskControl.Upshift;break;
                case KeyCode.H:action=DeskControl.Home;break; case KeyCode.N:action=DeskControl.Navigation;break;
                case KeyCode.A:action=DeskControl.Audio;break; case KeyCode.G:action=DeskControl.Apps;break; case KeyCode.Escape:action=DeskControl.Back;break;
                default:return false;
            }
            if(!DeskAvailable(action))return false;
            Consumed();UseDeskControl(action);return true;
        }

        internal void SetDeskPedal(bool throttle,bool held)
        {
            if(held && !DeskAvailable(throttle?DeskControl.Throttle:DeskControl.Brake))return;
            if(throttle)deskThrottle=held?1:0;else deskBrake=held?1:0;
            ApplyDeskPedals();
        }
        void ApplyDeskPedals(bool accelerate=false,bool brake=false)
        {
            if(state==null || !(state.LiveDrive || state.ParkingActive))return;
            float accelerator=DeskAvailable(DeskControl.Throttle)?Mathf.Max(deskThrottle,accelerate||eventPedals.Contains(KeyCode.W)||eventPedals.Contains(KeyCode.UpArrow)?1:0):0;
            float braking=DeskAvailable(DeskControl.Brake)?Mathf.Max(deskBrake,brake||eventPedals.Contains(KeyCode.S)||eventPedals.Contains(KeyCode.DownArrow)?1:0):0;
            state.SetPedalDemand(Mathf.Max(accelerator,Cabin?.AcceleratorDemand??0),Mathf.Max(braking,Cabin?.ServiceBrakeDemand??0));
        }
        internal void SetMonitorFocus(bool focused)
        {
            monitorFocused=focused;
            if(focused)
            {
                if(!Input.GetKey(KeyCode.W) && !Input.GetKey(KeyCode.UpArrow) && !Input.GetKey(KeyCode.S) && !Input.GetKey(KeyCode.DownArrow))
                    needsPedalRelease=false;
                return;
            }
            needsPedalRelease=true;eventPedals.Clear();eventCommands.Clear();dispatchedKeyFrame.Clear();
            deskThrottle=deskBrake=0;driveDesk?.ReleasePedals();Cabin?.ReleaseOperatorPedals();state?.SetPedals(false,false);
        }
        void UpdateMonitorInput()
        {
            if(!MonitorLiveInput || !monitorFocused)return;
            if(MonitorWelcomeShowing)
            {
                if(!HandleMonitorWelcomeKeyboard())
                    for(var key=KeyCode.F1;key<=KeyCode.F6;key++)if(Input.GetKeyDown(key))RunMonitorKey(key,false);
                return;
            }
            if(Input.GetKeyUp(KeyCode.W))eventPedals.Remove(KeyCode.W);
            if(Input.GetKeyUp(KeyCode.S))eventPedals.Remove(KeyCode.S);
            if(Input.GetKeyUp(KeyCode.UpArrow))eventPedals.Remove(KeyCode.UpArrow);
            if(Input.GetKeyUp(KeyCode.DownArrow))eventPedals.Remove(KeyCode.DownArrow);
            bool gas=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow),brake=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow);
            bool typing=EditingMonitorText, modified=Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)||Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand);
            if(typing || modified || MonitorModal)
            {
                if(gas||brake || eventPedals.Count>0)needsPedalRelease=true;
                eventPedals.Clear();
            }
            if(needsPedalRelease && !gas && !brake)needsPedalRelease=false;
            if(!typing && !modified)
            {
                bool shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
                foreach(var key in MonitorKeys)if(Input.GetKeyDown(key))RunMonitorKey(key,shift);
            }
            bool usePedals=!typing && !modified && !MonitorModal && !needsPedalRelease;
            ApplyDeskPedals(usePedals && gas,usePedals && brake);
        }
    }
}
