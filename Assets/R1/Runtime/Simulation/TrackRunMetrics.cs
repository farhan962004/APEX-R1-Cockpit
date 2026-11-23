using System;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        const double SixtyMphInKph = 60 * 1.609344;
        const double StartCueSeconds = 1.4;
        bool launchEligible, launchInProgress;
        double launchSeconds, cueSeconds;
        string timingCue = "";

        internal bool ManualTimingStart { get; private set; }
        internal bool ManualOutLap => Get("session") == "Timing" && !Flag("runningLap");
        internal double TrackElapsedSeconds { get; private set; }
        internal double? TrackTopKph { get; private set; }
        internal double? TrackZeroHundredSeconds { get; private set; }
        internal double? TrackZeroSixtySeconds { get; private set; }
        internal string TrackStartCue => cueSeconds > 0 ? timingCue : "";
        internal float TrackCueStrength => (float)Math.Clamp(cueSeconds / StartCueSeconds, 0, 1);
        internal double DistanceToTimingLine => Math.Max(0, nextTimingMark - previousTimingMetres);
        internal string TrackLineDistance
        {
            get
            {
                double metres = DistanceToTimingLine;
                if (metres >= 100) return NavigationDistance(metres);
                bool miles = Get("distanceUnit") == "Miles";
                double distance = miles ? metres / .3048 : metres;
                return (distance > 0 && distance < 1 ? "<1" : distance.ToString("0", Invariant)) + (miles ? " ft" : " m");
            }
        }
        internal bool CanStartTrackTimer => AtSelectedCircuit && Flag("core") && Flag("engine") &&
            Flag("trackMode") && !Flag("redFault") && !Flag("pause") && Get("session") == "Idle" &&
            (VerifiedPark || LiveDrive && Get("gearLabel") == "DRIVE" && !Flag("guide"));

        internal string SurveyLength(CircuitDefinition circuit) => Get("distanceUnit") == "Miles" ?
            (circuit.LengthMetres / 1609.344).ToString("0.00", Invariant) + " mi" :
            (circuit.LengthMetres / 1000d).ToString("0.00", Invariant) + " km";
        internal string TrackTopText => TripSpeed(TrackTopKph);
        internal string TrackLaunchCaption => TrackZeroSixtySeconds.HasValue || TrackZeroHundredSeconds.HasValue ?
            "Measured from first vehicle motion" : Get("session") == "Finished" ? "No standing launch recorded" :
            !ManualTimingStart ? "Rolling session  ·  No standing launch" : !launchEligible ? "No standing start recorded" :
            launchInProgress ? "Measuring standing launch" : "Waiting for first vehicle motion";

        internal static string TrackSprintText(double? time) => time.HasValue ? time.Value.ToString("0.00", Invariant) + " s" : "—";

        void ClearTrackRun()
        {
            TrackElapsedSeconds = launchSeconds = cueSeconds = 0;
            TrackTopKph = TrackZeroHundredSeconds = TrackZeroSixtySeconds = null;
            launchEligible = launchInProgress = false;
            timingCue = "";
        }

        void ShowTrackCue(string caption)
        {
            timingCue = caption;
            cueSeconds = StartCueSeconds;
        }

        void StartManualClock()
        {
            Set("session", "Timing");
            Set("lap", "—");
            Flag("runningLap", false);
            lapSeconds = 0;
            // Require an actual stationary car and start at first observed motion, independent of the stopwatch.
            launchEligible = VerifiedPark || LiveDrive && ExactSpeedKph == 0;
            if (LiveDrive && ExactSpeedKph > 0) TrackTopKph = ExactSpeedKph;
            Scene = "trackLive";
            ShowTrackCue("TIMER STARTED");
        }

        void RecordTrackMotion(double dt, double previousKph, double currentKph)
        {
            if (!AtSelectedCircuit || !Flag("core") || !Flag("engine") || Flag("redFault")) return;
            bool timing = Get("session") == "Timing";
            bool crossedWhileArmed = Get("session") == "Armed" && RunMetres >= nextTimingMark;
            if (!timing && !crossedWhileArmed) return;
            if (currentKph > 0)
                TrackTopKph = Math.Max(TrackTopKph ?? 0, currentKph);
            if (!launchEligible || !timing) return;
            if (!launchInProgress)
            {
                if (previousKph > 0) { launchEligible = false; return; }
                if (currentKph <= 0) return;
                launchInProgress = true;
            }
            if (currentKph <= 0) { launchEligible = false; return; }
            if (currentKph > previousKph)
            {
                double Crossing(double target) => launchSeconds + dt * (target - previousKph) / (currentKph - previousKph);
                if (!TrackZeroSixtySeconds.HasValue && previousKph < SixtyMphInKph && currentKph >= SixtyMphInKph)
                    TrackZeroSixtySeconds = Crossing(SixtyMphInKph);
                if (!TrackZeroHundredSeconds.HasValue && previousKph < 100 && currentKph >= 100)
                    TrackZeroHundredSeconds = Crossing(100);
            }
            launchSeconds += dt;
            if (TrackZeroHundredSeconds.HasValue && TrackZeroSixtySeconds.HasValue) launchEligible = false;
        }
    }
}
