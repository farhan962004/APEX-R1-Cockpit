using System;

namespace Apex.R1
{
    public static class TripReadingsProof
    {
        public static string Verify(CockpitDocument layout)
        {
            void Check(bool ok, string message)
            {
                if (!ok) throw new InvalidOperationException("Trip computer: " + message);
            }
            bool Near(double a, double b) => Math.Abs(a - b) < .0001;
            var fractional = new DriveReadings { MovingSeconds = 5.6, StoppedSeconds = 3.6, SampledDistance = 92 };
            var clock = fractional.DisplaySeconds;
            Check(clock.Moving == 6 && clock.Stopped == 3 && clock.Unavailable == 0 &&
                clock.Moving + clock.Stopped == DriveReadings.WholeSeconds(fractional.ElapsedSeconds) && Near(fractional.AverageKph ?? -1, 36),
                "5.6 seconds moving plus 3.6 stopped displays a total of 9 without rounding the average-speed denominator");
            fractional.UnknownSeconds = 2.87;
            clock = fractional.DisplaySeconds;
            Check(clock.Unavailable == 3 && clock.Moving + clock.Stopped + clock.Unavailable == DriveReadings.WholeSeconds(fractional.ElapsedSeconds) &&
                Near(fractional.AverageKph ?? -1, 36), "missing-data seconds share the same display clock and stay outside average speed");
            fractional.MovingSeconds = fractional.StoppedSeconds = .9999994; fractional.UnknownSeconds = 0;
            clock = fractional.DisplaySeconds;
            Check(clock.Moving + clock.Stopped + clock.Unavailable == DriveReadings.WholeSeconds(fractional.ElapsedSeconds),
                "near-integer samples cannot round both components above the displayed elapsed time");
            var model = new CockpitState(layout);
            model.Ready();
            model.Advance(30);
            Check(!model.PreviousTrip.HasValue && model.CurrentTrip.ElapsedSeconds == 0, "an unstarted car has no drive record");
            Check(model.Operate("Start"), "ignition is available from verified Park");
            model.Advance(.3);
            Check(model.CurrentTrip.ElapsedSeconds == 0, "cranking is excluded");
            model.Advance(.8);
            Check(Near(model.CurrentTrip.StoppedSeconds, .5), "time starts when ignition catches inside the update");
            model.Advance(4.5);
            model.Press("Settings"); model.Press("System information"); model.Press("Demo controls");
            model.Press("Road scenario"); model.Press("Drive · 60 km/h");
            model.Advance(12);
            var road = model.CurrentTrip;
            Check(Near(road.MovingSeconds, 12) && Near(road.StoppedSeconds, 5) && Near(road.Distance, 800) && Near(road.StagedDistance, 600) &&
                Near(road.SampledDistance, 200) && Near(road.AverageKph ?? -1, 720d / 17) && Near(road.PeakKph, 60),
                "12 seconds at 60 km/h after a 5-second stop gives 200 m and an elapsed-time average");
            model.Operate("GPS unavailable"); model.Advance(3);
            Check(Near(model.CurrentTrip.SampledDistance, 250) && Near(model.TripMetres, 850) && Near(model.CurrentTrip.MovingSeconds, 15),
                "vehicle telemetry survives a GPS outage");
            model.Operate("Restore GPS");
            model.Set("core", "false"); model.Advance(2); model.Set("core", "true");
            model.Set("speed", "NaN"); model.Advance(3);
            model.Set("speed", "Infinity"); model.Advance(2);
            model.Set("moving", "false");
            Check(!model.CanPark, "an invalid speed cannot authorize a shift into Park");
            model.Set("moving", "true");
            model.Advance(double.NaN); model.Advance(double.PositiveInfinity); model.Advance(-1);
            Check(Near(model.CurrentTrip.UnknownSeconds, 7) && Near(model.CurrentTrip.ElapsedSeconds, 27) &&
                Near(model.CurrentTrip.AverageKph ?? -1, 45), "invalid samples stay out of stopped time, distance, peak and average");
            model.Press("Settings"); model.Press("System information"); model.Press("Demo controls");
            model.Press("Road scenario"); model.Press("Park vehicle");
            Check(model.VerifiedPark && !model.PreviousTrip.HasValue, "selecting Park keeps the drive open");
            model.Advance(10);
            model.Press("Home"); model.Press("Engine control"); model.Press("Keep engine running");
            Check(model.Flag("engine") && !model.PreviousTrip.HasValue, "cancelling shutdown keeps recording");
            model.Press("Engine control"); model.Press("Stop engine");
            var saved = model.PreviousTrip.GetValueOrDefault();
            Check(!model.Flag("engine") && Near(saved.Distance, 850) && Near(saved.ElapsedSeconds, 37) &&
                Near(saved.MovingSeconds, 15) && Near(saved.StoppedSeconds, 15) && Near(saved.AverageKph ?? -1, 30) &&
                Near(saved.OdometerKm, 12480.85),
                "confirmed shutdown freezes the completed record");
            model.Advance(100);
            var reopened=new CockpitState(layout);
            Check(!reopened.ImportOwnerDrive("{\"version\":0}") && reopened.ImportOwnerDrive(model.ExportOwnerDrive()) &&
                Near(reopened.PreviousTrip.Value.Distance,saved.Distance) && Near(reopened.CurrentTrip.OdometerKm,saved.OdometerKm) &&
                reopened.PreviousTrip.Value.EndedUtc>0, "an owner shutdown record round-trips including odometer and park time");
            reopened.Set("valet","true");
            Check(!reopened.PreviousTrip.HasValue,"parked handover conceals a restored owner record");
            model.Set("distanceUnit", "Miles");
            Check(model.TripSpeed(saved.PeakKph) == "37 mph" && model.TripDistanceText(saved.Distance) == "0.5 mi" &&
                CockpitState.TripDuration(3661) == "1:01:01", "the same record can be reviewed in imperial units");
            model.Operate("Start"); model.Advance(.6);
            Check(model.CurrentTrip.Distance == 0 && !model.CurrentTrip.AverageKph.HasValue &&
                Near(model.PreviousTrip.Value.ElapsedSeconds, 37), "a second ignition starts fresh and keeps the last drive");
            model.Press("Navigation"); model.Press("Start route"); model.Operate("Drive");
            Check(model.Operate("Approach") && model.CurrentTrip.StagedDistance > 0 && model.CurrentTrip.SampledDistance == 0 &&
                !model.CurrentTrip.AverageKph.HasValue && !model.CurrentTrip.HasSpeed, "a staged route jump cannot generate speed readings");
            model.SetPedalDemand(double.NaN, double.PositiveInfinity);
            Check(!model.BrakeHeld && !model.ThrottleHeld, "malformed touch input releases both pedals");
            model.SetPedals(true, false);
            for (int i = 0; i < 15; i++) { model.StepDrive(.2); model.Advance(.2); }
            var rolling = model.CurrentTrip;
            Check(Near(rolling.ElapsedSeconds, 3) && Near(rolling.Distance, rolling.StagedDistance + rolling.SampledDistance) &&
                Near(rolling.SampledDistance, model.RunMetres) && rolling.HasSpeed && rolling.PeakKph >= 100,
                "fixed physics and coalesced UI clocks count real speed, distance and time exactly once");
            model.Set("pause","true"); model.StepDrive(1); model.Advance(1); model.Set("pause","false");
            Check(Near(model.CurrentTrip.ElapsedSeconds, rolling.ElapsedSeconds), "a paused simulation holds the trip at its last sample");
            model.SetPedals(false, true);
            for (int i = 0; i < 30; i++) { model.StepDrive(.2); model.Advance(.2); }
            Check(model.Operate("Park"), "real braking permits Park again");
            model.Set("guest", "true");
            Check(!model.PreviousTrip.HasValue, "guest mode hides owner history");
            model.Set("guest", "false");
            model.Press("Home"); model.Press("Engine control"); model.Press("Stop engine");
            Check(!model.Flag("engine") && Near(model.PreviousTrip.Value.Distance, 850),
                "a drive shared with a guest cannot replace the owner's last drive");
            Check(model.CurrentTrip.OdometerKm > model.PreviousTrip.Value.OdometerKm &&
                Near(model.PreviousTrip.Value.OdometerKm, saved.OdometerKm), "the previous drive retains its shutdown odometer");
            model.Reset();
            Check(model.CurrentTrip.Distance == 0 && !model.PreviousTrip.HasValue, "reset clears current and saved observations");
            return "R1 TRIP VERIFIED | 250 m measured + 600 m staged, 15 s moving / 15 s stopped / 7 s unavailable, 30 km/h average, 60 km/h peak";
        }
    }
}
