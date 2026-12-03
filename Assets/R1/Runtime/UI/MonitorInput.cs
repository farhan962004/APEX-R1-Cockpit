using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal enum DeskControl { Ignition, Drive, Reverse, Park, Throttle, Brake, Gearbox, Downshift, Upshift, Home, Navigation, Audio, Apps, Back, Replay, WelcomePlay, WelcomeEnter, WelcomeRestart, WelcomeEarlier, WelcomeLater }

    public sealed partial class CockpitPlayer
    {
        bool monitorFocused=true, needsPedalRelease;
        float deskThrottle,deskBrake;
        readonly HashSet<KeyCode> eventPedals=new();
        readonly HashSet<KeyCode> eventCommands=new();
        readonly Dictionary<KeyCode,int> dispatchedKeyFrame=new();
        static readonly KeyCode[] MonitorKeys={KeyCode.F1,KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F5,KeyCode.F6,KeyCode.F7,KeyCode.F11,KeyCode.Space,KeyCode.Home,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.Return,KeyCode.KeypadEnter,KeyCode.I,KeyCode.Y,KeyCode.D,KeyCode.R,KeyCode.P,KeyCode.M,KeyCode.Q,KeyCode.E,KeyCode.H,KeyCode.N,KeyCode.A,KeyCode.G,KeyCode.Escape,KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Backspace};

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
        static bool PreviewKey(KeyCode key)=>(key>=KeyCode.F1 && key<=KeyCode.F7) || key==KeyCode.F11;

        float shutdownDeadline;
        internal bool DeskShutdownPending => shutdownDeadline>Time.unscaledTime && state.VerifiedPark && state.Flag("engine");
        internal bool SetPresenterInput(string command)
        {
            string before=state.Scene;
            if(!state.ApplyPresenterInput(command))return false;
            if(command=="Pause / resume" || command=="Core data lost") {driveDesk?.ReleasePedals();state.SetPedals(false,false);}
            if(command=="Simulate startup failure" || command=="Core data lost")shutdownDeadline=0;
            SyncOutput("Presenter input",before,false);
            Refresh();
            return true;
        }
        internal void ResetFromPresenter()
        {
            shutdownDeadline=0;driveDesk?.ReleasePedals();
            Presenter(CockpitState.PresentationStep.Reset);
        }

        internal void BeginNextVisitor()
        {
            ReleaseMonitorInputs();
            advanceProofOpening=unattendedWelcome=false;
            media.Stop(); playbackRequested=recordingStarted=false; audibleTitle=null;
            state.PrepareNextVisitor();
            Cabin?.ResetPresentationView();
            previewLayout?.Invoke(PreviewMode.SideBySide);
            SyncOutput("Next visitor","presenter");
            Refresh();driveDesk?.Refresh();
        }

        internal bool DeskAvailable(DeskControl action)
        {
            if(state==null)return false;
            if(DeskShutdownPending && action!=DeskControl.Ignition && action!=DeskControl.Back)return false;
            if(action>=DeskControl.WelcomePlay)return MonitorWelcomeShowing;
            if(action==DeskControl.Replay)return !MonitorWelcomeShowing && CanReplayMonitorWelcome;
            if(MonitorWelcomeShowing || state.Scene=="startup")return false;
            if(action==DeskControl.Back && state.DisplayFitOpen)return true;
            if(MonitorModal)return action==DeskControl.Back && state.Scene!="startupFailed" || action==DeskControl.Ignition && state.Scene=="stop" && state.VerifiedPark;
            bool valid=state.InstrumentFeedAvailable, paused=state.Flag("pause"), engine=state.Flag("engine"), fault=state.HasStopWarning;
            bool selector=(state.VerifiedPark || state.StoppedInNeutral) && !paused && engine && !state.Starting && !fault;
            return action switch {
                DeskControl.Ignition=>state.VerifiedPark && !state.Starting && !paused && (engine || !fault),
                DeskControl.Drive=>valid && (state.CanTakeOverDrivingSample || selector),
                DeskControl.Reverse=>selector,
                DeskControl.Park=>valid && state.CanPark && !paused,
                DeskControl.Throttle=>valid && !paused && !fault && (state.LiveDrive || state.CanCreepInReverse),
                DeskControl.Brake=>!paused && (state.LiveDrive || state.ParkingActive),
                DeskControl.Gearbox=>valid && state.LiveDrive && !paused && !fault,
                DeskControl.Upshift=>valid && !fault && state.CanShiftUp,
                DeskControl.Downshift=>valid && !fault && state.CanShiftDown,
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
                case DeskControl.Replay: ReplayMonitorWelcome();break;
                case DeskControl.Ignition:
                    if(state.Scene=="stop")Dispatch("Stop engine");
                    else if(!state.Flag("engine"))Dispatch("Sim/Start");
                    else if(DeskShutdownPending)
                    {
                        string before=state.Scene;
                        shutdownDeadline=0;
                        if(state.StopFromPresenter()){SyncOutput("Stop engine",before);Refresh();}
                    }
                    else shutdownDeadline=Time.unscaledTime+8;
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
                    if(DeskShutdownPending)shutdownDeadline=0;
                    else if(state.DisplayFitOpen)state.SetDisplayFit(false);
                    else if(Cabin!=null)Cabin.NavigateBack();
                    else Dispatch("Cockpit back");
                    break;
            }
            driveDesk?.Refresh();
        }

        void BindMonitorKeyboard(VisualElement root)
        {
            root.RegisterCallback<KeyDownEvent>(ev=>{
                if(galleryRun || !monitorFocused || (EditingMonitorText && !PreviewKey(ev.keyCode)) || ev.altKey || ev.ctrlKey || ev.commandKey)return;
                if(MonitorWelcomeShowing || PreviewKey(ev.keyCode))
                {
                    if(eventCommands.Contains(ev.keyCode) || RunMonitorKey(ev.keyCode,ev.shiftKey))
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
            if(!monitorFocused)return false;
            if(dispatchedKeyFrame.TryGetValue(key,out int frame) && frame==Time.frameCount)return true;
            void Consumed()=>dispatchedKeyFrame[key]=Time.frameCount;
            if(!shift && key==KeyCode.F7 && driveDesk!=null){Consumed();driveDesk.ToggleOptions();return true;}
            if(!shift && PreviewKey(key) && previewLayout!=null)
            {
                Consumed();
                if(key==KeyCode.F11)ToggleMonitorFullscreen();
                else previewLayout(key switch {
                    KeyCode.F1=>PreviewMode.Instruments, KeyCode.F2=>PreviewMode.Companion,
                    KeyCode.F4=>PreviewMode.InCar, KeyCode.F5=>PreviewMode.Stacked, _=>PreviewMode.SideBySide
                });
                return true;
            }
            if(EditingMonitorText)return false;
            if(key==KeyCode.Escape && DeskShutdownPending){shutdownDeadline=0;Consumed();return true;}
            if(DeskShutdownPending && (shift || key!=KeyCode.Y))return false;
            if(key==KeyCode.Escape && driveDesk?.CancelSessionRequest()==true){Consumed();return true;}
            if(key==KeyCode.Escape && driveDesk?.CloseOptions()==true){Consumed();return true;}
            if(MonitorWelcomeShowing)
            {
                if(shift || !HandleMonitorWelcomeKey(key))return false;
                Consumed();return true;
            }
            if(shift)
            {
                if(MonitorModal)return false;
                CockpitState.PresentationStep step;
                switch(key){
                    case KeyCode.Alpha1:step=CockpitState.PresentationStep.Drive;break;
                    case KeyCode.Alpha2:step=CockpitState.PresentationStep.Arrive;break;
                    case KeyCode.Alpha3:step=CockpitState.PresentationStep.Park;break;
                    case KeyCode.Backspace: if(driveDesk==null)return false; Consumed();driveDesk.RequestReset();return true;
                    default:return false;
                }
                Consumed();Presenter(step);return true;
            }
            DeskControl action;
            switch(key)
            {
                case KeyCode.I: if(state.Scene=="stop" || DeskShutdownPending)return false;action=DeskControl.Ignition;break;
                case KeyCode.Y: if(state.Scene!="stop" && !DeskShutdownPending)return false;action=DeskControl.Ignition;break;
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
            ReleaseMonitorInputs();
        }
        void ReleaseMonitorInputs()
        {
            shutdownDeadline=0;needsPedalRelease=true;eventPedals.Clear();eventCommands.Clear();dispatchedKeyFrame.Clear();
            deskThrottle=deskBrake=0;driveDesk?.CloseOptions();driveDesk?.ReleasePedals();Cabin?.ReleaseOperatorPedals();state?.SetPedals(false,false);
        }
        void UpdateMonitorInput()
        {
            if(!MonitorLiveInput || !monitorFocused)return;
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
            if(!modified)
            {
                bool shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
                foreach(var key in MonitorKeys)if((!typing || PreviewKey(key)) && Input.GetKeyDown(key))RunMonitorKey(key,shift);
            }
            bool usePedals=!MonitorWelcomeShowing && !typing && !modified && !MonitorModal && !needsPedalRelease;
            ApplyDeskPedals(usePedals && gas,usePedals && brake);
        }
    }
}
