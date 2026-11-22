using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static readonly ParkingSide[] ParkingViews = { ParkingSide.Rear, ParkingSide.Front, ParkingSide.Left, ParkingSide.Right };
        ParkingSide parkingView;
        bool selectedParkingView;
        bool parkingViewChanged;
        float guideSteering;

        void ResetParkingView()
        {
            selectedParkingView = false;
            parkingViewChanged = false;
            guideSteering = 0;
        }

        Color ParkingColor(float distance)
        {
            if (float.IsPositiveInfinity(distance)) return Quiet;
            return distance < .42f ? Danger : distance < 1.05f ? Amber : Aqua;
        }

        string ParkingReading(ParkingSide side)
        {
            if (!F("core")) return "—";
            float distance = state.ParkingClearance(side);
            return float.IsPositiveInfinity(distance) ? "Clear" : distance.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture) + " m";
        }

        void RearCamera(VisualElement page)
        {
            if (!selectedParkingView)
            {
                parkingView = ParkingSide.Rear;
                selectedParkingView = true;
            }

            Text(page,190,79,480,67,"Parking assist",51,Ink,true);
            Text(page,190,143,484,31,state.ParkingOffsetCourse ? "Simulation · Offset cones" : "Simulation · Lined bay",22,Muted);
            bool cameraReady = F("cameraOK") && F("core");
            for (int i = 0; i < ParkingViews.Length; i++)
            {
                ParkingSide side = ParkingViews[i];
                var tab = Key(page,742+i*128,91,116,58,"Parking view "+side,side.ToString(),null,
                    parkingView==side ? Control.Selected : Control.Soft,()=>
                    {
                        if (parkingView == side) return;
                        parkingView = side;
                        parkingViewChanged = true;
                        RequestLayout();
                    },cameraReady);
                tab.tooltip = cameraReady ? side + " simulated camera" : "Camera feed unavailable";
            }

            var camera = SurfaceCard(page,190,182,1064,282,true);
            camera.style.overflow = Overflow.Hidden;
            var image = Box(camera,4,4,1056,274);
            image.style.overflow = Overflow.Hidden;
            if (cameraReady)
            {
                DrawParkingCamera(image,1056,274);
                if (parkingViewChanged && !Reduced)
                {
                    float reveal = .72f;
                    image.style.opacity = reveal;
                    animation.Add(dt=>
                    {
                        if (reveal == 1) return;
                        reveal = Mathf.MoveTowards(reveal,1,dt * 3);
                        image.style.opacity = reveal;
                    });
                }
                var footer = Panel(camera,20,227,283,39,C("#132025"),6);
                Text(footer,12,0,252,39,parkingView==ParkingSide.Rear ? "Rear · projected path" : parkingView + " camera",20,Ink,true);
            }
            else
            {
                Glyph(camera,505,53,54,"driver",Amber);
                Text(camera,55,109,954,69,"Camera feed unavailable",42,Ink,true,TextAnchor.MiddleCenter);
                Text(camera,55,178,954,42,F("core") ? "Surround sensors are still available" : "Vehicle position and clearances unavailable",
                    24,Muted,false,TextAnchor.MiddleCenter);
            }
            parkingViewChanged = false;

            var surround = SurfaceCard(page,1272,85,589,379,true);
            Kicker(surround,20,12,548,"SURROUND  /  TOP VIEW");
            Panel(surround,18,52,553,1,Line);
            if (F("core")) DrawParkingOverhead(surround,18,59,334,306);
            else Text(surround,26,133,318,66,"Sensors unavailable",24,Muted,true,TextAnchor.MiddleCenter);
            Panel(surround,368,63,1,294,Line);
            Text(surround,385,60,178,34,"CLEARANCE",18,Muted,true);
            for (int i=0;i<ParkingViews.Length;i++)
            {
                ParkingSide side = ParkingViews[i];
                float y = 100+i*48;
                Text(surround,385,y,86,37,side.ToString(),21,Muted);
                var read = Live(surround,476,y,95,37,()=>ParkingReading(side),23,Ink,true,TextAnchor.MiddleRight);
                readings.Add(()=>read.style.color = F("core") ? ParkingColor(state.ParkingClearance(side)) : Quiet);
            }
            Live(surround,385,297,178,51,()=>!F("core") ? "No sensor data" :
                state.ParkingBlocked ? "Stop · obstacle" : state.ParkingSpeed > 0 ? V("speed") + " km/h · Reverse" : "Stationary",
                20,Ink,true);

            ParkingControls(page,cameraReady);
            animation.Add(dt=>guideSteering = Reduced ? state.ParkingSteering :
                Mathf.MoveTowards(guideSteering,state.ParkingSteering,dt * 8));
        }

        void ParkingControls(VisualElement page,bool cameraReady)
        {
            const float y = 478;
            var creep = Touch(page,190,y,196,64,"Parking creep",()=>{},Control.Soft,F("engine")&&F("core")&&!F("redFault")&&!F("pause"));
            var brake = Touch(page,400,y,128,64,"Parking brake",()=>{},Control.Soft,F("core"));
            Text(creep,12,0,172,64,"Hold to move",22,Ink,true,TextAnchor.MiddleCenter);
            Text(brake,10,0,108,64,"Brake",23,Ink,true,TextAnchor.MiddleCenter);
            creep.tooltip = "Hold to move. Release to stop.";
            WirePedal(creep,true);
            WirePedal(brake,false);
            for (int i=-1;i<=1;i++)
            {
                string direction = i == -1 ? "left" : i == 0 ? "centre" : "right";
                int target = i;
                string action = "Park steering " + direction;
                var steer = Touch(page,549+(i+1)*111,y,103,64,action,()=>dispatch(action),Control.Soft,F("core"));
                Text(steer,3,0,97,57,i==-1 ? "Left" : i==0 ? "Centre" : "Right",21,Ink,true,TextAnchor.MiddleCenter);
                steer.tooltip = "Steer " + direction + " while reversing";
                Show(Panel(steer,25,53,53,3,Aqua,2),()=>state.ParkingSteering==target);
            }

            var chimes = Key(page,898,y,147,64,"Park chimes",state.ParkingChimesMuted ? "Muted" : "Chimes",null,
                state.ParkingChimesMuted ? Control.Soft : Control.Selected,null,F("core"));
            chimes.tooltip = state.ParkingChimesMuted ? "Unmute the proximity chime" : "Mute the proximity chime";
            var feed = Key(page,1056,y,196,64,"Camera signal",cameraReady ? "Cut camera" : "Restore feed",null,
                Control.Soft,null,F("core"));
            feed.tooltip = cameraReady ? "Simulate loss of all parking camera feeds" : "Restore the simulated camera feeds";
            var reset = Key(page,1272,y,111,64,"Park reset","Reset",null,Control.Soft);
            var course = Key(page,1394,y,186,64,state.ParkingOffsetCourse ? "Park lined bay" : "Park offset cones",
                state.ParkingOffsetCourse ? "Lined bay" : "Offset bay",null,Control.Soft);
            var park = Key(page,1591,y,270,64,"Select Park","Select Park","vehicle",Control.Primary);
            reset.tooltip = "Return to the exercise start while stopped";
            course.tooltip = "Switch the obstacle layout while stopped";
            var parkLabel = park.Q<Label>();
            readings.Add(()=>
            {
                Available(reset,state.CanPark);Available(course,state.CanPark);Available(park,state.CanPark);
                parkLabel.text = !F("core") ? "Data unavailable" : state.CanPark ? "Select Park" : "Stop for Park";
            });
        }

        void DrawParkingOverhead(VisualElement host,float x,float y,float w,float h)
        {
            var overlay = Drawing(host,x,y,w,h,pen=>
            {
                const float scale = 22;
                Vector2 Point(Vector2 at) => P(w * .5f + at.x * scale,92 - at.y * scale);
                void LineAt(float x1,float z1,float x2,float z2,Color color,float width)
                    => Stroke(pen,color,width,Point(P(x1,z1)),Point(P(x2,z2)));
                for (int i=-6;i<=6;i++) LineAt(i,3,i,-9.6f,C("#2a3638"),.65f);
                for (int i=-9;i<=3;i++) LineAt(-6,i,6,i,C("#2a3638"),.65f);
                LineAt(-1.55f,-4,-1.55f,-9.15f,Muted,1.5f);
                LineAt(1.55f,-4,1.55f,-9.15f,Muted,1.5f);
                LineAt(-1.55f,-9.15f,1.55f,-9.15f,Muted,1.5f);
                var heading = state.ParkingHeading;
                var forward = CockpitState.ParkingForward(heading);
                var right = CockpitState.ParkingRight(heading);
                Vector2 Car(float localX,float localZ) => Point(state.ParkingPosition + right*localX + forward*localZ);
                Vector2 Predict(float distance)
                {
                    float change = -guideSteering * distance * .24f;
                    return Point(state.ParkingPosition - CockpitState.ParkingForward(heading + change*.5f)*distance - CockpitState.ParkingForward(heading+change)*2.28f);
                }
                Stroke(pen,A(Aqua,.76f),1.8f,Predict(0),Predict(.4f),Predict(.8f),Predict(1.2f),Predict(1.6f),Predict(2));
                foreach(var obstacle in state.ParkingObstacles)
                {
                    var at = Point(obstacle.Position);
                    float radius = obstacle.Radius * scale;
                    Shape(pen,C("#94634a"),at+P(0,-radius),at+P(radius,0),at+P(0,radius),at+P(-radius,0));
                    Stroke(pen,C("#dfa578"),1.4f,at+P(-2,0),at+P(2,0));
                }
                Vector2[] outline = {Car(-.98f,-1.72f),Car(-.8f,-2.28f),Car(.8f,-2.28f),Car(.98f,-1.72f),
                    Car(.98f,1.6f),Car(.72f,2.27f),Car(-.72f,2.27f),Car(-.98f,1.6f)};
                foreach (float lateral in new[]{-.94f,.94f})
                    foreach (float axle in new[]{-1.45f,1.35f})
                        Shape(pen,C("#080f12"),Car(lateral-.16f,axle-.35f),Car(lateral+.16f,axle-.35f),
                            Car(lateral+.16f,axle+.35f),Car(lateral-.16f,axle+.35f));
                Shape(pen,C("#40545b"),outline);
                Stroke(pen,C("#8ca3a9"),1.4f,outline[0],outline[1],outline[2],outline[3],outline[4],outline[5],outline[6],outline[7],outline[0]);
                Shape(pen,C("#122027"),Car(-.65f,-1),Car(.65f,-1),Car(.59f,.88f),Car(-.59f,.88f));
                Stroke(pen,C("#bed4d6"),1.8f,Car(-.52f,1.77f),Car(.52f,1.77f));
                Stroke(pen,C("#df846c"),1.8f,Car(-.51f,-1.94f),Car(.51f,-1.94f));
                foreach(var side in ParkingViews)
                {
                    float range=state.ParkingClearance(side);
                    if (float.IsPositiveInfinity(range)) continue;
                    Color color=ParkingColor(range);
                    for (int step=0;step<3;step++)
                    {
                        float d=.2f+step*.25f;
                        float alpha=step==0 ? .95f : .76f-step*.13f;
                        if (side is ParkingSide.Front or ParkingSide.Rear)
                        {
                            float sign=side==ParkingSide.Front?1:-1, z=sign*(2.28f+d);
                            Stroke(pen,A(color,alpha),2.5f,Car(-.85f,z-.13f*sign),Car(-.45f,z),Car(.45f,z),Car(.85f,z-.13f*sign));
                        }
                        else
                        {
                            float sign=side==ParkingSide.Right?1:-1, lateral=sign*(.99f+d);
                            Stroke(pen,A(color,alpha),2.5f,Car(lateral-.13f*sign,-1.4f),Car(lateral,-.9f),Car(lateral,.9f),Car(lateral-.13f*sign,1.4f));
                        }
                    }
                }
            });
            overlay.style.overflow = Overflow.Hidden;
            animation.Add(_=>overlay.MarkDirtyRepaint());
        }
    }
}
