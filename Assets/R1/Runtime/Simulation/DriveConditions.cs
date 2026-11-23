using System;

namespace Apex.R1
{
    internal enum StationSky { Clear, Cloud, Rain }

    internal readonly struct WeatherHour
    {
        internal readonly StationSky Sky;
        internal readonly int Celsius, RainChance;
        internal WeatherHour(StationSky sky, int celsius, int rainChance)
        {
            Sky = sky;
            Celsius = celsius;
            RainChance = rainChance;
        }
    }

    internal sealed class StationReport
    {
        // Independent local fixtures model a station observation and a four-hour forecast issued together.
        static readonly WeatherHour[] WarmHours = {
            new WeatherHour(StationSky.Clear, 19, 5), new WeatherHour(StationSky.Clear, 20, 5),
            new WeatherHour(StationSky.Cloud, 19, 15), new WeatherHour(StationSky.Cloud, 18, 20)
        };
        static readonly WeatherHour[] WetHours = {
            new WeatherHour(StationSky.Rain, 12, 85), new WeatherHour(StationSky.Rain, 11, 70),
            new WeatherHour(StationSky.Cloud, 12, 35), new WeatherHour(StationSky.Cloud, 13, 20)
        };
        static readonly WeatherHour[] QuarryHours = {
            new WeatherHour(StationSky.Cloud, 15, 20), new WeatherHour(StationSky.Cloud, 14, 35),
            new WeatherHour(StationSky.Rain, 13, 65), new WeatherHour(StationSky.Rain, 12, 70)
        };

        internal bool Online;
        internal DateTime? ObservedUtc, ForecastUtc, SurfaceUtc;
        internal StationSky Sky;
        internal int Celsius, WindKmh, Humidity;
        internal string WindDirection;
        internal WeatherHour[] Hours => Sky == StationSky.Rain ? WetHours : Sky == StationSky.Cloud ? QuarryHours : WarmHours;
        internal bool Fresh => Online && CockpitState.FreshObservation(ObservedUtc);
        internal bool FreshSurface => CockpitState.FreshObservation(SurfaceUtc);
        internal string Condition => !Online ? "Station offline" : !Fresh ? "Observation expired" :
            Sky == StationSky.Rain ? "Rain" : Sky == StationSky.Cloud ? "Overcast" : "Clear skies";

        internal void Observe(StationSky sky)
        {
            Online = true;
            Sky = sky;
            ObservedUtc = ForecastUtc = DateTime.UtcNow;
            Celsius = sky == StationSky.Rain ? 12 : sky == StationSky.Cloud ? 15 : 18;
            WindKmh = sky == StationSky.Rain ? 22 : sky == StationSky.Cloud ? 14 : 8;
            Humidity = sky == StationSky.Rain ? 88 : sky == StationSky.Cloud ? 70 : 57;
            WindDirection = sky == StationSky.Rain ? "SW" : sky == StationSky.Cloud ? "NW" : "W";
        }

        internal DateTime ForecastHourUtc(int index)
        {
            DateTime issued = ForecastUtc.GetValueOrDefault();
            return new DateTime(issued.Year, issued.Month, issued.Day, issued.Hour, 0, 0, DateTimeKind.Utc).AddHours(index + 1);
        }
    }

    public sealed partial class CockpitState
    {
        static readonly TimeSpan StationLifetime = TimeSpan.FromMinutes(30);
        readonly StationReport apexStation = new StationReport(), quarryStation = new StationReport();

        // The paddock/road fixture supplies geography. Browsing a remote forecast never relocates the vehicle.
        internal CircuitDefinition WeatherRegion => positionCircuit ?? CircuitDirectory.Apex;
        internal StationReport WeatherAt(CircuitDefinition place) => place == CircuitDirectory.Quarry ? quarryStation : apexStation;
        StationReport VehicleStation => WeatherAt(WeatherRegion);

        internal bool WeatherFresh => VehicleStation.Fresh;
        internal bool HasWeatherObservation => VehicleStation.ObservedUtc.HasValue;
        internal bool WeatherOnline => VehicleStation.Online;
        internal bool Raining => VehicleStation.Sky == StationSky.Rain;
        internal bool SurfaceReportFresh => VehicleStation.FreshSurface;
        internal bool HasSurfaceReport => VehicleStation.SurfaceUtc.HasValue;
        internal bool ShowJourneyConditions => SurfaceReportFresh || WeatherFresh && Raining;
        internal string SkyText => VehicleStation.Condition;
        internal string AmbientText => WeatherFresh ? LastAmbientText : "—";
        internal string LastAmbientText => HasWeatherObservation ? FormatWeatherTemp(VehicleStation.Celsius) : "—";
        internal string WeatherTime => ObservationTime(VehicleStation.ObservedUtc);
        internal string SurfaceTime => ObservationTime(VehicleStation.SurfaceUtc);
        internal string SurfaceArea(CircuitDefinition place) => place == CircuitDirectory.Quarry ? "Quarry hairpin" : "Ridge Road";
        internal string FormatWeatherTemp(int celsius) => Get("tempUnit") == "°F"
            ? Math.Round(celsius * 9d / 5 + 32).ToString(Invariant) + "°F" : celsius.ToString(Invariant) + "°C";
        internal string FormatWind(StationReport report) => Get("distanceUnit") == "Miles"
            ? Math.Round(report.WindKmh / 1.609344).ToString(Invariant) + " mph " + report.WindDirection
            : report.WindKmh.ToString(Invariant) + " km/h " + report.WindDirection;

        internal static bool FreshObservation(DateTime? observation)
        {
            if (!observation.HasValue) return false;
            var age = DateTime.UtcNow - observation.Value;
            return age >= TimeSpan.Zero && age < StationLifetime;
        }

        internal string ObservationTime(DateTime? observation) => observation.HasValue
            ? observation.Value.ToLocalTime().ToString(Get("clockMode") == "12 hour" ? "h:mm tt" : "HH:mm", Invariant)
            : "—";

        void RecordWeatherSample(string sample)
        {
            var report = VehicleStation;
            if (sample == "Clear · 18°C") report.Observe(StationSky.Clear);
            else if (sample == "Rain · 12°C") report.Observe(StationSky.Rain);
            else report.Online = false;
        }

        void ResetConditions()
        {
            apexStation.SurfaceUtc = quarryStation.SurfaceUtc = null;
            apexStation.Observe(StationSky.Clear);
            quarryStation.Observe(StationSky.Cloud);
        }

        bool TryConditionsFixture(string action)
        {
            switch (action)
            {
                case "Age weather report":
                    if (!WeatherOnline || !HasWeatherObservation) return false;
                    VehicleStation.ObservedUtc = DateTime.UtcNow - StationLifetime - TimeSpan.FromMinutes(1);
                    return true;
                case "Station offline":
                    Set("weather", "Station offline");
                    return true;
                case "Marshal surface report":
                    VehicleStation.SurfaceUtc = SurfaceReportFresh ? (DateTime?)null : DateTime.UtcNow;
                    return true;
                default:
                    return false;
            }
        }
    }
}
