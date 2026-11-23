using System;
using System.Collections.Generic;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        internal static readonly string[] AmbientPresets = { "Apex", "Glacier", "Ember", "Ultraviolet" };
        internal static readonly string[] LightingPreferences = {
            "ambientPreset", "ambientLevel", "ambientPower", "ambientDash", "ambientDoors", "ambientFeet", "ambientCourtesy"
        };
        static readonly string[] LightDefaults = { "Apex", "55", "true", "true", "true", "true", "true" };
        readonly Dictionary<string, string[]> lightingProfiles = new Dictionary<string, string[]>();
        string lightingProfile;

        internal bool CanTuneLighting => VerifiedPark && !Flag("valet");
        internal int AmbientLevel => int.TryParse(Get("ambientLevel"), out int level) ? Math.Clamp(level, 0, 100) : 55;
        internal bool CourtesyLit => Flag("ambientCourtesy") && Flag("door");
        internal string AmbientSummary => !Flag("ambientPower") || AmbientLevel == 0 ? "Ambience off" :
            !Flag("ambientDash") && !Flag("ambientDoors") && !Flag("ambientFeet") ? "All zones off" : Get("ambientPreset") + "  ·  " + AmbientLevel + "%";
        internal bool AmbientZoneLit(string zone) => Flag("ambientPower") && AmbientLevel > 0 && Flag(zone);

        void ResetCabinLighting()
        {
            lightingProfile = "Owner";
            lightingProfiles.Clear();
            ApplyLightProfile(LightDefaults);
            Flag("driverReading", false);
            Flag("passengerReading", false);
        }

        void ApplyLightProfile(string[] values)
        {
            for (int i = 0; i < LightingPreferences.Length; i++) Set(LightingPreferences[i], values[i]);
        }

        void SyncLightingProfile()
        {
            string active = Flag("valet") ? "Valet" : Flag("guest") ? "Guest" : "Owner";
            if (lightingProfile == null || lightingProfile == active) return;
            lightingProfiles[lightingProfile] = Array.ConvertAll(LightingPreferences, Get);
            ApplyLightProfile(lightingProfiles.TryGetValue(active, out var saved) ? saved : LightDefaults);
            lightingProfile = active;
            Flag("driverReading", false);
            Flag("passengerReading", false);
        }

        internal void SetAmbientBrightness(int level)
        {
            if (Scene != "cabinLighting" || !CanTuneLighting) return;
            level = Math.Clamp(level, 0, 100);
            Set("ambientLevel", level.ToString(Invariant));
            if (level > 0) Flag("ambientPower", true);
        }

        bool CabinLightCommand(string action)
        {
            if (action == "Cabin lighting")
            {
                Scene = "cabinLighting";
                return true;
            }
            if (Scene == "lighting" && action == "Toggle driver door")
            {
                if (VerifiedPark || Flag("door")) Flag("door", !Flag("door"));
                return true;
            }
            if (Scene != "cabinLighting") return false;
            switch (action)
            {
                case "Cabin ambience power":
                    Flag("ambientPower", !Flag("ambientPower"));
                    if (Flag("ambientPower") && AmbientLevel == 0) Set("ambientLevel", "35");
                    return true;
                case "Cabin light dimmer": case "Cabin light brighter":
                    int change = action == "Cabin light brighter" ? 10 : -10;
                    if (Flag("ambientPower")) Set("ambientLevel", Math.Clamp(AmbientLevel + change, 0, 100).ToString(Invariant));
                    return true;
                case "Driver reading lamp":
                    if (CanTuneLighting || Flag("driverReading")) Flag("driverReading", !Flag("driverReading"));
                    return true;
                case "Passenger reading lamp":
                    Flag("passengerReading", !Flag("passengerReading")); return true;
                case "Door courtesy lamps":
                    if (CanTuneLighting) Flag("ambientCourtesy", !Flag("ambientCourtesy"));
                    return true;
                case "Save cabin brightness": return true;
            }
            if (action.StartsWith("Ambient preset ", StringComparison.Ordinal))
            {
                string preset = action.Substring("Ambient preset ".Length);
                if (CanTuneLighting && Array.IndexOf(AmbientPresets, preset) >= 0)
                {
                    Set("ambientPreset", preset);
                    Flag("ambientPower", true);
                    if (AmbientLevel == 0) Set("ambientLevel", "35");
                }
                return true;
            }
            string zone = action switch { "Ambient dashboard" => "ambientDash", "Ambient doors" => "ambientDoors",
                "Ambient footwells" => "ambientFeet", _ => null };
            if (zone == null) return false;
            if (CanTuneLighting) Flag(zone, !Flag(zone));
            return true;
        }
    }
}
