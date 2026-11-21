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
        public void SetPedals(bool throttle,bool brake){ThrottleHeld=LiveDrive&&throttle;BrakeHeld=LiveDrive&&brake;}
        void ExitDrive(){LiveDrive=false;ThrottleHeld=BrakeHeld=false;roadSpeed=engineRpm=shiftHold=0;ratio=1;}
        bool DriveAction(string action)
        {
            if(action=="Start driving simulator")
            {
                if(!Flag("core")||Flag("moving")||Flag("redFault")||!Flag("park"))return true;
                LiveDrive=true;RunMetres=0;roadSpeed=0;engineRpm=900;ratio=1;shiftHold=0;SetPedals(false,false);
                if(double.TryParse(Get("fuel").TrimEnd('%'),out double percent))FuelPercent=percent;
                Flag("engine",true);Flag("park",false);Flag("moving",false);Set("engineText","Engine running");Set("ignition","Stop engine");
                Set("gearLabel","DRIVE");Set("gear","1");Set("rpm","900");Set("speed","0");Set("transmission","Manual");Refresh();return true;
            }
            if(action=="Fuel sample"){
                double.TryParse(Get("fuel").TrimEnd('%'),out var current);
                FuelPercent=current>80?65:current>20?12:100;Set("fuel",Math.Round(FuelPercent)+"%");Flag("lowFuel",FuelPercent<=15);Refresh();return true;
            }
            if(!LiveDrive)return false;
            switch(action)
            {
                case "Shift up": if(Get("transmission")=="Manual"&&ratio<8){ratio++;shiftHold=.18;}break;
                case "Shift down": if(Get("transmission")=="Manual"&&ratio>1&&roadSpeed<GearLimitKph[ratio-1]*.97){ratio--;shiftHold=.15;}break;
                case "Change gearbox": Set("transmission",Get("transmission")=="Manual"?"Automatic":"Manual");break;
                case "Stop driving simulator":
                    ExitDrive();Flag("park",true);Flag("moving",false);Set("gear","P");Set("gearLabel","PARK");Set("rpm","900");Set("speed","0");break;
                default:return false;
            }
            if(LiveDrive)Set("gear",ratio.ToString());Refresh();return true;
        }
        public void StepDrive(double seconds)
        {
            if(!LiveDrive||seconds<=0)return;
            if(!Flag("core")||!Flag("engine")||Get("gearLabel")!="DRIVE"){ExitDrive();return;}
            if(Flag("pause"))return;
            double dt=Math.Min(seconds,.1);shiftHold=Math.Max(0,shiftHold-dt);
            double throttle=ThrottleHeld&&!BrakeHeld&&!Flag("redFault")&&FuelPercent>0&&shiftHold<=0?1:0;
            double acceleration=throttle*(32/Math.Sqrt(ratio))-(1.4+roadSpeed*roadSpeed*.00007)-(BrakeHeld?47:0);
            roadSpeed=Math.Clamp(roadSpeed+acceleration*dt,0,GearLimitKph[ratio]);
            RunMetres+=roadSpeed*dt/3.6;
            double goal=900+(LimiterRpm-900)*roadSpeed/GearLimitKph[ratio];
            engineRpm+= (goal-engineRpm)*(1-Math.Exp(-dt*21));
            if(Get("transmission")=="Automatic"&&shiftHold<=0){
                if(engineRpm>7250&&ratio<8){ratio++;shiftHold=.2;}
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
