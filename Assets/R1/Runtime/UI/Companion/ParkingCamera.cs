using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DrawParkingCamera(VisualElement host,float width,float height)
        {
            var layer = Drawing(host,0,0,width,height,pen=>PaintParkingCamera(pen,width,height));
            layer.style.overflow = Overflow.Hidden;
            animation.Add(_=>layer.MarkDirtyRepaint());
        }

        void PaintParkingCamera(Painter2D pen,float width,float height)
        {
            var baseHeading=state.CameraFrameHeading;
            var front=CockpitState.ParkingForward(baseHeading);
            var side=CockpitState.ParkingRight(baseHeading);
            var direction=parkingView switch
            {
                ParkingSide.Rear => -front,
                ParkingSide.Front => front,
                ParkingSide.Left => -side,
                _ => side
            };
            Vector2 horizontal=parkingView==ParkingSide.Rear ? side : P(direction.y,-direction.x);
            float mount=parkingView is ParkingSide.Left or ParkingSide.Right ? .78f : 1.96f;
            Vector2 camera=state.CameraFramePosition+direction*mount;
            const float near=.8f, cameraHeight=.93f;
            float horizon = height * .27f, lens=height*.73f;
            float Depth(Vector2 point)=>Vector2.Dot(point-camera,direction);
            Vector2 Project(Vector2 point,float altitude)
            {
                float scale=lens/Mathf.Max(near,Depth(point));
                return P(width*.5f+Vector2.Dot(point-camera,horizontal)*scale,horizon+(cameraHeight-altitude)*scale);
            }

            void GroundLine(Vector2 a,Vector2 b,Color color,float thickness)
            {
                float aDepth=Depth(a), bDepth=Depth(b);
                if (aDepth<near && bDepth<near) return;
                if (aDepth<near) a=Vector2.Lerp(a,b,(near-aDepth)/(bDepth-aDepth));
                if (bDepth<near) b=Vector2.Lerp(b,a,(near-bDepth)/(Depth(a)-bDepth));
                Stroke(pen,color,thickness,Project(a,0),Project(b,0));
            }
            void Fill(float x,float y,float w,float h,Color color)
                => Shape(pen,color,P(x,y),P(x+w,y),P(x+w,y+h),P(x,y+h));

            Fill(0,0,width,horizon,C("#2a424d"));
            Fill(0,horizon,width,height-horizon,C("#273439"));
            for(int band=0;band<6;band++)
            {
                float t=band/6f;
                float y=horizon+(height-horizon)*t;
                Fill(0,y,width,(height-horizon)/6+.4f,Color.Lerp(C("#344448"),C("#1c282e"),t));
            }
            float skylineShift=70*Mathf.Sin(baseHeading+(int)parkingView);
            for(int building=0;building<10;building++)
            {
                float x=building*135-145+skylineShift;
                float rise=15+building%3*8, top=horizon-rise;
                Fill(x,top,129,rise,C("#1d3038"));
                Stroke(pen,C("#4d6771"),1.6f,P(x,top),P(x+129,top));
                Fill(x+14,top+7,90,3,C("#5d6d70"));
            }
            for(int x=-8;x<=8;x++)
                GroundLine(P(x,-13),P(x,9),C("#37464a"),.65f);
            for(int z=-13;z<=9;z++)
                GroundLine(P(-8,z),P(8,z),C("#3d4a4c"),.65f);
            GroundLine(P(-1.55f,-4),P(-1.55f,-9.15f),C("#b2b6aa"),2.7f);
            GroundLine(P(1.55f,-4),P(1.55f,-9.15f),C("#b2b6aa"),2.7f);
            GroundLine(P(-1.55f,-9.15f),P(1.55f,-9.15f),C("#b2b6aa"),2.7f);

            if (parkingView==ParkingSide.Rear && rearGuides)
            {
                Vector2 Guide(float d,float offset)
                {
                    float turn=-(state.CameraFramesHeld?state.CameraFrameSteering:guideSteering)*d*.24f;
                    return state.CameraFramePosition-CockpitState.ParkingForward(baseHeading+turn*.5f)*d
                        -CockpitState.ParkingForward(baseHeading+turn)*2.28f+CockpitState.ParkingRight(baseHeading+turn)*offset;
                }
                float rearRange=state.CameraFrameRearRange;
                float limit=float.IsInfinity(rearRange)||float.IsNaN(rearRange) ? 3.3f : Mathf.Max(.55f,Mathf.Min(3.3f,rearRange+.19f));
                for(int i=0;i<15;i++)
                {
                    float nearPath=Mathf.Lerp(.47f,limit,i/15f),farPath=Mathf.Lerp(.47f,limit,(i+1)/15f);
                    Color tone=float.IsNaN(rearRange)?Muted:rearRange<.42f?Danger:rearRange<1.05f?Amber:Aqua;
                    GroundLine(Guide(nearPath,-.92f),Guide(farPath,-.92f),tone,2.6f);
                    GroundLine(Guide(nearPath,.92f),Guide(farPath,.92f),tone,2.6f);
                    if (i==14 || i==7)
                        GroundLine(Guide(farPath,-.92f),Guide(farPath,.92f),A(tone,.76f),2);
                }
            }

            var obstacles=state.ParkingObstacles;
            Span<int> sorted=stackalloc int[obstacles.Length];
            int count=0;
            for(int i=0;i<obstacles.Length;i++)
            {
                float depth=Depth(obstacles[i].Position);
                if (depth<near) continue;
                int at=count++;
                while(at>0 && Depth(obstacles[sorted[at-1]].Position)<depth)
                {
                    sorted[at]=sorted[at-1];
                    at--;
                }
                sorted[at]=i;
            }
            for(int i=0;i<count;i++)
            {
                var obj=obstacles[sorted[i]];
                var foot=Project(obj.Position,0);
                var tip=Project(obj.Position,obj.Height);
                float size=lens*obj.Radius/Depth(obj.Position);
                if (foot.x+size<0 || foot.x-size>width) continue;
                Shape(pen,A(Base,.55f),foot+P(-size*1.3f,-2),foot+P(size*1.25f,-2),foot+P(size*.8f,6),foot+P(-size*.8f,6));
                Shape(pen,C("#c67d51"),foot+P(-size,0),foot+P(size,0),tip+P(size*.19f,0),tip+P(-size*.19f,0));
                Shape(pen,C("#955233"),foot+P(size*.16f,0),foot+P(size,0),tip+P(size*.19f,0));
                float stripeY=Mathf.Lerp(tip.y,foot.y,.45f);
                float half=size*.52f;
                Shape(pen,C("#eee1c6"),P(foot.x-half,stripeY),P(foot.x+half,stripeY),
                    P(foot.x+size*.61f,stripeY+Mathf.Max(2,size*.15f)),P(foot.x-size*.61f,stripeY+Mathf.Max(2,size*.15f)));
            }
            Stroke(pen,A(Ink,.5f),1.2f,P(width*.5f-10,horizon),P(width*.5f+10,horizon));
        }
    }
}
