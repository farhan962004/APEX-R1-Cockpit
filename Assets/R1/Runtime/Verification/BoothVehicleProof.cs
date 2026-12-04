using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator BoothVehicleJourney()
        {
            var model=player.State;
            var root=player.Cabin.Root;
            void Refresh()
            {
                player.Cabin.Refresh();
                player.Instruments.Refresh();
                player.Cabin.Animate(0);
                player.Instruments.Animate(0);
            }
            void Reset()
            {
                model.Reset(); model.Ready(); model.Set("motion","Reduced");
                player.Cabin.ResetPresentationView(); player.Dispatch("Home"); Refresh();
            }
            void Signal(string command)
            {
                Check(model.ApplyPresenterInput(command),"Accepted simulation input "+command);
                Refresh();
            }
            void StartEngine()
            {
                Check(model.Operate("Start"),"Stationary engine starts in Park");
                model.Advance(.61); model.Advance(1.2); Refresh();
            }
            void Arrow(VisualElement element,KeyCode key)
            {
                using var ev=KeyDownEvent.GetPooled(new Event{type=EventType.KeyDown,keyCode=key});
                ev.target=element; element.SendEvent(ev);
            }
            player.enabled=false;
            Reset();
            PathThrough("Open apps","Climate");
            var wheel=root.Q("Cabin setpoint wheel");
            wheel.Focus(); Arrow(wheel,KeyCode.RightArrow);
            yield return null; yield return null;
            Check(root.panel.focusController.focusedElement==root.Q("Cabin setpoint wheel"),"Cabin setpoint keeps its keyboard focus after a step");
            Arrow(root.Q("Cabin setpoint wheel"),KeyCode.RightArrow);
            Check(model.Get("cabin")=="23","Two consecutive arrow presses deliver two real setpoint steps");
            PathThrough("Air settings","Fan level 4","Start max defrost","Release max defrost");
            Check(model.Get("fan")=="4" && !model.Flag("defrost"),"Front MAX returns the driver's original fan selection");

            PathThrough("Open apps","Cabin lighting","Cabin music tab"); Refresh();
            float Meter(string zone)=>root.Q("Music response "+zone).style.width.value.value;
            Check(Meter("Dashboard")==0 && Meter("Doors")==0 && Meter("Footwells")==0 && model.AmbientOutputLevel>0,
                "An illuminated cabin with sync off has no music-reactive output");
            yield return new WaitForEndOfFrame(); Shot(1,"Cabin 01 steady lamps");
            Tap("Toggle music sync"); model.Set("motion","Standard"); model.Set("playing","true");
            model.SetMusicLevels(.95f,.2f,true,.5f); player.Cabin.Animate(.02f);
            Check(Meter("Footwells")>Meter("Doors") && Meter("Doors")>Meter("Dashboard") && Meter("Dashboard")>0,
                "The three displayed meters respond to distinct measured bass and body inputs");
            model.SetMusicLevels(0,0,false,.02f); player.Cabin.Animate(.02f);
            Check(Meter("Footwells")==0 && Meter("Dashboard")==0 && model.AmbientOutputLevel>0,
                "An inaudible stream clears the meters while preserving the saved cabin brightness");

            Reset();
            PathThrough("Open apps","Vehicle");
            Signal("Lamp tpms");
            Check(root.Q<Label>("Tyre pressure status").text.Contains("wheel unknown") &&
                root.Query<Label>().ToList().FindAll(l=>l.name?.StartsWith("Tyre reading ")==true && l.text=="—").Count==4,
                "A fault without a wheel measurement does not leave four healthy tyre readings");
            yield return new WaitForEndOfFrame(); Shot(1,"Vehicle 01 unlocalised tyre warning");
            Signal("Lamp tpms");
            Check(root.Q<Label>("Tyre reading Front left").text=="228 kPa","Clearing the TPMS fixture restores the normal wheel samples");
            Tap("Coolant"); Signal("Lamp hot");
            Check(root.Q<Label>("Vehicle reading status").text==model.TrackStopWarning &&
                root.Q<Label>("Vehicle measurement").text=="—" && root.Q<Button>("Pin to driver")==null &&
                root.Query<Label>().ToList().Exists(l=>l.text.Contains("allow the engine to cool")),
                "A telltale-only Stop prioritises the same driver instruction without manufacturing a coolant measurement");
            model.Advance(.1);Refresh();
            Check(model.Get("coolant")=="—","A normal thermal tick cannot overwrite the independent coolant alert");
            yield return new WaitForEndOfFrame(); Shot(1,"Vehicle 02 live coolant warning");
            Signal("Lamp hot");
            Check(root.Q<Label>("Vehicle reading status").text=="Available on instruments" && model.Get("coolant").EndsWith("°C"),
                "Clearing the fault restores the modelled coolant temperature and removes the old instruction");

            Reset();
            StartEngine();
            Signal("Load track setup"); Signal("Position at Quarry");
            PathThrough("Open apps","Track");
            Check(model.NearbyCircuit==CircuitDirectory.Quarry && model.SelectedCircuit==CircuitDirectory.Apex &&
                Find("Use nearby circuit")!=null && root.Q<Button>("Route to circuit")==null,"The physically detected course is offered without an invented inter-circuit road");
            model.Press("Route to circuit");
            Check(model.Scene=="track" && model.NearbyCircuit==CircuitDirectory.Quarry,"Direct route commands cannot bypass the unmapped road boundary");
            yield return new WaitForEndOfFrame(); Shot(1,"Track 01 select the detected circuit");
            Tap("Use nearby circuit");
            Check(model.AtSelectedCircuit && model.SelectedCircuit==CircuitDirectory.Quarry,"Select the local survey without moving the car");
            Signal("Lamp brake");
            Check(!model.CanStartTrackTimer && !root.Q<Button>("Arm timing").enabledInHierarchy &&
                root.Q<Label>("Track readiness").text.Contains("Brake system warning"),"A critical brake signal blocks the timing offer while Park and oil remain valid");
            Signal("Lamp brake");
            PathThrough("Manual start mode","Start manual timer");
            model.Advance(1); Signal("Lamp hot");
            Check(!model.TrackCountdownActive && model.Get("session")=="Idle" && model.TrackElapsedSeconds==0 &&
                model.TrackCountdownNotice.Contains("Coolant temperature high"),"A coolant stop cancels the count before GO");
            Signal("Lamp hot");
            Tap("Start manual timer"); model.Advance(3.8); Refresh();
            Signal("Lamp brake");
            Check(model.Scene=="results" && model.TimingStopReason=="Brake system warning" && model.TimedLaps.Count==0 &&
                root.Q<Label>("Track run time").text=="00:00.80","Critical interruption retains precisely eighty hundredths without manufacturing a lap");
            yield return new WaitForEndOfFrame(); Shot(1,"Track 02 retained interrupted session");

            Reset(); StartEngine();
            Signal("Rain · 12°C"); Signal("Drive");
            PathThrough("Open apps","Weather app");
            Check(root.Q<Label>("Weather driving outlook").text=="Along your drive" && root.Q("Weather surface report")==null &&
                root.Query<Label>().ToList().Exists(l=>l.text=="FOLLOWING HOUR"),"Road driving shows the local hourly forecast without an unrelated marshal bulletin");
            yield return new WaitForEndOfFrame(); Shot(1,"Weather 01 public road");
            Signal("Park"); Signal("Position at APEX"); Signal("Marshal surface report"); Signal("Drive");
            Check(root.Q<Label>("Weather driving outlook").text=="Circuit conditions" &&
                root.Q<Label>("Weather surface report").text.StartsWith("Wet on"),"An actual paddock fix brings back the separately reported track surface");
            yield return new WaitForEndOfFrame(); Shot(1,"Weather 02 circuit conditions");
            Signal("Park"); Signal("Reverse");
            Check(model.ParkingActive && model.ParkingCameraFresh,"Reverse has a fresh rear camera");
            if(root.Q<Label>("Parking camera caption").text!="Rear · projected path")Tap("Rear guidance lines");
            Tap("Rear guidance lines");
            Check(root.Q<Label>("Parking camera caption").text=="Rear camera","Turning off the projected path also clears its camera caption");
            Tap("Parking view Front"); Refresh();
            Check(root.Q<Label>("Parking camera caption").text=="Front camera" && !root.Q<Button>("Rear guidance lines").enabledInHierarchy,
                "A front camera never offers rear projection controls");
            Tap("Parking view Rear"); Tap("Rear guidance lines"); Signal("Camera signal");
            Check(!root.Q<Button>("Rear guidance lines").enabledInHierarchy && model.ParkingSensorsAvailable,
                "A failed camera removes projection without suppressing the surrounding sensors");
            Signal("Camera signal"); model.StepDrive(.05); Refresh();
            Check(model.ParkingCameraFresh && root.Q<Button>("Rear guidance lines").enabledInHierarchy &&
                root.Q<Label>("Parking camera caption").text=="Rear · projected path","Fresh rear video restores the selected projected path");
            yield return new WaitForEndOfFrame(); Shot(1,"Parking 01 restored rear feed");

            Reset();
            PathThrough("Settings","Wireless devices","Pair new device","Nothing found","Search again","R1 demo phone");
            string firstCode=model.PairingCode;
            PathThrough("Different code","Try again","R1 demo phone");
            Check(model.PairingCode!=firstCode && !model.Flag("paired"),"A new scan issues a fresh challenge and rejects the wrong code");
            Tap("Codes match");
            Check(model.Flag("phone"),"A matched code grants the parked demo handset connection");
            PathThrough("Settings","Vehicle & valet","Enable valet","Open apps","Phone");
            Check(model.Flag("valet") && !model.CanUseDirectory && Find("Valet settings")!=null,
                "Valet keeps a saved personal directory out of the phone page");
            PathThrough("Valet settings","End valet");
            yield return new WaitForEndOfFrame(); Shot(1,"Privacy 01 confirm owner return");
            Tap("Keep valet on");
            Check(model.Flag("valet") && !model.CanUseDirectory,"Cancelling valet return keeps the phone private");
            PathThrough("Settings","Vehicle & valet","End valet","Return to Robert");
            Check(!model.Flag("valet") && model.CanUseDirectory,"The simulator's explicit parked owner return restores the directory");
            PathThrough("Settings","Wireless devices","Manage phone","Forget phone","Keep phone");
            Check(model.Flag("paired"),"Cancelling forget preserves the existing pairing");
            if(model.Scene=="devices")Tap("Manage phone");
            PathThrough("Forget phone","Forget");
            Check(!model.Flag("paired") && !model.CanUseDirectory,"Confirming forget removes the handset and its directory");
            player.enabled=true;
            Debug.Log("APEX BOOTH VEHICLE JOURNEYS VERIFIED");
        }
    }
}
