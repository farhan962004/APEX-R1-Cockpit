using System;
using System.Collections.Generic;

namespace Apex.R1
{
    // The two fictional circuit surveys ship with the cockpit and work offline.
    internal sealed class CircuitDefinition
    {
        internal readonly string Id, Name, Locality, SurveyResource;
        internal readonly int LengthMetres;
        internal readonly float SectorTwo, SectorThree;
        internal readonly GroundsStop RoadDestination;

        internal CircuitDefinition(string id, string name, string locality, int lengthMetres,
            float sectorTwo, float sectorThree, string surveyResource, GroundsStop roadDestination)
        {
            Id = id;
            Name = name;
            Locality = locality;
            LengthMetres = lengthMetres;
            SectorTwo = sectorTwo;
            SectorThree = sectorThree;
            SurveyResource = surveyResource;
            RoadDestination = roadDestination;
        }
    }

    internal static class CircuitDirectory
    {
        internal static readonly CircuitDefinition Apex = new CircuitDefinition("apex", "APEX Test Circuit", "North paddock",
            1800, .31076f, .69886f, "circuit-line", GroundsStop.Places[0]);
        internal static readonly CircuitDefinition Quarry = new CircuitDefinition("quarry", "Quarry Club Circuit", "Quarry paddock",
            2350, .358f, .684f, "quarry-line", null);
        internal static readonly IReadOnlyList<CircuitDefinition> Saved = Array.AsReadOnly(new[] { Apex, Quarry });
    }

    public sealed partial class CockpitState
    {
        CircuitDefinition positionCircuit;
        internal CircuitDefinition SelectedCircuit { get; private set; } = CircuitDirectory.Apex;
        internal CircuitDefinition NearbyCircuit => PositionAvailable ? positionCircuit : null;
        internal bool AtSelectedCircuit => NearbyCircuit == SelectedCircuit;
        internal bool CanStageCircuitPosition => VerifiedPark && PositionAvailable && !Starting &&
            Get("session") != "Armed" && Get("session") != "Timing";

        // A selected survey does not supply a vehicle position. Only mapped travel or the operator's
        // explicit position fixture can place the car inside a known course in this simulation.
        void LocateOnRoadRoute()
        {
            if (!PositionAvailable) return;
            const double paddockApproachMetres = 45;
            positionCircuit = Destination == CircuitDirectory.Apex.RoadDestination &&
                RouteMetres >= Destination.Metres - paddockApproachMetres ? CircuitDirectory.Apex : null;
        }

        bool HandleCircuitCommand(string action)
        {
            if (Scene == "trackBench")
            {
                if (action == "Load track setup")
                {
                    if (!CanStageCircuitPosition) return true;
                    positionCircuit = SelectedCircuit = CircuitDirectory.Apex;
                    return false; // The existing fixture also supplies ignition, transmission and drive mode.
                }
                if (action is "Position on public road" or "Position at APEX" or "Position at Quarry")
                {
                    if (CanStageCircuitPosition) {
                        positionCircuit = action == "Position at APEX" ? CircuitDirectory.Apex :
                            action == "Position at Quarry" ? CircuitDirectory.Quarry : null;
                        LastValidFixUtc = DateTime.UtcNow;
                        Refresh();
                    }
                    return true;
                }
            }
            if (Scene != "track" || !VerifiedPark || Get("session") != "Idle") return false;
            foreach (var circuit in CircuitDirectory.Saved)
            {
                if (action == "Select circuit " + circuit.Id)
                {
                    SelectedCircuit = circuit;
                    Refresh();
                    return true;
                }
            }
            if (action == "Route to circuit")
            {
                if (SelectedCircuit.RoadDestination != null && !Flag("guide") && SelectDestination(SelectedCircuit.RoadDestination))
                    Scene = CurrentVersionOf("nav");
                return true;
            }
            return false;
        }
    }
}
