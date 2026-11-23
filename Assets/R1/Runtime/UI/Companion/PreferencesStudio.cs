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
            Text(units,30,69,289,62,"Cabin temperature",25,Ink,true);
            PreferenceOptions(units,332,69,443,"Temperature","tempUnit",new[]{"°C","°F"});
            Panel(units,30,149,747,1,Line);
            Text(units,30,169,296,62,"Route distance",25,Ink,true);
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
            ServiceRow(screen,266,804,"Replay startup","Replay startup","Preview","power");
        }

        void SoundPreferences(VisualElement p)
        {
            if(!CanConfigure){ParkedSettings(p,"Sound");return;}
            ServiceHeading(p,"Sound");
            var eq=SurfaceCard(p,ServiceX,ServiceTop,944,ServiceHeight,true);
            Kicker(eq,28,21,875,"EQUALIZER");
            string[] fields={"bass","mid","treble"},controls={"Bass","Midrange","Treble"};
            for(int i=0;i<fields.Length;i++)
            {
                float y=73+i*94;
                string action=controls[i];
                int level=(int)Reading(V(fields[i]),0);
                Text(eq,30,y,213,62,action,27,Ink,true);
                Text(eq,206,y,99,62,(level>0?"+":"")+(2*level)+" dB",26,Muted,true,TextAnchor.MiddleRight,true);
                Round(eq,337,y,61,action+" −","minus",null,level> -3);
                for(int j=0;j<7;j++)
                {
                    bool selected=j==level+3;
                    Panel(eq,429+j*48,y+(selected?18:24),31,selected?26:14,selected?Accent:C("#445354"),3);
                }
                Round(eq,814,y,61,action+" +","plus",null,level<3);
                if(i!=2)Panel(eq,31,y+78,878,1,Line);
            }
            var balance=SurfaceCard(p,1180,ServiceTop,673,ServiceHeight);
            Kicker(balance,29,21,612,"STEREO BALANCE");
            var car=Original(balance,17,73,246,228,"a006");
            car.tintColor=C("#b1c2c1");
            string side=V("balance");
            Text(balance,264,86,374,78,side,48,Ink,true,TextAnchor.MiddleLeft,true);
            Text(balance,266,152,371,42,"Listening position",23,Muted);
            for (int i=0;i<3;i++)
            {
                string label = i==0 ? "Left" : i==1 ? "Centre" : "Right";
                bool selected = side == label;
                Panel(balance,268+i*111,205,92,3,selected ? Aqua : Line,2);
            }
            Round(balance,268,239,65,"Balance −","back",null,side!="Left");
            Round(balance,365,239,65,"Balance +","right",null,side!="Right");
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
            Kicker(testing,29,25,700,"LOCAL SIMULATION");
            ServiceNote(testing,31,87,687,77,"Drive the car and test its signals using the on-screen simulator.");
            ServiceChoice(testing,29,193,641,66,"Demo controls","Demo controls","demo",Control.Primary);
            ServiceChoice(testing,29,273,641,59,"Preferences","Preferences","settings",Control.Ghost);
        }
    }
}
