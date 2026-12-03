using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool DriverOpeningActive=>state.Scene=="startup" && state.CanShowWelcome && !state.ShowRoadGuidance && !state.ParkingActive;

        VisualElement DriverEngineTemperatures(VisualElement p)
        {
            var wing=Box(p,1377,309,472,172);
            wing.name="Driver powertrain temperatures";
            Text(wing,0,0,463,38,"ENGINE TEMPERATURES",20,Quiet,true,TextAnchor.MiddleLeft,false,.8f);
            Panel(wing,216,58,1,85,C("#3b4a4c"));
            Text(wing,0,51,205,34,"Oil",24,Muted);
            Text(wing,243,51,215,34,"Coolant",24,Muted);
            var oil=Live(wing,0,82,212,69,()=>state.InstrumentFeedAvailable&&!F("oilUnknown")?V("oilTemp"):"—",47,Ink,true,TextAnchor.MiddleLeft,true);
            oil.name="Driver measured oil";
            Live(wing,241,82,227,69,()=>state.InstrumentFeedAvailable?V("coolant"):"—",47,Ink,true,TextAnchor.MiddleLeft,true).name="Driver measured coolant";
            var line=Panel(wing,1,157,417,2,C("#354346"));
            var ready=Panel(line,0,0,44,2,Muted);
            readings.Add(()=>{ready.style.backgroundColor=state.OilWarming?Aqua:state.PerformanceThermallyReady?Accent:Muted;});
            return wing;
        }
    }
}
