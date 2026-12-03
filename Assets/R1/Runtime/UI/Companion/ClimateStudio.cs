using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool climateAirflow;
        string lastCabinTarget;
        string displayedVent, fadingVent;
        float ventBlend = 1, airflowStrength, airflowPhase, seatWarmth, temperatureFeedback, coolingBlend, intakeBlend;
        Color temperatureAccent;
        readonly Dictionary<string, float> climateSwitchPositions = new();

        internal void SetClimateTab(bool airflow)
        {
            if (climateAirflow == airflow) return;
            if (previous == "climate") SetPageDirection(airflow ? 1 : -1, true);
            climateAirflow = airflow;
            RequestLayout();
        }

        void AdvanceClimateFeedback(float dt)
        {
            string cabinTarget = V("cabin");
            string vent = V("vent");
            float fan = Reading(V("fan"),0) / 5;
            float heat = V("seatHeat") switch { "High" => 1f, "Low" => .48f, _ => 0 };
            float cooling = V("ac") == "On" ? 1 : 0;
            float intake = V("recirc") == "Recirculate" ? 1 : 0;
            if (lastCabinTarget == null || Reduced)
            {
                displayedVent = vent;
                ventBlend = 1;
                airflowStrength = fan;
                seatWarmth = heat;
                coolingBlend = cooling;
                intakeBlend = intake;
                temperatureFeedback = 0;
            }
            else
            {
                if (cabinTarget != lastCabinTarget)
                {
                    temperatureAccent = Reading(cabinTarget) > Reading(lastCabinTarget) ? Track : Aqua;
                    temperatureFeedback = 1;
                }
                if (displayedVent != vent)
                {
                    fadingVent = displayedVent;
                    displayedVent = vent;
                    ventBlend = 0;
                }
                ventBlend = Mathf.MoveTowards(ventBlend,1,dt * 5);
                airflowStrength = Mathf.MoveTowards(airflowStrength,fan,dt * 3.5f);
                seatWarmth = Mathf.MoveTowards(seatWarmth,heat,dt * 2.6f);
                coolingBlend = Mathf.MoveTowards(coolingBlend,cooling,dt * 5);
                intakeBlend = Mathf.MoveTowards(intakeBlend,intake,dt * 5);
                temperatureFeedback = Mathf.MoveTowards(temperatureFeedback,0,dt * 2.4f);
                airflowPhase = (airflowPhase + dt * (.24f + .35f * airflowStrength)) % 1;
            }
            lastCabinTarget = cabinTarget;
        }

        void ClimateTemperatureFeedback(Label value)
        {
            animation.Add(_=>value.style.color = Color.Lerp(Ink,temperatureAccent,temperatureFeedback * .7f));
        }

        string ClimateSummary()
        {
            if (F("defrost")) return "MAX defrost";
            if (V("fan") == "0") return "Fan off";
            return (V("automatic") == "Auto" ? "Auto" : V("vent")) + " · Fan " + V("fan");
        }

        void Climate(VisualElement p)
        {
            Text(p,194,80,690,76,"Climate",62,Ink,true,TextAnchor.MiddleLeft,true);
            var tabs=SurfaceCard(p,1240,84,621,65);
            Key(tabs,4,4,300,55,"Climate overview","Comfort","climate",!climateAirflow?Control.Selected:Control.Ghost,()=>SetClimateTab(false));
            Key(tabs,309,4,305,55,"Air settings","Airflow","fan",climateAirflow?Control.Selected:Control.Ghost,()=>SetClimateTab(true));
            ClimatePages(p);
        }

        void CabinComfort(VisualElement p)
        {
            var temp=SurfaceCard(p,194,168,638,368,true);
            Kicker(temp,29,20,568,"SET TEMPERATURE");
            Round(temp,29,87,84,"Cooler","minus",null,Reading(V("cabin"))>16);
            int? preview = null;
            var temperature = Live(temp,119,45,388,135,()=>preview.HasValue ? ClimateSetpointText(preview.Value) : V("tempDisplay"),108,Ink,true,TextAnchor.MiddleCenter,true);
            ClimateTemperatureFeedback(temperature);
            TemperatureWheel(temp, value => { preview = value; temperature.text = value.HasValue ? ClimateSetpointText(value.Value) : V("tempDisplay"); });
            Text(temp,48,166,78,40,F("cabinF") ? "61°F" : "16°C",19,Muted);
            Text(temp,514,166,78,40,F("cabinF") ? "82°F" : "28°C",19,Muted,false,TextAnchor.MiddleRight);
            Round(temp,518,87,84,"Warmer","plus",null,Reading(V("cabin"))<28);
            Panel(temp,28,216,579,1,Line);
            bool automatic=V("automatic")=="Auto";
            var auto=Touch(temp,23,239,585,94,"Auto",()=>dispatch("Auto"),automatic?Control.Selected:Control.Soft,!F("defrost"));
            auto.tooltip=automatic?"Fan demand follows the difference between the set and outside temperatures":"Use automatic fan speed";
            Glyph(auto,20,24,36,"fan",automatic?Accent:Muted);
            Text(auto,78,5,361,42,"Auto climate",30,Ink,true);
            Text(auto,79,49,420,32,F("defrost")?"Front defrost active":automatic?"Automatic fan · Level "+V("fan"):"Manual fan · Level "+V("fan"),22,Muted);
            SwitchThumb(auto,490,27,"Auto",automatic);

            var cabin=SurfaceCard(p,853,168,1007,368);
            Kicker(cabin,25,20,470,"AIR DISTRIBUTION");
            CabinDiagram(cabin,8,59,502,230);
            var airflow = Touch(cabin,24,292,457,57,"Open airflow controls",()=>SetClimateTab(true),Control.Soft);
            Glyph(airflow,14,16,25,"air",Aqua);
            Text(airflow,55,0,340,57,ClimateSummary(),23,Ink,true);
            Glyph(airflow,413,19,19,"right",Muted);
            Panel(cabin,516,23,1,322,Line);
            Picture(cabin,539,17,46,37,"Studio/hvac-seat-heat",V("seatHeat")=="Off" ? Muted : Amber).sourceRect=new Rect(25,25,105,99);
            Kicker(cabin,595,20,373,"DRIVER SEAT");
            Text(cabin,541,66,436,53,"Seat heating",34,Ink,true);
            var heat=V("seatHeat");
            string[] levels={"Off","Low","High"};
            Text(cabin,543,197,416,27,heat=="High" ? "Cushion and backrest · High" :
                heat=="Low" ? "Cushion and backrest · Low" : "Seat heating off",20,heat is "Low" or "High" ? Amber : Muted);
            for(int i=0;i<levels.Length;i++){
                string level=levels[i];
                Key(cabin,543+i*142,132,132,64,"Seat "+level,level,null,heat==level?Control.Selected:Control.Soft);
            }
            Panel(cabin,543,224,426,1,Line);
            ClimateSwitch(cabin,543,245,428,"Rear glass","Rear defrost",V("rear")=="On",
                V("rear")=="On" ? "Rear glass heating" : "Off","air",true);
        }

        void SwitchThumb(VisualElement host,float x,float y,string id,bool on)
        {
            float target = on ? 1 : 0;
            float position = climateSwitchPositions.TryGetValue(id,out var last) && !Reduced ? last : target;
            var well = Panel(host,x,y,68,38,Color.Lerp(Line,Aqua,position),19);
            var thumb = Panel(well,5 + position * 30,5,28,28,Color.Lerp(Ink,Base,position),14);
            climateSwitchPositions[id] = position;
            animation.Add(dt=>
            {
                if (position == target) return;
                position = Reduced ? target : Mathf.MoveTowards(position,target,dt * 7);
                climateSwitchPositions[id] = position;
                well.style.backgroundColor = Color.Lerp(Line,Aqua,position);
                thumb.style.left = 5 + position * 30;
                thumb.style.backgroundColor = Color.Lerp(Ink,Base,position);
            });
        }
        void ClimateSwitch(VisualElement p,float x,float y,float width,string cmd,string label,bool on,string value,string icon,bool enabled)
        {
            var b=Touch(p,x,y,width,91,cmd,()=>dispatch(cmd),Control.Overlay,enabled);
            b.tooltip = enabled ? label + " · " + value : label + " is controlled by MAX defrost";
            if (cmd == "Rear glass")
                RearGlassFeedback(b,on);
            else if (cmd == "Intake")
                Picture(b,2,24,49,41,on ? "Studio/hvac-circulate" : "Studio/hvac-fresh",on ? Aqua : Muted).sourceRect=new Rect(49,38,116,65);
            else
                Glyph(b,4,25,34,icon,on?Aqua:Muted);
            Text(b,56,4,width-153,44,label,28,Ink,true);
            Text(b,57,51,width-153,31,value,22,on?Aqua:Muted);
            SwitchThumb(b,width-78,25,cmd,on);
        }

        void RearGlassFeedback(VisualElement host,bool on)
        {
            float intensity = on && Reduced ? 1 : 0;
            var glass = Drawing(host,4,25,34,34,pen=>
            {
                Stroke(pen,Color.Lerp(Muted,Amber,intensity),2,P(2,5),P(32,5),P(29,30),P(5,30),P(2,5));
                for (int i = 0; i < 3; i++)
                {
                    float x = 10 + i * 7;
                    Stroke(pen,Color.Lerp(Muted,Amber,intensity),1.8f,P(x,24),P(x + 2,19),P(x,16),P(x + 2,11));
                }
            });
            if (on && !Reduced)
                animation.Add(dt=>
                {
                    if (intensity >= 1) return;
                    intensity = Mathf.MoveTowards(intensity,1,dt * 3.5f);
                    glass.MarkDirtyRepaint();
                });
        }

        void AirflowSettings(VisualElement p)
        {
            bool manualAllowed=!F("defrost");
            int fan=(int)Reading(V("fan"),0);
            var air=SurfaceCard(p,194,168,873,368,true);
            Kicker(air,28,18,480,"FAN SPEED");
            Text(air,430,11,406,45,!manualAllowed?"MAX · fan 5":V("automatic")=="Auto"?"Automatic":
                fan==0?"Ventilation off":"Manual",22,manualAllowed?Muted:Amber,true,TextAnchor.MiddleRight);
            for(int i=0;i<6;i++){
                int speed=i;
                var detent = Touch(air,29+i*135,67,128,81,"Fan level "+speed,()=>dispatch("Fan level "+speed),
                    fan==speed?Control.Selected:Control.Soft,manualAllowed);
                Text(detent,6,5,116,42,speed==0?"Off":speed.ToString(),29,Ink,true,TextAnchor.MiddleCenter);
                for(int mark=0;mark<5;mark++)
                    Panel(detent,35+12*mark,58-mark*2,8,4+mark*2,mark<speed?(fan==speed?Accent:Muted):Line,2);
                detent.tooltip = manualAllowed ? "Set fan to "+(speed==0?"off":speed.ToString()) : "Front MAX defrost controls the fan";
                detent.RegisterCallback<KeyDownEvent>(e=>{
                    if(!manualAllowed || e.keyCode!=KeyCode.LeftArrow && e.keyCode!=KeyCode.RightArrow)return;
                    int next=Mathf.Clamp((int)Reading(V("fan"),0)+(e.keyCode==KeyCode.RightArrow?1:-1),0,5);
                    dispatch("Fan level "+next);
                    e.StopPropagation();
                });
            }
            Panel(air,29,170,804,1,Line);
            Kicker(air,28,181,728,"AIR OUTLETS");
            string[] outlets={"Face","Feet","Glass"};
            string[] symbols={"a050","a052","a034"};
            for(int i=0;i<outlets.Length;i++){
                string id=outlets[i];bool chosen=V("vent")==(id=="Glass"?"Windshield":id);
                var b=Touch(air,29+i*271,220,253,66,id,()=>dispatch(id),chosen?Control.Selected:Control.Soft,manualAllowed);
                b.tooltip = manualAllowed ? (id=="Glass" ? "Direct air to windshield" : "Direct air to " + id.ToLowerInvariant()) : "MAX defrost controls air outlets";
                Original(b,18,15,35,35,symbols[i]);Text(b,69,0,169,66,id=="Glass"?"Windshield":id,24,Ink,true);
            }

            var conditions = SurfaceCard(p,1087,168,774,368);
            Kicker(conditions,28,18,695,manualAllowed ? ClimateSummary().ToUpperInvariant() : "MAX DEFROST · WINDSHIELD");
            if (manualAllowed && fan > 0)
            {
                string cooling = V("ac") == "On" ? "A/C on" : "A/C off";
                string intake = V("recirc") == "Recirculate" ? "Cabin air" : "Fresh air";
                Text(conditions,530,20,216,30,cooling + " · " + intake,18,Muted,false,TextAnchor.MiddleRight);
            }
            CabinDiagram(conditions,22,51,730,188,true);
            Panel(conditions,28,246,718,1,Line);
            ClimateSwitch(conditions,28,254,345,"A/C","A/C",V("ac")=="On",
                !manualAllowed ? "On · MAX" : fan==0 && V("ac")=="On" ? "On · Fan off" : V("ac"),"snow",manualAllowed);
            Panel(conditions,387,264,1,75,Line);
            ClimateSwitch(conditions,403,254,343,"Intake","Air intake",V("recirc")=="Recirculate",
                !manualAllowed ? "Fresh air · MAX" : V("recirc")=="Recirculate" ? "Cabin air" : "Fresh air","loop",manualAllowed);
            var max=Touch(air,29,302,335,56,manualAllowed ? "Start max defrost" : "Release max defrost",
                ()=>dispatch("Dock · Toggle front max defrost"),manualAllowed ? Control.Soft : Control.Selected);
            Original(max,18,12,34,33,"a034");
            Text(max,63,0,260,55,manualAllowed?"Front MAX defrost":"Turn off MAX",24,Ink,true);
            if (!manualAllowed)
                Text(air,381,306,453,49,"Turn off MAX to restore your airflow.",20,Muted);
            else
                Key(air,383,302,447,56,"Airflow automatic fan",V("automatic")=="Auto"?"Return to manual fan":"Use automatic fan",
                    "fan",Control.Ghost,()=>dispatch("Auto"));
        }
        void CabinDiagram(VisualElement p,float x,float y,float w,float h,bool showIntake=false)
        {
            float width = Mathf.Min(w,h * 1.5f), height = width / 1.5f;
            float left = x + (w - width) / 2, top = y + (h - height) / 2;
            Picture(p,left,top,width,height,"Studio/cabin",Color.white);
            var effects = Drawing(p,left,top,width,height,pen=>
            {
                DrawSeatHeat(pen,width,height,seatWarmth);
                if (airflowStrength <= .001f) return;
                if (showIntake)
                    DrawAirIntake(pen,width,height);
                if (ventBlend < 1 && fadingVent != null)
                    DrawCabinAir(pen,width,height,fadingVent,(1 - ventBlend) * airflowStrength);
                DrawCabinAir(pen,width,height,displayedVent ?? V("vent"),ventBlend * airflowStrength);
            });
            float priorHeat = -1, priorFlow = -1, priorBlend = -1, priorCooling = -1, priorIntake = -1;
            animation.Add(_=>
            {
                if (priorHeat != seatWarmth || priorFlow != airflowStrength || priorBlend != ventBlend ||
                    priorCooling != coolingBlend || priorIntake != intakeBlend ||
                    !Reduced && (seatWarmth > 0 || airflowStrength > 0))
                {
                    effects.MarkDirtyRepaint();
                    priorHeat = seatWarmth;
                    priorFlow = airflowStrength;
                    priorBlend = ventBlend;
                    priorCooling = coolingBlend;
                    priorIntake = intakeBlend;
                }
            });
        }

        void DrawAirIntake(Painter2D pen,float width,float height)
        {
            // Show incoming air at the cowl or the cabin return path, separately from the vents.
            Vector2 At(float x,float y) => P(x * width,y * height);
            float opacity = Mathf.Clamp01(airflowStrength * 2);
            Color intakeColor = C("#a1c7bd");
            if (intakeBlend < 1)
                Stroke(pen,A(intakeColor,.8f * (1 - intakeBlend) * opacity),2,
                    At(.04f,.40f),At(.16f,.40f),At(.23f,.51f),At(.20f,.49f),At(.23f,.51f),At(.23f,.47f));
            if (intakeBlend > 0)
                Stroke(pen,A(intakeColor,.8f * intakeBlend * opacity),2,
                    At(.61f,.66f),At(.50f,.66f),At(.43f,.63f),At(.41f,.56f),At(.39f,.59f),At(.41f,.56f),At(.44f,.58f));
        }

        void DrawSeatHeat(Painter2D pen,float width,float height,float warmth)
        {
            if (warmth <= .001f) return;
            Color heat = Color.Lerp(Amber,C("#ff7e48"),Mathf.InverseLerp(.48f,1,warmth));
            float pulse = Reduced ? .9f : .84f + .16f * Mathf.Sin(airflowPhase * Mathf.PI * 2);
            // These lines follow the cushion and backrest on the existing cabin illustration.
            for (int line = 0; line < 3; line++)
            {
                float opacity = line < 2 ? warmth : Mathf.InverseLerp(.48f,1,warmth);
                if (opacity <= .001f) continue;
                float offset = line * .027f;
                pen.lineCap = LineCap.Round;
                for (int pass = 0; pass < 2; pass++)
                {
                    pen.strokeColor = A(heat,opacity * pulse * (pass == 0 ? .23f : .94f));
                    pen.lineWidth = width * (pass == 0 ? .026f : .008f);
                    pen.BeginPath();
                    pen.MoveTo(P(.53f * width,(.75f + offset) * height));
                    pen.BezierCurveTo(P(.61f * width,(.70f + offset) * height),
                        P(.66f * width,(.78f + offset) * height),P(.72f * width,(.78f + offset) * height));
                    pen.BezierCurveTo(P((.71f + offset) * width,.63f * height),
                        P((.81f + offset) * width,.49f * height),P((.84f + offset) * width,.33f * height));
                    pen.Stroke();
                }
            }
        }

        void DrawCabinAir(Painter2D pen,float width,float height,string vent,float strength)
        {
            if (strength <= .001f) return;
            bool glass = vent == "Windshield", feet = vent == "Feet";
            for (int i = 0; i < 3; i++)
            {
                float offset = (i - 1) * .027f;
                Vector2 a = glass ? P(.22f,.48f) : feet ? P(.29f,.66f) : P(.31f,.55f);
                Vector2 b = glass ? P(.28f,.38f) : feet ? P(.30f,.79f) : P(.44f,.50f);
                Vector2 c = glass ? P(.37f,.26f) : feet ? P(.39f,.80f) : P(.58f,.50f);
                Vector2 d = glass ? P(.435f,.20f) : feet ? P(.46f,.80f) : P(.69f,.46f);
                Vector2 At(Vector2 point) => P(point.x * width,(point.y + offset) * height);
                float opacity = Mathf.Clamp01(strength * 1.7f);
                Color flowColor = Color.Lerp(C("#afcfca"),Aqua,coolingBlend);
                pen.strokeColor = A(flowColor,.52f * opacity);
                pen.lineWidth = Mathf.Max(1,width * .008f);
                pen.lineCap = LineCap.Round;
                pen.BeginPath();
                pen.MoveTo(At(a));
                pen.BezierCurveTo(At(b),At(c),At(d));
                pen.Stroke();
                float position = Reduced ? .84f : (airflowPhase + i * .22f) % 1;
                Vector2 Along(float t)
                {
                    float j = 1 - t;
                    return At(j*j*j*a + 3*j*j*t*b + 3*j*t*t*c + t*t*t*d);
                }
                Stroke(pen,A(flowColor,.92f * opacity),Mathf.Max(1.5f,width * .011f),
                    Along(Mathf.Max(0,position - .12f)),Along(position));
                var end = At(d);
                var direction = (end - Along(.96f)).normalized;
                var side = P(-direction.y,direction.x);
                float arrow = width * .022f;
                Stroke(pen,A(flowColor,opacity),Mathf.Max(1,width * .006f),
                    end - direction * arrow + side * (arrow * .5f),end,end - direction * arrow - side * (arrow * .5f));
            }
        }
    }
}
