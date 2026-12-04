using System;
using System.Collections.Generic;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        internal static readonly string[] AmbientPresets = { "Apex", "Glacier", "Ember", "Ultraviolet" };
        internal static readonly string[] LightingPreferences = {
            "ambientPreset", "ambientLevel", "ambientPower", "ambientDash", "ambientDoors", "ambientFeet", "ambientCourtesy", "ambientMusic"
        };
        static readonly string[] LightDefaults = { "Apex", "55", "true", "true", "true", "true", "true", "false" };
        readonly Dictionary<string, string[]> lightingProfiles = new Dictionary<string, string[]>();
        string lightingProfile;

        internal bool CanTuneLighting => VerifiedPark && !Flag("valet");
        internal int AmbientLevel => int.TryParse(Get("ambientLevel"), out int level) ? Math.Clamp(level, 0, 100) : 55;
        internal bool CourtesyLit => Flag("ambientCourtesy") && Flag("door");
        internal string AmbientSummary => !Flag("ambientPower") || AmbientLevel == 0 ? "Ambience off" :
            !Flag("ambientDash") && !Flag("ambientDoors") && !Flag("ambientFeet") ? "All zones off" : Get("ambientPreset") + "  ·  " + AmbientLevel + "%";
        internal bool AmbientZoneLit(string zone) => Flag("ambientPower") && AmbientLevel > 0 && Flag(zone);
        internal int AmbientOutputLevel => AmbientZoneLit("ambientDash") || AmbientZoneLit("ambientDoors") || AmbientZoneLit("ambientFeet") ? AmbientLevel : 0;
        internal bool MusicSyncEnabled => Flag("ambientMusic");
        internal bool CanToggleMusicSync => CanTuneLighting;
        bool MediaVolumeUp
        {
            get {
                string level = Get("volume") ?? "";
                int length = level.EndsWith("%", StringComparison.Ordinal) ? level.Length - 1 : level.Length;
                return int.TryParse(level.AsSpan(0,length), out int percent) && percent > 0;
            }
        }
        internal bool MusicSyncActive => MusicSyncEnabled && CanTuneLighting && Get("motion") != "Reduced" &&
            !Flag("redFault") && !Flag("caution") && !Flag("callActive") && Flag("playing") && MediaVolumeUp &&
            Flag("ambientPower") && AmbientLevel > 0 && (Flag("ambientDash") || Flag("ambientDoors") || Flag("ambientFeet"));
        internal string MusicSyncStatus => !MusicSyncEnabled ? "Off" : !CanTuneLighting ? "Park to resume" :
            Get("motion") == "Reduced" ? "Steady · reduced motion" : Flag("redFault") || Flag("caution") ? "Steady · vehicle warning" :
            Flag("callActive") ? "Paused for call" : !Flag("ambientPower") || AmbientLevel == 0 ? "Ambience is off" :
            !Flag("ambientDash") && !Flag("ambientDoors") && !Flag("ambientFeet") ? "Choose a lit zone" :
            !Flag("playing") ? "Waiting for playback" : !MediaVolumeUp ? "Media is muted" : "Following music";
        float bassResponse, bodyResponse;
        bool followingSound;

        internal void SetMusicLevels(float bass, float body, bool audible, float dt)
        {
            followingSound = audible && MusicSyncActive;
            if (!followingSound) { bassResponse = bodyResponse = 0; return; }
            float attack = 1 - (float)Math.Exp(-13 * Math.Max(0,dt));
            float release = 1 - (float)Math.Exp(-5 * Math.Max(0,dt));
            bassResponse += (Math.Clamp(bass,0,1) - bassResponse) * (bass > bassResponse ? attack : release);
            bodyResponse += (Math.Clamp(body,0,1) - bodyResponse) * (body > bodyResponse ? attack : release);
        }

        internal float MusicZoneResponse(int channel)
        {
            if (!followingSound || !MusicSyncActive) return 0;
            return channel switch {
                0 => bodyResponse,
                1 => .55f * bodyResponse + .45f * bassResponse,
                2 => bassResponse,
                _ => 0
            };
        }

        internal float MusicZoneGain(int channel)
        {
            if (!followingSound || !MusicSyncActive) return 1;
            float response=MusicZoneResponse(channel);
            return channel switch {
                0 => .70f + .30f * response,
                1 => .64f + .36f * response,
                2 => .55f + .45f * response,
                _ => 1
            };
        }

        void ResetCabinLighting()
        {
            lightingProfile = "Owner";
            lightingProfiles.Clear();
            ApplyLightProfile(LightDefaults);
            followingSound = false;
            bassResponse = bodyResponse = 0;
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
        }

        bool CabinLightCommand(string action)
        {
            if (action == "Toggle music sync")
            {
                if (CanToggleMusicSync && (Scene == "cabinLighting" || IsMusicPage(Scene)))
                    Flag("ambientMusic", !MusicSyncEnabled);
                return true;
            }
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
