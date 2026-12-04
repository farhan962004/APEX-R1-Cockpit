using System.Collections.Generic;

namespace Apex.R1
{
    internal enum WarningLevel { Stop, Caution, Reminder, Unavailable }

    internal readonly struct VehicleWarning
    {
        internal readonly string Key, Name, Symbol, Advice;
        internal readonly WarningLevel Level;
        internal VehicleWarning(string key, string name, string symbol, WarningLevel level, string advice)
        {
            Key=key; Name=name; Symbol=symbol; Level=level; Advice=advice;
        }
    }

    public sealed partial class CockpitState
    {
        // Priority order is stable as independent signals arrive or clear. Bulb proves and status indications use their own cluster path.
        static readonly VehicleWarning[] WarningOrder = {
            new("oil", "Low oil pressure", "a024", WarningLevel.Stop, "Stop safely. Once parked, switch off the engine."),
            new("brake", "Brake system warning", "a016", WarningLevel.Stop, "Stop safely and have the braking system checked."),
            new("hot", "Coolant temperature high", "a027", WarningLevel.Stop, "Stop safely and allow the engine to cool."),
            new("coreLost", "Vehicle data unavailable", null, WarningLevel.Unavailable, "Speed, gear and further warnings cannot be confirmed until the instrument feed returns."),
            new("caution", "Oil temperature high", "a029", WarningLevel.Caution, "Reduce engine load and monitor oil temperature."),
            new("oilUnknown", "Oil temperature unavailable", "a029", WarningLevel.Unavailable, "Temperature cannot be verified. The track timer is unavailable."),
            new("airbag", "Airbag system warning", "a020", WarningLevel.Caution, "Have the airbag system checked."),
            new("abs", "ABS warning", "a018", WarningLevel.Caution, "The anti-lock braking system reports a fault. Have the system checked."),
            new("battery", "Charging system warning", "a023", WarningLevel.Caution, "The charging system reports a fault. Have the vehicle checked."),
            new("mil", "Check engine", "a025", WarningLevel.Caution, "The engine management system reports a fault. Have the vehicle checked."),
            new("tpms", "Tyre pressure warning", "a022", WarningLevel.Caution, "Check tyre pressures when safely parked."),
            new("lowFuel", "Low fuel", "a028", WarningLevel.Caution, "Plan a fuel stop."),
            new("belt", "Fasten seat belt", "a015", WarningLevel.Reminder, "Fasten the seat belt before driving."),
            new("door", "Door open", "a026", WarningLevel.Reminder, "Close the door when safely stopped."),
            new("esc", "Stability control active", "a019", WarningLevel.Reminder, "The stability-control indicator is illuminated.")
        };

        bool WarningFeedAvailable => InstrumentFeedAvailable;

        bool ReportsWarning(string key) => key switch {
            // A missing sample cannot clear a stop already reported by the vehicle.
            "oil" => Flag("redFault") || Flag("oil"),
            "brake" or "hot" => Flag(key),
            "caution" => Flag("caution"),
            "coreLost" => !WarningFeedAvailable,
            "oilUnknown" => WarningFeedAvailable && Flag("oilUnknown") && !Flag("caution"),
            _ => WarningFeedAvailable && Flag(key)
        };

        internal VehicleWarning? ClusterInterruption
        {
            get
            {
                foreach(var warning in WarningOrder)
                    if((warning.Level is WarningLevel.Stop or WarningLevel.Unavailable || warning.Key=="caution") && ReportsWarning(warning.Key))
                        return warning;
                return null;
            }
        }

        internal int WarningDisplaySignature
        {
            get
            {
                int signature=(Flag("cautionSeen")?1<<24:0) | (Flag("oilUnknown")?1<<25:0);
                for (int i=0;i<WarningOrder.Length;i++)
                    if (ReportsWarning(WarningOrder[i].Key)) signature |= 1<<i;
                return signature;
            }
        }

        internal bool HasStopWarning => ClusterInterruption?.Level==WarningLevel.Stop;
        internal bool IsLastReportedStop(VehicleWarning warning) => warning.Level==WarningLevel.Stop && !WarningFeedAvailable;

        internal List<VehicleWarning> ActiveWarnings()
        {
            var warnings=new List<VehicleWarning>();
            foreach(var warning in WarningOrder) if(ReportsWarning(warning.Key)) warnings.Add(warning);
            return warnings;
        }

        internal string WarningName(VehicleWarning warning) =>
            warning.Key=="caution" && Flag("oilUnknown") ? "Last oil temperature high" : warning.Name;

        internal string WarningReading(VehicleWarning warning) => warning.Key switch {
            "caution" => Flag("oilUnknown") || !WarningFeedAvailable ? "No reading" : Get("oilTemp"),
            "lowFuel" => Get("fuel"),
            _ => ""
        };

        internal string WarningAdvice(VehicleWarning warning)
        {
            if(warning.Key=="caution" && (Flag("oilUnknown") || !WarningFeedAvailable)) return "The last reading was high. The temperature signal is unavailable. Reduce engine load.";
            if(warning.Key=="oil" && !WarningFeedAvailable) return "Low pressure was reported before the feed was lost. Stop safely. Once parked, switch off the engine.";
            if(IsLastReportedStop(warning)) return "Last reported before signal loss. "+warning.Advice;
            string reading=WarningReading(warning);
            if(warning.Key=="lowFuel" && reading.Length>0)return reading+" remaining. "+warning.Advice;
            if(warning.Key=="caution" && reading.Length>0)return reading+" oil temperature. "+warning.Advice;
            return warning.Advice;
        }
    }
}
