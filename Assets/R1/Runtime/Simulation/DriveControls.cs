using System;

namespace Apex.R1
{
    public sealed class GroundsStop
    {
        public readonly string Name, Area, SearchTerms;
        public readonly int Metres, Legs;
        GroundsStop(string name, string area, string terms, int metres, int legs)
        {
            Name = name; Area = area; SearchTerms = terms; Metres = metres; Legs = legs;
        }
        // These endpoints correspond to successive legs of Studio/grounds-route.json.
        public static readonly GroundsStop[] Places = {
            new GroundsStop("APEX Test Circuit", "North paddock", "track circuit paddock", 2400, 3),
            new GroundsStop("Ridge Overlook", "Ridge Road", "viewpoint ridge lookout", 900, 1),
            new GroundsStop("Circuit Approach", "East bank", "east bank approach entry", 1700, 2)
        };
        public bool Matches(string query) =>
            (Name + " " + Area + " " + SearchTerms).IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public sealed partial class CockpitState
    {
        public GroundsStop Destination { get; private set; } = GroundsStop.Places[0];
        public double? SpeedTarget { get; private set; }
        bool approaching;
        GroundsStop lastCompletedStop;
        double roadPoseMetres, routeOriginMetres, lastRouteLength;
        internal double RouteOrigin => Flag("guide") || Flag("arrived") ? routeOriginMetres : MapMetres;
        internal double PlannedMetres => Math.Max(0,Destination.Metres-RouteOrigin);
        internal float RouteProgress => PlannedMetres>0 ? (float)Math.Clamp((RouteMetres-RouteOrigin)/PlannedMetres,0,1) : 0;
        internal string ForwardRouteIssue => ForwardRouteIssueFor(Destination);
        internal string ForwardRouteIssueFor(GroundsStop destination) => destination==null ? "No road approach mapped" :
            !OnMappedRoadNetwork ? "Outside the APEX road survey" :
            destination.Metres < MapMetres-3 ? "Return direction outside this survey" :
            destination.Metres <= MapMetres+3 ? "Already at this destination" : "";
        internal string PlaceDistance(GroundsStop place)
        {
            if(!OnMappedRoadNetwork || !PositionAvailable)return "—";
            double remaining=place.Metres-MapMetres;
            return remaining < -3 ? "No return route" : remaining <= 3 ? "Here" : RouteDistance(remaining);
        }
        void BeginRoadGuidance()
        {
            routeOriginMetres=RouteMetres=MapMetres;
            Set("trip",Destination.Name);
            RememberRoadDestination();
        }
        public bool CanPark => InstrumentFeedAvailable && !Flag("park") && (ParkingActive ? ParkingStopped : Get("speed") == "0" && !Flag("moving"));
        internal bool OnMappedRoadNetwork => positionCircuit == null || positionCircuit.RoadDestination != null;
        public bool SelectDestination(GroundsStop stop)
        {
            if (!VerifiedPark || !PositionAvailable || Flag("guide") || stop == null || Array.IndexOf(GroundsStop.Places, stop) < 0) return false;
            Destination = stop; RouteMetres = 0; Flag("arrived", false); Refresh(); return true;
        }
        public string RouteDistance(double metres) => Get("distanceUnit") == "Miles"
            ? (metres / 1609.344).ToString("0.0", Invariant) + " mi"
            : (metres / 1000).ToString("0.0", Invariant) + " km";

        public string NavigationDistance(double metres)
        {
            bool imperial = Get("distanceUnit") == "Miles";
            if (metres >= (imperial ? 160.9344 : 1000)) return RouteDistance(metres);
            double value = imperial ? metres / .3048 : metres;
            double rounded = 10 * Math.Round(Math.Max(0,value) / 10, MidpointRounding.AwayFromZero);
            return rounded.ToString("0",Invariant) + (imperial ? " ft" : " m");
        }

        // The operator can change vehicle signals without navigating the companion away from its current app.
        bool ApplySignal(string source, string command)
        {
            var page = Scene;
            Scene = source;
            ApplyInteraction(command);
            Scene = page;
            if (page == "reverse" && command == "Park vehicle" && VerifiedPark) ReturnFromReverse();
            if (command == "Restore GPS" && page == "gps") Scene = Flag("guide") ? "follow" : "nav";
            Refresh();
            return true;
        }
        public bool Operate(string command)
        {
            if (Scene == "startup") return false;
            switch (command)
            {
                case "Stage cold start": return StageThermals(true);
                case "Stage warm restart": return StageThermals(false);
                case "Restore parked data":
                    return !InstrumentFeedAvailable && ApplySignal("faults", command);
                case "Start":
                    if (Starting || Flag("engine") || !VerifiedPark || HasStopWarning) return false;
                    return ApplySignal("home", "Engine control");
                case "Take control": return TakeOverDrivingSample();
                case "Resume simulation":
                    return Flag("pause") && ApplySignal("roadBench","Pause / resume");
                case "Drive":
                    if ((!VerifiedPark && !StoppedInNeutral) || !Flag("engine") || Starting || HasStopWarning) return false;
                    BeginDrive(false); return true;
                case "Reverse":
                    if((!VerifiedPark && !StoppedInNeutral) || !Flag("engine") || HasStopWarning || Starting)return false;
                    string task = Scene;
                    Scene="vehicleBench"; ApplyInteraction("R");
                    if (ParkingActive) RememberReverseTask(task);
                    return ParkingActive;
                case "Park":
                    if (!CanPark) return false;
                    return ApplySignal("roadBench", "Park vehicle");
                case "Gearbox": case "Shift up": case "Shift down":
                    if (!LiveDrive) return false;
                    return DriveAction(command == "Gearbox" ? "Change gearbox" : command);
                case "Faster": case "Slower": case "Hold":
                    if (!LiveDrive || HasStopWarning || Flag("pause")) return false;
                    double current = SpeedTarget ?? roadSpeed;
                    SpeedTarget = command == "Hold" ? (SpeedTarget.HasValue ? (double?)null : roadSpeed)
                        : Math.Clamp(current + (command == "Faster" ? 10 : -10), 0, V8Longitudinal.TopSpeedKph);
                    approaching = false; return true;
                case "Timing pulse": return EmitTimingPulse();
                case "Toggle driver door":
                    if (!VerifiedPark && !Flag("door")) return false;
                    return ApplySignal("lighting", command);
                case "Approach":
                    if (!LiveDrive || !Flag("guide") || !PositionAvailable || HasStopWarning || Flag("pause")) return false;
                    if (approaching) return true;
                    // Shorten the route for a rehearsal only. Vehicle speed and gear remain continuous.
                    double distanceToBrake = Math.Max(65, roadSpeed * roadSpeed / (2 * 2.2 * 12.96) + 15);
                    StageRouteAt(Destination.Metres - distanceToBrake);
                    approaching = true; SpeedTarget = Math.Clamp(roadSpeed, 28, 65); Refresh(); return true;
                case "Oil temp 132°C": case "Oil pressure low": case "Restore oil signals":
                case "GPS unavailable": case "Restore GPS": case "Oil sensor lost":
                    if (Flag("lampTest")) ApplySignal("lampTest", "Release lamps");
                    if (command == "Oil pressure low") { SpeedTarget = null; approaching = false; }
                    return ApplySignal("faults", command);
                case "Command test": case "Release lamps":
                    if (!VerifiedPark) return false;
                    return ApplySignal("lampTest", command);
                case "Left": case "Right": case "Off": case "Hazards": case "High beam": case "Seat belt":
                    return ApplySignal("lighting", command);
                case "Rain · 12°C": case "Clear · 18°C": return ApplySignal("roadBench", command);
                default: return false;
            }
        }

        // These are simulated vehicle movements. Stage only the untravelled part and keep the trip and odometer together.
        void StageRouteAt(double targetMetres)
        {
            if (!PositionAvailable) return;
            double target = Math.Min(targetMetres, Destination.Metres);
            if (target <= roadPoseMetres) return;
            double jump=target-roadPoseMetres;
            trip.StagedDistance += jump;
            AddTripDistance(jump);
            roadPoseMetres=RouteMetres=target;
            LocateOnRoadRoute();
            SamplePosition();
        }

        void FinishRoute()
        {
            lastCompletedStop = Destination;
            lastRouteLength = Math.Max(0,Destination.Metres-routeOriginMetres);
            trip.LastArrival = Destination;
            StageRouteAt(Destination.Metres);
            LocateOnRoadRoute();
            MapMetres = RouteMetres;
            approaching = false;
            if (SpeedTarget.HasValue) SpeedTarget = null;
            Flag("guide", false); Flag("arrived", true); Flag("hasTrip", true);
            Set("routeState", "Arrived"); Set("trip", Destination.Name); Set("leg", Destination.Area);
            Set("nextTurn", "Arrived"); Set("dRoute", RouteDistance(0));
            if (driverViewBeforeHandoff != null && Get("driverView") == "Navigate")
                Set("driverView", driverViewBeforeHandoff);
            driverViewBeforeHandoff = null;
            if (Scene == "follow" || Scene == "navActive") Scene = "arrived";
        }
    }
}

