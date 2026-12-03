using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DriverOpening(VisualElement canvas)
        {
            DrawInstruments(canvas,false);
            var roadSpeed=canvas.Q<Label>("Cluster road speed");
            var roadGear=canvas.Q<Label>("Cluster selected gear");
            var curtain=Box(canvas,0,0,1920,720);
            curtain.name="Opening intake assembly";
            curtain.style.overflow=Overflow.Hidden;
            curtain.style.backgroundColor=C("#10181b");
            var artwork=Drawing(curtain,0,0,1920,720,pen=>{
                float t=state.WelcomePosition;
                Shape(pen,C("#18252b"),P(732,0),P(1920,0),P(1920,720),P(882,720),P(528,508));
                Shape(pen,C("#142026"),P(804,0),P(1920,0),P(1920,720),P(985,720),P(601,502));
                Shape(pen,C("#101a1e"),P(574,564),P(1920,122),P(1920,720),P(912,720));
                Stroke(pen,C("#36454a"),1.5f,P(733,0),P(529,508),P(881,719));
                Stroke(pen,C("#324349"),1.3f,P(672,593),P(1771,248),P(1918,248));
                for(int i=0;i<13;i++)
                {
                    float x=12+12*i;
                    Stroke(pen,C("#26363b"),2,P(1670+x,681),P(1683+x,706));
                }
                DrawIntakeAssembly(pen,t,Reduced);
            });
            artwork.name="Eight machined intake runners";
            Original(curtain,84,49,341,51,"a001");
            var eyebrow=Text(curtain,87,177,546,52,"POWERTRAIN",25,Muted,true,TextAnchor.MiddleLeft,false,2);
            var mark=Text(curtain,75,195,370,192,"R1",168,Ink,true,TextAnchor.MiddleLeft,true);
            var v8=Text(curtain,263,276,233,92,"V8",68,Road,true,TextAnchor.MiddleLeft,true);
            var intake=Text(curtain,88,405,541,61,"Intake assembly",37,Muted);
            var salutation=Text(curtain,81,218,560,118,"Welcome,",92,Ink,true,TextAnchor.MiddleLeft,true);
            var name=Text(curtain,78,316,568,137,"",112,Ink,true,TextAnchor.MiddleLeft,true);
            salutation.name="Opening driver salutation";name.name="Opening driver greeting";
            var ignition=Box(curtain,86,582,535,80);
            ignition.name="Opening driver ignition";
            Panel(ignition,0,8,38,3,Road);
            Text(ignition,0,19,197,50,"IGNITION",23,Quiet,true,TextAnchor.MiddleLeft,false,1);
            Live(ignition,182,12,340,61,()=>F("engine")?"Engine running":"Engine off",34,Ink,true,TextAnchor.MiddleLeft,true).name="Opening engine truth";
            var readings=Box(curtain,1447,34,386,98);
            Text(readings,0,0,174,32,"SPEED",19,Muted,true,TextAnchor.MiddleLeft,false,.8f);
            Live(readings,-1,30,78,61,()=>F("core")?V("speed"):"—",50,Ink,true,TextAnchor.MiddleLeft,true).name="Opening road speed";
            Text(readings,71,43,82,42,"km/h",24,Muted,true,TextAnchor.MiddleLeft,true);
            Panel(readings,167,10,1,69,C("#435154"));
            Text(readings,194,0,180,32,"GEAR",19,Muted,true,TextAnchor.MiddleLeft,false,.8f);
            Live(readings,191,30,156,61,()=>F("core")?V("gear"):"—",50,Ink,true,TextAnchor.MiddleLeft,true).name="Opening selected gear";
            var wipe=Panel(curtain,0,718,1920,2,C("#75867d"));
            float lastTime=-1;bool lastReduced=!Reduced,previousActive=false;string previousName=null;
            void Paint()
            {
                float t=state.WelcomePosition;bool active=DriverOpeningActive;
                string person=F("valet")?"Valet":F("guest")?"Guest":V("account")??"";
                if(lastTime==t && lastReduced==Reduced && previousActive==active && previousName==person)return;
                lastTime=t;lastReduced=Reduced;previousActive=active;previousName=person;
                float cut=Reduced?(t>=WelcomeDuration?1:0):Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.48f,6.38f,t));
                curtain.style.display=active && cut<1?DisplayStyle.Flex:DisplayStyle.None;
                float height=720*(1-cut);curtain.style.height=height;wipe.style.top=Mathf.Max(0,height-2);
                // Hand off all at once as the edge clears both large numerals. There is exactly one complete speed/gear pair.
                bool liveDials=!active || height<=302;
                readings.style.display=liveDials?DisplayStyle.None:DisplayStyle.Flex;
                roadSpeed.style.visibility=roadGear.style.visibility=liveDials?Visibility.Visible:Visibility.Hidden;
                bool greeting=t>=4.23f;
                eyebrow.text=greeting?"DRIVER PROFILE":"POWERTRAIN";
                mark.style.display=v8.style.display=intake.style.display=greeting?DisplayStyle.None:DisplayStyle.Flex;
                salutation.style.display=name.style.display=greeting?DisplayStyle.Flex:DisplayStyle.None;
                salutation.text=person.Length==0?"Welcome.":"Welcome,";
                name.text=person.Length==0?"":person+".";
                name.style.fontSize=person.Length>12?68:112;
                float arrive=Reduced?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.18f,4.48f,t));
                name.style.opacity=salutation.style.opacity=arrive;
                name.style.translate=new Translate(0,Reduced?0:8*(1-arrive));
                artwork.MarkDirtyRepaint();
            }
            Paint();this.readings.Add(Paint);animation.Add(_=>Paint());
            // These fixed-position lamps remain visible over both the artwork and the real instruments throughout the parked handoff.
            DriverIndicatorLamps(canvas);DriverWarningLamps(canvas);
        }

        static void DrawIntakeAssembly(Painter2D pen,float t,bool reduced)
        {
            // Axonometric view of a longitudinal crankcase, two four-runner intake banks and a timing cover.
            Vector2 View(float x,float z,float height)=>P(1145+x*1.22f+z*.79f,420-x*.31f+z*.53f-height);
            void Casting(float xmin,float xmax,float zmin,float zmax,float floor,float top,Color face,Color flank,Color end)
            {
                float dx=Mathf.Min(21,(xmax-xmin)*.13f),dz=Mathf.Min(14,(zmax-zmin)*.21f);
                var footprint=new[]{P(xmin+dx,zmin),P(xmax-dx,zmin),P(xmax,zmin+dz),P(xmax,zmax-dz),
                    P(xmax-dx,zmax),P(xmin+dx,zmax),P(xmin,zmax-dz),P(xmin,zmin+dz)};
                var crown=new Vector2[8];
                for(int i=0;i<8;i++)crown[i]=View(footprint[i].x,footprint[i].y,top);
                for(int i=3;i<8;i++){
                    int n=(i+1)%8;
                    var a=footprint[i];var b=footprint[n];
                    Color side=i==4?flank:i==6?end:Color.Lerp(flank,end,.55f);
                    Shape(pen,side,crown[i],crown[n],View(b.x,b.y,floor),View(a.x,a.y,floor));
                }
                Shape(pen,face,crown);
                Stroke(pen,A(Ink,.30f),2,crown[0],crown[1],crown[2],crown[3],crown[4]);
                Stroke(pen,A(Ink,.21f),1.5f,crown[4],crown[5],crown[6],crown[7],crown[0]);
            }
            Vector2[] Ring(float x,float z,float height,float radius)
            {
                var result=new Vector2[28];
                for(int i=0;i<result.Length;i++){
                    float angle=i*Mathf.PI*2/result.Length;
                    result[i]=View(x+radius*Mathf.Cos(angle),z+radius*Mathf.Sin(angle),height);
                }
                return result;
            }
            float assembly=reduced?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,2.52f,t));
            float spread=63*(1-assembly);
            float scan=reduced?-4:Mathf.Lerp(-1.7f,9.7f,Mathf.InverseLerp(.65f,3.7f,t));
            Shape(pen,C("#0c1317"),View(-357,-145,-48),View(338,-145,-48),View(360,157,-48),View(-351,169,-48));
            Casting(-316,303,-86,86,-42,25,C("#53636a"),C("#26353d"),C("#32424a"));
            for(int i=0;i<8;i++){
                float x=-297+i*79;
                Stroke(pen,C("#59696d"),4,View(x,87,-30),View(x,87,11));
            }
            // A front timing cover and pulley continue the two heads down into the crankcase.
            Vector2 Front(float z,float y)=>View(-322,z,y);
            Shape(pen,C("#526369"),Front(-76,39),Front(-55,63),Front(53,63),Front(76,39),Front(59,-29),
                Front(31,-54),Front(-30,-54),Front(-61,-25));
            Stroke(pen,C("#849195"),2.4f,Front(-75,38),Front(-54,61),Front(52,61),Front(75,38),Front(58,-28));
            Vector2[] Pulley(float radius,int count)
            {
                var result=new Vector2[count];
                for(int i=0;i<count;i++){
                    float a=i*Mathf.PI*2/count;
                    result[i]=View(-330,radius*Mathf.Cos(a),2+radius*Mathf.Sin(a));
                }
                return result;
            }
            Shape(pen,C("#1e2b31"),Pulley(37,28));Shape(pen,C("#6d7a7e"),Pulley(29,28));
            Shape(pen,C("#2b3940"),Pulley(23,28));Shape(pen,C("#a0a8a1"),Pulley(11,6));
            Casting(-302,297,-35,35,25,70,C("#68767a"),C("#34464c"),C("#415159"));
            for(int i=0;i<3;i++)
                Stroke(pen,C("#a0a9a4"),2.5f,View(-279,-20+i*18,71),View(273,-20+i*18,71));
            var machinedShadow=C("#29373c");var machinedEdge=C("#829294");
            for(int bank=0;bank<2;bank++)
            {
                float z=(bank==0?-1:1)*(98+spread);
                float lift=45+17*(1-assembly);
                Casting(-305,302,z-45,z+45,20,lift+25,C("#53656c"),C("#2b393e"),C("#405057"));
                Stroke(pen,C("#62747a"),2.8f,View(-277,z+45,lift+15),View(272,z+45,lift+15));
                for(int rib=0;rib<7;rib++){
                    float x=-266+rib*88;
                    Shape(pen,C("#415158"),View(x,z+45,22),View(x+11,z+45,22),View(x+24,z+45,lift+16),View(x+15,z+45,lift+16));
                }
                for(int runner=0;runner<4;runner++)
                {
                    float x=-221+runner*147;
                    float weight=Mathf.Clamp01(1-Mathf.Abs(scan-(2*runner+bank))/1.55f);
                    float lipHeight=lift+91;
                    var mount=Ring(x,z,lift+26,39);
                    Shape(pen,C("#8a9898"),mount);Shape(pen,C("#536167"),Ring(x,z,lift+27,33));
                    foreach(float offset in new[]{-44f,44f}){
                        Shape(pen,C("#28363b"),Ring(x+offset,z+23,lift+26,7.5f));
                        Shape(pen,C("#a0aaa4"),Ring(x+offset,z+23,lift+27,4.3f));
                    }
                    Vector2[] foot=Ring(x,z,lift+23,28),rim=Ring(x,z,lipHeight,46);
                    for(int i=0;i<rim.Length;i++)
                    {
                        int next=(i+1)%rim.Length;
                        float finish=.5f+.5f*Mathf.Cos((i-3)*Mathf.PI*2/rim.Length);
                        Color metal=Color.Lerp(machinedShadow,machinedEdge,finish);
                        Shape(pen,metal,foot[i],foot[next],rim[next],rim[i]);
                    }
                    Shape(pen,Color.Lerp(C("#a0aaa5"),C("#d9eab4"),weight*.8f),rim);
                    Shape(pen,C("#566365"),Ring(x,z,lipHeight+.5f,38));
                    Shape(pen,C("#111b20"),Ring(x,z,lipHeight+1,31.5f));
                    var front=new Vector2[11];
                    for(int i=0;i<front.Length;i++)front[i]=rim[(i+18)%rim.Length];
                    Stroke(pen,Color.Lerp(C("#bdc5bc"),Road,weight),weight>0?3.2f:2,front);
                }
            }
        }
    }
}
