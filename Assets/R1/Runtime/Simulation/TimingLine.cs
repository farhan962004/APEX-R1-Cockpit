using System;
using System.Collections.Generic;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        public const double StartLineMetres = 25;
        // Retained for existing editor tools that target the original APEX course.
        public const double CircuitLengthMetres = 1800;
        double nextTimingMark, previousTimingMetres;
        readonly double[] sectorEnds = { double.NaN, double.NaN };
        readonly List<double[]> lapSectors = new List<double[]>();
        int bestLapIndex = -1;
        internal string TimingStopReason { get; private set; } = "";
        internal int RehearsalCrossings { get; private set; }
        internal bool RehearsalLap { get; private set; }
        internal IReadOnlyList<double> TimedLaps => completedLaps;
        internal bool TimingPulseAvailable => AtSelectedCircuit && Flag("trackMode") && Flag("core") && Flag("engine") &&
            !Flag("pause") && !Flag("redFault") && !TrackCountdownActive &&
            ((Get("session") == "Armed" || ManualOutLap) && (VerifiedPark || LiveDrive) || Flag("runningLap") && lapSeconds >= 1);
        internal double TimedCircuitFraction => 1 - Math.Clamp((nextTimingMark - RunMetres) / SelectedCircuit.LengthMetres, 0, 1);
        internal int CurrentSector => double.IsNaN(sectorEnds[0]) ? 0 : double.IsNaN(sectorEnds[1]) ? 1 : 2;
        internal string TimingReferenceText => completedLaps.Count == 0 ? "Set a reference lap" :
            completedLaps.Count == 1 ? "Reference lap set" : Get("delta") + " vs prior best";

        internal string SectorCaption(int sector)
        {
            if (RehearsalLap && Flag("runningLap")) return "S" + (sector + 1) + "  ·  rehearsal";
            bool hasReference = bestLapIndex >= 0 && !double.IsNaN(lapSectors[bestLapIndex][sector]);
            string source = Flag("runningLap") && sector < CurrentSector ? (hasReference ? "vs best" : "this lap") :
                completedLaps.Count > 0 ? "last lap" : "split";
            return "S" + (sector + 1) + "  ·  " + source;
        }

        internal string SectorResult(int sector)
        {
            if (RehearsalLap && Flag("runningLap")) return "—";
            if (Flag("runningLap") && sector < CurrentSector)
            {
                double seconds = sectorEnds[sector] - (sector == 0 ? 0 : sectorEnds[sector - 1]);
                if (bestLapIndex >= 0 && !double.IsNaN(lapSectors[bestLapIndex][sector]))
                    return SignedSeconds(seconds - lapSectors[bestLapIndex][sector]);
                return TimeText(seconds);
            }
            if (lapSectors.Count == 0) return "—";
            double last = lapSectors[lapSectors.Count - 1][sector];
            return double.IsNaN(last) ? "—" : TimeText(last);
        }

        internal string LapComparison(int index)
        {
            if (index == 0) return "Reference";
            double priorBest = completedLaps[0];
            for (int lap = 1; lap < index; lap++) priorBest = Math.Min(priorBest, completedLaps[lap]);
            return SignedSeconds(completedLaps[index] - priorBest);
        }

        static string SignedSeconds(double seconds) => (seconds < 0 ? "−" : "+") + Math.Abs(seconds).ToString("0.00", Invariant) + " s";

        void ClearTimingMeasurements()
        {
            completedLaps.Clear();
            lapSectors.Clear();
            bestLapIndex = -1;
            sectorEnds[0] = sectorEnds[1] = double.NaN;
            lapSeconds = 0;
            Set("lap", "—"); Set("last", "—"); Set("best", "—"); Set("delta", "—");
            Set("laps", "0"); Set("sessionReport", "No completed laps");
            TimingStopReason = "";
            RehearsalCrossings = 0;
            RehearsalLap = false;
            ClearTrackRun();
        }

        void ResetTimingLine()
        {
            previousTimingMetres = LiveDrive ? RunMetres : 0;
            double length = SelectedCircuit.LengthMetres;
            nextTimingMark = previousTimingMetres < StartLineMetres ? StartLineMetres :
                StartLineMetres + (Math.Floor((previousTimingMetres - StartLineMetres) / length) + 1) * length;
        }

        void RefreshTimingValidity()
        {
            string session = Get("session");
            if (TrackCountdownActive && session != "Armed") countdownRemaining = 0;
            if (session == "Armed" && TrackCountdownActive)
            {
                string reason = !PositionAvailable ? "GPS signal lost" : !Flag("core") ? "Vehicle signal lost" :
                    !AtSelectedCircuit ? "Outside circuit" : Flag("redFault") ? "Engine warning" :
                    !Flag("engine") ? "Engine stopped" : !PerformanceThermallyReady ? ThermalStatus :
                    !Flag("trackMode") ? "Track mode required" : Flag("pause") ? "Simulation paused" :
                    Flag("guide") ? "Road guidance active" :
                    !VerifiedPark && !(LiveDrive && Get("gearLabel") == "DRIVE") ? "Drive position changed" : null;
                if (reason != null)
                {
                    CancelTrackCountdown("Countdown cancelled · " + reason);
                    return;
                }
            }
            bool invalid = !AtSelectedCircuit || !Flag("core") || !Flag("engine") || Flag("redFault");
            bool coldArm = session == "Armed" && !PerformanceThermallyReady;
            if ((invalid || coldArm) && (session == "Armed" || session == "Timing"))
            {
                bool active = session == "Timing";
                TimingStopReason = !PositionAvailable ? "GPS signal lost" : !Flag("core") ? "Vehicle signal lost" :
                    Flag("redFault") ? "Engine warning" : !Flag("engine") ? "Engine stopped" :
                    !AtSelectedCircuit ? "Outside circuit" : ThermalStatus;
                Set("session", active ? "Finished" : "Idle");
                launchEligible = false;
                cueSeconds = 0;
                Flag("runningLap", false);
                Set("lap", "—");
            }
            if ((Scene == "trackLive" || Scene == "finish") && Get("session") == "Finished") Scene = "results";
            if (Scene == "trackArmed" && Get("session") == "Idle") Scene = "track";
        }

        bool TryCrossTimingLine(string action)
        {
            if (HandleCircuitCommand(action)) return true;
            if (TrackCountdownActive && (action == "Cancel track countdown" || action == "Disarm"))
            {
                CancelTrackCountdown("Countdown cancelled. Ready to stage again.");
                Refresh();
                return true;
            }
            if (Scene == "track" && (action == "Rolling start mode" || action == "Manual start mode"))
            {
                if (VerifiedPark && Get("session") == "Idle") ManualTimingStart = action == "Manual start mode";
                return true;
            }
            if (Scene == "track" && (action == "Arm timing" || action == "Start manual timer"))
            {
                if (!CanStartTrackTimer) return true;
                ManualTimingStart = action == "Start manual timer";
                ClearTimingMeasurements();
                ResetTimingLine();
                if (ManualTimingStart) PrepareManualClock();
                else
                {
                    Set("session", "Armed");
                    Flag("runningLap", false);
                    Scene = "trackArmed";
                    ShowTrackCue("ROLLING START ARMED");
                }
                Refresh();
                return true;
            }
            if (Scene == "newSession" && action == "New session" && VerifiedPark)
                ClearTimingMeasurements();
            if (action == "Apply Road" && Scene == "preset" && VerifiedPark &&
                (Get("session") == "Armed" || Get("session") == "Timing"))
            {
                Scene = Get("session") == "Armed" ? "trackArmed" : "finish";
                return true;
            }
            if ((Scene == "trackArmed" && action == "Cross start line") || (Scene == "trackLive" && action == "Cross lap line"))
            {
                EmitTimingPulse();
                return true;
            }
            return false;
        }

        bool EmitTimingPulse()
        {
            if (!TimingPulseAvailable) return false;
            RehearsalCrossings++;
            RehearsalLap = true;
            Set("session", "Timing");
            Flag("runningLap", true);
            lapSeconds = 0;
            Set("lap", TimeText(0));
            sectorEnds[0] = sectorEnds[1] = double.NaN;
            // Require a fresh pair of physical gate crossings before a measured lap can enter history.
            ResetTimingLine();
            if (Scene == "trackArmed") Scene = "trackLive";
            ShowTrackCue("REHEARSAL CROSSING");
            Refresh();
            return true;
        }

        void StartLapTimer(double atMetres)
        {
            RehearsalLap = false;
            sectorEnds[0] = sectorEnds[1] = double.NaN;
            Set("session", "Timing");
            Flag("runningLap", true);
            ShowTrackCue("START LINE CROSSED");
            lapSeconds = 0;
            Set("lap", TimeText(0));
            nextTimingMark = atMetres + SelectedCircuit.LengthMetres;
            if (Scene == "trackArmed") Scene = "trackLive";
        }

        void RecordTimedLap()
        {
            ShowTrackCue("LAP RECORDED");
            double priorBest = bestLapIndex == -1 ? double.NaN : completedLaps[bestLapIndex];
            completedLaps.Add(lapSeconds);
            lapSectors.Add(new[] { sectorEnds[0], sectorEnds[1] - sectorEnds[0], lapSeconds - sectorEnds[1] });
            if (bestLapIndex < 0 || lapSeconds < priorBest) bestLapIndex = completedLaps.Count - 1;
            Set("last", TimeText(lapSeconds));
            Set("best", TimeText(completedLaps[bestLapIndex]));
            Set("delta", double.IsNaN(priorBest) ? "—" : SignedSeconds(lapSeconds - priorBest));
            Set("laps", completedLaps.Count.ToString(Invariant));
            Set("sessionReport", completedLaps.Count + (completedLaps.Count == 1 ? " completed lap" : " completed laps"));
            lapSeconds = 0;
            sectorEnds[0] = sectorEnds[1] = double.NaN;
        }

        void AdvanceTimingLine(double seconds)
        {
            cueSeconds = Math.Max(0, cueSeconds - seconds);
            RefreshTimingValidity();
            if (TrackCountdownActive)
            {
                if (seconds < countdownRemaining - 1e-9)
                {
                    countdownRemaining -= seconds;
                    return;
                }
                seconds = Math.Max(0, seconds - countdownRemaining);
                countdownRemaining = 0;
                StartManualClock(true);
                cueSeconds = Math.Max(0, cueSeconds - seconds);
            }
            bool timing = Flag("runningLap"), armed = Get("session") == "Armed", outLap = ManualOutLap;
            if (!timing && !armed && !outLap) return;
            if (!armed) TrackElapsedSeconds += seconds;
            // Park can retain the preceding drive's physical distance until the next Drive selection.
            double currentMetres = LiveDrive ? RunMetres : previousTimingMetres;
            double travelled = currentMetres - previousTimingMetres;
            if (LiveDrive && travelled > 0)
            {
                double TimeTo(double gate) => seconds * Math.Clamp((gate - previousTimingMetres) / travelled, 0, 1);
                if (timing && !RehearsalLap)
                {
                    double lapStart = nextTimingMark - SelectedCircuit.LengthMetres;
                    for (int i = CurrentSector; i < 2; i++)
                    {
                        double fraction = i == 0 ? SelectedCircuit.SectorTwo : SelectedCircuit.SectorThree;
                        double gate = lapStart + SelectedCircuit.LengthMetres * fraction;
                        if (RunMetres < gate) break;
                        sectorEnds[i] = lapSeconds + TimeTo(gate);
                    }
                }
                if (RunMetres >= nextTimingMark)
                {
                    double before = TimeTo(nextTimingMark);
                    if (armed || outLap || RehearsalLap)
                    {
                        if (armed) TrackElapsedSeconds += seconds - before;
                        StartLapTimer(nextTimingMark);
                    }
                    else
                    {
                        lapSeconds += before;
                        RecordTimedLap();
                        nextTimingMark += SelectedCircuit.LengthMetres;
                    }
                    lapSeconds += seconds - before;
                    previousTimingMetres = currentMetres;
                    return;
                }
            }
            if (timing) lapSeconds += seconds;
            previousTimingMetres = currentMetres;
        }
    }
}
