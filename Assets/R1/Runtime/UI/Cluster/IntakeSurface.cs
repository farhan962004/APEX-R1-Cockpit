using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        // The short horizontal cut in the shoulder is shared with the original APEX Figma fascia.
        static readonly Vector2[] IntakeShoulder = {
            new(0,474), new(134,528), new(166,528), new(332,585), new(442,589)
        };
        static readonly Color IntakeShadow=C("#0b1115"), IntakeSteel=C("#26343b"),
            IntakeCut=C("#42535b"), IntakeBright=C("#84928f"), IntakeBore=C("#1b262c");

        static Vector2 OnIntake(int side,float x,float y) =>
            side==0 ? P(x,y) : P(1920-.81f*x,680-y);

        static void IntakeBacking(MeshGenerationContext context)
        {
            int count=IntakeShoulder.Length;
            var mesh=context.Allocate(count*4,(count-1)*12);
            for(int side=0;side<2;side++)
            {
                for(int station=0;station<count;station++)
                {
                    var lip=IntakeShoulder[station];
                    float fade=station/(float)(count-1);
                    Color upper=Color.Lerp(C("#213038"),Base,fade*.93f);
                    Color lower=Color.Lerp(C("#10191d"),Base,fade);
                    mesh.SetNextVertex(new Vertex{position=OnIntake(side,lip.x,lip.y),tint=upper});
                    mesh.SetNextVertex(new Vertex{position=OnIntake(side,lip.x,593),tint=lower});
                }
                for(int station=0;station<count-1;station++)
                {
                    ushort a=(ushort)(2*(side*count+station));
                    mesh.SetNextIndex(a);mesh.SetNextIndex((ushort)(a+2));mesh.SetNextIndex((ushort)(a+3));
                    mesh.SetNextIndex(a);mesh.SetNextIndex((ushort)(a+3));mesh.SetNextIndex((ushort)(a+1));
                }
            }
        }

        // A few staggered drilled rows, permanently outside the alert and navigation lanes.
        static void IntakePerforations(Painter2D pen)
        {
            for(int side=0;side<2;side++)
            {
                for(int col=0;col<4;col++)
                {
                    pen.fillColor=Color.Lerp(IntakeCut,IntakeBore,col/3f);
                    pen.BeginPath();
                    for(int row=0;row<15-col*2;row++)
                    {
                        float x=10+col*10, y=273+row*12.5f+col*8;
                        var at=side==0?P(x,y+37):P(1920-x,y);
                        const float r=1.45f;
                        pen.MoveTo(at+P(-r,0));
                        pen.BezierCurveTo(at+P(-r,-1.7f),at+P(r,-1.7f),at+P(r,0));
                        pen.BezierCurveTo(at+P(r,1.7f),at+P(-r,1.7f),at+P(-r,0));
                        pen.ClosePath();
                    }
                    pen.Fill();
                }
            }
        }

        // The ribs have fixed feet. Air opens their leading edges, like light catching a throttle blade.
        static void IntakeRibs(Painter2D pen,int side,float intake,float eventLight,Color enamel)
        {
            Vector2 At(float x,float y)=>OnIntake(side,x,y);
            Color reflection=Color.Lerp(IntakeBright,enamel,.24f+.36f*eventLight);
            for(int rib=0;rib<4;rib++)
            {
                float row=rib/4f, eased=Mathf.SmoothStep(0,1,Mathf.Clamp01(intake*(1.17f-.12f*row)));
                float y0=484+rib*23, y1=537+rib*12;
                float elbow=128+rib*4+eased*(25-rib*3);
                float cut=35-rib*3, throat=y1-9*eased*(1-row*.35f);
                float tip=339-rib*26+eased*(17-rib*2);
                Vector2 start=At(0,y0), shoulder=At(elbow,throat);
                Vector2 joint=At(elbow+cut,throat), end=At(tip,587+rib*.8f);
                var lower=At(elbow+cut,throat+2.8f+2.5f*eased);
                Shape(pen,Color.Lerp(IntakeSteel,IntakeShadow,row*.85f),
                    start,shoulder,joint,end,lower,At(elbow,throat+4+2.2f*eased),At(0,y0+6+3*eased));
                Stroke(pen,Color.Lerp(IntakeSteel,IntakeCut,.46f-row*.32f),1.3f,start,shoulder,joint,end);
                // The specular edge slides over the cut as each rib opens. There is no moving particle field.
                float pickup=.46f+.28f*eased-.055f*rib;
                var pickupPoint=Vector2.Lerp(start,shoulder,pickup);
                Shape(pen,Color.Lerp(IntakeCut,reflection,Mathf.Clamp01(.06f+.29f*eased+.38f*eventLight)),
                    pickupPoint,shoulder,joint,Vector2.Lerp(joint,end,.14f+.11f*eased),
                    joint+P(0,side==0?1.65f:-1.65f),shoulder+P(0,side==0?1.65f:-1.65f));
            }
        }

        void DriverIntakeSurface(VisualElement parent)
        {
            var surface=Box(parent,0,0,1920,720);
            surface.name="Driver intake surface";
            surface.generateVisualContent+=IntakeBacking;
            Drawing(surface,0,0,1920,720,IntakePerforations);
            float aperture=0,light=0,load=0;
            Color enamel=Accent;
            var ribs=Drawing(surface,0,0,1920,720,pen=>{
                IntakeRibs(pen,0,aperture,light,enamel);
                IntakeRibs(pen,1,aperture,light,enamel);
            });
            // Quantise subpixel travel to avoid dirtying the panel for invisible changes.
            int previous=-1;
            animation.Add(dt=>{
                bool active=!Reduced && state.Scene!="startup" && state.InstrumentFeedAvailable &&
                    !state.ClusterInterruption.HasValue && !state.ParkingActive && !F("lampTest") && !F("pause");
                float target=active && F("engine")?(float)state.AppliedThrottle:0;
                load=active?Mathf.Lerp(load,target,1-Mathf.Exp(-Mathf.Max(0,dt)*4.5f)):0;
                float transient=active?Mathf.Max(Illumination.ModeLight,Illumination.StarterLight):0;
                float opening=active?Mathf.Clamp01(Illumination.EngineBreath+.22f*load+.92f*transient):0;
                int step=Mathf.RoundToInt(96*opening), glint=Mathf.RoundToInt(80*transient);
                int mood=Mathf.RoundToInt(32*modeBlend);
                int sample=(step*81+glint)*33+mood;
                if(previous==sample)return;
                previous=sample;aperture=step/96f;light=glint/80f;enamel=Color.Lerp(Road,Track,mood/32f);
                ribs.MarkDirtyRepaint();
            });
        }
    }
}
