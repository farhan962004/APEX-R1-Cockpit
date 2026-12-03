using System;
using System.Globalization;

namespace Apex.R1
{
    public static class DriveDynamicsProof
    {
        public static string Verify(CockpitDocument document)
        {
            ThermalProof.Verify(document);
            PresenterRecoveryProof.Verify(document);
            VehicleWarningProof.Verify(document);
            void Check(bool accepted, string message)
            {
                if (!accepted) throw new InvalidOperationException(message);
            }
            CockpitState Start(bool track = false)
            {
                var state = new CockpitState(document);
                state.Ready();
                state.Press("Engine control");
                state.Advance(1);
                state.Set("trackMode", track ? "true" : "false");
                Check(state.Operate("Drive"), "Calibration run starts in Drive");
                return state;
            }
            (double seconds, double metres) SprintAndStop(bool track)
            {
                const double dt = V8Longitudinal.StepSeconds;
                var state = Start(track);
                state.SetPedals(true, false);
                int ticks = 0;
                while (state.ExactSpeedKph < 100 && ticks < 900)
                {
                    state.StepDrive(dt);
                    ticks++;
                }
                double seconds = ticks * dt;
                Check(seconds > 2.5 && seconds < 3.6 && state.ExactSpeedKph < 100.5 && state.Get("gear") != "1",
                    "The V8 reaches 100 through the automatic gearbox");
                Check(!state.Operate("Park"), "Park is unavailable at road speed");
                double before = state.RunMetres;
                state.SetPedals(true, true);
                state.StepDrive(dt);
                Check(state.AppliedThrottle == 0 && state.AppliedBrake > 0 && state.AppliedBrake < .1,
                    "The brake cuts drive torque immediately as brake pressure begins to build");
                for (int i = 0; i < 720 && !state.CanPark; i++) state.StepDrive(dt);
                double metres = state.RunMetres - before;
                Check(state.ExactSpeedKph == 0 && state.CanPark && metres > 29 && metres < 38,
                    "The car stops within the calibrated braking envelope");
                state.SetPedals(false, false);
                state.StepDrive(.3);
                Check(state.Operate("Park") && state.AppliedBrake == 0 && state.AppliedThrottle == 0,
                    "Released pedals stay neutral in Park");
                return (seconds, metres);
            }

            var tone = new V8Oscillator();
            var audio = new float[8192];
            tone.Set(900, 0, 0);
            tone.Fill(audio, 2, 48000);
            Check(Array.TrueForAll(audio, value => value == 0), "Muted drivetrain produces silence");
            tone.Set(6200, .9, .3f);
            tone.Fill(audio, 2, 48000);
            double energy = 0;
            for (int i = 0; i < audio.Length; i += 2)
            {
                Check(audio[i] == audio[i + 1] && Math.Abs(audio[i]) < .3, "Transmission sound is centred and stays within mixer headroom");
                energy += audio[i] * audio[i];
            }
            Check(energy > .5, "A loaded V8 produces an audible signal");

            var road = SprintAndStop(false);
            var track = SprintAndStop(true);
            Check(track.seconds < road.seconds, "Track throttle and gear change respond sooner than Road");

            // A driver approaching a corner must keep engine braking as the accelerator comes up.
            var transmission = new V8Longitudinal();
            transmission.ResumeSample(125, 3, 7100);
            for (int i = 0; i < 90; i++)
                transmission.Step(V8Longitudinal.StepSeconds, 0, 0, true, true, true);
            Check(transmission.Gear == 3 && transmission.SpeedKph < 125 && transmission.Rpm > 6000,
                "Track holds the selected ratio on lift-off before a corner");
            foreach (bool trackBraking in new[] { false, true })
            {
                transmission.ResumeSample(125, 3, 7100);
                int previousGear = transmission.Gear;
                for (int i = 0; i < 540; i++)
                {
                    transmission.Step(V8Longitudinal.StepSeconds, 0, .8, true, trackBraking, true);
                    Check(transmission.Gear <= previousGear && transmission.Rpm <= CockpitState.LimiterRpm,
                        "Braking can downshift without upshifting or exceeding the rev limit");
                    previousGear = transmission.Gear;
                }
                Check(transmission.Gear == 1 && transmission.SpeedKph == 0,
                    "Both automatic shift maps return to first when the driver brakes to a stop");
            }

            CockpitState Sequence(int fps)
            {
                var state = Start();
                void Run(double throttle, double brake, int seconds)
                {
                    state.SetPedalDemand(throttle, brake);
                    for (int frame = 0; frame < seconds * fps; frame++) state.StepDrive(1.0 / fps);
                }
                Run(1, 0, 3);
                double speed = state.ExactSpeedKph;
                Run(0, 0, 1);
                double coastLoss = speed - state.ExactSpeedKph;
                Check(coastLoss > .5 && coastLoss < 10, "Lift-off coasts with road load and engine braking");
                speed = state.ExactSpeedKph;
                Run(0, .35, 1);
                Check(state.ExactSpeedKph < speed - coastLoss && Math.Abs(state.AppliedBrake - .35) < .001,
                    "Feathering the pedal creates a partial stop pressure");
                Run(.4, 0, 1);
                Check(Math.Abs(state.AppliedThrottle - .4) < .001 && state.AppliedBrake == 0,
                    "Easing off the brake returns positive drive at the selected pedal depth");
                return state;
            }
            var fast = Sequence(120);
            var slow = Sequence(15);
            Check(Math.Abs(fast.RunMetres - slow.RunMetres) < .001 && Math.Abs(fast.ExactSpeedKph - slow.ExactSpeedKph) < .001 &&
                fast.Get("gear") == slow.Get("gear") && fast.Get("rpm") == slow.Get("rpm"),
                "Matching pedal inputs produce the same distance, speed and gear at 15 and 120 fps");

            var guided = Start();
            Check(guided.Operate("Park"), "Guidance rehearsal starts in Park");
            guided.Press("Navigation"); guided.Press("Start route"); guided.Operate("Drive");
            Check(guided.Operate("Approach") && guided.SpeedTarget.HasValue, "Guided approach owns the pedals");
            guided.Operate("GPS unavailable"); guided.StepDrive(.05);
            Check(!guided.SpeedTarget.HasValue && !guided.Flag("arrived"), "A lost fix disengages the guided approach");
            guided.Operate("Restore GPS"); guided.StepDrive(.25);
            Check(!guided.SpeedTarget.HasValue && guided.ExactSpeedKph == 0, "Restoring GPS waits for fresh driver input");

            return string.Format(CultureInfo.InvariantCulture,
                "R1 DRIVETRAIN VERIFIED | Road 0–100 km/h {0:F2} s, 100–0 {1:F1} m | Track {2:F2} s, {3:F1} m",
                road.seconds, road.metres, track.seconds, track.metres);
        }
    }
}
