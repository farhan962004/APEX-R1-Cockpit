using System;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        static readonly TimeSpan StationLifetime = TimeSpan.FromMinutes(30);
        DateTime? stationObservationUtc, surfaceObservationUtc;
        bool stationOnline, stationRain;
        int stationCelsius;

        internal bool WeatherFresh => stationOnline && IsFresh(stationObservationUtc);
        internal bool HasWeatherObservation => stationObservationUtc.HasValue;
        internal bool WeatherOnline => stationOnline;
        internal bool Raining => stationRain;
        internal bool SurfaceReportFresh => IsFresh(surfaceObservationUtc);
        internal bool HasSurfaceReport => surfaceObservationUtc.HasValue;
        internal bool ShowJourneyConditions => SurfaceReportFresh || WeatherFresh && Raining;
        internal string SkyText => !stationOnline ? "Station offline" : !WeatherFresh ? "Report out of date" :
            stationRain ? "Rain" : "Clear skies";
        internal string AmbientText => WeatherFresh ? LastAmbientText : "—";
        internal string LastAmbientText => !HasWeatherObservation ? "—" : Get("tempUnit") == "°F"
            ? Math.Round(stationCelsius * 9d / 5 + 32).ToString(Invariant) + "°F"
            : stationCelsius.ToString(Invariant) + "°C";
        internal string WeatherTime => ObservationTime(stationObservationUtc);
        internal string SurfaceTime => ObservationTime(surfaceObservationUtc);

        static bool IsFresh(DateTime? observation)
        {
            if (!observation.HasValue) return false;
            var age = DateTime.UtcNow - observation.Value;
            return age >= TimeSpan.Zero && age < StationLifetime;
        }

        string ObservationTime(DateTime? observation) => observation.HasValue
            ? observation.Value.ToLocalTime().ToString(Get("clockMode") == "12 hour" ? "h:mm tt" : "HH:mm", Invariant)
            : "—";

        // The recorded fixtures are independent of the simulated track marshal and of vehicle GPS.
        void RecordWeatherSample(string sample)
        {
            if (sample != "Clear · 18°C" && sample != "Rain · 12°C")
            {
                stationOnline = false;
                return;
            }
            stationOnline = true;
            stationRain = sample == "Rain · 12°C";
            stationCelsius = stationRain ? 12 : 18;
            stationObservationUtc = DateTime.UtcNow;
        }

        void ResetConditions()
        {
            stationObservationUtc = surfaceObservationUtc = null;
            RecordWeatherSample(Get("weather"));
        }

        bool TryConditionsFixture(string action)
        {
            switch (action)
            {
                case "Age weather report":
                    if (!stationOnline || !HasWeatherObservation) return false;
                    stationObservationUtc = DateTime.UtcNow - StationLifetime - TimeSpan.FromMinutes(1);
                    return true;
                case "Station offline":
                    Set("weather", "Station offline");
                    return true;
                case "Marshal surface report":
                    surfaceObservationUtc = SurfaceReportFresh ? (DateTime?)null : DateTime.UtcNow;
                    return true;
                default:
                    return false;
            }
        }
    }
}
