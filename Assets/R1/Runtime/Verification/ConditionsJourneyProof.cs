using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        void CheckAppGrid()
        {
            var grid = player.Cabin.Root.Q<VisualElement>("App launcher");
            string[] actions = { "Navigation", "Media", "Phone", "Climate", "Weather app", "Track",
                "Vehicle", "Driver view", "Trip summary", "Warnings", "Assistance", "Cabin lighting" };
            Check(grid != null && grid.Query<Button>().ToList().Count == actions.Length, "The launcher has twelve unique app places");
            for(int row=0;row<2;row++)
            {
                var buttons=grid.Q("App row "+(row+1)).Query<Button>().ToList();
                Check(buttons.Count==6,"Six familiar app positions on launcher row "+(row+1));
                for(int column=0;column<buttons.Count;column++)
                {
                    var button=buttons[column];
                    Check(button.name==actions[row*6+column] && grid.Query<Button>(button.name).ToList().Count==1,
                        "Stable launcher place for "+actions[row*6+column]);
                    int labelCount=button.Query<Label>().ToList().Count;
                    Check(labelCount==(button.Q("Launcher warning count")!=null || !button.enabledSelf?2:1),
                        "Each app has one name and adds a badge only when its condition requires one");
                }
            }
        }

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
                overview.Q<Button>("Widget Climate") == null && overview.Q<Image>("R1 departure photograph")?.image != null &&
                overview.Q<Button>("Home vehicle readings") == null, "Parked Home loads the R1 artwork and a single vehicle-status entry");
            Check(overview.Q("Survey route line")==null && overview.Q("Destination map flag")!=null &&
                overview.Q<Button>("Home vehicle").style.height.value.value<=92,
                "Before ignition Home marks a suggested destination and only the vehicle status strip opens Vehicle");
            PathThrough("Open apps");
            CheckAppGrid();
            model.Set("abs","true");model.Refresh();player.Cabin.Refresh();
            Check(player.Cabin.Root.Q<Label>("Launcher warning count")?.text=="1",
                "A live secondary controller signal appears on the Warnings app without a page change");
            var cautionTone=player.Cabin.Root.Q<Label>("Launcher warning count").parent.style.backgroundColor.value;
            model.Set("brake","true");model.Refresh();player.Cabin.Refresh();
            var stopBadge=player.Cabin.Root.Q<Label>("Launcher warning count");
            Check(stopBadge?.text=="2" && stopBadge.parent.style.backgroundColor.value!=cautionTone &&
                player.Cabin.Root.Q<Button>("Warnings").tooltip.Contains("Brake system warning"),
                "The launcher promotes a brake stop warning over a concurrent ABS caution");
            model.Set("brake","false");model.Refresh();player.Cabin.Refresh();
            Check(player.Cabin.Root.Q<Label>("Launcher warning count")?.parent.style.backgroundColor.value==cautionTone,
                "Clearing a stop warning restores the surviving ABS caution colour");
            model.Set("abs","false");model.Refresh();player.Cabin.Refresh();
            Check(player.Cabin.Root.Q("Launcher warning count")==null,"The warning badge disappears when the signal clears");
            PathThrough("Warnings", "Cockpit back");
            Check(model.Scene == "apps", "Opening Warnings directly from the grid returns to Apps");
            PathThrough("Weather app", "Weather location quarry");
            Check(player.Cabin.Root.Q<Label>("Weather location name").text == CircuitDirectory.Quarry.Name &&
                player.Cabin.Root.Q<Label>("Weather reading").text == "15°C" && model.AmbientText == "18°C" &&
                model.SelectedCircuit == CircuitDirectory.Apex && model.NearbyCircuit == null,
                "A saved circuit has its own station. Browsing it changes neither vehicle position nor timing selection");
            Check(player.Cabin.Root.Q("Weather hourly outlook") != null && player.Cabin.Root.Q("Weather driving outlook") == null,
                "Park exposes the hourly outlook for the selected station");
            yield return new WaitForEndOfFrame(); Shot(1, "Weather Quarry forecast");
            Tap("Outside conditions");
            Check(player.Cabin.Root.Q<Label>("Weather location name").text == CircuitDirectory.Apex.Name,
                "The outside-temperature shortcut returns to the vehicle's regional station");
            PathThrough("Home");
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
            Tap("Weather location quarry");
            Check(player.Cabin.Root.Q<Label>("Weather reading").text == "15°C" &&
                player.Cabin.Root.Q<Label>("Weather surface report").text == "No marshal report" &&
                !model.WeatherOnline && model.SurfaceReportFresh, "A local outage and marshal bulletin do not cross over to another saved circuit");
            Tap("Weather location apex");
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
            PathThrough("Open apps", "Weather app", "Weather location quarry", "Simulation strip", "Sim Drive", "Sim Close");
            Check(!model.VerifiedPark && player.Cabin.Root.Q<Label>("Weather location name")?.text == model.WeatherRegion.Name &&
                player.Cabin.Root.Q<Label>("Weather reading")?.text == model.AmbientText &&
                player.Cabin.Root.Q("Weather driving outlook") != null && player.Cabin.Root.Q("Weather hourly outlook") == null &&
                player.Cabin.Root.Q("Weather location quarry") == null, "Entering Drive dismisses the browsed station and shows only the local road outlook");
            yield return new WaitForEndOfFrame(); Shot(1, "Weather driving outlook");
            Tap("Open apps");
            CheckAppGrid();
            Check(!player.Cabin.Root.Q<Button>("Trip summary").enabledInHierarchy && !player.Cabin.Root.Q<Button>("Assistance").enabledInHierarchy &&
                player.Cabin.Root.Q("Park required for Trip summary")!=null && player.Cabin.Root.Q("Park required for Assistance")!=null &&
                player.Cabin.Root.Q<Button>("Climate").enabledInHierarchy, "The app grid keeps its places and explains the two parked interlocks in Drive");
        }
    }
}
