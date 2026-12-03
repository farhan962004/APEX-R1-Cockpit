using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class DesktopDriveDesk
    {
        readonly Dictionary<string,VisualElement> sectionPages = new();
        readonly Dictionary<string,Button> sectionTabs = new();
        readonly List<(string tab, string command, Button button, string hint, Func<bool> active)> fixtures = new();
        string category = "Drive";
        float nextFixtureRefresh;
        Slider timeline;
        Label handset;
        Button reset, nextVisitor, cancelReset;
        enum SessionRequest { None, Reset, NextVisitor }
        SessionRequest pendingSession;
        CockpitState Car => player.State;

        void CreatePresenterSections(VisualElement tabs)
        {
            foreach (string name in new[]{"Drive","Signals","Faults","Road","Track","Parking","Phone","Display"})
            {
                string tab = name;
                var b = MakeButton(tabs,"Simulator tab "+tab,tab,"Show "+tab.ToLowerInvariant()+" controls",()=>ShowCategory(tab));
                b.AddToClassList("presenter-tab");
                sectionTabs.Add(tab,b);
                sectionPages.Add(tab,Part(optionList.contentContainer,"Simulator page "+tab,"presenter-page"));
            }
        }

        void ShowCategory(string tab)
        {
            if (!sectionPages.ContainsKey(tab)) return;
            category=tab;
            foreach(var section in sectionPages)
            {
                Open(section.Value,section.Key==tab);
                sectionTabs[section.Key].EnableInClassList("monitor-selected",section.Key==tab);
            }
            optionList.scrollOffset=Vector2.zero;
            CancelSessionRequest();
            RefreshFixtures();
        }

        static VisualElement GroupLine(VisualElement page,string title)
        {
            var row=Row(page,null); row.AddToClassList("presenter-line");
            var label=new Label(title) {pickingMode=PickingMode.Ignore};
            label.AddToClassList("presenter-label"); row.Add(label);
            return row;
        }

        void AddPresenterFixtures()
        {
            void Add(string tab,VisualElement row,string command,string title,string hint,Func<bool> active=null)
            {
                var b=MakeButton(row,"Presenter "+command,title,hint,()=>{
                    if (player.SetPresenterInput(command)) RefreshFixtures();
                });
                fixtures.Add((tab,command,b,hint,active));
            }

            var drive=sectionPages["Drive"];
            var pace=GroupLine(drive,"Speed hold");
            Add("Drive",pace,"Slower","−10 km/h","Lower the held target by 10 km/h");
            Add("Drive",pace,"Hold","Hold speed","Hold the current speed or release to coast",()=>Car.SpeedTarget.HasValue);
            Add("Drive",pace,"Faster","+10 km/h","Raise the held target by 10 km/h");
            var startup=GroupLine(drive,"Powertrain");
            Add("Drive",startup,"Stage cold start","Cold engine","Match oil and coolant to outside temperature");
            Add("Drive",startup,"Stage warm restart","Warm engine","Stage normal operating temperatures");
            Add("Drive",startup,"Simulated engine sound","Engine sound","Toggle the simulated V8 sound",()=>Car.DriveSoundEnabled);
            Add("Drive",startup,"Fuel sample","Fuel sample","Cycle the fuel sender through 12%, 100% and 65%");
            Add("Drive",startup,"Neutral","Neutral","Select Neutral while stationary",()=>Car.Get("gear")=="N");
            var session=GroupLine(drive,"Session");
            Add("Drive",session,"Pause / resume","Pause","Freeze or resume the driving simulation",()=>Car.Flag("pause"));
            nextVisitor=MakeButton(session,"Next visitor","Next visitor…","Start a fresh, temporary visit at the opening. Keep saved owner data.",()=>{
                if(pendingSession==SessionRequest.NextVisitor){CancelSessionRequest();player.BeginNextVisitor();}
                else RequestSession(SessionRequest.NextVisitor);
            });
            reset=MakeButton(session,"Presenter reset","Reset demo…","Clear this simulation and its saved local demo data",()=>{
                if(pendingSession==SessionRequest.Reset){CancelSessionRequest();player.ResetFromPresenter();}
                else RequestReset();
            });
            cancelReset=MakeButton(session,"Cancel presenter reset","Cancel","Keep the current simulation",()=>CancelSessionRequest());
            Open(cancelReset,false);

            var signals=sectionPages["Signals"];
            var lights=GroupLine(signals,"Exterior");
            Add("Signals",lights,"Left","Left signal","Set the left indicator",()=>Car.Flag("left")&&!Car.Flag("hazard"));
            Add("Signals",lights,"Off","Signals off","Cancel the direction indicators");
            Add("Signals",lights,"Right","Right signal","Set the right indicator",()=>Car.Flag("right")&&!Car.Flag("hazard"));
            Add("Signals",lights,"Hazards","Hazards","Toggle both indicators",()=>Car.Flag("hazard"));
            Add("Signals",lights,"High beam","High beams","Toggle high beams",()=>Car.Flag("high"));
            var occupants=GroupLine(signals,"Cabin");
            Add("Signals",occupants,"Seat belt","Seat belt","Toggle the seat-belt reminder",()=>Car.Flag("belt"));
            Add("Signals",occupants,"Toggle driver door","Driver door","Open or close the driver door",()=>Car.Flag("door"));
            Add("Signals",occupants,"Lamp passenger","Passenger airbag off","Toggle the passenger airbag indication",()=>Car.Flag("passenger"));
            Add("Signals",occupants,"Parking brake","Parking brake","Toggle the parking brake indication",()=>Car.Flag("parkLamp"));
            var lamps=GroupLine(signals,"Lamp check");
            Add("Signals",lamps,"Command test","Illuminate lamps","Prove the telltales in Park",()=>Car.Flag("lampTest"));
            Add("Signals",lamps,"Release lamps","Release lamps","Restore the prior vehicle signals");

            var faults=sectionPages["Faults"];
            var oil=GroupLine(faults,"Engine oil");
            Add("Faults",oil,"Oil temp 132°C","132°C","Inject a high oil temperature",()=>Car.Flag("caution")&&!Car.Flag("oilUnknown"));
            Add("Faults",oil,"Oil temp 125°C","125°C","Inject the recovery threshold");
            Add("Faults",oil,"Oil pressure low","Low pressure","Inject an oil-pressure stop warning",()=>Car.Flag("redFault"));
            Add("Faults",oil,"Oil sensor lost","Lose sensor","Interrupt oil temperature data",()=>Car.Flag("oilUnknown"));
            Add("Faults",oil,"Restore oil signals","Restore oil","Restore nominal oil readings");
            var lampsFault=GroupLine(faults,"Telltales");
            var names=new[]{("brake","Brake system"),("abs","ABS"),("hot","Coolant"),("mil","Check engine"),("airbag","Airbag"),("battery","Charging"),("tpms","Tyre pressure"),("esc","Stability")};
            foreach(var (key,title) in names) {string flag=key; Add("Faults",lampsFault,"Lamp "+flag,title,"Toggle this independent vehicle signal",()=>Car.Flag(flag));}
            var feed=GroupLine(faults,"Instruments");
            Add("Faults",feed,"Core data lost","Cut feed","Remove the instrument signal",()=>!Car.InstrumentFeedAvailable);
            Add("Faults",feed,"Restore parked data","Restore parked feed","Supply a valid parked instrument reading");
            Add("Faults",feed,"Simulate startup failure","Boot fault","Stage an instrument initialization failure");

            var road=sectionPages["Road"];
            var route=GroupLine(road,"Guidance");
            Add("Road",route,"GPS unavailable","Lose GPS","Hold the last valid position",()=>!Car.PositionAvailable);
            Add("Road",route,"Restore GPS","Restore GPS","Reacquire position");
            Add("Road",route,"Drive · 60 km/h","Stage 60 km/h","Stage a road speed sample");
            Add("Road",route,"Set arrival","Approach arrival","Advance along the active route toward the stop");
            var sky=GroupLine(road,"Weather");
            Add("Road",sky,"Clear · 18°C","Clear · 18°C","Refresh the local clear-weather station");
            Add("Road",sky,"Rain · 12°C","Rain · 12°C","Refresh the local rain station");
            Add("Road",sky,"Age weather report","Age reading","Mark the station reading as stale");
            Add("Road",sky,"Station offline","Station offline","Disconnect the weather feed",()=>!Car.WeatherOnline);
            Add("Road",sky,"Marshal surface report","Wet surface report","Toggle a recent marshal report",()=>Car.SurfaceReportFresh);

            var track=sectionPages["Track"];
            var pos=GroupLine(track,"Position");
            Add("Track",pos,"Position on public road","Public road","Place the parked car on the mapped road",()=>Car.PositionAvailable&&Car.NearbyCircuit==null);
            Add("Track",pos,"Position at APEX","APEX paddock","Place the parked car at APEX",()=>Car.NearbyCircuit==CircuitDirectory.Apex);
            Add("Track",pos,"Position at Quarry","Quarry paddock","Place the parked car at Quarry",()=>Car.NearbyCircuit==CircuitDirectory.Quarry);
            var timing=GroupLine(track,"Timing");
            Add("Track",timing,"Load track setup","Stage APEX session","Load the APEX session setup in Park");
            Add("Track",timing,"Timing pulse","Cross timing line","Send one timing-line crossing to the armed timer");

            var parking=sectionPages["Parking"];
            var steer=GroupLine(parking,"Steering");
            foreach(var (direction,value) in new[]{("left",-1),("centre",0),("right",1)})
            {
                int angle=value;
                Add("Parking",steer,"Park steering "+direction,direction=="centre"?"Centre":direction=="left"?"Left":"Right","Set steering in Reverse",()=>Car.ParkingActive&&Car.ParkingSteering==angle);
            }
            var bay=GroupLine(parking,"Test bay");
            Add("Parking",bay,"Park reset","Reset position","Reset the stopped car within this bay");
            Add("Parking",bay,"Park lined bay","Lined bay","Use the marked parking bay",()=>Car.ParkingActive&&!Car.ParkingOffsetCourse);
            Add("Parking",bay,"Park offset cones","Offset cones","Use the offset-cone course",()=>Car.ParkingActive&&Car.ParkingOffsetCourse);
            Add("Parking",bay,"Camera signal","Cut camera feed","Toggle camera signal availability",()=>Car.ParkingActive&&!Car.Flag("cameraOK"));
            Add("Parking",bay,"Park freeze camera","Freeze frames","Freeze or resume camera frames",()=>Car.CameraFramesHeld);
            var sensors=GroupLine(parking,"Sensor faults");
            foreach(ParkingSide side in Enum.GetValues(typeof(ParkingSide)))
            {
                var sector=side;
                Add("Parking",sensors,"Park sensor "+side,side.ToString(),"Toggle this parking sensor fault",()=>Car.ParkingActive&&((int)Car.ParkingSensorFaults&(1<<(int)sector))!=0);
            }

            var calls=GroupLine(sectionPages["Phone"],"Paired handset");
            handset=new Label {name="Simulated handset",pickingMode=PickingMode.Ignore};
            handset.style.color=new Color(.81f,.88f,.92f); handset.style.marginRight=12; calls.Add(handset);
            Add("Phone",calls,"Incoming call","Ring cockpit","Simulate an incoming call from the paddock");
            var calibration=GroupLine(sectionPages["Display"],"Calibration");
            Add("Display",calibration,"Align displays","Alignment pattern","Show the native glass bounds while parked");
        }

        internal void RequestReset()=>RequestSession(SessionRequest.Reset);

        void RequestSession(SessionRequest request)
        {
            if (!optionsOpen) ToggleOptions();
            ShowCategory("Drive");
            pendingSession=request;
            var committing=request==SessionRequest.NextVisitor ? nextVisitor : reset;
            committing.text=request==SessionRequest.NextVisitor ? "Start next visit" : "Confirm reset";
            Open(cancelReset,true);
            optionList.ScrollTo(committing);
        }

        internal bool CancelSessionRequest()
        {
            if(pendingSession==SessionRequest.None)return false;
            pendingSession=SessionRequest.None;
            reset.text="Reset demo…";nextVisitor.text="Next visitor…";Open(cancelReset,false);
            return true;
        }

        void RefreshFixtures()
        {
            nextFixtureRefresh=Time.unscaledTime+.15f;
            if(category=="Drive")reset.tooltip=Car.TransientVisitor
                ? "Reset this temporary visit to Home. The saved owner profile is kept."
                : "Clear this simulation and its saved local demo data";
            if(category=="Phone") handset.text=Car.Scene=="pairCode" ? "Handset code  ·  "+Car.PairingCode : Car.Flag("phone") ? "Handset connected" : "Handset ready to pair";
            foreach(var item in fixtures)
            {
                if(item.tab!=category)continue;
                string blocked=Car.PresenterBlock(item.command);
                bool ok=blocked.Length==0, selected=item.active?.Invoke()==true;
                if(item.button.enabledSelf!=ok)item.button.SetEnabled(ok);
                item.button.EnableInClassList("monitor-selected",selected);
                string label=item.command switch {
                    "Pause / resume"=>Car.Flag("pause")?"Resume":"Pause",
                    "Hold"=>Car.SpeedTarget.HasValue?"Release · "+Math.Round(Car.SpeedTarget.Value)+" km/h":"Hold speed",
                    "Camera signal"=>Car.ParkingActive&&!Car.Flag("cameraOK")?"Restore camera":"Cut camera feed",
                    "Align displays"=>Car.DisplayFitOpen?"Close alignment":"Alignment pattern",
                    "Park freeze camera"=>Car.CameraFramesHeld?"Resume frames":"Freeze frames",
                    _=>null
                };
                if(label!=null && item.button.text!=label)item.button.text=label;
                item.button.tooltip=ok?item.hint:blocked;
            }
        }

        void BuildOpeningTimeline(VisualElement row)
        {
            timeline=new Slider(0,CockpitState.WelcomeLength) {name="Opening timeline",tooltip="Scrub the opening"};
            timeline.AddToClassList("presenter-timeline");
            row.Add(timeline);
            timeline.RegisterValueChangedCallback(e=>{
                if(player.MonitorWelcomeShowing)Car.SeekWelcome(e.newValue);
            });
        }
        void SyncOpeningTimeline() => timeline.SetValueWithoutNotify(Car.WelcomePosition);
    }
}
