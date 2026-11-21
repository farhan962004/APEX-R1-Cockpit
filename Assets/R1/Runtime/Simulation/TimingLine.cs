using System;
using System.Linq;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        // Virtual transponder signal for the fictional closed course shown by the companion.
        public const double StartLineMetres = 25;
        public const double CircuitLengthMetres = 1800;
        double nextTimingMark, previousTimingMetres;
        internal System.Collections.Generic.IReadOnlyList<double> TimedLaps => completedLaps;
        internal bool TimingPulseAvailable => Flag("trackMode") && Flag("core") && Flag("engine") &&
            !Flag("pause") && !Flag("redFault") &&
            (Get("session") == "Armed" && (Flag("park") || LiveDrive) || Flag("runningLap") && lapSeconds >= 1);
        internal double TimedCircuitFraction => 1 - Math.Clamp((nextTimingMark - RunMetres) / CircuitLengthMetres, 0, 1);

        void ResetTimingLine()
        {
            previousTimingMetres = 0;
            nextTimingMark = StartLineMetres;
        }

        bool TryCrossTimingLine(string action)
        {
            if (Scene == "track" && action == "Arm timing")
            {
                if (Flag("redFault")) { Scene = "alerts"; return true; }
                ResetTimingLine();
                return false;
            }
            if (action == "Apply Road" && Scene == "preset" && Flag("park") && Flag("core") &&
                (Get("session") == "Armed" || Get("session") == "Timing"))
            {
                Scene = Get("session") == "Armed" ? "trackArmed" : "finish";
                return true;
            }
            if (Scene == "trackArmed" && action == "Cross start line" || Scene == "trackLive" && action == "Cross lap line")
            {
                EmitTimingPulse();
                return true;
            }
            return false;
        }

        bool EmitTimingPulse()
        {
            if (!TimingPulseAvailable) return false;
            if (Get("session") == "Armed")
            {
                if (!LiveDrive) BeginDrive(false);
                StartLapTimer(RunMetres);
            }
            else
            {
                // A manual pulse and the next automatic crossing represent the same transponder.
                RecordTimedLap();
                nextTimingMark = RunMetres + CircuitLengthMetres;
            }
            previousTimingMetres = RunMetres;
            Refresh();
            return true;
        }

        void StartLapTimer(double atMetres)
        {
            Set("session", "Timing"); Flag("runningLap", true);
            completedLaps.Clear();
            lapSeconds = 0;
            Set("lap", TimeText(0));
            nextTimingMark = atMetres + CircuitLengthMetres;
            if (Scene == "trackArmed") Scene = "trackLive";
        }

        void RecordTimedLap()
        {
            double previousBest = completedLaps.Count == 0 ? double.NaN : completedLaps.Min();
            completedLaps.Add(lapSeconds);
            double delta = lapSeconds - previousBest;
            Set("last", TimeText(lapSeconds));
            Set("best", TimeText(completedLaps.Min()));
            Set("delta", double.IsNaN(delta) ? "—" : (delta >= 0 ? "+" : "−") + Math.Abs(delta).ToString("0.00", Invariant) + " s");
            Set("laps", completedLaps.Count.ToString(Invariant));
            Set("sessionReport", completedLaps.Count + (completedLaps.Count == 1 ? " completed lap" : " completed laps"));
            lapSeconds = 0;
        }

        void AdvanceTimingLine(double seconds)
        {
            bool timing = Flag("runningLap"), armed = Get("session") == "Armed";
            if (!timing && !armed) return;
            if (armed && Flag("redFault"))
            {
                Set("session", "Idle");
                if (Scene == "trackArmed") Scene = "track";
                return;
            }
            double travelled = RunMetres - previousTimingMetres;
            if (LiveDrive && Flag("trackMode") && travelled > 0 && RunMetres >= nextTimingMark)
            {
                // Split the frame so both laps get the time on their side of the line.
                double before = seconds * Math.Clamp((nextTimingMark - previousTimingMetres) / travelled, 0, 1);
                if (armed) StartLapTimer(nextTimingMark);
                else
                {
                    lapSeconds += before;
                    RecordTimedLap();
                    nextTimingMark += CircuitLengthMetres;
                }
                lapSeconds += seconds - before;
            }
            else if (timing) lapSeconds += seconds;
            previousTimingMetres = RunMetres;
        }
    }
}
