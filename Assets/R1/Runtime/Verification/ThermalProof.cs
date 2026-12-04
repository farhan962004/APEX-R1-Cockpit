using System;

namespace Apex.R1
{
    internal static class ThermalProof
    {
        internal static void Verify(CockpitDocument document)
        {
            void Check(bool value, string reason)
            {
                if (!value) throw new InvalidOperationException("R1 thermal rehearsal: " + reason);
            }
            int Celsius(CockpitState car, string field) => int.Parse(car.Get(field).Split('°')[0]);
            var car = new CockpitState(document);
            car.Ready();
            Check(car.Get("oilTemp") == "92°C" && car.PerformanceThermallyReady, "warm restart remains available");
            Check(car.Operate("Stage cold start") && car.OilWarming && !car.PerformanceThermallyReady,
                "cold soak sets a valid cold sample");
            int cold = Celsius(car, "oilTemp");
            Check(car.Operate("Start"), "the cold engine can start");
            car.Advance(.61);
            Check(car.Flag("engine") && car.OilWarming && !car.Operate("Stage warm restart"),
                "the ignition flare cannot set the oil ready or restage a running car");
            car.Advance(75);
            int oil = Celsius(car,"oilTemp");
            Check(oil > cold && Celsius(car,"coolant") > oil && car.OilWarming, "coolant warms before oil");
            car.Set("pause","true"); car.Advance(240); car.Set("pause","false");
            Check(Celsius(car,"oilTemp") == oil, "thermal time stops when the model is paused");
            Check(car.Operate("Drive"), "thermal warm-up permits normal driving");
            car.SetPedals(true,false);
            for (int i=0; i<240; i++) {car.StepDrive(.5);car.Advance(.5);}
            Check(car.PerformanceThermallyReady, "driving load warms the sampled oil into its working band");
            car.Operate("Oil temp 132°C");
            car.Advance(90);
            Check(car.Get("oilTemp") == "132°C" && !car.PerformanceThermallyReady, "hot fault retains its sample");
            car.Operate("Oil sensor lost"); car.Advance(30);
            Check(car.Get("oilTemp") == "—" && !car.PerformanceThermallyReady, "missing oil is never ready");
            car.Operate("Oil pressure low");
            Check(car.ThermalStatus == "Oil pressure low", "critical pressure takes precedence");
            car.Operate("Restore oil signals");
            Check(car.Get("oilTemp") == "118°C" && car.PerformanceThermallyReady, "restored readings re-enable eligibility");
        }
    }
}
