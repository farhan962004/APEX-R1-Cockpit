using System;
using System.Collections;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal static class VehicleWarningProof
    {
        internal static void StageLowFuel(CockpitState car)
        {
            foreach(string action in new[]{"Settings","System information","Demo controls","Vehicle inputs","Fuel sample","Open apps","Warnings"})
                car.Press(action);
        }

        internal static void Verify(CockpitDocument document)
        {
            void Require(bool condition,string expectation){if(!condition)throw new InvalidOperationException("Warning rehearsal: "+expectation);}
            var car=new CockpitState(document);
            car.Ready();
            car.Operate("Command test");
            Require(car.IsTelltaleLit("abs") && car.ActiveWarnings().Count==0,"lamp proofs are distinct from reported faults");
            car.Operate("Release lamps");
            StageLowFuel(car);
            Require(car.Scene=="alerts" && car.Get("fuel")=="12%" && car.ActiveWarnings()[0].Key=="lowFuel","the fuel sample creates a genuine low-fuel advisory");
            car.Operate("Oil temp 132°C");car.Operate("Oil pressure low");
            var warnings=car.ActiveWarnings();
            Require(warnings.Count==3 && warnings[0].Key=="oil" && warnings[1].Key=="caution" && warnings[2].Key=="lowFuel","pressure, temperature and fuel remain present in priority order");
            int previous=car.WarningDisplaySignature;
            // Inject raw independent controller readings. These have no UI command to force a redraw.
            car.Set("abs","true");car.Refresh();
            Require(previous!=car.WarningDisplaySignature && car.ActiveWarnings().Count==4,"a secondary-only input invalidates the open list");
            car.Set("redFault","false");car.Set("oil","false");car.Refresh();
            warnings=car.ActiveWarnings();
            Require(warnings.Count==3 && warnings[0].Key=="caution" && warnings[1].Key=="abs" && warnings[2].Key=="lowFuel" &&
                car.Get("alertTitle")=="Oil temperature high","clearing pressure promotes the real remaining caution");
            car.Operate("Restore oil signals");
            Require(car.ActiveWarnings().Count==2 && car.ActiveWarnings()[0].Key=="abs","restoring oil leaves independent ABS and fuel inputs");
            Require(car.ApplyPresenterInput("Lamp brake") && car.ApplyPresenterInput("Lamp hot"),"independent brake and coolant stop conditions can coincide");
            Require(car.HasStopWarning && !car.Operate("Start"),"a parked start respects all stop-priority warnings");
            Require(car.ApplyPresenterInput("Core data lost"),"operator interrupts the real signal");
            warnings=car.ActiveWarnings();
            Require(warnings.Count==3 && warnings[0].Key=="brake" && warnings[1].Key=="hot" && warnings[2].Key=="coreLost" &&
                car.IsLastReportedStop(warnings[0]) && car.WarningAdvice(warnings[1]).Contains("before signal loss") &&
                car.IsTelltaleLit("brake") && !car.IsTelltaleLit("abs"),"on feed loss the two last reported stops remain, independent routine readings are unavailable");
            Require(car.ApplyPresenterInput("Restore parked data") && !car.IsLastReportedStop(car.ClusterInterruption.Value) &&
                car.ClusterInterruption?.Key=="brake","restoring a valid feed does not clear its two fault signals");
            car.ApplyPresenterInput("Lamp brake"); Require(car.ClusterInterruption?.Key=="hot","recovery promotes the remaining stop");
            car.ApplyPresenterInput("Lamp hot"); Require(!car.HasStopWarning,"each stop must clear independently");
            car.Set("gear","?");car.Refresh();
            Require(!car.InstrumentFeedAvailable && !car.VerifiedPark && car.ClusterInterruption?.Key=="coreLost" &&
                car.PresenterBlock("Drive · 60 km/h").Length>0,"a malformed live packet behaves like a disconnected feed on every surface");
            car.ApplyPresenterInput("Restore parked data");
            Require(car.VerifiedPark && car.InstrumentFeedAvailable,"only a coherent parked packet restores the selector");
            car.Operate("Start");car.Advance(1);car.Operate("Drive");car.Set("speed","?");car.StepDrive(.25);
            Require(!car.LiveDrive && !car.InstrumentFeedAvailable && car.Get("speed")=="?",
                "a running simulator never overwrites an invalid speed sample with a fabricated recovery");
        }
    }

    public sealed partial class StudioPlaybackProof
    {
        IEnumerable LiveWarningList()
        {
            var model=player.State;
            model.Present(CockpitState.PresentationStep.Reset);
            VehicleWarningProof.StageLowFuel(model);
            model.Operate("Oil temp 132°C");
            model.Operate("Oil pressure low");
            player.Cabin.Refresh();
            Label Primary()=>player.Cabin.Root.Q<Label>("Primary warning");
            Label Row(string key)=>player.Cabin.Root.Q<Label>("Warning row "+key);
            Check(Primary()?.text=="Low oil pressure" && Row("caution")?.text=="Oil temperature high" && Row("lowFuel")?.text=="Low fuel" &&
                player.Cabin.Root.Q<Button>("Read warning details")==null,"Warnings shows all three independent conditions without linking to itself");
            // The rendered page is already open. No dispatch or RequestLayout is used for these signal-only changes.
            model.Set("abs","true"); model.Refresh(); player.Cabin.Refresh();
            Check(Primary()?.text=="Low oil pressure" && Row("abs")?.text=="ABS warning" && Row("lowFuel")!=null,"a new ABS signal refreshes the visible secondary list");
            foreach(var frame in ServiceFrame("36b Concurrent warnings"))yield return frame;
            Tap("Inspect warning abs");
            Check(Primary()?.text=="Low oil pressure" && player.Cabin.Root.Q<Label>("Primary warning advice").text.Contains("Stop safely") &&
                player.Cabin.Root.Q<Label>("Secondary warning advice")?.text.Contains("anti-lock braking")==true,
                "A parked driver can read ABS guidance with the primary stop instruction still in view");
            foreach(var frame in ServiceFrame("36c Secondary warning advice"))yield return frame;
            Tap("Cockpit back");
            Check(model.Scene=="alerts" && Row("abs")!=null,"Back from a secondary warning restores the live list");
            PathThrough("Inspect warning lowFuel","All active warnings","Inspect warning abs");
            model.Set("abs","false");model.Refresh();player.Cabin.Refresh();
            Check(player.Cabin.Root.Q("Secondary warning advice")==null && Row("lowFuel")!=null && Row("abs")==null,
                "When the inspected signal recovers, stale instructions disappear and other live faults remain");
            model.Set("abs","true");model.Refresh();player.Cabin.Refresh();
            Tap("Inspect warning caution");
            model.Set("oil","false");model.Set("redFault","false");model.Refresh();player.Cabin.Refresh();
            Check(Primary()?.text=="Oil temperature high" && player.Cabin.Root.Q("Secondary warning advice")==null &&
                Row("abs")!=null && Row("lowFuel")!=null,"pressure recovery promotes the selected caution to primary and retains the ABS and fuel rows");
            foreach(string signal in new[]{"airbag","tpms","mil","battery"})model.Set(signal,"true");
            model.Refresh();player.Cabin.Refresh();
            Tap("Next warnings");
            Check(Row("lowFuel")!=null && player.Cabin.Root.Q<Button>("Previous warnings").enabledSelf,"overflow pages keep every warning reachable");
            void SetParkedSample(bool parked)
            {
                model.Set("gear",parked?"P":"D");model.Set("gearLabel",parked?"PARK":"DRIVE");
                model.Set("park",parked?"true":"false");model.Set("moving",parked?"false":"true");model.Set("speed",parked?"0":"32");
                model.Refresh();player.Cabin.Refresh();
            }
            Tap("Inspect warning lowFuel");
            SetParkedSample(false);
            Check(model.Scene=="alerts" && Primary()?.text=="Oil temperature high" && player.Cabin.Root.Q("Secondary warning advice")==null &&
                player.Cabin.Root.Q<Button>("Warning lamp guide")?.enabledSelf==false &&
                player.Cabin.Root.Q<Button>("Inspect warning lowFuel")==null && Find("Acknowledge caution")!=null,
                "Drive dismisses secondary browsing, retains the caution action and suppresses the indicator reference");
            model.Press("Warning lamp guide");
            Check(model.Scene=="alerts","A direct event cannot enter the reference in Drive");
            SetParkedSample(true);
            Tap("Warning lamp guide");
            Check(model.Scene=="lamps","Selecting Park makes the indicator reference available");
            SetParkedSample(false);
            Check(model.Scene=="alerts" && Primary()!=null,"Leaving Park from the indicator reference restores live warnings");
            model.Present(CockpitState.PresentationStep.Reset);
            player.Cabin.Refresh();player.Instruments.Refresh();
        }
    }
}
