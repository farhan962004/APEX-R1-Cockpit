# APEX R1 Cockpit

An editable Unity project for the Ottawa Infotainment challenge. One vehicle state drives the instrument cluster and the touch companion. The simulator can run an entire trip with a finger or a mouse.

## Open the project

1. Clone the team repository or extract the project archive. In Unity Hub choose **Projects → Add → Add project from disk**. Select the folder that directly contains **Assets**, **Packages** and **ProjectSettings**.
2. Use **Unity 6000.6.8f1**. Hub can install that Editor if needed. Let Unity finish its first import and package restore.
3. Select **APEX R1 → Open cockpit scene**, then **Play ▶** and click the **Game** tab. The scene is `Assets/R1/Scenes/Cockpit.unity`. The bottom preview controls switch between both displays, instruments and companion. Stop Play before editing.

Unity Hub may show a deprecation notice for the built-in render pipeline used by this UI Toolkit project. The pinned Editor version is in `ProjectSettings/ProjectVersion.txt`.

For a Windows demonstration, extract the entire Windows player folder and double-click **APEX R1.exe**. Keep the adjacent files together. The player runs locally without signing in.

## A first drive

[Driver and passenger journey map](Docs/Driver%20journeys.md) · [See the cockpit in six frames](Docs/Drive%20in%20six%20frames.jpg)

| Driver's intention | What to touch | What to look for |
| --- | --- | --- |
| Get ready | On Home, tap **Start engine**. | The starter catches, RPM flares and settles. The ignition stays in the same place. |
| Set a destination | On **Home → Journey**, tap the map and **Search places**, enter **RI**, choose **Ridge Overlook**, then **Start guidance**. | The next manoeuvre appears on the driver display. Home now leads with the route. |
| Drive with the dashboard in view | Tap **Sim → Drive**. Hold **Accelerate**. Release to coast or tap **+10** to set a speed target. | Road speed and RPM rise together. Automatic shifting drops the RPM. **Automatic** switches to manual, exposing **Gear − / Gear +**. |
| Use everyday controls | Tap **Audio → APEX Sessions → Coastline** and drag **Volume**. On Home, swipe between **Overview**, **Journey** and **Cabin**, or tap a page name. | Music continues through app changes. An active route keeps priority on Home. |
| Show the warning hierarchy | Open **Climate**. In **Sim → Test signals**, inject **Hot oil**, then **Low oil pressure**. Reopen the drawer for **Restore oil**. | Read the critical warning first. The rail’s **Back** returns to the same Climate tab. |
| Arrive and shut down | During guidance tap **Sim → Test signals → Approach stop**. Wait for zero, tap **Park**, then **Home → Stop engine → Confirm stop**. | Guided approach slows the car to a stop. Park and ignition are interlocked with vehicle state. |

**Hold speed** sets a target. Tap its **Release** state to coast. Touching either pedal takes over. **Sim → Close** returns the top bar to its usual status display. The full test menu is under **Settings → System information → Demo controls**, including the parked lamp test and simulation reset.

On a keyboard, click the Game view, start the engine and select **Sim → Drive** first. Hold **W / S** for accelerator and brake. In manual, **E / Q** shift up and down. In the desktop preview **F1 / F2 / F3** select instruments, companion or both. With a started engine and active route in Park, **Shift+1** selects Drive and accelerates towards 60 km/h, **Shift+2** stages a final approach, and **Shift+3** parks after the car stops.

## Try parking assist

Start the engine in Park. Open **Sim → Select Reverse**, then close the strip to see the full parking view. Choose **Rear**, **Front**, **Left** or **Right**. Hold **Hold to reverse**, steer or press **Brake**. The driver display, surround view and chime use the same nearest obstacle. In the lined bay both sides come within about **0.6 m** even while the rear sensor has no detection.

Open **Sim → Parking tests** to cut or restore the camera feed. A camera outage leaves valid proximity readings available. When stationary you can reset the position or load offset cones. **Select Park** restores the last driving app. A setup dialog or simulator menu returns to Home.

## Try the new drive rules

- In Park, start a route. Select the Track preset and watch the next turn stay on the cluster. **Arm timing** offers **Keep route** or **End route & arm**. A lost GPS fix pauses guidance. Use **Restore GPS** in the simulator to recover.
- On Home, **Overview** leads with departure, the current turn or the completed drive. **Journey** opens destination search in Park. **Cabin** holds music, climate and phone. Open **Apps → Conditions** to see the station observation and the independent track surface report. Try fresh, expired and offline observations under **Settings → System information → Demo controls → Road conditions**.
- Stop after an unguided drive and select Park. **View trip** keeps the distance you drove. The next successful engine start begins a new drive. To run the native walkthrough or a focused exercise, launch the Windows player with `-r1-gallery "C:\Temp\R1-full"`. Add `-r1-flow=audio`, `calls`, `conditions`, `parking`, `services` or `track` using the same `-r1-flow=` prefix to exercise one path.

## Where to edit

| Work on | Location |
| --- | --- |
| Scene and display startup | `Assets/R1/Scenes/Cockpit.unity` and `Assets/R1/Runtime/CockpitPlayer.cs` |
| Speed, shifting, ignition, warning and route state | `Assets/R1/Runtime/Simulation/` |
| Speedometer, RPM flag and telltales | `Assets/R1/Runtime/UI/Cluster/InstrumentStudio.cs` |
| Home, widgets, climate, maps, audio and weather | `Assets/R1/Runtime/UI/Companion/` |
| Touch simulator and reusable controls | `Assets/R1/Runtime/UI/TouchDriveStrip.cs`, `StudioSurface.cs` and `StudioControls.cs` |
| Sounds, artwork, type, map and imported screen data | `Assets/R1/Resources/R1/`. Editable vector masters are in `ArtSource/`. |
| Build and verification | `Assets/R1/Editor/` for Editor checks and builds, `Assets/R1/Runtime/Verification/` for opt-in player checks |

The screens are native UI Toolkit elements built in C#. Open a script from the Project window to change it. The scene binds the player component. Both displays read the same `CockpitState`. To extend an imported screen interaction, edit `ArtSource/commands.json` and run `node Tools/generate-commands.cjs` from this folder. The generated C# is checked in. Node is optional for normal Unity work.

## Work together

The integrated cockpit is on **feature/drive-experience**. To build on it, run these commands in your local clone. Replace `feature/cabin-audio` with a short name for your change.

```sh
git fetch origin
git switch -c feature/cabin-audio origin/feature/drive-experience
git push -u origin feature/cabin-audio
```

Make and test your change in Unity, commit it, then run `git push`. Open a pull request with **feature/drive-experience** as its base while the team is integrating this drive. Once it lands on **main**, start new branches from **origin/main**.

Commit each asset with its adjacent **.meta** file. Move assets in Unity’s Project window to preserve their IDs. The repository includes the scene, text-serialized settings, packages and lockfile. Unity recreates Library, Temp, IDE files and local preferences on each workstation. Built players stay in **Builds/**.

Before merging, run **APEX R1 → Verify simulation**, then play through the matching story in the journey map. **APEX R1 → Build Windows demonstration** creates `Builds/Windows/APEX R1.exe` and copies the asset notices. The same build can be run headless with the installed Editor executable followed by `-batchmode -nographics -quit -buildTarget Win64 -projectPath "<project folder>" -executeMethod R1Build.BuildDesktop -logFile "<build log>"`.

## Device scope

The Windows player uses separate driver and companion outputs when Unity detects two displays. One display offers the combined desktop preview. GPS, weather, Bluetooth, FM presets and vehicle signals are local scenarios. The recorded music actually plays. The engine and eight-speed calibration describe the fictional R1. The Ottawa target still needs a device run to check deployment, frame rate, physical touch targets, display order and telltale visibility. See `Licences/Asset credits.txt` for the symbol and artwork references.
