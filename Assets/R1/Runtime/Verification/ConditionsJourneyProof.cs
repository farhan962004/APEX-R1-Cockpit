using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator ConditionsJourney()
        {
            var model = player.State;
            void RoadConditions(params string[] controls)
            {
                PathThrough("Settings", "System information", "Demo controls", "Road scenario");
                PathThrough(controls);
            }
            VisualElement HomePage(string title) => player.Cabin.Root.Q<VisualElement>("Home content " + title);

            PathThrough("Settings", "System information", "Demo controls", "Reset simulation", "Reset");
            Check(model.WeatherFresh && !model.Raining && !model.HasSurfaceReport, "Clear station sample is independent of track surface");
            var overview = HomePage("Overview");
            Check(overview.Q<Button>("Plan route") != null && overview.Q<Button>("Widget Now playing") == null &&
                overview.Q<Button>("Widget Climate") == null, "Departure has a destination and avoids duplicating the dock");
            Tap("Home page Journey");
            Check(HomePage("Journey").Q<Button>("Widget Weather") == null, "Clear weather stays out of Journey");
            Tap("Home journey details");
            Check(model.Scene == "nav" && player.Cabin.Root.Q<Button>("Place Ridge Overlook") != null,
                "Find destination opens the parked touch search directly");

            RoadConditions("Rain · 12°C");
            Check(model.WeatherFresh && model.Raining && !model.HasSurfaceReport, "Rain alone supplies no pavement reading");
            PathThrough("Home", "Home page Journey", "Widget Weather");
            Check(model.Scene == "weather" && model.AmbientText == "12°C", "The relevant journey tile opens the station observation");
            yield return new WaitForEndOfFrame(); Shot(1, "Conditions station rain");
            RoadConditions("Age weather report");
            PathThrough("Home", "Home page Journey");
            Check(!model.WeatherFresh && model.AmbientText == "—" && HomePage("Journey").Q<Button>("Widget Weather") == null,
                "An expired observation leaves Journey and stops claiming a current temperature");
            RoadConditions("Marshal surface report", "Station offline");
            PathThrough("Home", "Home page Journey", "Widget Weather");
            Check(!model.WeatherOnline && model.SurfaceReportFresh && model.Scene == "weather",
                "An independent marshal report survives a weather-station outage");
            yield return new WaitForEndOfFrame(); Shot(1, "Conditions independent surface");
            RoadConditions("Clear · 18°C", "Marshal surface report");
            PathThrough("Settings", "Display & units", "Temperature °F", "Outside conditions");
            Check(model.AmbientText == "64°F" && !model.HasSurfaceReport && model.WeatherFresh,
                "Restored station respects the selected unit without inventing a surface report");

            PathThrough("Home", "Home page Overview", "Engine control");
            while (model.Starting) yield return null;
            PathThrough("Plan route", "Search places", "Place Ridge Overlook", "Start route");
            RoadConditions("Drive · 60 km/h");
            RoadConditions("Reach destination");
            RoadConditions("Park vehicle");
            PathThrough("Home", "Plan route");
            Check(model.Scene == "tripReport" && player.Cabin.Root.Q<Label>("Trip destination").text == "Ridge Overlook" &&
                model.Get("tripDistance") == "0.9 km", "The parked Ridge arrival shows the full 900 m drive, including staged distance");
            PathThrough("Navigation", "New destination", "Place Circuit Approach", "Start route", "Open apps", "Trip summary");
            Check(model.Scene == "tripReport" && player.Cabin.Root.Q<Label>("Trip destination").text == "Circuit Approach",
                "The next trip and its route button feature the active destination ahead of the last completed one");
            yield return new WaitForEndOfFrame(); Shot(1, "Trip second route");
        }
    }
}
