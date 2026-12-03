using System;
using System.Globalization;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        // Fictional R1 rehearsal calibration, in Celsius. A normal launch represents a warm restart.
        // Cold soak is explicit. Oil heats more slowly than coolant and retains heat after shutdown.
        const double WarmRestartOil = 92, WarmRestartCoolant = 88;
        const double MinimumPerformanceOil = 70, MaximumPerformanceOil = 125;
        double modelOil, modelCoolant;
        bool fixedOilSample, coolantTelltaleOnly;
        string lastOilReading;
        double lastOilCelsius;

        internal bool CanStageColdStart => VerifiedPark && !Flag("engine") && !Starting &&
            !HasStopWarning && !Flag("caution") && !Flag("oilUnknown") && !Flag("lampTest");

        double ReportedOil
        {
            get
            {
                string value = Get("oilTemp");
                if (value != lastOilReading)
                {
                    lastOilReading = value;
                    lastOilCelsius = value.EndsWith("°C", StringComparison.Ordinal) &&
                        double.TryParse(value.Substring(0, value.Length - 2), NumberStyles.Float, Invariant, out double celsius)
                        ? celsius : double.NaN;
                }
                return lastOilCelsius;
            }
        }
        internal bool OilWarming => Flag("core") && !Flag("oilUnknown") && !Flag("redFault") &&
            !Flag("caution") && ReportedOil < MinimumPerformanceOil;
        internal double WarmupFraction => Math.Clamp(ReportedOil / MinimumPerformanceOil, 0, 1);
        internal bool PerformanceThermallyReady => Flag("core") && !Flag("oilUnknown") &&
            !Flag("redFault") && !Flag("caution") &&
            ReportedOil >= MinimumPerformanceOil && ReportedOil < MaximumPerformanceOil;
        internal string ThermalStatus
        {
            get
            {
                if (Flag("redFault")) return "Oil pressure low";
                if (!Flag("core")) return "Instrument feed unavailable";
                if (Flag("oilUnknown") || double.IsNaN(ReportedOil)) return "Oil signal unavailable";
                if (Flag("caution") || ReportedOil >= MaximumPerformanceOil) return "Oil temperature high";
                return OilWarming ? "Oil warming" : "Oil ready";
            }
        }

        void ResetThermals()
        {
            modelOil = WarmRestartOil;
            modelCoolant = WarmRestartCoolant;
            fixedOilSample = false;
            coolantTelltaleOnly = false;
        }

        void SetCoolantTelltaleOnly(bool active)
        {
            coolantTelltaleOnly=active;
            PublishCoolant();
        }

        void PublishCoolant()
        {
            // The independent warning fixture carries no temperature reading.
            Set("coolant",coolantTelltaleOnly?"—":Math.Round(modelCoolant).ToString(Invariant)+"°C");
        }

        bool StageThermals(bool cold)
        {
            if (!CanStageColdStart) return false;
            double outside = HasWeatherObservation ? VehicleStation.Celsius : 18;
            modelOil = cold ? outside : WarmRestartOil;
            modelCoolant = cold ? outside : WarmRestartCoolant;
            fixedOilSample = false;
            PublishThermals();
            Refresh();
            return true;
        }

        void ObserveThermalFixture(string action)
        {
            switch (action)
            {
                case "Oil temp 132°C":
                case "Oil temp 125°C":
                case "Oil sensor lost":
                    fixedOilSample = true;
                    break;
                case "Restore oil signals":
                    modelOil = ReportedOil;
                    fixedOilSample = false;
                    break;
            }
        }

        void AdvanceThermals(double seconds)
        {
            if (seconds <= 0 || Flag("pause") || !Flag("core")) return;
            // First-order time constants in simulation seconds. The heavy oil mass warms after the coolant.
            // Warm-up is a measured state; the boot sequence and ignition flare have no effect on readiness.
            double load = Math.Clamp(EngineLoad, 0, 1);
            bool running = Flag("engine");
            double outside = HasWeatherObservation ? VehicleStation.Celsius : 18;
            double oilTarget = running ? WarmRestartOil + 22 * load : outside;
            double coolantTarget = running ? WarmRestartCoolant + 9 * load : outside;
            double oilTime = running ? 245 - 105 * load : 4200;
            double coolantTime = running ? 135 - 45 * load : 2700;
            modelOil += (oilTarget - modelOil) * (1 - Math.Exp(-seconds / oilTime));
            modelCoolant += (coolantTarget - modelCoolant) * (1 - Math.Exp(-seconds / coolantTime));
            PublishThermals();
        }

        void PublishThermals()
        {
            if (!fixedOilSample)
                Set("oilTemp", Math.Round(modelOil).ToString(Invariant) + "°C");
            PublishCoolant();
        }
    }
}
