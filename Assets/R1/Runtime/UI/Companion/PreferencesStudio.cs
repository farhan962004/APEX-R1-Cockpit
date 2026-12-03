using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void PreferenceOptions(VisualElement host,float x,float y,float width,string action,
            string field,string[] choices,string[] titles=null)
        {
            float cell=(width-8*(choices.Length-1))/choices.Length;
            for(int i=0;i<choices.Length;i++)
            {
                string choice=choices[i];
                bool selected=V(field)==choice;
                Key(host,x+i*(cell+8),y,cell,61,action+" "+choice,titles==null?choice:titles[i],null,
                    selected?Control.Selected:Control.Soft,()=>{
                        // The imported action advances one position through this setting's fixed list.
                        for(int step=0;step<choices.Length && V(field)!=choice && CanConfigure;step++)dispatch(action);
                    });
            }
        }

        void DisplayPreferences(VisualElement p)
        {
            if(!CanConfigure){ParkedSettings(p,"Display & units");return;}
            ServiceHeading(p,"Display & units");
            var units=SurfaceCard(p,ServiceX,ServiceTop,813,ServiceHeight);
            Kicker(units,29,21,750,"UNITS & CLOCK");
            Text(units,30,69,289,62,"Temperature units",25,Ink,true);
            PreferenceOptions(units,332,69,443,"Temperature","tempUnit",new[]{"°C","°F"});
            Panel(units,30,149,747,1,Line);
            Text(units,30,169,296,62,"Distance units",25,Ink,true);
            PreferenceOptions(units,332,169,443,"Route distance","distanceUnit",new[]{"Kilometres","Miles"});
            Panel(units,30,249,747,1,Line);
            Text(units,30,268,294,62,"Clock format",25,Ink,true);
            PreferenceOptions(units,332,268,443,"Clock format","clockMode",new[]{"12 hour","24 hour"},
                new[]{"12-hour","24-hour"});

            var screen=SurfaceCard(p,1049,ServiceTop,804,ServiceHeight,true);
            Kicker(screen,29,21,737,"COMPANION DISPLAY");
            Text(screen,30,69,258,62,"Brightness",25,Ink,true);
            PreferenceOptions(screen,294,69,478,"Brightness target","bright",new[]{"40%","70%","100%"});
            Panel(screen,30,149,744,1,Line);
            Text(screen,30,169,256,62,"Motion",25,Ink,true);
            PreferenceOptions(screen,294,169,478,"Motion","motion",new[]{"Standard","Reduced"});
            Panel(screen,30,249,744,1,Line);
            if(state.TouchWorkshop)ServiceRow(screen,266,804,"Replay startup","Replay startup","Preview","power");
            else ServiceFact(screen,30,272,741,"Instrument display","Driver side");
        }

        void SoundPreferences(VisualElement p)
        {
            SoundDesk(p);
        }

        void SystemPage(VisualElement p)
        {
            ServiceHeading(p,"System information");
            var system=SurfaceCard(p,ServiceX,ServiceTop,856,ServiceHeight,true);
            Original(system,29,31,225,37,"a001");
            Text(system,28,91,786,80,"R1 cockpit",55,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceFact(system,31,196,787,"Unity runtime",Application.unityVersion);
            Panel(system,31,251,791,1,Line);
            ServiceFact(system,31,267,787,"Display canvas","1920 × 720 each");
            var testing=SurfaceCard(p,1091,ServiceTop,762,ServiceHeight);
            if(!state.TouchWorkshop)
            {
                Kicker(testing,29,25,700,"COCKPIT");
                ServiceFact(testing,29,91,698,"Driver profile",V("account"));
                ServiceFact(testing,29,166,698,"Display motion",V("motion"));
                ServiceChoice(testing,29,266,641,64,"Preferences","Display preferences","settings",Control.Soft);
                return;
            }
            Kicker(testing,29,25,700,"LOCAL SIMULATION");
            ServiceNote(testing,31,87,687,77,"Drive the car and test its signals using the on-screen simulator.");
            ServiceChoice(testing,29,193,641,66,"Demo controls","Demo controls","demo",Control.Primary);
            ServiceChoice(testing,29,273,641,59,"Preferences","Preferences","settings",Control.Ghost);
        }
    }
}
