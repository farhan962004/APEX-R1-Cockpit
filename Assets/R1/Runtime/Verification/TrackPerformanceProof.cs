using System;

namespace Apex.R1
{
    public static class TrackPerformanceProof
    {
        public static string Verify(CockpitDocument document)
        {
            const double tick = V8Longitudinal.StepSeconds;
            void Require(bool valid, string reason) { if (!valid) throw new InvalidOperationException(reason); }
            CockpitState AtCircuit()
            {
                var state = new CockpitState(document);
                state.Ready();
                state.Press("Demo"); state.Press("Track timing"); state.Press("Load track setup");
                Require(state.AtSelectedCircuit, "Operator fixture supplies the paddock position");
                return state;
            }
            void Step(CockpitState state)
            {
                state.StepDrive(tick);
                state.Advance(tick);
            }

            var manual = AtCircuit();
            manual.Press("Manual start mode");
            manual.Press("Start manual timer");
            Require(manual.ManualOutLap && manual.TrackStartCue == "TIMER STARTED", "Manual stopwatch starts on the touch");
            manual.Advance(2.25);
            Require(manual.TrackElapsedSeconds == 2.25 && manual.TrackStartCue == "" && !manual.TrackTopKph.HasValue &&
                manual.TimedLaps.Count == 0, "Waiting in the paddock counts as run time without producing speed or a lap");
            Require(manual.Operate("Drive"), "Manual timing permits a real departure from rest");
            manual.SetPedals(true, false);
            double motionOrigin = -1, sixty = -1, hundred = -1, peak = 0, sampleTime = 0;
            for (int i = 0; i < 1200 && manual.ExactSpeedKph < 108; i++)
            {
                double before = manual.ExactSpeedKph;
                Step(manual);
                double after = manual.ExactSpeedKph;
                if (motionOrigin < 0 && after > 0) motionOrigin = sampleTime;
                double Interpolate(double target) => sampleTime - motionOrigin + tick * (target - before) / (after - before);
                if (sixty < 0 && after >= 60 * 1.609344) sixty = Interpolate(60 * 1.609344);
                if (hundred < 0 && after >= 100) hundred = Interpolate(100);
                peak = Math.Max(peak, after);
                sampleTime += tick;
            }
            Require(sixty > 0 && hundred > sixty && manual.TrackZeroSixtySeconds.HasValue && manual.TrackZeroHundredSeconds.HasValue &&
                Math.Abs(manual.TrackZeroSixtySeconds.Value - sixty) < 1e-8 && Math.Abs(manual.TrackZeroHundredSeconds.Value - hundred) < 1e-8,
                "Both launch measurements agree with independent threshold interpolation on real, unrounded drivetrain samples");
            Require(!manual.ManualOutLap && manual.Flag("runningLap") && manual.TimedLaps.Count == 0 &&
                Math.Abs(manual.TrackElapsedSeconds - 2.25 - sampleTime) < .000001 && manual.TrackTopKph == peak,
                "Crossing the first line starts lap one without resetting the manual stopwatch, peak or sprint");
            string metricTop = manual.TrackTopText;
            manual.Set("distanceUnit", "Miles");
            Require(metricTop.EndsWith(" km/h") && manual.TrackTopText == Math.Round(peak / 1.609344) + " mph",
                "Top speed converts the same measured value when distance units change");
            manual.Press("Finish session"); manual.Press("Finish session");
            double total = manual.TrackElapsedSeconds;
            manual.Advance(1);
            Require(manual.Scene == "results" && manual.TrackElapsedSeconds == total && manual.TrackTopKph == peak &&
                manual.TrackZeroHundredSeconds.HasValue && manual.TimedLaps.Count == 0,
                "Finishing a short acceleration run retains its measurements without saving a partial lap");

            manual.SetPedals(false, true);
            for (int i = 0; i < 1500 && !manual.CanPark; i++) Step(manual);
            Require(manual.Operate("Park"), "A completed run can be parked for review");
            manual.Press("New session"); manual.Press("New session");
            manual.Press("Rolling start mode"); manual.Press("Arm timing"); manual.Advance(1);
            Require(manual.DistanceToTimingLine == CockpitState.StartLineMetres && manual.TrackElapsedSeconds == 0 &&
                !manual.TrackZeroHundredSeconds.HasValue && !manual.TrackTopKph.HasValue,
                "A confirmed new session clears old measurements and stages from the true parked start position");

            var routed = AtCircuit();
            routed.Press("Navigation"); routed.Press("Start route"); routed.Press("Open apps"); routed.Press("Track");
            routed.Press("Manual start mode"); routed.Press("Start manual timer");
            Require(routed.RouteToTimingConfirmation && routed.Flag("guide"), "A manual timer preserves road guidance until confirmation");
            routed.Press("End route");
            Require(routed.ManualOutLap && !routed.Flag("guide"), "Confirming the handoff starts the requested manual clock immediately");

            var rolling = AtCircuit();
            Require(rolling.Operate("Drive"), "Car can join a surveyed circuit before arming");
            rolling.SetPedals(true, false);
            for (int i = 0; i < 2400 && rolling.RunMetres < 130; i++) Step(rolling);
            Require(rolling.RunMetres > CockpitState.StartLineMetres && rolling.ExactSpeedKph > 30, "The car has passed the staging line at speed");
            rolling.Press("Arm timing");
            double next = CockpitState.StartLineMetres + rolling.SelectedCircuit.LengthMetres;
            Require(rolling.Get("session") == "Armed" && Math.Abs(rolling.DistanceToTimingLine + rolling.RunMetres - next) < 1e-6 &&
                rolling.TrackStartCue == "ROLLING START ARMED", "A moving arm targets the next surveyed line and preserves the vehicle position");
            for (int i = 0; i < 12000 && rolling.Get("session") == "Armed"; i++)
            {
                Require(rolling.TrackElapsedSeconds == 0 && !rolling.TrackTopKph.HasValue, "An armed rolling timer contains no approach telemetry");
                Step(rolling);
            }
            Require(rolling.RunMetres >= next && rolling.Get("session") == "Timing" && rolling.TimedLaps.Count == 0 &&
                rolling.TrackStartCue == "START LINE CROSSED" && rolling.TrackElapsedSeconds <= tick && rolling.TrackTopKph > 100 &&
                !rolling.TrackZeroSixtySeconds.HasValue && !rolling.TrackZeroHundredSeconds.HasValue,
                "Crossing at speed starts the clock at the line, including only the portion of the crossing frame after the gate");

            var movingManual = AtCircuit();
            movingManual.Press("Manual start mode"); movingManual.Operate("Drive"); movingManual.SetPedals(true, false);
            for (int i = 0; i < 600 && movingManual.ExactSpeedKph < 35; i++) Step(movingManual);
            movingManual.Press("Start manual timer");
            for (int i = 0; i < 1500 && movingManual.ExactSpeedKph < 110; i++) Step(movingManual);
            Require(movingManual.TrackTopKph > 100 && !movingManual.TrackZeroHundredSeconds.HasValue && !movingManual.TrackZeroSixtySeconds.HasValue,
                "A manual start above zero measures real speed but cannot become a standing launch");
            movingManual.Operate("GPS unavailable");
            Require(movingManual.Get("session") == "Finished" && movingManual.TimingStopReason == "GPS signal lost",
                "A lost circuit fix stops the active run");

            var fixture = AtCircuit();
            fixture.Press("Manual start mode"); fixture.Press("Start manual timer");
            Require(fixture.Operate("Timing pulse"), "Operator can supply a line crossing on the bench");
            fixture.Advance(24);
            Require(fixture.Operate("Timing pulse") && fixture.TimedLaps.Count == 1 &&
                !fixture.TrackZeroSixtySeconds.HasValue && !fixture.TrackZeroHundredSeconds.HasValue && !fixture.TrackTopKph.HasValue,
                "Bench pulses can demonstrate the lap timer, without invented performance or acceleration");
            fixture.SetPedals(true, false);
            for (int i = 0; i < 1200 && fixture.ExactSpeedKph < 105; i++) Step(fixture);
            Require(fixture.TrackTopKph > 100 && !fixture.TrackZeroSixtySeconds.HasValue && !fixture.TrackZeroHundredSeconds.HasValue,
                "A physical acceleration after a bench start does not retroactively qualify as a standing start");
            return "Track timing passed. Real standing launch: 0–60 mph " + CockpitState.TrackSprintText(sixty) +
                ", 0–100 km/h " + CockpitState.TrackSprintText(hundred) + ". Both start modes and stored measurements verified.";
        }
    }
}
