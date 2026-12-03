using System;

namespace Apex.R1
{
    // The fictional R1 runs on level ground. Speeds in this model are km/h; forces and distances are SI.
    internal sealed class V8Longitudinal
    {
        internal const double StepSeconds = 1.0 / 120;
        internal const int TopSpeedKph = 320;
        const double MassKg = 1560;
        const double DrivelineEfficiency = .90;
        const double RollingAcceleration = .014 * 9.81;
        const double DragForcePerSpeedSquared = .5 * 1.225 * .72;
        const double FullBrakeAcceleration = 12.15;
        const double TractionAcceleration = 10.85;
        static readonly double[] GearLimitKph = { 0, 64, 99, 141, 181, 222, 260, 300, TopSpeedKph };
        static readonly (int rpm, int nm)[] TorqueCurve = {
            (900, 280), (2000, 485), (3200, 685), (4400, 765),
            (5500, 755), (6500, 712), (7300, 630), (8000, 558)
        };

        internal double SpeedKph { get; private set; }
        internal double Rpm { get; private set; }
        internal double Throttle { get; private set; }
        internal double Brake { get; private set; }
        internal double EngineLoad { get; private set; }
        internal int Gear { get; private set; } = 1;
        double shiftRemaining, shiftDuration;
        internal bool CanShiftUp => Gear < GearLimitKph.Length - 1 && shiftRemaining <= 0 &&
            (Gear == 1 || WheelRpm(Gear + 1) >= 1400);
        internal bool CanShiftDown => Gear > 1 && shiftRemaining <= 0 && WheelRpm(Gear - 1) < CockpitState.LimiterRpm * .97;

        internal void Reset(bool running)
        {
            SpeedKph = Throttle = Brake = EngineLoad = shiftRemaining = shiftDuration = 0;
            Rpm = running ? 900 : 0;
            Gear = 1;
        }

        double WheelRpm(int gear) => CockpitState.LimiterRpm * SpeedKph / GearLimitKph[gear];

        internal void ResumeSample(double speed, int gear, double rpm)
        {
            Reset(true);
            SpeedKph=Math.Clamp(speed, 0, TopSpeedKph);
            Gear=Math.Clamp(gear, 1, GearLimitKph.Length-1);
            Rpm=Math.Clamp(rpm, 900, CockpitState.LimiterRpm);
        }

        static double TorqueAt(double rpm)
        {
            for (int i = 1; i < TorqueCurve.Length; i++)
            {
                if (rpm > TorqueCurve[i].rpm) continue;
                var low = TorqueCurve[i - 1];
                var high = TorqueCurve[i];
                double fraction = Math.Clamp((rpm - low.rpm) / (high.rpm - low.rpm), 0, 1);
                return low.nm + (high.nm - low.nm) * fraction;
            }
            return TorqueCurve[TorqueCurve.Length - 1].nm;
        }

        // The wheel leverage follows from road speed at the limiter in each ratio.
        double WheelLeverage => (CockpitState.LimiterRpm * Math.PI / 30) / (GearLimitKph[Gear] / 3.6);
        double DriveAcceleration => TorqueAt(Rpm) * WheelLeverage * DrivelineEfficiency / MassKg;
        double RoadLoad => RollingAcceleration + DragForcePerSpeedSquared * Math.Pow(SpeedKph / 3.6, 2) / MassKg;
        double EngineBraking => (14 + 35 * Rpm / CockpitState.LimiterRpm) * WheelLeverage / MassKg *
            Math.Clamp((WheelRpm(Gear) - 900) / 1100, 0, 1);

        internal void ChangeGear(int direction, bool track)
        {
            Gear += direction;
            shiftDuration = direction > 0 ? (track ? .105 : .16) : (track ? .135 : .19);
            shiftRemaining = SpeedKph > 1 ? shiftDuration : 0;
        }

        static double MoveTowards(double value, double target, double amount) =>
            value + Math.Clamp(target - value, -amount, amount);

        // The speed-hold and guided-approach controllers operate the same pedals as the driver.
        internal void HoldSpeed(double targetKph, bool track, out double throttle, out double brake)
        {
            double wanted = Math.Clamp((targetKph - SpeedKph) * 1.7 / 3.6, -3.8, 3.6);
            double overrun = EngineBraking;
            double wheelDemand = Math.Clamp((wanted + RoadLoad + overrun) / (DriveAcceleration + overrun), 0, 1);
            double linear = track ? .82 : .55;
            // Invert the pedal map to hold a true set speed through different gears.
            throttle = 2 * wheelDemand / (linear + Math.Sqrt(linear * linear + 4 * (1 - linear) * wheelDemand));
            brake = Math.Clamp((-wanted - RoadLoad - overrun) / FullBrakeAcceleration, 0, 1);
            if (targetKph <= 0)
            {
                throttle = 0;
                brake = Math.Max(brake, .16);
            }
        }

        internal double Step(double seconds, double throttleDemand, double brakeDemand, bool automatic, bool track, bool powered)
        {
            // Hydraulic pressure builds progressively. A brake demand immediately cuts positive engine torque.
            Brake = MoveTowards(Brake, brakeDemand, seconds * (brakeDemand > Brake ? 5.0 : 8.0));
            bool brakeOverride = brakeDemand > 0 || Brake > .001;
            Throttle = powered && !brakeOverride ? MoveTowards(Throttle, throttleDemand,
                seconds * (throttleDemand > Throttle ? (track ? 4.8 : 2.9) : 9)) : 0;
            double oldSpeed = SpeedKph / 3.6;
            double pedalMap = track ? .82 : .55;
            double demand = Throttle * (pedalMap + (1 - pedalMap) * Throttle);
            double clutch = shiftRemaining > 0 ? .18 + .82 * Math.Abs(1 - 2 * shiftRemaining / shiftDuration) : 1;
            EngineLoad = demand * clutch;
            double drive = Math.Min(TractionAcceleration, DriveAcceleration * EngineLoad);
            double acceleration = drive - RoadLoad - EngineBraking * (1 - demand) - FullBrakeAcceleration * Brake;
            double newSpeed = Math.Clamp(oldSpeed + acceleration * seconds, 0, GearLimitKph[Gear] / 3.6);
            SpeedKph = newSpeed * 3.6;

            // During launch the clutch slips to the available engine torque, then settles onto the road-speed ratio.
            double launchRpm = 900 + (track ? 2900 : 2350) * Throttle * Math.Clamp(1 - SpeedKph / 60, 0, 1);
            double crankTarget = Math.Max(launchRpm, WheelRpm(Gear));
            Rpm += (crankTarget - Rpm) * (1 - Math.Exp(-seconds * (shiftRemaining > 0 ? 15 : 26)));
            shiftRemaining = Math.Max(0, shiftRemaining - seconds);
            if (automatic && shiftRemaining <= 0)
            {
                double upAt = track ? 4350 + 3350 * Throttle : 2450 + 5070 * Throttle;
                double downAt = track ? 2650 + 2150 * Throttle : 1250 + 3350 * Throttle;
                // A lift before turn-in keeps Track in gear. Braking in either mode can request a downshift.
                bool allowUpshift = !brakeOverride && (!track || throttleDemand > .035);
                if (allowUpshift && Rpm >= upAt && CanShiftUp) ChangeGear(1, track);
                else if (Rpm < downAt && CanShiftDown && WheelRpm(Gear - 1) < upAt * .89) ChangeGear(-1, track);
            }

            // Trapezoidal travel avoids charging a whole simulation tick at its ending speed.
            double movingSeconds = newSpeed == 0 && acceleration < 0 ? Math.Min(seconds, oldSpeed / -acceleration) : seconds;
            return .5 * (oldSpeed + newSpeed) * movingSeconds;
        }
    }
}
