using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator CabinLightJourney()
        {
            var model = player.State;
            bool previousClock = player.FilmClock;
            player.FilmClock = true;
            PathThrough("Settings", "System information", "Demo controls", "Reset simulation", "Reset", "Open apps", "Cabin lighting");
            Check(model.Scene == "cabinLighting" && model.CanTuneLighting, "Lighting opens from the app library in Park");
            Tap("Cockpit back");
            Check(model.Scene == "apps", "Lighting returns to its real launcher");
            PathThrough("Home", "Home page Cabin", "Home cabin lighting", "Ambient preset Ember");
            var slider = player.Cabin.Root.Q<VisualElement>("Cabin brightness slider");
            yield return new WaitForEndOfFrame();
            Vector2 point = slider.LocalToWorld(new Vector2(13 + .74f * (slider.layout.width - 26), slider.layout.height / 2));
            Pointer(slider, EventType.MouseDown, point); Pointer(slider, EventType.MouseUp, point);
            player.Cabin.Refresh();
            Check(model.Get("ambientPreset") == "Ember" && model.AmbientLevel == 74, "Physical slider sets a one-percent brightness value");
            slider = player.Cabin.Root.Q<VisualElement>("Cabin brightness slider");
            using (var key = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = KeyCode.LeftArrow }))
            { key.target = slider; slider.SendEvent(key); }
            player.Cabin.Refresh();
            Check(model.AmbientLevel == 73, "Arrow key trims brightness one percent");
            for (int frame = 0; frame < 30; frame++) yield return null;
            var dash = player.Cabin.Root.Q<Image>("Cabin emission dash");
            Check(dash.image != null && dash.tintColor.r > dash.tintColor.b && dash.tintColor.a > .60f, "The parked photo receives the selected warm dashboard emission");
            var photo=player.Cabin.Root.Q<Image>("APEX cabin trim study");
            foreach(string name in new[]{"Dashboard","Doors","Footwells"})
                Check(photo.worldBound.Contains(Find("Cabin zone marker "+name).worldBound.center),"The "+name+" hotspot is inside the registered photograph");
            yield return new WaitForEndOfFrame(); Shot(1, "Lighting Ember interior");
            Tap("Cabin zone marker Doors");
            for (int frame = 0; frame < 30; frame++) yield return null;
            Check(player.Cabin.Root.Q<Image>("Cabin emission doors").tintColor.a < .01f &&
                player.Cabin.Root.Q<Image>("Cabin emission dash").tintColor.a > .60f, "Door strips dim independently of the dashboard");
            Tap("Cabin ambience power");
            for (int frame = 0; frame < 30; frame++) yield return null;
            Check(player.Cabin.Root.Q<Image>("Cabin emission dash").tintColor.a < .01f, "Master Off removes ambient light");
            Check(model.AmbientLevel == 73 && model.AmbientOutputLevel == 0 &&
                player.Cabin.Root.Q<Label>("Cabin ambient output").text.Contains("Off"), "Saved brightness is independent of actual output");
            Tap("Ambient preset Glacier"); model.SetAmbientBrightness(37);
            Check(model.AmbientOutputLevel == 0 && model.AmbientLevel==37 && !model.Flag("ambientPower"),
                "Preparing a preset and dim level while off keeps the cabin dark");
            Tap("Ambient preset Ember"); model.SetAmbientBrightness(73); player.Cabin.Refresh();
            yield return new WaitForEndOfFrame(); Shot(1, "Lighting unlit interior");
            PathThrough("Cabin reading tab", "Passenger reading lamp", "Simulation strip", "Sim Signals", "Sim Toggle driver door", "Sim Close");
            Check(model.Flag("passengerReading") && !model.Flag("driverReading") && model.IsTelltaleLit("door") && model.CourtesyLit,
                "The vehicle door signal triggers the courtesy light with ambience off");
            for (int frame = 0; frame < 26; frame++) yield return null;
            var passenger = player.Cabin.Root.Q<Image>("Cabin emission passenger");
            Check(passenger.tintColor.a > .95f && passenger.tintColor.r > passenger.tintColor.b &&
                player.Cabin.Root.Q<Image>("Cabin emission driver").tintColor.a < .01f, "Only the selected warm reading lamp is lit");
            yield return new WaitForEndOfFrame(); Shot(1, "Lighting courtesy and passenger");
            PathThrough("Door courtesy lamps", "Simulation strip", "Sim Signals", "Sim Toggle driver door", "Sim Close", "Cabin ambience tab", "Cabin ambience power");
            Check(!model.CourtesyLit && !model.Flag("door") && !model.Flag("ambientCourtesy"), "The closed door and disabled courtesy mode are independent");
            PathThrough("Open driver profile", "Use guest", "Home", "Open apps", "Cabin lighting", "Ambient preset Glacier");
            Check(model.Get("ambientPreset") == "Glacier" && model.AmbientLevel == 55, "A guest gets independent cabin settings");
            PathThrough("Open driver profile", "Return to Robert", "Home", "Open apps", "Cabin lighting");
            Check(model.Get("ambientPreset") == "Ember" && model.AmbientLevel == 73 && !model.Flag("ambientDoors") && !model.Flag("ambientCourtesy"),
                "Returning to the owner restores the palette, brightness, zones and courtesy preference");

            PathThrough("Home", "Engine control");
            while (model.Starting) yield return null;
            PathThrough("Open apps", "Cabin lighting", "Simulation strip", "Sim Drive", "Sim Close");
            Check(!model.CanTuneLighting && player.Cabin.Root.Q<Button>("Ambient preset Glacier") == null &&
                player.Cabin.Root.Q<VisualElement>("Cabin brightness slider") == null, "Drive keeps only brief lighting controls");
            model.Press("Ambient preset Glacier"); model.Press("Ambient dashboard");
            Check(model.Get("ambientPreset") == "Ember" && model.Flag("ambientDash"), "Commands enforce the same driving restriction");
            PathThrough("Cabin light dimmer", "Passenger reading lamp");
            Check(model.AmbientLevel == 63 && model.Flag("passengerReading"), "Passenger reading and one-step dimming remain operable in Drive");
            yield return new WaitForEndOfFrame(); Shot(1, "Lighting driving controls");
            PathThrough("Simulation strip", "Sim Drive", "Sim Parking", "Sim Close", "Select Park");
            Check(model.VerifiedPark && model.Scene == "cabinLighting", "Park restores the interrupted lighting app after Reverse");
            player.FilmClock = previousClock;
        }
    }
}
