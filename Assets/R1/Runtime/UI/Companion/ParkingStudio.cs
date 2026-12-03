using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static readonly ParkingSide[] ParkingViews = { ParkingSide.Rear, ParkingSide.Front, ParkingSide.Left, ParkingSide.Right };
        ParkingSide parkingView;
        bool selectedParkingView;
        bool rearGuides=true;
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
            if (float.IsNaN(distance)) return Amber;
            if (float.IsPositiveInfinity(distance)) return Muted;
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
            return float.IsPositiveInfinity(closest) ? state.ParkingSensorFaults==ParkingDirections.None?"No detection":"Coverage limited" : ParkingDistance(closest);
        }

        string ParkingDetail()
        {
            if (!F("core")) return "Vehicle data unavailable";
            if (!state.ParkingSensorsAvailable) return "Parking sensors offline";
            if (state.ParkingBoundaryReached) return "Edge of exercise area";
            if (state.NearestParkingDirections == ParkingDirections.None)
                return state.ParkingBlocked ? "Obstacle near the vehicle" : state.ParkingSensorFaults==ParkingDirections.None?
                    "Within sensor range of 2.5 m":"Check unmonitored sides";
            return state.ParkingBlocked ? ParkingDirection + "  ·  " + ParkingDistance(state.ClosestParkingObstacle()) : ParkingDirection;
        }

        void RearCamera(VisualElement page)
        {
            if (!selectedParkingView)
            {
                parkingView = ParkingSide.Rear;
                selectedParkingView = true;
            }

            Text(page,190,74,480,52,"Parking assist",43,Ink,true,TextAnchor.MiddleLeft,true);
            var parkingStatus=Live(page,190,123,550,31,()=>state.ParkingSensorsAvailable && !state.ParkingBlocked &&
                state.ParkingSensorFaults==ParkingDirections.None && state.NearestParkingDirections==ParkingDirections.None ?
                "Nothing detected within 2.5 m" : ParkingHeadline()+"  ·  "+ParkingDetail(),21,Muted,true);
            parkingStatus.name="Parking proximity";
            readings.Add(()=>parkingStatus.style.color=state.ParkingBlocked ? Danger :
                state.NearestParkingDirections!=ParkingDirections.None ? ParkingColor(state.ClosestParkingObstacle()) :
                !state.ParkingSensorsAvailable || state.ParkingSensorFaults!=ParkingDirections.None ? Amber : Muted);
            bool CameraReady() => state.ParkingCameraFresh;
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

            const float cameraWidth=1064,cameraHeight=379;
            var camera = SurfaceCard(page,190,156,cameraWidth,cameraHeight,true);
            camera.name="Parking camera frame";
            camera.style.overflow = Overflow.Hidden;
            var image = Box(camera,4,4,cameraWidth-8,cameraHeight-8);
            image.name="Parking live image";
            image.style.overflow = Overflow.Hidden;
            DrawParkingCamera(image,cameraWidth-8,cameraHeight-8);
            var footer = Panel(image,16,cameraHeight-60,283,39,C("#132025"),6);
            Live(footer,12,0,252,39,()=>parkingView==ParkingSide.Rear && rearGuides ?
                "Rear · projected path" : parkingView + " camera",20,Ink,true).name="Parking camera caption";
            Show(image,CameraReady);
            var disconnected = Box(camera,0,0,cameraWidth,cameraHeight);
            Drawing(disconnected,499,77,68,54,pen=>{
                Stroke(pen,Amber,2.8f,P(4,13),P(17,13),P(22,7),P(42,7),P(47,13),P(60,13),P(60,45),P(4,45),P(4,13));
                Arc(pen,32,29,9,0,360,Amber,2.6f);
                Stroke(pen,Amber,3f,P(8,49),P(56,5));
            });
            Live(disconnected,45,145,974,67,()=>!F("core")?"Vehicle data unavailable":
                state.ParkingCameraStale?"Camera image out of date":"Camera feed unavailable",42,Ink,true,TextAnchor.MiddleCenter).name="Parking camera state";
            Live(disconnected,45,220,974,57,()=>!F("core")?"Vehicle position and clearances unavailable":
                state.ParkingSensorsAvailable?"Use mirrors and look around. Available sensors are shown.":"Use mirrors and check around the vehicle.",24,Muted,false,TextAnchor.MiddleCenter);
            Show(disconnected,()=>!CameraReady());
            animation.Add(dt=>
            {
                cameraReveal = Reduced ? 1 : Mathf.MoveTowards(cameraReveal,1,dt * 3);
                image.style.opacity = cameraReveal;
            });

            var surround = SurfaceCard(page,1272,85,589,450,true);
            Live(surround,20,12,548,32,()=>CameraReady()?"SURROUND  /  TOP VIEW":
                state.ParkingSensorsAvailable?"SENSOR COVERAGE":"SURROUND UNAVAILABLE",20,Muted,true).name="Parking surround source";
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
            Live(surround,337,291,238,59,()=>state.ParkingMotionStatus,20,Ink,true).name="Parking motion state";
            Panel(surround,18,357,550,1,Line);

            var instruction = Text(page,190,546,1660,53,"",22,Muted);
            ParkingControls(surround);
            animation.Add(dt=>
            {
                holdHint = Mathf.Max(0,holdHint-dt);
                instruction.text = !F("core") ? "Vehicle data unavailable" : F("redFault") ? "Stop safely before continuing" :
                    F("pause") ? "Simulation paused · Release the pedal and resume the simulation" :
                    state.ParkingBlocked ? "Stop  ·  " + ParkingDetail() + "  ·  Release the pedal." :
                    state.BrakeHeld ? (state.ParkingStopped?"Stationary · Park available":"Braking · Park is available once stopped") :
                    state.ThrottleHeld ? "Reversing · Keep holding to move. Release to slow down." :
                    state.ParkingSpeed > 0 ? "Slowing down  ·  Stop before selecting Park." :
                    !CameraReady() ? "" :
                    holdHint > 0 ? parkingConfirmation :
                    "Check mirrors and surroundings.";
                instruction.style.color = state.ParkingBlocked || !CameraReady() ? Amber : Muted;
                instruction.style.display = F("alerts") ? DisplayStyle.None : DisplayStyle.Flex;
            });
            animation.Add(dt=>guideSteering = Reduced ? state.ParkingSteering :
                Mathf.MoveTowards(guideSteering,state.ParkingSteering,dt * 8));
        }

        void ParkingControls(VisualElement card)
        {
            var chimes=Touch(card,17,371,169,63,"Park chimes",()=>{
                dispatch("Park chimes");
                ConfirmParkingAction(state.ParkingChimesMuted?"Chimes muted · Sensors remain active.":"Proximity chimes on.");
            },Control.Soft);
            var chimeLabel=Text(chimes,4,0,159,61,"Chimes",22,Ink,true,TextAnchor.MiddleCenter);
            if(!state.TouchWorkshop)
            {
                var guides=Touch(card,202,371,369,63,"Rear guidance lines",()=>{rearGuides=!rearGuides;RequestLayout();},
                    rearGuides?Control.Selected:Control.Soft);
                var caption=Text(guides,7,0,350,61,"",22,Ink,true,TextAnchor.MiddleCenter);
                readings.Add(()=>{
                    Available(chimes,state.ParkingSensorsAvailable);
                    chimeLabel.text=state.ParkingChimesMuted?"Chimes off":"Chimes on";
                    Available(guides,state.ParkingCameraFresh && parkingView==ParkingSide.Rear);
                    caption.text=!state.ParkingCameraFresh?"Guidance unavailable":parkingView!=ParkingSide.Rear?"Rear view for guides":
                        rearGuides?"Guidance lines on":"Guidance lines off";
                });
                return;
            }
            var controls=Touch(card,194,371,181,63,"Open parking controls",()=>SetSimOpen(!simOpen),Control.Soft);
            Glyph(controls,15,19,25,"demo",Muted);
            Text(controls,45,0,126,61,"Controls",23,Ink,true,TextAnchor.MiddleCenter);
            controls.tooltip="Open steering and pedals";
            var park=Touch(card,383,371,189,63,"Select Park",()=>dispatch("Select Park"),Control.Primary);
            var parkLabel=Text(park,4,0,179,61,"Select Park",23,Base,true,TextAnchor.MiddleCenter);
            readings.Add(()=>{
                Available(chimes,state.ParkingSensorsAvailable);
                Available(park,state.CanPark);
                chimeLabel.text=state.ParkingChimesMuted?"Chimes off":"Chimes on";
                parkLabel.text=!F("core")?"Unavailable":state.CanPark?"Select Park":"Stop for Park";
            });
        }

        void DrawParkingOverhead(VisualElement host,float x,float y,float w,float h)
        {
            var overlay = Drawing(host,x,y,w,h,pen=>
            {
                bool cameraLive=state.ParkingCameraFresh;
                float scale=cameraLive?22:39;
                float centreY=cameraLive?92:h*.5f;
                Vector2 position=cameraLive?state.CameraFramePosition:Vector2.zero;
                Vector2 Point(Vector2 at) => P(w * .5f + at.x * scale,centreY - at.y * scale);
                void LineAt(float x1,float z1,float x2,float z2,Color color,float width)
                    => Stroke(pen,color,width,Point(P(x1,z1)),Point(P(x2,z2)));
                var heading = cameraLive?state.CameraFrameHeading:0;
                var forward = CockpitState.ParkingForward(heading);
                var right = CockpitState.ParkingRight(heading);
                Vector2 Car(float localX,float localZ) => Point(position + right*localX + forward*localZ);
                Vector2 Predict(float distance)
                {
                    float change = -state.CameraFrameSteering * distance * .24f;
                    return Point(position - CockpitState.ParkingForward(heading + change*.5f)*distance - CockpitState.ParkingForward(heading+change)*2.28f);
                }
                if (cameraLive)
                {
                    for (int i=-6;i<=6;i++) LineAt(i,3,i,-9.6f,C("#2a3638"),.65f);
                    for (int i=-9;i<=3;i++) LineAt(-6,i,6,i,C("#2a3638"),.65f);
                    LineAt(-1.55f,-4,-1.55f,-9.15f,Muted,1.5f);
                    LineAt(1.55f,-4,1.55f,-9.15f,Muted,1.5f);
                    LineAt(-1.55f,-9.15f,1.55f,-9.15f,Muted,1.5f);
                    Stroke(pen,A(Aqua,.76f),1.8f,Predict(0),Predict(.4f),Predict(.8f),Predict(1.2f),Predict(1.6f),Predict(2));
                    foreach(var obstacle in state.ParkingObstacles)
                    {
                        var at = Point(obstacle.Position);
                        float radius = obstacle.Radius * scale;
                        Shape(pen,C("#94634a"),at+P(0,-radius),at+P(radius,0),at+P(0,radius),at+P(-radius,0));
                        Stroke(pen,C("#dfa578"),1.4f,at+P(-2,0),at+P(2,0));
                    }
                }
                DrawVehiclePlan(pen,Car,scale);
                if (state.ParkingCameraFresh)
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
                    if (float.IsNaN(range))
                    {
                        Vector2 marker=side switch {
                            ParkingSide.Front=>Car(0,2.85f), ParkingSide.Rear=>Car(0,-2.85f),
                            ParkingSide.Left=>Car(-1.7f,0), _=>Car(1.7f,0)
                        };
                        Stroke(pen,Amber,2,marker+P(-4,-4),marker+P(4,4));
                        Stroke(pen,Amber,2,marker+P(4,-4),marker+P(-4,4));
                        continue;
                    }
                    if (float.IsInfinity(range)) continue;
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
