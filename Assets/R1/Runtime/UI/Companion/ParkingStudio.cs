using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static readonly ParkingSide[] ParkingViews = { ParkingSide.Rear, ParkingSide.Front, ParkingSide.Left, ParkingSide.Right };
        ParkingSide parkingView;
        bool selectedParkingView;
        float cameraReveal = 1;
        float guideSteering, holdHint;
        string parkingConfirmation;

        void ConfirmParkingAction(string message)
        {
            parkingConfirmation = message;
            holdHint = 2.5f;
        }

        void ResetParkingView()
        {
            selectedParkingView = false;
            cameraReveal = 1;
            guideSteering = holdHint = 0;
        }

        Color ParkingColor(float distance)
        {
            if (float.IsNaN(distance) || float.IsPositiveInfinity(distance)) return Quiet;
            return distance < CockpitState.ParkingStopRange ? Danger : distance <= CockpitState.ParkingChimeRange ? Amber : Aqua;
        }

        static readonly string[] ParkingDirectionLabels =
        {
            "", "Rear", "Front", "Front + rear", "Left", "Rear + left", "Front + left", "Front, rear + left",
            "Right", "Rear + right", "Front + right", "Front, rear + right", "Both sides", "Rear + both sides",
            "Front + both sides", "All sides"
        };
        static string ParkingDistance(float value) => value.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture) + " m";
        string ParkingDirection => ParkingDirectionLabels[(int)state.NearestParkingDirections];

        string ParkingReading(ParkingSide side)
        {
            float distance = state.ParkingClearance(side);
            if (float.IsNaN(distance)) return "Unavailable";
            return float.IsPositiveInfinity(distance) ? "No detection" : ParkingDistance(distance);
        }

        string ParkingHeadline()
        {
            if (!state.ParkingSensorsAvailable) return "Unavailable";
            if (state.ParkingBlocked) return "Stop";
            float closest = state.ClosestParkingObstacle();
            return float.IsPositiveInfinity(closest) ? "No detection" : ParkingDistance(closest);
        }

        string ParkingDetail()
        {
            if (!state.ParkingSensorsAvailable) return "Vehicle data unavailable";
            if (state.ParkingBoundaryReached) return "Edge of exercise area";
            if (state.NearestParkingDirections == ParkingDirections.None)
                return state.ParkingBlocked ? "Obstacle near the vehicle" : "Within sensor range of 2.5 m";
            return state.ParkingBlocked ? ParkingDirection + "  ·  " + ParkingDistance(state.ClosestParkingObstacle()) : ParkingDirection;
        }

        void RearCamera(VisualElement page)
        {
            if (!selectedParkingView)
            {
                parkingView = ParkingSide.Rear;
                selectedParkingView = true;
            }

            Text(page,190,79,480,67,"Parking assist",51,Ink,true);
            var parkingStatus=Live(page,190,143,540,31,()=>ParkingHeadline()+"  ·  "+ParkingDetail(),22,Muted,true);
            parkingStatus.name="Parking proximity";
            readings.Add(()=>parkingStatus.style.color=state.ParkingBlocked ? Danger :
                state.NearestParkingDirections == ParkingDirections.None ? Muted : ParkingColor(state.ClosestParkingObstacle()));
            bool CameraReady() => F("cameraOK") && F("core");
            for (int i = 0; i < ParkingViews.Length; i++)
            {
                ParkingSide side = ParkingViews[i];
                var tab = Key(page,742+i*128,91,116,58,"Parking view "+side,side.ToString(),null,Control.Soft,()=>
                {
                    if (!CameraReady() || parkingView == side) return;
                    parkingView = side;
                    if (!Reduced) cameraReveal = .74f;
                });
                Show(Panel(tab,22,48,72,3,Aqua,2),()=>parkingView==side && CameraReady());
                readings.Add(()=>
                {
                    Available(tab,CameraReady());
                    tab.tooltip = CameraReady() ? side + " simulated camera" : "Restore the camera feed to switch views";
                });
            }

            var camera = SurfaceCard(page,190,182,1064,282,true);
            camera.style.overflow = Overflow.Hidden;
            var image = Box(camera,4,4,1056,274);
            image.style.overflow = Overflow.Hidden;
            DrawParkingCamera(image,1056,274);
            var footer = Panel(image,16,223,283,39,C("#132025"),6);
            Live(footer,12,0,252,39,()=>parkingView==ParkingSide.Rear ? "Rear · projected path" : parkingView + " camera",20,Ink,true);
            Show(image,CameraReady);
            var disconnected = Box(camera,0,0,1064,282);
            Glyph(disconnected,505,53,54,"driver",Amber);
            Live(disconnected,55,109,954,69,()=>F("core")?"Camera feed unavailable":"Vehicle data unavailable",42,Ink,true,TextAnchor.MiddleCenter);
            Live(disconnected,55,178,954,42,()=>F("core") ? "Surround sensors are still available" :
                "Vehicle position and clearances unavailable",24,Muted,false,TextAnchor.MiddleCenter);
            Show(disconnected,()=>!CameraReady());
            animation.Add(dt=>
            {
                cameraReveal = Reduced ? 1 : Mathf.MoveTowards(cameraReveal,1,dt * 3);
                image.style.opacity = cameraReveal;
            });

            var surround = SurfaceCard(page,1272,85,589,379,true);
            Kicker(surround,20,12,548,"SURROUND  /  TOP VIEW");
            Panel(surround,18,52,553,1,Line);
            if (F("core")) DrawParkingOverhead(surround,16,59,303,306);
            else Text(surround,26,133,318,66,"Sensors unavailable",24,Muted,true,TextAnchor.MiddleCenter);
            Panel(surround,321,63,1,294,Line);
            Text(surround,337,60,239,34,"SENSORS  /  2.5 m",18,Muted,true);
            for (int i=0;i<ParkingViews.Length;i++)
            {
                ParkingSide side = ParkingViews[i];
                float y = 100+i*48;
                Text(surround,337,y,83,37,side.ToString(),21,Muted);
                var read = Live(surround,411,y,157,37,()=>ParkingReading(side),21,Ink,true,TextAnchor.MiddleRight);
                read.name="Parking clearance "+side;
                readings.Add(()=>read.style.color = F("core") ? ParkingColor(state.ParkingClearance(side)) : Quiet);
            }
            Live(surround,337,297,234,51,()=>!F("core") ? "No sensor data" :
                state.ParkingBlocked ? "Stopped" : state.ParkingSpeed > 0 ? V("speed") + " km/h · Reverse" : "Stationary",
                20,Ink,true);

            var instruction = Text(page,190,546,1660,53,"",22,Muted);
            ParkingControls(page);
            animation.Add(dt=>
            {
                holdHint = Mathf.Max(0,holdHint-dt);
                instruction.text = !F("core") ? "Vehicle data unavailable" : F("redFault") ? "Stop safely before continuing" :
                    F("pause") ? "Simulation paused · Release the pedal and resume the simulation" :
                    state.ParkingBlocked ? "Stop  ·  " + ParkingDetail() + "  ·  Release the pedal." :
                    state.BrakeHeld ? "Braking · Park is available once stopped" :
                    state.ThrottleHeld ? "Reversing · Keep holding to move. Release to slow down." :
                    state.ParkingSpeed > 0 ? "Slowing down  ·  Stop before selecting Park." :
                    !CameraReady() ? "Camera unavailable  ·  Check your surroundings." :
                    holdHint > 0 ? parkingConfirmation :
                    "Check your surroundings. Hold to reverse and release to slow down.";
                instruction.style.color = state.ParkingBlocked || !CameraReady() ? Amber : Muted;
                instruction.style.display = F("alerts") ? DisplayStyle.None : DisplayStyle.Flex;
            });
            animation.Add(dt=>guideSteering = Reduced ? state.ParkingSteering :
                Mathf.MoveTowards(guideSteering,state.ParkingSteering,dt * 8));
        }

        void ParkingControls(VisualElement page)
        {
            const float y = 478;
            var creep = Touch(page,190,y,242,64,"Parking creep",()=>ConfirmParkingAction("Hold to reverse. Release to slow down."),Control.Soft);
            var brake = Touch(page,447,y,165,64,"Parking brake",()=>{if(state.ParkingSpeed==0)ConfirmParkingAction("Vehicle stopped · Select Park when ready.");},Control.Soft);
            Text(creep,10,0,222,64,"Hold to reverse",23,Ink,true,TextAnchor.MiddleCenter);
            Text(brake,10,0,145,64,"Brake",23,Ink,true,TextAnchor.MiddleCenter);
            creep.tooltip = "Hold to move. Release to stop.";
            WirePedal(creep,true);
            WirePedal(brake,false);
            for (int i=-1;i<=1;i++)
            {
                string direction = i == -1 ? "left" : i == 0 ? "centre" : "right";
                int target = i;
                string action = "Park steering " + direction;
                var steer = Touch(page,657+(i+1)*162,y,150,64,action,()=>dispatch(action),Control.Soft,F("core"));
                Text(steer,3,0,144,57,i==-1 ? "Steer left" : i==0 ? "Centre" : "Steer right",21,Ink,true,TextAnchor.MiddleCenter);
                steer.tooltip = "Steer " + direction + " while reversing";
                Show(Panel(steer,42,53,66,3,Aqua,2),()=>state.ParkingSteering==target);
            }

            var chimes = Key(page,1162,y,177,64,"Park chimes","Chimes",null,Control.Soft,()=>
            {
                dispatch("Park chimes");
                ConfirmParkingAction(state.ParkingChimesMuted ? "Chimes muted · Clearance readings are still active." :
                    "Chimes on · They sound as an obstacle gets closer.");
            });
            var chimeLabel = chimes.Q<Label>();
            Show(Panel(chimes,32,53,83,3,Aqua,2),()=>!state.ParkingChimesMuted);
            var park = Key(page,1591,y,270,64,"Select Park","Select Park","vehicle",Control.Primary);
            var parkLabel = park.Q<Label>();
            readings.Add(()=>
            {
                Available(creep,state.CanCreepInReverse);
                Available(brake,F("core"));
                Available(chimes,F("core"));
                Available(park,state.CanPark);
                chimeLabel.text = state.ParkingChimesMuted ? "Muted" : "Chimes";
                chimes.tooltip = state.ParkingChimesMuted ? "Unmute proximity chimes" : "Mute proximity chimes";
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
                if (F("cameraOK"))
                {
                    Vector2 active = parkingView switch
                    {
                        ParkingSide.Rear => Car(0,-2.65f),
                        ParkingSide.Front => Car(0,2.65f),
                        ParkingSide.Left => Car(-1.45f,0),
                        _ => Car(1.45f,0)
                    };
                    Stroke(pen,Aqua,2.4f,active+P(-4,0),active+P(4,0));
                }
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
