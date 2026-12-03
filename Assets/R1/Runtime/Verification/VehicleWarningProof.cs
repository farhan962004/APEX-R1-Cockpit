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
            model.Set("oil","false");model.Set("redFault","false");model.Refresh();player.Cabin.Refresh();
            Check(Primary()?.text=="Oil temperature high" && Row("abs")!=null && Row("lowFuel")!=null,"pressure recovery promotes hot oil and retains the ABS and fuel rows");
            foreach(string signal in new[]{"airbag","tpms","mil","battery"})model.Set(signal,"true");
            model.Refresh();player.Cabin.Refresh();
            Tap("Next warnings");
            Check(Row("lowFuel")!=null && player.Cabin.Root.Q<Button>("Previous warnings").enabledSelf,"overflow pages keep every warning reachable");
            model.Present(CockpitState.PresentationStep.Reset);
            player.Cabin.Refresh();player.Instruments.Refresh();
        }
    }
}
