using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayProof
    {
        IEnumerable ExerciseSeparatedInputs()
        {
            var root=document.rootVisualElement;
            var state=player.State;
            var shelf=root.Q("Desktop preview controls");
            foreach(var frame in SelectPreview(0))yield return frame;
            foreach(var frame in Use("Dock · Open climate"))yield return frame;
            Require(state.Scene=="climate","Open a real customer task before staging");
            foreach(var glass in new[]{player.Instruments.Root,player.Cabin.Root})
            foreach(var name in new[]{"Simulation strip","Sim","Open simulator","Opening timeline","Desktop preview controls"})
                Require(glass.Q(name)==null,"No "+name+" exists in customer glass");

            foreach(var tab in new[]{"Drive","Signals","Faults","Road","Track","Parking","Phone","Display"})
            {
                foreach(var frame in SetMonitorOptions(true,tab))yield return frame;
                Rect tools=shelf.worldBound;
                Require(shelf.Contains(root.Q("Simulator page "+tab)) &&
                    player.Instruments.Root.worldBound.yMax<=tools.yMin+1 && player.Cabin.Root.worldBound.yMax<=tools.yMin+1,
                    tab+" lies below both glass apertures");
                Require(state.Scene=="climate","Changing the simulator tab leaves Climate open");
            }
            IEnumerable Fixture(string tab,string command)
            {
                foreach(var step in SetMonitorOptions(true,tab))yield return step;
                var button=root.Q<Button>("Presenter "+command);
                var scroll=button?.GetFirstAncestorOfType<ScrollView>();
                if(scroll!=null)scroll.ScrollTo(button);
                yield return new WaitForEndOfFrame();
                ClickMonitor(button,command);yield return new WaitForEndOfFrame();yield return null;
            }
            foreach(var frame in Fixture("Signals","Left"))yield return frame;
            Require(state.Flag("left") && state.Scene=="climate","Left indicator reaches the cluster with Climate still open");
            foreach(var frame in Fixture("Signals","Off"))yield return frame;
            foreach(var frame in Fixture("Faults","Lamp abs"))yield return frame;
            Require(state.Flag("abs") && state.Scene=="climate","The ABS signal is independent of the companion");
            foreach(var frame in Fixture("Faults","Lamp abs"))yield return frame;
            foreach(var frame in Fixture("Faults","Oil pressure low"))yield return frame;
            Require(state.Flag("redFault") && state.Scene=="climate","Pressure fault interrupts the cluster and preserves Climate");
            foreach(var frame in Fixture("Faults","Restore oil signals"))yield return frame;
            foreach(var frame in Fixture("Faults","Lamp brake"))yield return frame;
            foreach(var frame in Fixture("Faults","Lamp hot"))yield return frame;
            foreach(var frame in Fixture("Faults","Core data lost"))yield return frame;
            var cluster=player.Instruments.Root;
            Require(!state.InstrumentFeedAvailable && cluster.Q<Label>("Cluster warning headline").text=="Brake system warning" &&
                cluster.Q<Label>("Cluster warning severity").text.Contains("LAST REPORTED") &&
                cluster.Q<Label>("Cluster road speed").text=="—" && cluster.Q<Label>("Cluster selected gear").text=="—" &&
                cluster.Q<Label>("Driver fuel reading").text=="—" && root.Q<Label>("Monitor speed").text=="— km/h" &&
                !DeskButton(DeskControl.Ignition).enabledSelf && !DeskButton(DeskControl.Drive).enabledSelf,
                "The parked feed interruption retains the known stop and blanks every unavailable reading on both driver and presenter");
            foreach(var frame in SetMonitorOptions(false))yield return frame;
            SaveMonitorFrame("Booth - last stop and lost feed.png");
            foreach(var frame in Fixture("Faults","Restore parked data"))yield return frame;
            Require(state.InstrumentFeedAvailable && state.VerifiedPark && cluster.Q<Label>("Cluster warning severity").text=="STOP SAFELY" &&
                root.Q<Label>("Monitor state").text=="Stop warning","Restored feed keeps the two live warnings and reapplies the desktop safety state");
            foreach(var frame in Fixture("Faults","Lamp brake"))yield return frame;
            Require(cluster.Q<Label>("Cluster warning headline").text=="Coolant temperature high","A recovering brake promotes the remaining coolant stop");
            foreach(var frame in Fixture("Faults","Lamp hot"))yield return frame;
            foreach(var frame in Fixture("Road","GPS unavailable"))yield return frame;
            Require(!state.PositionAvailable,"External GPS outage");
            foreach(var frame in Fixture("Road","Restore GPS"))yield return frame;
            foreach(var frame in Fixture("Road","Rain · 12°C"))yield return frame;
            Require(state.Raining && state.Scene=="climate","Local station updates without changing the active page");
            foreach(var frame in Fixture("Road","Clear · 18°C"))yield return frame;
            foreach(var frame in Fixture("Track","Position at Quarry"))yield return frame;
            Require(state.NearbyCircuit==CircuitDirectory.Quarry && state.Scene=="climate","Paddock staging leaves the user in Climate");
            foreach(var frame in Fixture("Track","Position on public road"))yield return frame;
            foreach(var frame in Fixture("Drive","Stage cold start"))yield return frame;
            foreach(var frame in Fixture("Drive","Stage warm restart"))yield return frame;
            foreach(var frame in Fixture("Drive","Neutral"))yield return frame;
            Require(state.StoppedInNeutral && state.Scene=="climate","Neutral leaves Climate in place");
            ClickMonitor(DeskButton(DeskControl.Park),"Park from Neutral");yield return new WaitForEndOfFrame();
            foreach(var frame in Fixture("Drive","Pause / resume"))yield return frame;
            Require(state.Flag("pause"),"External pause");
            foreach(var frame in Fixture("Drive","Pause / resume"))yield return frame;
            var resetButton=root.Q<Button>("Presenter reset");
            resetButton.GetFirstAncestorOfType<ScrollView>().ScrollTo(resetButton);yield return new WaitForEndOfFrame();
            ClickMonitor(resetButton,"request demo reset");yield return new WaitForEndOfFrame();
            ClickMonitor(root.Q<Button>("Cancel presenter reset"),"cancel demo reset");yield return new WaitForEndOfFrame();
            Require(state.Scene=="climate" && state.VerifiedPark && !state.Flag("pause"),"Cancellation preserves the user's place");
            foreach(var frame in SetMonitorOptions(true,"Signals"))yield return frame;
            yield return new WaitForEndOfFrame();
            var fullTarget=capture;
            var fitted=CockpitPlayer.FittedMonitorSize(CockpitPlayer.PreviewMode.SideBySide,1600,900,true);
            capture=new RenderTexture(fitted.x,fitted.y,24,RenderTextureFormat.ARGB32);
            capture.Create();document.panelSettings.targetTexture=capture;
            yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();
            CheckFittedGlass(CockpitPlayer.PreviewMode.SideBySide,fitted);
            var screen=ReadFrame();
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)),"Presenter controls.png"),screen.EncodeToPNG());
            Destroy(screen);
            var fittedTarget=capture;capture=fullTarget;document.panelSettings.targetTexture=capture;
            yield return new WaitForEndOfFrame();fittedTarget.Release();Destroy(fittedTarget);
            PressDeskKey(KeyCode.F7);yield return new WaitForEndOfFrame();
            Require(!Shown(root.Q("Monitor options")) && state.Scene=="climate","F7 folds the controls without navigating");
            ClickMonitor(DeskButton(DeskControl.Ignition),"Start from Climate");
            yield return new WaitForSecondsRealtime(.9f);
            foreach(var frame in Fixture("Drive","Neutral"))yield return frame;
            ClickMonitor(DeskButton(DeskControl.Reverse),"Reverse from Neutral");yield return new WaitForEndOfFrame();
            Require(state.ParkingActive && !Shown(player.Cabin.Root.Q("Sim Controls")),"Reverse uses the camera while the test inputs stay outside");
            foreach(var frame in Fixture("Parking","Park steering left"))yield return frame;
            Require(state.ParkingSteering<0,"Steering the external parking rig updates the camera");
            foreach(var frame in Fixture("Parking","Camera signal"))yield return frame;
            Require(!state.Flag("cameraOK"),"Camera fault can be exercised below the live parking view");
            foreach(var frame in Fixture("Parking","Camera signal"))yield return frame;
            ClickMonitor(DeskButton(DeskControl.Park),"Return from Reverse");yield return new WaitForEndOfFrame();
            Require(state.Scene=="climate" && state.VerifiedPark,"Leaving Reverse restores Climate");
            foreach(var frame in SetMonitorOptions(false))yield return frame;
            PressDeskKey(KeyCode.I);yield return new WaitForEndOfFrame();PressDeskKey(KeyCode.Y);yield return new WaitForEndOfFrame();
            Require(state.Scene=="climate" && !state.Flag("engine"),"External shutdown restores the existing app");
            foreach(var frame in ExerciseVisitorHandoff())yield return frame;
            state.Present(CockpitState.PresentationStep.Reset);
            player.Cabin.Refresh();player.Instruments.Refresh();
            Debug.Log("APEX SEPARATE PRESENTER INPUTS VERIFIED");
        }
    }
}
