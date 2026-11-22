using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool climateAirflow;
        void SetClimateTab(bool airflow){climateAirflow=airflow;RequestLayout();}

        string ClimateSummary()
        {
            if (F("defrost")) return "MAX defrost";
            if (V("fan") == "0") return "Fan off";
            return (V("automatic") == "Auto" ? "Auto" : V("vent")) + " · Fan " + V("fan");
        }

        void Climate(VisualElement p)
        {
            Text(p,197,81,690,76,"Climate",58,Ink,true);
            var tabs=SurfaceCard(p,1240,84,621,65);
            Key(tabs,4,4,300,55,"Climate overview","Comfort","climate",!climateAirflow?Control.Selected:Control.Ghost,()=>SetClimateTab(false));
            Key(tabs,309,4,305,55,"Air settings","Airflow","fan",climateAirflow?Control.Selected:Control.Ghost,()=>SetClimateTab(true));
            if(climateAirflow)AirflowSettings(p);else CabinComfort(p);
        }

        void CabinComfort(VisualElement p)
        {
            var temp=SurfaceCard(p,194,168,638,368,true);
            Kicker(temp,29,20,568,"SET TEMPERATURE");
            Round(temp,29,87,84,"Cooler","minus",null,Reading(V("cabin"))>16);
            Live(temp,119,48,388,150,()=>V("tempDisplay"),108,Ink,true,TextAnchor.MiddleCenter,true);
            Round(temp,518,87,84,"Warmer","plus",null,Reading(V("cabin"))<28);
            Panel(temp,28,216,579,1,Line);
            bool automatic=V("automatic")=="Auto";
            var auto=Touch(temp,23,239,585,94,"Auto",()=>dispatch("Auto"),automatic?Control.Selected:Control.Soft,!F("defrost"));
            Glyph(auto,20,24,36,"fan",automatic?Accent:Muted);
            Text(auto,78,5,361,42,"Auto climate",30,Ink,true);
            Text(auto,79,49,420,32,F("defrost")?"Front defrost active":automatic?"Fan speed automatic":"Manual fan control",22,Muted);
            SwitchThumb(auto,490,27,automatic);

            var cabin=SurfaceCard(p,853,168,1007,368);
            Kicker(cabin,25,20,470,"AIR DISTRIBUTION");
            CabinDiagram(cabin,8,59,502,230);
            var airflow = Touch(cabin,24,292,457,57,"Open airflow controls",()=>SetClimateTab(true),Control.Soft);
            Glyph(airflow,14,16,25,"air",Aqua);
            Text(airflow,55,0,340,57,ClimateSummary(),23,Ink,true);
            Glyph(airflow,413,19,19,"right",Muted);
            Panel(cabin,516,23,1,322,Line);
            Kicker(cabin,543,20,432,"DRIVER SEAT");
            Text(cabin,541,66,436,53,"Seat heating",34,Ink,true);
            var heat=V("seatHeat");
            string[] levels={"Off","Low","High"};
            for(int i=0;i<levels.Length;i++){
                string level=levels[i];
                Key(cabin,543+i*142,132,132,64,"Seat "+level,level,null,heat==level?Control.Selected:Control.Soft);
            }
            Panel(cabin,543,224,426,1,Line);
            ClimateSwitch(cabin,543,245,428,"Rear glass","Rear defrost",V("rear")=="On",V("rear"),"air",true);
        }

        static void SwitchThumb(VisualElement host,float x,float y,bool on)
        {
            var well=Panel(host,x,y,68,38,on?Aqua:C("#354246"),19);
            Panel(well,on?35:5,5,28,28,on?Base:Ink,14);
        }
        void ClimateSwitch(VisualElement p,float x,float y,float width,string cmd,string label,bool on,string value,string icon,bool enabled)
        {
            var b=Touch(p,x,y,width,91,cmd,()=>dispatch(cmd),Control.Overlay,enabled);
            Glyph(b,4,25,34,icon,on?Aqua:Muted);
            Text(b,56,4,width-153,44,label,28,Ink,true);
            Text(b,57,51,width-153,31,value,22,on?Aqua:Muted);
            SwitchThumb(b,width-78,25,on);
        }

        void AirflowSettings(VisualElement p)
        {
            bool manualAllowed=!F("defrost");
            int fan=(int)Reading(V("fan"),0);
            var air=SurfaceCard(p,194,168,873,368,true);
            Kicker(air,28,18,649,"FAN SPEED");
            Text(air,706,11,129,48,fan==0?"Off":fan+" / 5",26,Ink,true,TextAnchor.MiddleRight);
            Round(air,29,78,66,"Fan −","minus",null,manualAllowed&&fan>0);
            for(int i=0;i<6;i++){
                int speed=i;
                Key(air,113+i*109,81,96,61,"Fan level "+speed,speed==0?"Off":speed.ToString(),null,fan==speed?Control.Selected:Control.Soft,null,manualAllowed);
            }
            Round(air,767,78,66,"Fan +","plus",null,manualAllowed&&fan<5);
            Panel(air,29,176,804,1,Line);
            Kicker(air,28,202,728,"AIR OUTLETS");
            string[] outlets={"Face","Feet","Glass"};
            string[] symbols={"a050","a052","a034"};
            for(int i=0;i<outlets.Length;i++){
                string id=outlets[i];bool chosen=V("vent")==(id=="Glass"?"Windshield":id);
                var b=Touch(air,29+i*271,251,253,81,id,()=>dispatch(id),chosen?Control.Selected:Control.Soft,manualAllowed);
                Original(b,18,23,35,35,symbols[i]);Text(b,69,0,169,79,id=="Glass"?"Windshield":id,24,Ink,true);
            }

            var conditions = SurfaceCard(p,1087,168,774,368);
            Kicker(conditions,28,18,695,manualAllowed ? ClimateSummary().ToUpperInvariant() : "MAX DEFROST · WINDSHIELD");
            CabinDiagram(conditions,22,51,730,188);
            Panel(conditions,28,246,718,1,Line);
            if (!manualAllowed)
            {
                Text(conditions,28,251,717,39,"Fan and outlets return to their previous settings when MAX is off.",23,Muted);
                Key(conditions,28,294,718,55,"Release max defrost","Turn off MAX defrost","air",Control.Soft,()=>dispatch("Dock · Toggle front max defrost"));
                return;
            }
            ClimateSwitch(conditions,28,254,345,"A/C","Cooling",V("ac")=="On",V("ac"),"snow",true);
            Panel(conditions,387,264,1,75,Line);
            ClimateSwitch(conditions,403,254,343,"Intake","Air intake",V("recirc")=="Recirculate",V("recirc")=="Recirculate"?"Cabin air":"Fresh air","loop",true);
        }
        float airflowPhase;
        void CabinDiagram(VisualElement p,float x,float y,float w,float h)
        {
            // Image and flow share a 3:2 coordinate space. Resizing the surrounding surface cannot separate them.
            float iw=Mathf.Min(w,h*1.5f),ih=iw/1.5f,left=x+(w-iw)/2,top=y+(h-ih)/2;
            Picture(p,left,top,iw,ih,"Studio/cabin",Color.white);
            float phase=airflowPhase;
            var flow=Drawing(p,left,top,iw,ih,pen=>{
                if(V("fan")=="0")return;
                bool glass=V("vent")=="Windshield",feet=V("vent")=="Feet";
                for(int i=0;i<3;i++){
                    float offset=(i-1)*.027f;
                    Vector2 a=glass?P(.22f,.48f):feet?P(.29f,.66f):P(.31f,.55f);
                    Vector2 b=glass?P(.28f,.38f):feet?P(.30f,.79f):P(.44f,.50f);
                    Vector2 c=glass?P(.37f,.26f):feet?P(.39f,.80f):P(.58f,.50f);
                    Vector2 d=glass?P(.435f,.20f):feet?P(.46f,.80f):P(.69f,.46f);
                    Vector2 At(float t){float j=1-t;var pt=j*j*j*a+3*j*j*t*b+3*j*t*t*c+t*t*t*d;return P(pt.x*iw,(pt.y+offset)*ih);}
                    pen.strokeColor=A(Aqua,.52f);pen.lineWidth=2.6f;pen.lineCap=LineCap.Round;pen.BeginPath();pen.MoveTo(At(0));
                    for(int k=1;k<=24;k++)pen.LineTo(At(k/24f));pen.Stroke();
                    float position=Reduced?.84f:(phase+i*.22f)%1;
                    Stroke(pen,A(Aqua,.92f),3.8f,At(Mathf.Max(0,position-.09f)),At(position));
                    var end=At(1);var dir=(end-At(.96f)).normalized;var side=P(-dir.y,dir.x);Stroke(pen,Aqua,2.4f,end-dir*8+side*4,end,end-dir*8-side*4);
                }
            });
            animation.Add(dt=>{if(!Reduced&&V("fan")!="0"){phase=(phase+dt*(.24f+.07f*Reading(V("fan"))))%1;airflowPhase=phase;flow.MarkDirtyRepaint();}});
        }

    }
}
