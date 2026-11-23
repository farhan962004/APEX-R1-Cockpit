using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator MapJourney()
        {
            var model = player.State;
            PathThrough("Settings", "System information", "Demo controls", "Reset simulation", "Reset", "Navigation");
            yield return new WaitForEndOfFrame();
            var pad = player.Cabin.Root.Q<VisualElement>("Map surface");
            var ridge = Find("Map pin Ridge Overlook");
            Check(pad != null && pad.Contains(ridge) && pad.Q<Button>("Map pin APEX Test Circuit") != null &&
                pad.Q<Button>("Map pin Circuit Approach") != null, "Parked survey exposes all three mapped places");
            var point = ridge.worldBound.center;
            var hit = ridge.panel.Pick(point);
            Check(hit == ridge || hit != null && ridge.Contains(hit), "The Ridge pin is visible above the pan surface");
            Pointer(hit, EventType.MouseDown, point);
            yield return null;
            Pointer(pad, EventType.MouseDrag, point + new Vector2(52, 22));
            Pointer(pad, EventType.MouseUp, point + new Vector2(52, 22));
            Check(model.Destination == GroundsStop.Places[0], "Dragging over a pin pans without selecting it");
            Pointer(hit, EventType.MouseDown, point);
            yield return null;
            Pointer(pad, EventType.MouseUp, point);
            yield return null;
            Check(model.Destination == GroundsStop.Places[1] && !model.Flag("guide") &&
                player.Cabin.Root.Q<Label>("Roadbook instruction").text == "Ridge Overlook",
                "A parked pin previews the surveyed destination and waits for explicit guidance");
            yield return new WaitForSecondsRealtime(.32f);
            yield return new WaitForEndOfFrame(); Shot(1, "Map surveyed places");
            Tap("Search places");
            Check(player.Cabin.Root.Q<Button>("Find R") == null && player.Cabin.Root.Q<Button>("Place Ridge Overlook") != null,
                "Saved destinations are ready before the touch keyboard opens");
            PathThrough("Destination query", "Find R", "Find I", "Hide keyboard");
            Check(player.Cabin.Root.Q<Button>("Find R") == null && player.Cabin.Root.Q<Button>("Place Ridge Overlook") != null &&
                player.Cabin.Root.Q<Button>("Place APEX Test Circuit") == null, "Closing the keyboard retains the place filter");
            PathThrough("Close search", "Home", "Engine control");
            while (model.Starting) yield return null;
            PathThrough("Navigation", "Start route", "Simulation strip", "Sim Drive", "Sim Close", "Navigation");
            Check(model.Flag("guide") && model.Destination == GroundsStop.Places[1] &&
                player.Cabin.Root.Q<Button>("Map pin Ridge Overlook") == null &&
                player.Cabin.Root.Q<Label>("Roadbook instruction").text == model.Get("nextTurn"),
                "In Drive the roadbook and driver share the next turn and destination editing closes");
            yield return new WaitForSecondsRealtime(.34f);
            yield return new WaitForEndOfFrame(); Shot(1, "Navigation live roadbook");
            PathThrough("Settings", "System information", "Demo controls", "Reset simulation", "Reset");
            PathThrough("Settings", "System information", "Demo controls", "Track timing", "Position at Quarry", "Navigation");
            Check(!model.OnMappedRoadNetwork && !player.Cabin.Root.Q<Button>("Start route").enabledInHierarchy &&
                player.Cabin.Root.Q<VisualElement>("Vehicle map marker").style.display.value == DisplayStyle.None,
                "Quarry lies outside the road survey and cannot produce a local position or road route");
            model.Press("Start route");
            Check(!model.Flag("guide"), "The state model also rejects start outside the road survey");
        }
    }
}
