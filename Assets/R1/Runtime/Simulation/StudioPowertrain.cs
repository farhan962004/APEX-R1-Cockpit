using System;
using System.Globalization;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        // Design-fixture calibration for the fictional V8. A real vehicle adapter owns its own limits.
        public const int RedlineRpm=7500, LimiterRpm=8000;
        static readonly double[] GearLimitKph={0,64,99,141,181,222,260,300,320};
        public bool LiveDrive {get;private set;}
        public bool ThrottleHeld {get;private set;}
        public bool BrakeHeld {get;private set;}
        public double FuelPercent {get;private set;}=65;
        public double RunMetres {get;private set;}
        double roadSpeed,engineRpm,shiftHold;
        int ratio=1;
        bool ManualDrive => LiveDrive && Flag("core") && Flag("engine") && !Flag("pause") && Get("transmission")=="Manual";
        internal bool CanShiftUp => ManualDrive && ratio < GearLimitKph.Length - 1;
        internal bool CanShiftDown => ManualDrive && ratio > 1 && roadSpeed < GearLimitKph[ratio-1] * .97;
        internal string DownshiftHint => !ManualDrive ? "Manual Drive required" : ratio == 1 ? "First gear" :
            CanShiftDown ? "Select the next lower gear" : "Reduce speed before downshifting";
        public void SetPedals(bool throttle,bool brake){if(throttle||brake){SpeedTarget=null;approaching=false;}ThrottleHeld=(LiveDrive||ParkingActive)&&throttle;BrakeHeld=(LiveDrive||ParkingActive)&&brake;}
        void ExitDrive(){SpeedTarget=null;approaching=false;LiveDrive=false;ThrottleHeld=BrakeHeld=false;roadSpeed=engineRpm=shiftHold=0;ratio=1;}
        void BeginDrive(bool manual)
        {
            SpeedTarget=null; approaching=false;
            LiveDrive=true;RunMetres=0;roadSpeed=0;engineRpm=900;ratio=1;shiftHold=0;SetPedals(false,false);
            if(double.TryParse(Get("fuel").TrimEnd('%'),out double percent))FuelPercent=percent;
            Flag("engine",true);Flag("park",false);Flag("moving",false);Set("engineText","Engine running");Set("ignition","Stop engine");
            Set("gearLabel","DRIVE");Set("gear","1");Set("rpm","900");Set("speed","0");Set("transmission",manual?"Manual":"Automatic");Refresh();
        }
        bool DriveAction(string action)
        {
            if(action=="Start driving simulator")
            {
                if(!Flag("core")||Flag("moving")||Flag("redFault")||!Flag("park"))return true;
                BeginDrive(true);return true;
            }
            if(action=="Fuel sample"){
                double.TryParse(Get("fuel").TrimEnd('%'),out var current);
                FuelPercent=current>80?65:current>20?12:100;Set("fuel",Math.Round(FuelPercent)+"%");Flag("lowFuel",FuelPercent<=15);Refresh();return true;
            }
            if(!LiveDrive)return false;
            switch(action)
            {
                case "Shift up":
                    if (!CanShiftUp) return false;
                    ratio++; shiftHold=.18; break;
                case "Shift down":
                    if (!CanShiftDown) return false;
                    ratio--; shiftHold=.15; break;
                case "Change gearbox": Set("transmission",Get("transmission")=="Manual"?"Automatic":"Manual");break;
                case "Stop driving simulator":
                    if (!CanPark) { SpeedTarget=0; approaching=false; return true; }
                    ExitDrive();Flag("park",true);Flag("moving",false);Set("gear","P");Set("gearLabel","PARK");Set("rpm","900");Set("speed","0");break;
                default:return false;
            }
            if(LiveDrive)Set("gear",ratio.ToString());Refresh();return true;
        }
        public void StepDrive(double seconds)
        {
            if (seconds <= 0) return;
            if (ParkingActive)
            {
                StepParking((float)Math.Min(seconds,.1));
                return;
            }
            if(!LiveDrive)return;
            if(!Flag("core")||!Flag("engine")||Get("gearLabel")!="DRIVE"){ExitDrive();return;}
            if(Flag("pause"))return;
            double dt=Math.Min(seconds,.1);shiftHold=Math.Max(0,shiftHold-dt);
            double requested = ThrottleHeld ? 1 : 0;
            double braking = BrakeHeld ? 1 : 0;
            if (SpeedTarget.HasValue && !BrakeHeld && !ThrottleHeld && !Flag("redFault"))
            {
                double target = SpeedTarget.Value;
                if (approaching)
                {
                    double remaining = Math.Max(0, Destination.Metres - RouteMetres - 1);
                    target = Math.Min(target, Math.Sqrt(2 * 2.2 * remaining) * 3.6);
                    if (remaining < 1.5) target = 0;
                }
                double delta = target-roadSpeed;
                requested = Math.Clamp((delta * 1.7 + 1.5 + roadSpeed * roadSpeed * .00007) / (32 / Math.Sqrt(ratio)), 0, 1);
                braking = Math.Clamp(-delta / 12, 0, .75);
                if (target <= 0) { requested = 0; braking = Math.Max(braking, .12); }
            }
            double throttle = braking == 0 && !Flag("redFault") && FuelPercent > 0 && shiftHold <= 0 ? requested : 0;
            double acceleration = throttle * (32 / Math.Sqrt(ratio)) - (1.4 + roadSpeed*roadSpeed*.00007) - braking*47;
            roadSpeed = Math.Clamp(roadSpeed + acceleration*dt, 0, GearLimitKph[ratio]);
            if (roadSpeed < .22 && throttle == 0) roadSpeed = 0;
            double metres = roadSpeed * dt / 3.6;
            RunMetres += metres;
            RecordTravel(metres);
            double goal = 900 + (LimiterRpm-900)*roadSpeed/GearLimitKph[ratio];
            engineRpm += (goal-engineRpm)*(1-Math.Exp(-dt*21));
            if(Get("transmission")=="Automatic"&&shiftHold<=0){
                double upshiftRpm = Flag("trackMode") ? 7650 : 3700 + 3550 * requested;
                if(engineRpm>upshiftRpm&&ratio<8){ratio++;shiftHold=.2;}
                else if(engineRpm<2350&&ratio>1&&roadSpeed<GearLimitKph[ratio-1]*.88){ratio--;shiftHold=.17;}
            }
            FuelPercent=Math.Max(0,FuelPercent-dt*(throttle>0?.005:.0005));
            Set("fuel",Math.Round(FuelPercent).ToString(CultureInfo.InvariantCulture)+"%");
            Set("speed",Math.Round(roadSpeed).ToString(CultureInfo.InvariantCulture));
            Set("rpm",(Math.Round(engineRpm/10)*10).ToString("N0",CultureInfo.InvariantCulture));
            Set("gear",ratio.ToString());Flag("moving",roadSpeed>.25);
        }
    }
}
