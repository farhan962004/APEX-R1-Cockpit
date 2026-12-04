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
            Require(manual.TrackCountdownDisplay == "3" && manual.TrackElapsedSeconds == 0 && !manual.TimingPulseAvailable,
                "A stationary touch stages a three-count with the clock and operator gate held");
            manual.Advance(1);
            Require(manual.TrackStartCue == "2" && manual.TrackElapsedSeconds == 0, "Second staging light");
            manual.Advance(1);
            Require(manual.TrackStartCue == "1" && manual.TrackElapsedSeconds == 0, "Last staging light");
            manual.Advance(1.25);
            Require(manual.ManualOutLap && manual.TrackStartCue == "GO" && manual.TrackElapsedSeconds == .25,
                "A frame spanning GO counts precisely its post-GO time");
            manual.Advance(2);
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
            routed.Press("Demo"); routed.Press("Track timing"); routed.Press("Position on public road"); routed.Press("Open current session");
            routed.Press("Navigation"); routed.Press("Start route");
            routed.Press("Demo"); routed.Press("Track timing"); routed.Press("Position at APEX"); routed.Press("Open current session");
            routed.Press("Manual start mode"); routed.Press("Start manual timer");
            Require(routed.RouteToTimingConfirmation && routed.Flag("guide"), "A manual timer preserves road guidance until confirmation");
            routed.Press("Keep route");
            Require(routed.Flag("guide") && !routed.TrackCountdownActive, "Keeping guidance leaves the stopwatch idle");
            routed.Press("Start manual timer"); routed.Press("End route");
            Require(routed.TrackCountdownDisplay == "3" && !routed.Flag("guide") && routed.TrackElapsedSeconds == 0,
                "Confirming the handoff stages the countdown only after ending guidance");
            routed.Advance(.75); routed.Press("Cancel track countdown"); routed.Advance(4);
            Require(routed.Scene == "track" && routed.Get("session") == "Idle" && routed.TrackStartCue == "" && routed.TrackElapsedSeconds == 0,
                "Touch cancellation cannot leave a hidden stopwatch running");
            routed.Press("Start manual timer"); routed.Operate("GPS unavailable"); routed.Advance(4);
            Require(routed.Get("session") == "Idle" && !routed.TrackCountdownActive && routed.TrackElapsedSeconds == 0 &&
                routed.TrackCountdownNotice.Contains("GPS"), "Lost start eligibility cancels and explains the countdown");
            routed.Operate("Restore GPS"); routed.Press("Start manual timer"); routed.Operate("Drive");
            routed.SetPedals(true, false);
            for (int i = 0; i < 35 && routed.TrackCountdownActive; i++) Step(routed);
            Require(routed.Get("session") == "Idle" && routed.TrackCountdownNotice.StartsWith("False start") &&
                routed.TrackElapsedSeconds == 0 && !routed.TrackTopKph.HasValue,
                "Movement before GO cancels a staged run and leaves all physical launch results empty");

            var cold = new CockpitState(document);
            cold.Ready(); cold.Operate("Stage cold start"); cold.Operate("Start"); cold.Advance(.61);
            cold.Press("Choose drive preset"); cold.Press("Apply Track"); cold.Press("Demo"); cold.Press("Track timing");
            cold.Press("Position at APEX"); cold.Press("Open current session"); cold.Press("Start manual timer");
            Require(cold.Scene == "track" && cold.AtSelectedCircuit && cold.Flag("trackMode") && cold.OilWarming &&
                !cold.CanStartTrackTimer && cold.Get("session") == "Idle", "Recognising a circuit does not bypass measured cold oil");
            cold.Advance(420); cold.Press("Start manual timer");
            Require(cold.PerformanceThermallyReady && cold.TrackCountdownDisplay == "3", "A warmed cold-soak fixture can stage normally");

            var interrupted = AtCircuit();
            interrupted.Press("Start manual timer"); interrupted.Operate("Oil sensor lost");
            Require(interrupted.Get("session") == "Idle" && !interrupted.TrackCountdownActive &&
                !interrupted.CanStartTrackTimer && interrupted.TrackCountdownNotice.Contains("Oil signal unavailable"),
                "A missing oil feed cancels and inhibits the standing count");
            interrupted.Press("Arm timing");
            Require(interrupted.Scene == "track" && interrupted.Get("session") == "Idle", "Unverified oil inhibits rolling timing in setup too");
            interrupted.Operate("Restore oil signals"); interrupted.Press("Arm timing"); interrupted.Operate("Oil temp 132°C");
            Require(interrupted.Get("session") == "Idle" && interrupted.TimingStopReason == "Oil temperature high",
                "An armed rolling clock disarms if performance eligibility changes before the line");
            interrupted.Operate("Restore oil signals"); interrupted.Press("Start manual timer"); interrupted.Advance(3);
            interrupted.Operate("Oil temp 132°C"); interrupted.Advance(1);
            Require(interrupted.ManualOutLap && interrupted.TrackElapsedSeconds == 1, "An active run retains elapsed time on amber oil");
            interrupted.Operate("Oil pressure low");
            Require(interrupted.Get("session") == "Finished" && interrupted.TrackElapsedSeconds == 1,
                "A critical engine warning ends timing and preserves recorded data");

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
            Require(movingManual.ManualOutLap && movingManual.TrackStartCue == "TIMER STARTED" && !movingManual.TrackCountdownActive,
                "An already moving car can start an immediate manual stopwatch without a launch cue");
            for (int i = 0; i < 1500 && movingManual.ExactSpeedKph < 110; i++) Step(movingManual);
            Require(movingManual.TrackTopKph > 100 && !movingManual.TrackZeroHundredSeconds.HasValue && !movingManual.TrackZeroSixtySeconds.HasValue,
                "A manual start above zero measures real speed but cannot become a standing launch");
            movingManual.Operate("GPS unavailable");
            Require(movingManual.Get("session") == "Finished" && movingManual.TimingStopReason == "GPS signal lost",
                "A lost circuit fix stops the active run");

            var fixture = AtCircuit();
            fixture.Press("Manual start mode"); fixture.Press("Start manual timer");
            Require(!fixture.Operate("Timing pulse"), "An injected crossing cannot bypass a standing count");
            fixture.Advance(3);
            Require(fixture.Operate("Timing pulse") && fixture.VerifiedPark, "A rehearsal crossing leaves the selector in Park");
            fixture.Advance(24);
            Require(fixture.Operate("Timing pulse") && fixture.TimedLaps.Count == 0 && fixture.Get("best") == "—" &&
                fixture.RehearsalCrossings == 2 && fixture.RehearsalLap && fixture.SectorResult(0) == "—" &&
                !fixture.TrackZeroSixtySeconds.HasValue && !fixture.TrackZeroHundredSeconds.HasValue && !fixture.TrackTopKph.HasValue,
                "Bench pulses demonstrate the clock without entering the measured lap sheet or acceleration results");
            fixture.Operate("Drive"); fixture.SetPedals(true, false);
            for (int i = 0; i < 1200 && fixture.ExactSpeedKph < 105; i++) Step(fixture);
            Require(fixture.TrackTopKph > 100 && fixture.TrackZeroSixtySeconds.HasValue && fixture.TrackZeroHundredSeconds.HasValue &&
                Math.Abs(fixture.TrackZeroSixtySeconds.Value - sixty) < 1e-8 && Math.Abs(fixture.TrackZeroHundredSeconds.Value - hundred) < 1e-8,
                "Injected gates neither fabricate nor suppress a later physical sprint from a confirmed standing start");
            Require(!fixture.RehearsalLap && fixture.TimedLaps.Count == 0 && fixture.RunMetres > CockpitState.StartLineMetres,
                "The first driven crossing after rehearsal starts a fresh measured lap");
            for (int i = 0; i < 12000 && fixture.TimedLaps.Count == 0; i++) Step(fixture);
            Require(fixture.TimedLaps.Count == 1 && fixture.Get("best") == fixture.Get("last") && fixture.SectorResult(2) != "—",
                "Two surveyed crossings produce a complete measured lap after bench rehearsal");
            string measuredBest = fixture.Get("best");
            fixture.Advance(2);
            Require(fixture.Operate("Timing pulse") && fixture.TimedLaps.Count == 1 && fixture.Get("best") == measuredBest,
                "A later operator crossing preserves the measured personal best");
            double capturedTime=fixture.TrackElapsedSeconds;
            fixture.ApplyPresenterInput("Lamp brake");
            Require(fixture.Get("session")=="Finished" && fixture.TimingStopReason=="Brake system warning" &&
                fixture.TrackElapsedSeconds==capturedTime && fixture.TimedLaps.Count==1 && fixture.Get("best")==measuredBest,
                "A critical brake signal closes the active clock and preserves the measured reference");
            var invalid=AtCircuit();
            invalid.Press("Arm timing");
            invalid.Set("speed","—"); invalid.Refresh(); invalid.Advance(1);
            Require(invalid.Get("session")=="Idle" && invalid.TimingStopReason=="Vehicle signal lost" && !invalid.TimingPulseAvailable,
                "An implausible speed sample disarms timing even if the core link still reports connected");
            return "Track timing passed. Real standing launch: 0–60 mph " + CockpitState.TrackSprintText(sixty) +
                ", 0–100 km/h " + CockpitState.TrackSprintText(hundred) + ". Both start modes and stored measurements verified.";
        }
    }
}
