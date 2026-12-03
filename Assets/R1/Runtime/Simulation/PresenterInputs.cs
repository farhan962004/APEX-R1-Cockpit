using System;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        internal bool TouchWorkshop { get; set; }

        internal bool StoppedInNeutral => InstrumentFeedAvailable && Get("gear")=="N" && Get("speed")=="0" && !Flag("moving");

        internal string PresenterBlock(string command)
        {
            if (Scene == "startup") return "Enter the cockpit first.";
            if (command == "Restore parked data") return InstrumentFeedAvailable ? "The instrument feed is available." : "";
            if (command == "Align displays") return CanUseAlignment ? "" : "Select Park and clear active warnings.";
            if (command == "Incoming call") return CanSimulateIncomingCall ? "" : "Connect a phone and finish any current call.";
            if (command is "Pause / resume" or "Simulated engine sound") return "";
            if (!InstrumentFeedAvailable) return "Restore the instrument feed first.";
            bool paused = Flag("pause");
            if (command is "Slower" or "Faster" or "Hold" or "Approach")
            {
                if (!LiveDrive || paused || HasStopWarning) return "Select live Drive, resume and clear stop warnings.";
                if (command == "Approach" && (!Flag("guide") || !PositionAvailable)) return "Start a route and restore GPS.";
            }
            if (command == "Neutral" && (paused || Starting || ParkingActive || (!VerifiedPark && !CanPark) || StoppedInNeutral))
                return "Stop the car and leave Reverse before selecting Neutral.";
            if (command == "Set arrival" && (!Flag("guide") || !PositionAvailable || paused || ParkingActive))
                return "Start road guidance with working GPS.";
            if (command is "Stage cold start" or "Stage warm restart")
                return CanStageColdStart ? "" : "Stop the engine in Park.";
            if (command is "Command test" or "Release lamps")
                return !VerifiedPark || (command == "Command test") == Flag("lampTest") ? "Use the lamp check in Park." : "";
            if (command == "Toggle driver door" && !VerifiedPark && !Flag("door")) return "Select Park to open the door.";
            if (command == "Drive · 60 km/h" && (paused || !VerifiedPark || !Flag("engine") || HasStopWarning ||
                !PositionAvailable || !OnMappedRoadNetwork || (!Flag("guide") && ForwardRouteIssue.Length != 0)))
                return "Start the engine in Park on the mapped road with valid GPS.";
            if (command is "Position on public road" or "Position at APEX" or "Position at Quarry" or "Load track setup")
                return CanStageCircuitPosition && !paused && !HasStopWarning ? "" : "Select Park with GPS and finish any active timing.";
            if (command == "Timing pulse" && !TimingPulseAvailable) return "Arm timing at the selected circuit first.";
            if (command == "GPS unavailable" && !PositionAvailable) return "GPS is already unavailable.";
            if (command == "Restore GPS" && PositionAvailable) return "GPS already has a fix.";
            if (command == "Age weather report" && !WeatherFresh) return "Load a fresh weather reading first.";
            if (command == "Station offline" && !WeatherOnline) return "The station is already offline.";
            if (command == "Parking brake" && !VerifiedPark && !Flag("parkLamp")) return "Select Park before setting the brake.";
            if (command.StartsWith("Park ", StringComparison.Ordinal) || command == "Camera signal")
            {
                if (!ParkingActive) return "Select Reverse to use the parking rig.";
                if (command is "Park reset" or "Park lined bay" or "Park offset cones") return CanPark ? "" : "Bring the car to a stop first.";
                if (command == "Park freeze camera" && !Flag("cameraOK")) return "Restore the camera feed first.";
            }
            return "";
        }

        internal bool ApplyPresenterInput(string command)
        {
            if (PresenterBlock(command).Length != 0) return false;
            if (command.StartsWith("Lamp ", StringComparison.Ordinal))
            {
                string lamp = command.Substring(5);
                if (lamp is not ("abs" or "airbag" or "mil" or "battery" or "brake" or "tpms" or "esc" or "hot" or "passenger")) return false;
                Flag(lamp, !Flag(lamp));
                if(lamp=="hot")SetCoolantTelltaleOnly(Flag("hot"));
                Refresh(); return true;
            }
            if (command.StartsWith("Park ", StringComparison.Ordinal) || command == "Camera signal")
                return ParkingAction(command);
            switch (command)
            {
                case "Neutral": return ApplySignal("vehicleBench", "N");
                case "Incoming call": return SimulateIncomingCall();
                case "Align displays": if(DisplayFitOpen) SetDisplayFit(false); else OpenPresenterAlignment(); return true;
                case "Pause / resume": SetPedals(false, false); return ApplySignal("roadBench", command);
                case "Core data lost": case "Oil temp 125°C": return ApplySignal("faults", command);
                case "Age weather report": case "Station offline": case "Marshal surface report":
                    return ApplySignal("roadBench", command);
                case "Drive · 60 km/h":
                    if (!ApplySignal("roadBench", command)) return false;
                    Scene = CurrentVersionOf(Scene);
                    return true;
                case "Set arrival":
                    if (LiveDrive) return Operate("Approach");
                    ApplySignal("roadBench", "Reach destination"); Scene = CurrentVersionOf(Scene); return true;
                case "Position on public road": case "Position at APEX": case "Position at Quarry": case "Load track setup":
                    ApplySignal("trackBench", command); Scene = CurrentVersionOf(Scene); return true;
                case "Parking brake": return ApplySignal("lighting", command);
                case "Simulated engine sound": case "Fuel sample": return DriveAction(command);
                case "Simulate startup failure":
                    Scene = "lampTest"; ApplyInteraction(command); Refresh(); return true;
                default: return Operate(command);
            }
        }

        internal bool StopFromPresenter()
        {
            if (!VerifiedPark || Starting || !Flag("engine") || Flag("pause")) return false;
            string task = Scene;
            ApplySignal("stop", "Stop engine");
            Scene = CurrentVersionOf(task == "stop" ? "home" : task);
            return !Flag("engine");
        }
    }
}
