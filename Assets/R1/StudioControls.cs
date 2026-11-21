using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static readonly Dictionary<string,string> UtilityGlyphs=new Dictionary<string,string>{
            {"home","house"},{"nav","nav"},{"vehicle","vehicle"},{"track","track"},{"view","driver"},{"settings","settings"},
            {"demo","demo"},{"music","audio"},{"play","play"},{"pause","pause"},{"next","next"},{"prev","previous"},
            {"plus","plus"},{"minus","minus"},{"bt","bluetooth"},{"arrow","right"},{"turn","routeRight"},{"power","power"},
            {"air","climate"},{"snow","snow"},{"check","check"},{"pin","pin"},{"gps","locate"},{"radio","signal"},
            {"volume","volume"},{"profile","user"},{"clock","timer"},{"sun","light"},{"lock","lock"},{"lap","timer"},
            {"help","help"},{"phone","phone"}
        };
        internal bool ThrottleTouch {get;private set;}
        internal bool BrakeTouch {get;private set;}
        internal void ReleasePedals(){ThrottleTouch=BrakeTouch=false;state.SetPedals(false,false);}

        void DriveBench(VisualElement p)
        {
            Text(p,211,85,1170,78,"Driving simulator",55,Ink,true);
            if(!state.LiveDrive){
                Kicker(p,226,173,950,"VEHICLE INPUTS");Text(p,219,209,1003,74,"Live V8 and eight-speed gearbox",49,Ink,true,TextAnchor.MiddleLeft,true);
                Text(p,226,298,1050,58,"Start in Park. Hold the accelerator, then shift at the redline.",26,Muted);
                Key(p,226,403,500,85,"Start driving simulator","Start driving simulator","power",Control.Primary,null,F("park")&&F("core")&&!F("redFault"));
                Panel(p,1203,175,1,358,Line);Kicker(p,1259,166,561,"FIXED INPUTS");
                int i=0;foreach(var gear in new[]{"P","R","N","D"})Key(p,1258+i++*126,217,106,70,gear,gear,null,V("gear")==gear?Control.Selected:Control.Soft);
                Key(p,1259,315,251,65,"Speed −","Speed −",null);Key(p,1532,315,251,65,"Speed +","Speed +",null);
                Key(p,1259,405,248,65,"Park vehicle","Park vehicle",null);Key(p,1532,405,251,65,"Fuel sample","Fuel sample","fuel");
                return;
            }
            Kicker(p,225,174,700,"PEDAL INPUT");Text(p,224,216,1007,56,"Hold a pedal or use W / S on the keyboard.",29,Muted);
            Pedal(p,228,317,342,110,"Brake pedal","Brake",false);Pedal(p,588,317,400,110,"Accelerator pedal","Accelerator",true);
            Key(p,230,466,382,66,"Stop driving simulator","End simulation","power",Control.Ghost);
            Panel(p,1134,176,1,355,Line);
            Kicker(p,1194,169,620,"GEARBOX");Live(p,1190,211,562,67,()=>V("transmission")+"   ·   Gear "+V("gear"),39,Ink,true,TextAnchor.MiddleLeft,true);
            Key(p,1193,315,266,80,"Shift down","Shift −  /  Q",null,Control.Soft,null,V("transmission")=="Manual");
            Key(p,1482,315,266,80,"Shift up","Shift +  /  E",null,Control.Soft,null,V("transmission")=="Manual");
            Key(p,1194,436,347,72,"Change gearbox","Change gearbox","settings",Control.Ghost);
            Key(p,1542,436,279,72,"Fuel sample","Fuel sample","fuel",Control.Ghost);
        }
        void Pedal(VisualElement p,float x,float y,float w,float h,string id,string title,bool throttle)
        {
            var b=Touch(p,x,y,w,h,id,()=>{},throttle?Control.Selected:Control.Soft);
            var lamp=Panel(b,25,23,9,h-46,throttle?Road:Muted,3);Text(b,69,0,w-82,h,title,33,Ink,true);
            bool keyHeld=false;
            void Hold(bool down){
                if(throttle)ThrottleTouch=down;else BrakeTouch=down;
                state.SetPedals(ThrottleTouch,BrakeTouch);lamp.style.backgroundColor=down?(throttle?Accent:Danger):Muted;
            }
            b.RegisterCallback<PointerDownEvent>(e=>{if(e.button==0)Hold(true);},TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_=>Hold(false),TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(_=>Hold(false));b.RegisterCallback<PointerCaptureOutEvent>(_=>Hold(false));
            b.RegisterCallback<DetachFromPanelEvent>(_=>Hold(false));
            b.RegisterCallback<KeyDownEvent>(e=>{if(e.keyCode==KeyCode.Space||e.keyCode==KeyCode.Return){keyHeld=true;Hold(true);}});
            b.RegisterCallback<KeyUpEvent>(_=>{keyHeld=false;Hold(false);});b.RegisterCallback<FocusOutEvent>(_=>{if(keyHeld){keyHeld=false;Hold(false);}});
        }
        void LegacyBody(VisualElement p,string id)
        {
            var host=Box(p,173,83,1920,486);
            host.style.transformOrigin=new TransformOrigin(Length.Percent(0),Length.Percent(0));
            host.style.scale=new Scale(new Vector3(.885f,.965f,1));
            foreach(var n in state.View(id).nodes)
            {
                // The native rail, warning band, status bar and climate dock own these screen regions.
                if(n.y<77||n.y>=553||n.id=="Warning band"||n.id=="Stop warning band")continue;
                float y=n.y-84;
                VisualElement e;
                if(n.t=="rect"){e=Panel(host,n.x,y,n.w,n.h,n.h<=2||n.w<=2?Line:C(n.fill));}
                else if(n.t=="text"){
                    var align=n.align=="RIGHT"?TextAnchor.MiddleRight:n.align=="CENTER"?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
                    Color col=n.color=="#F4F2E9"?Ink:n.color=="#B8C3C8"?Muted:n.color=="#D7F56D"?Accent:C(n.color);
                    bool bold=n.style=="Semi Bold"||n.style=="Bold";
                    var txt=Text(host,n.x,y,n.w,n.h,n.value,n.size,col,bold,align,n.condensed,n.spacing);
                    if(!string.IsNullOrEmpty(n.bind))readings.Add(()=>{string v=V(n.bind);if(txt.text!=v)txt.text=v;});e=txt;
                }
                else if(n.t=="art"){
                    if(n.id.StartsWith("Cutline",StringComparison.Ordinal)){
                        bool primary=n.id.Contains("#D7F56D");e=Panel(host,n.x,y,n.w,n.h,primary?Accent:Surface,15);Border(e,primary?Accent:Line);
                    }else if(n.id.StartsWith("Icon · ",StringComparison.Ordinal)){
                        var parts=n.id.Split('·');string key=parts[1].Trim();
                        e=UtilityGlyphs.TryGetValue(key,out var glyph)?Picture(host,n.x,y,n.w,n.h,"Studio/"+glyph,C(parts[2].Trim())):Original(host,n.x,y,n.w,n.h,n.texture);
                    }else e=Original(host,n.x,y,n.w,n.h,n.texture);
                }
                else if(n.t=="hit"){
                    string key=n.id;e=Touch(host,n.x,y,n.w,n.h,key,()=>dispatch(key),Control.Overlay,true,13);
                }else continue;
                if(!string.IsNullOrEmpty(n.show))Show(e,()=>F(n.show));
            }
        }
    }
}
