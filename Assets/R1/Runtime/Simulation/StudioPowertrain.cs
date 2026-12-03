using System;
using System.Globalization;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        public const int RedlineRpm = 7500, LimiterRpm = 8000;
        readonly V8Longitudinal drivetrain = new V8Longitudinal();
        double throttleDemand, brakeDemand, pendingDriveSeconds;
        double roadSpeed => drivetrain.SpeedKph;

        public bool LiveDrive { get; private set; }
        public bool ThrottleHeld { get; private set; }
        public bool BrakeHeld { get; private set; }
        public double RunMetres { get; private set; }
        public double FuelPercent { get; private set; } = 65;
        internal bool CanTakeOverDrivingSample => !LiveDrive && !ParkingActive && InstrumentFeedAvailable && Flag("engine") &&
            !Flag("park") && !Flag("pause") && Get("gearLabel")=="DRIVE" && int.TryParse(Get("speed"),out int speed) && speed>0;

        bool TakeOverDrivingSample()
        {
            if (!CanTakeOverDrivingSample) return false;
            int speed=Number("speed"), gear=Math.Clamp(Number("gear"),1,8);
            double.TryParse(Get("rpm"),NumberStyles.Number,Invariant,out double rpm);
            BeginDrive(Get("transmission")=="Manual");
            drivetrain.ResumeSample(speed,gear,rpm);
            Set("speed",speed.ToString(Invariant));Set("gear",gear.ToString(Invariant));
            Set("rpm",drivetrain.Rpm.ToString("N0",Invariant));Flag("moving",true);
            Refresh();
            return true;
        }
        internal double AppliedThrottle => drivetrain.Throttle;
        internal double AppliedBrake => drivetrain.Brake;
        internal double ExactSpeedKph => drivetrain.SpeedKph;
        internal double EngineSpeedRpm => drivetrain.Rpm;
        internal double EngineLoad => drivetrain.EngineLoad;
        internal bool DriveSoundEnabled { get; private set; } = true;

        bool ManualDrive => LiveDrive && InstrumentFeedAvailable && Flag("engine") && !Flag("pause") && Get("transmission") == "Manual";
        internal bool CanShiftUp => ManualDrive && drivetrain.CanShiftUp;
        internal bool CanShiftDown => ManualDrive && drivetrain.CanShiftDown;
        internal string UpshiftHint => !ManualDrive ? "Manual Drive required" : drivetrain.Gear == 8 ? "Highest gear" :
            CanShiftUp ? "Select the next higher gear" : "Next gear unavailable at this speed";
        internal string DownshiftHint => !ManualDrive ? "Manual Drive required" : drivetrain.Gear == 1 ? "First gear" :
            CanShiftDown ? "Select the next lower gear" : "Lower gear unavailable at this speed";

        public void SetPedals(bool throttle, bool brake) => SetPedalDemand(throttle ? 1 : 0, brake ? 1 : 0);

        internal void SetPedalDemand(double throttle, double brake)
        {
            bool engaged = !Flag("pause") && (LiveDrive || ParkingActive);
            double Demand(double input) => engaged && !double.IsNaN(input) && !double.IsInfinity(input) ? Math.Clamp(input, 0, 1) : 0;
            throttleDemand = Demand(throttle);
            brakeDemand = Demand(brake);
            ThrottleHeld = throttleDemand > 0;
            BrakeHeld = brakeDemand > 0;
            if (ThrottleHeld || BrakeHeld)
            {
                SpeedTarget = null;
                approaching = false;
            }
        }

        void ExitDrive()
        {
            LiveDrive = false;
            SpeedTarget = null;
            approaching = false;
            pendingDriveSeconds = 0;
            SetPedals(false, false);
            drivetrain.Reset(false);
        }

        void BeginDrive(bool manual)
        {
            LiveDrive = true;
            RunMetres = pendingDriveSeconds = 0;
            SpeedTarget = null;
            approaching = false;
            drivetrain.Reset(true);
            SetPedals(false, false);
            if (double.TryParse(Get("fuel").TrimEnd('%'), out double percent)) FuelPercent = percent;
            Flag("engine", true); Flag("park", false); Flag("moving", false);
            Set("engineText", "Engine running"); Set("ignition", "Stop engine");
            Set("gearLabel", "DRIVE"); Set("gear", "1"); Set("rpm", "900"); Set("speed", "0");
            Set("transmission", manual ? "Manual" : "Automatic");
            Refresh();
        }

        bool DriveAction(string action)
        {
            if (action == "Start driving simulator")
            {
                if (VerifiedPark && !Starting && !HasStopWarning) BeginDrive(true);
                return true;
            }
            if (action == "Simulated engine sound")
            {
                DriveSoundEnabled = !DriveSoundEnabled;
                return true;
            }
            if (action == "Fuel sample")
            {
                double.TryParse(Get("fuel").TrimEnd('%'), out var current);
                FuelPercent = current > 80 ? 65 : current > 20 ? 12 : 100;
                PublishFuel();
                Refresh();
                return true;
            }
            if (!LiveDrive) return false;
            switch (action)
            {
                case "Shift up":
                    if (!CanShiftUp) return false;
                    drivetrain.ChangeGear(1, Flag("trackMode")); break;
                case "Shift down":
                    if (!CanShiftDown) return false;
                    drivetrain.ChangeGear(-1, Flag("trackMode")); break;
                case "Change gearbox":
                    Set("transmission", Get("transmission") == "Manual" ? "Automatic" : "Manual"); break;
                case "Stop driving simulator":
                    if (!CanPark) { SpeedTarget = 0; approaching = false; return true; }
                    ExitDrive(); Flag("park", true); Flag("moving", false);
                    Set("gear", "P"); Set("gearLabel", "PARK"); Set("rpm", "900"); Set("speed", "0");
                    break;
                default: return false;
            }
            if (LiveDrive) Set("gear", drivetrain.Gear.ToString(Invariant));
            Refresh();
            return true;
        }

        void PublishFuel()
        {
            Set("fuel", Math.Round(FuelPercent).ToString(CultureInfo.InvariantCulture) + "%");
            Flag("lowFuel", FuelPercent <= 15);
        }

        public void StepDrive(double seconds)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds) || Flag("pause")) return;
            if (ParkingActive)
            {
                if (!InstrumentFeedAvailable)
                {
                    cameraClock+=seconds;
                    cameraSampleValid=false;
                    return;
                }
                while (seconds > .1) { StepParking(.1f); seconds -= .1; }
                if (seconds > .000001) StepParking((float)seconds);
                return;
            }
            if (!LiveDrive) return;
            if (!InstrumentFeedAvailable || !Flag("engine") || Get("gearLabel") != "DRIVE") { ExitDrive(); return; }

            bool track = Flag("trackMode"), automatic = Get("transmission") == "Automatic";
            bool healthy = !HasStopWarning;
            if (!healthy || (approaching && (!PositionAvailable || !Flag("guide"))))
            {
                SpeedTarget = null;
                approaching = false;
            }
            pendingDriveSeconds += seconds;
            const double dt = V8Longitudinal.StepSeconds;
            while (pendingDriveSeconds + 1e-10 >= dt)
            {
                pendingDriveSeconds -= dt;
                double throttle = throttleDemand, brake = brakeDemand;
                if (SpeedTarget.HasValue && !BrakeHeld && !ThrottleHeld && healthy)
                {
                    double target = SpeedTarget.Value;
                    if (approaching)
                    {
                        double remaining = Math.Max(0, Destination.Metres - RouteMetres - 2);
                        target = remaining < 1.5 ? 0 : Math.Min(target, Math.Sqrt(2 * 2.2 * remaining) * 3.6);
                    }
                    drivetrain.HoldSpeed(target, track, out throttle, out brake);
                }
                double speedBeforeKph = drivetrain.SpeedKph;
                double metres = drivetrain.Step(dt, throttle, brake, automatic, track, healthy && FuelPercent > 0);
                RunMetres += metres;
                RecordTrackMotion(dt, speedBeforeKph, drivetrain.SpeedKph);
                SampleTripPhysics(dt, speedBeforeKph, drivetrain.SpeedKph, metres);
                RecordTravel(metres);
                double burnRate = .0005 + .055 * drivetrain.Throttle * drivetrain.Rpm / LimiterRpm;
                FuelPercent = Math.Max(0, FuelPercent - dt * burnRate);
            }
            PublishFuel();
            Set("speed", Math.Round(roadSpeed).ToString(Invariant));
            Set("rpm", (Math.Round(drivetrain.Rpm / 10) * 10).ToString("N0", Invariant));
            Set("gear", drivetrain.Gear.ToString(Invariant));
            Flag("moving", roadSpeed > 0);
        }
    }
}
