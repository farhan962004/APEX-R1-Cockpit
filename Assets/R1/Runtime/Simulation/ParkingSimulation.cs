using System;
using UnityEngine;

namespace Apex.R1
{
    internal enum ParkingSide { Rear, Front, Left, Right }
    [Flags]
    internal enum ParkingDirections { None=0, Rear=1, Front=2, Left=4, Right=8 }

    internal readonly struct ParkingObstacle
    {
        internal readonly Vector2 Position;
        internal readonly float Radius, Height;
        internal ParkingObstacle(float x,float z,float radius,float height)
        {
            Position = new Vector2(x,z);
            Radius = radius;
            Height = height;
        }
    }

    public sealed partial class CockpitState
    {
        internal const float ParkingHalfWidth = .99f, ParkingHalfLength = 2.28f, ParkingSensorReach = 2.5f;
        internal const float ParkingChimeRange = 1.65f, ParkingStopRange = .42f;
        static readonly ParkingObstacle[] BayObstacles =
        {
            new(-1.85f,-4.9f,.22f,.75f), new(1.85f,-4.9f,.22f,.75f),
            new(-1.85f,-7.8f,.22f,.75f), new(1.85f,-7.8f,.22f,.75f),
            new(-1.15f,-9.3f,.36f,.78f), new(0,-9.3f,.36f,.78f), new(1.15f,-9.3f,.36f,.78f),
            new(4.6f,.9f,.4f,.85f), new(-4.6f,1.8f,.4f,.85f)
        };
        static readonly ParkingObstacle[] OffsetObstacles =
        {
            new(-1.65f,-4.2f,.35f,.82f), new(1.1f,-6.7f,.45f,.9f),
            new(-2.85f,-7.7f,.28f,.74f), new(2.85f,-8.2f,.28f,.74f),
            new(0,-9.4f,.38f,.8f), new(-4.6f,1.8f,.4f,.85f)
        };

        internal bool ParkingActive => Scene == "reverse" && Get("gear") == "R";
        internal bool CanCreepInReverse => ParkingActive && Flag("core") && Flag("engine") && !Flag("redFault") && !Flag("pause");
        internal float ParkingSpeed { get; private set; }
        internal Vector2 ParkingPosition { get; private set; }
        internal float ParkingHeading { get; private set; }
        internal int ParkingSteering { get; private set; }
        internal bool ParkingOffsetCourse { get; private set; }
        internal bool ParkingChimesMuted { get; private set; }
        internal bool ParkingBlocked { get; private set; }
        internal bool ParkingBoundaryReached { get; private set; }
        internal bool ParkingSensorsAvailable => Flag("core") && Scene == "reverse";
        readonly float[] parkingClearances = new float[4];
        float closestParkingRange = float.PositiveInfinity;
        ParkingDirections closestParkingDirections;
        internal ParkingDirections NearestParkingDirections => ParkingSensorsAvailable ? closestParkingDirections : ParkingDirections.None;
        internal ParkingObstacle[] ParkingObstacles => ParkingOffsetCourse ? OffsetObstacles : BayObstacles;
        internal static Vector2 ParkingForward(float angle) => new(Mathf.Sin(angle),Mathf.Cos(angle));
        internal static Vector2 ParkingRight(float angle) => new(Mathf.Cos(angle),-Mathf.Sin(angle));

        void ResetParking(bool fullReset = false)
        {
            ParkingPosition = Vector2.zero;
            ParkingHeading = ParkingSpeed = 0;
            ParkingSteering = 0;
            ParkingBlocked = false;
            ParkingBoundaryReached = false;
            ThrottleHeld = BrakeHeld = false;
            if (fullReset)
            {
                ParkingOffsetCourse = false;
                ParkingChimesMuted = false;
            }
            UpdateParkingSensors();
        }

        internal float ParkingClearance(ParkingSide side) => ParkingSensorsAvailable ? parkingClearances[(int)side] : float.NaN;
        internal float ClosestParkingObstacle() => ParkingSensorsAvailable ? closestParkingRange : float.NaN;

        void UpdateParkingSensors()
        {
            var right = ParkingRight(ParkingHeading);
            var forward = ParkingForward(ParkingHeading);
            closestParkingRange = float.PositiveInfinity;
            closestParkingDirections = ParkingDirections.None;
            for (int i=0; i<parkingClearances.Length; i++)
            {
                float clearance = MeasureParkingClearance((ParkingSide)i,right,forward);
                parkingClearances[i] = clearance;
                closestParkingRange = Mathf.Min(closestParkingRange,clearance);
            }
            if (float.IsPositiveInfinity(closestParkingRange)) return;
            // If two sensors have the same displayed decimetre, acknowledge both directions.
            int nearestDecimetre = Mathf.RoundToInt(closestParkingRange * 10);
            for (int i=0; i<parkingClearances.Length; i++)
                if (!float.IsPositiveInfinity(parkingClearances[i]) && Mathf.RoundToInt(parkingClearances[i]*10)==nearestDecimetre)
                    closestParkingDirections |= (ParkingDirections)(1 << i);
        }

        float MeasureParkingClearance(ParkingSide side,Vector2 right,Vector2 forward)
        {
            float nearest = float.PositiveInfinity;
            foreach (var obstacle in ParkingObstacles)
            {
                var offset = obstacle.Position - ParkingPosition;
                float x = Vector2.Dot(offset,right), z = Vector2.Dot(offset,forward);
                bool lateral = side is ParkingSide.Left or ParkingSide.Right;
                float along = side switch { ParkingSide.Rear => -z, ParkingSide.Front => z, ParkingSide.Left => -x, _ => x };
                float across = Mathf.Abs(lateral ? z : x);
                float acrossLimit = (lateral ? ParkingHalfLength : ParkingHalfWidth) + .45f + obstacle.Radius;
                float edge = lateral ? ParkingHalfWidth : ParkingHalfLength;
                if (along > edge && across <= acrossLimit)
                {
                    float corner = Mathf.Max(0,across - (lateral ? ParkingHalfLength : ParkingHalfWidth));
                    float gap = Mathf.Sqrt((along-edge)*(along-edge) + corner*corner) - obstacle.Radius;
                    nearest = Mathf.Min(nearest,Mathf.Max(0,gap));
                }
            }
            return nearest <= ParkingSensorReach ? nearest : float.PositiveInfinity;
        }

        bool ParkingAction(string name)
        {
            if (!ParkingActive) return false;
            switch (name)
            {
                case "Park steering left": ParkingSteering = -1; return true;
                case "Park steering centre": ParkingSteering = 0; return true;
                case "Park steering right": ParkingSteering = 1; return true;
                case "Park chimes": ParkingChimesMuted = !ParkingChimesMuted; return true;
                case "Park reset":
                case "Park lined bay":
                case "Park offset cones":
                    if (CanPark)
                    {
                        if (name != "Park reset") ParkingOffsetCourse = name == "Park offset cones";
                        ResetParking();
                        Set("speed","0");
                        Flag("moving",false);
                    }
                    return true;
                default: return false;
            }
        }

        void StepParking(float dt)
        {
            bool canMove = CanCreepInReverse;
            if (!canMove) ThrottleHeld = false;
            bool pull = canMove && ThrottleHeld && !BrakeHeld;
            if (!pull) { ParkingBlocked = false; ParkingBoundaryReached = false; }
            ParkingSpeed = Mathf.MoveTowards(ParkingSpeed,pull ? 1.38f : 0,dt * (BrakeHeld || !canMove ? 4.5f : pull ? 1.2f : 2.3f));
            float distance = ParkingSpeed * dt;
            float heading = ParkingHeading - ParkingSteering * distance * .24f;
            Vector2 next = ParkingPosition - ParkingForward((ParkingHeading + heading) * .5f) * distance;
            if (distance > 0 && !ParkingPoseClear(next,heading,out bool boundary))
            {
                ParkingSpeed = 0;
                distance = 0;
                ParkingBlocked = true;
                ParkingBoundaryReached = boundary;
            }
            else if (distance > 0)
            {
                ParkingPosition = next;
                ParkingHeading = heading;
                RecordTravel(distance);
                UpdateParkingSensors();
            }
            SampleTripPhysics(dt, ParkingSpeed * 3.6, ParkingSpeed * 3.6, distance);
            Flag("moving",ParkingSpeed > 0);
            Set("speed",Math.Round(ParkingSpeed * 3.6f,MidpointRounding.AwayFromZero).ToString(Invariant));
        }

        bool ParkingPoseClear(Vector2 position,float angle,out bool boundary)
        {
            // Include the vehicle's footprint and keep the exercise inside the paddock.
            boundary = Mathf.Abs(position.x) > 4.6f || position.y < -8.3f || position.y > 3.5f;
            if (boundary) return false;
            Vector2 forward = ParkingForward(angle), right = ParkingRight(angle);
            foreach (var obstacle in ParkingObstacles)
            {
                Vector2 offset = obstacle.Position - position;
                float x = Mathf.Max(0,Mathf.Abs(Vector2.Dot(offset,right)) - ParkingHalfWidth);
                float z = Mathf.Max(0,Mathf.Abs(Vector2.Dot(offset,forward)) - ParkingHalfLength);
                if (x*x + z*z < (obstacle.Radius + .16f)*(obstacle.Radius + .16f)) return false;
            }
            return true;
        }
    }
}
