using System;

namespace Apex.R1
{
    internal static class PresenterRecoveryProof
    {
        static void Require(bool condition, string expectation)
        {
            if (!condition) throw new InvalidOperationException("Presenter recovery: " + expectation);
        }

        static void Press(CockpitState car, params string[] actions)
        {
            foreach (string action in actions) car.Press(action);
        }

        internal static void Verify(CockpitDocument document)
        {
            var car = new CockpitState(document);
            car.Ready();
            Press(car, "Settings", "System information", "Demo controls", "Signals & lamps", "Lamp test", "Simulate startup failure");
            Require(car.Scene == "startupFailed" && !car.InstrumentFeedAvailable, "the explicit loss fixture removes instrument data");
            Press(car, "Retry initialization", "Retry initialization");
            car.Advance(3);
            Require(car.Scene == "startupFailed" && car.InstrumentRetryRequested && !car.VerifiedPark &&
                !car.Flag("core") && car.Get("gear") == "—" && car.Get("speed") == "—" && car.Get("rpm") == "—",
                "repeated retries retain unavailable readings until the feed returns");
            Require(car.Operate("Restore parked data") && car.InstrumentFeedAvailable && car.Scene == "startupFailed",
                "the explicitly staged parked sample is available for the next check");
            string gear = car.Get("gear"), speed = car.Get("speed"), rpm = car.Get("rpm");
            car.Press("Retry initialization");
            Require(car.Scene == "home" && car.VerifiedPark && !car.InstrumentRetryRequested &&
                car.Get("gear") == gear && car.Get("speed") == speed && car.Get("rpm") == rpm && !car.Operate("Restore parked data"),
                "successful retry consumes the actual sample and cannot stage a second parked signal");

            Press(car, "Settings", "System information", "Demo controls", "Road scenario", "Drive · 60 km/h");
            Require(!car.LiveDrive && car.CanTakeOverDrivingSample && car.Get("speed") == "60" && car.Get("gear") == "4",
                "the road fixture is a 60 km/h fourth-gear snapshot");
            Require(car.Operate("Take control") && car.LiveDrive && car.ExactSpeedKph == 60 && car.Get("gear") == "4" &&
                car.Flag("guide") && !car.Operate("Park"), "handover preserves speed, gear and the route; Park stays locked");
            car.SetPedals(false, true);
            for (int ticks = 0; ticks < 1200 && !car.CanPark; ticks++) car.StepDrive(V8Longitudinal.StepSeconds);
            Require(car.CanPark && car.ExactSpeedKph == 0 && car.RunMetres > 0, "the held touchscreen brake stops a live car");
            car.SetPedals(false, false);
            Require(car.Operate("Park") && car.VerifiedPark && !car.LiveDrive && !car.BrakeHeld, "releasing the pedal and selecting Park completes handover");

            var profile = new CockpitState(document);
            profile.Ready();
            Press(profile, "Settings", "Display & units", "Route distance", "Brightness target", "Clock format");
            Press(profile, "Settings", "Sound", "Bass +", "Balance +", "Open driver profile", "Home start Journey");
            string brightness = profile.Get("bright"), clock = profile.Get("clockMode"), balance = profile.Get("balance");
            Require(profile.Get("distanceUnit") == "Miles" && brightness != "70%" && clock != "24 hour" &&
                balance != "Centre" && profile.Get("bass") == "1" && profile.HomeStartupPage == "Journey", "owner changes are exercised with normal controls");
            profile.Press("Use guest");
            Require(profile.Flag("guest") && profile.Get("distanceUnit") == "Kilometres" && profile.Get("bright") == "70%" &&
                profile.Get("bass") == "0" && profile.HomeStartupPage == "Overview", "Guest receives neutral display and sound settings");
            Press(profile, "Settings", "Display & units", "Brightness target", "Brightness target", "Settings", "Sound", "Bass −", "Balance −");
            Require(profile.Get("bass") == "-1" && profile.Get("balance") != balance && profile.Get("bright") != brightness,
                "Guest adjustments alter the active session");
            Press(profile, "Open driver profile", "Return to Robert");
            Require(!profile.Flag("guest") && profile.Get("distanceUnit") == "Miles" && profile.Get("bright") == brightness &&
                profile.Get("clockMode") == clock && profile.Get("balance") == balance && profile.Get("bass") == "1" &&
                profile.HomeStartupPage == "Journey", "returning to Robert reinstates the complete owner selection");
        }
    }
}
