# APEX R1 Cockpit

An editable Unity project for the Ottawa Infotainment challenge. One vehicle state drives the instrument cluster and the touch companion. The simulator can run an entire trip with a finger or a mouse.

## Open the project

1. Clone the team repository or extract the project archive. In Unity Hub choose **Projects → Add → Add project from disk**. Select the folder that directly contains **Assets**, **Packages** and **ProjectSettings**.
2. Use **Unity 6000.6.8f1**. Hub can install that Editor if needed. Let Unity finish its first import and package restore.
3. Select **APEX R1 → Open cockpit scene**, then **Play ▶** and click the **Game** tab. The scene is `Assets/R1/Scenes/Cockpit.unity`. The bottom preview controls switch between both displays, instruments, companion and the in-car installation. Stop Play before editing.

Unity Hub may show a deprecation notice for the built-in render pipeline used by this UI Toolkit project. The pinned Editor version is in `ProjectSettings/ProjectVersion.txt`.

For a Windows demonstration, extract the whole ZIP and keep the files together. On a laptop, double-click **Open laptop preview.cmd** to see the instruments above the touch display. Drag any window edge or double-click the title bar to maximize. **Open side-by-side preview.cmd** shows the Ottawa layout with the instruments on the left. **Open in-car preview.cmd** shows the cockpit interior. With two monitors in Windows **Extend** mode, open **APEX R1.exe** directly for one display per monitor. The player runs locally without signing in.

## A first drive

[Driver and passenger journey map](Docs/Driver%20journeys.md) · [The mounted cockpit in Unity](Docs/Installed%20cockpit.jpg) · [One drive in six frames](Docs/Drive%20in%20six%20frames.jpg)

In the single-window player or Unity **Game** tab, use **F5** to stack the two displays, **F1** for instruments, **F2** for the touch companion, **F3** for the side-by-side Ottawa layout, or **F4** for the installation. The toolbar offers the same views. Switching views keeps the current drive and window size. Each 1920 × 720 display scales proportionally. [The OI layout running in Unity](Docs/OI%20paired%20displays.jpg)

| Driver's intention | What to touch | What to look for |
| --- | --- | --- |
| Get ready | On Home, hold the round **Engine start** switch until the starter engages. A short touch or dragging away cancels. | The starter catches, RPM flares and settles. The ignition stays in the same place. |
| Set a destination | On **Home → Journey**, tap the map, open **Find a place**, choose **Ridge Overlook**, then **Start guidance**. | The next manoeuvre appears on the driver display. Home now leads with the route. |
| Drive with the dashboard in view | Tap **Sim → Drive**. Hold **Accelerate**. Drag down the held pedal to feather it. Release to coast or tap **+10** to set a speed target. | Road speed and RPM rise together. Automatic shifting drops the RPM. **Automatic** switches to manual, exposing **Gear − / Gear +**. |
| Use everyday controls | Tap **Audio → APEX Sessions → Coastline** and drag **Volume**. On Home, swipe between **Overview**, **Journey** and **Cabin**, or tap a page name. | Music continues through app changes. An active route keeps priority on Home. |
| Show the warning hierarchy | Open **Climate**. In **Sim → Test signals**, inject **Hot oil**, then **Low oil pressure**. Reopen the drawer for **Restore oil**. | Read the critical warning first. The rail’s **Back** returns to the same Climate tab. |
| Arrive and shut down | During guidance tap **Sim → Test signals → Approach stop**. Wait for zero, tap **Park**, then **Home → Stop engine → Confirm stop**. | Guided approach slows the car to a stop. Park and ignition are interlocked with vehicle state. |

**Hold speed** sets a target. Tap **Release** to coast. Drag a held pedal down to ease pressure, or lift to release. The short bars show the pressure reaching the car. Either pedal takes over from speed hold. If a presenter has staged a speed sample, tap **Sim → Take control** to keep the displayed speed and gear and drive from there. **Resume** releases a paused simulation. **Hide Sim** restores the usual status bar. Under **Settings → System information → Demo controls**, **Vehicle inputs → Engine sound** mutes the simulated V8 independently of music. The same menu includes the parked lamp test and simulation reset.

Road shifts earlier under a light pedal. Track holds a lower gear and changes ratios faster. The fictional R1 uses a 1,560 kg vehicle mass, a V8 torque curve, eight forward ratios, tyre grip, rolling resistance and aerodynamic drag. The **Verify simulation** benchmark measures Road at **2.94 s from 0–100 km/h** and **33.3 m from 100 km/h to rest** on level ground. McLaren publishes 2.8 s and 30 m for the 750S, which provided a performance reference for the team. [McLaren 750S specifications](https://cars.mclaren.com/us_en/750s)

The default demonstration starts with warm oil at 92°C and coolant at 88°C. To rehearse a cold start, stage the cold engine in Park with ignition off. Oil and coolant begin at the simulated outside temperature. The cluster shows **Oil warm-up** while the car can drive. Oil heats more slowly than coolant, responds to time and engine load, and retains heat after shutdown. For this fictional R1, starting a performance run requires a valid oil reading from 70°C up to 125°C exclusive and clear oil warnings. At an 18°C start, idling takes about five simulated minutes to reach 70°C. The explicit warm-restart fixture provides a shorter track rehearsal.

On a keyboard, click the Game view, start the engine and select **Sim → Drive** first. Hold **W / S** for accelerator and brake. In manual, **E / Q** shift up and down. The desktop preview offers **F1** for instruments, **F2** for the companion, **F3** for both and **F4** for the live displays inside the APEX cabin. You can switch views mid-drive and touch the displays in any view. On a two-monitor desktop, start with `-r1-window -r1-interior` to open the in-car preview in one window. With a started engine and active route in Park, **Shift+1** selects Drive and accelerates towards 60 km/h, **Shift+2** stages a final approach, and **Shift+3** parks after the car stops.

## Try parking assist

Start the engine in Park. Open **Sim → Select Reverse**, then close the strip to see the full parking view. Choose **Rear**, **Front**, **Left** or **Right**. Hold **Hold to reverse**, steer or press **Brake**. The driver display, surround view and chime use the same nearest obstacle. In the lined bay both sides come within about **0.6 m** even while the rear sensor has no detection.

Open **Sim → Parking tests** to cut or restore the camera feed. A camera outage leaves valid proximity readings available. When stationary you can reset the position or load offset cones. **Select Park** restores the last driving app. A setup dialog or simulator menu returns to Home.

## Try the cabin and circuit

- **In car · F4** shows both live displays standing on the R1 dash. Use **Companion · F2** for closer touch work. On the bench, the driver and companion each use their own native 1920 × 720 output.
- **Home → Cabin → Lighting** opens the cabin configurator. In Park, select Apex, Glacier, Ember or Ultraviolet, drag the dimmer and choose Dashboard, Doors or Footwells. In **Reading lights**, try the passenger lamp independently. Under **Sim → Test signals**, open the driver door to demonstrate courtesy lighting. Drive offers simplified controls.
- **Apps → Track → Saved circuits** lets you browse APEX Test Circuit and Quarry. A circuit you browse can be miles from the car. At the garage, choose APEX and follow its surveyed route to the paddock. For a short rehearsal, use **Settings → System information → Demo controls → Track timing → Load APEX session**. Arm timing, select Drive and cross the line. The first completed lap is the reference. The next lap shows measured sector and lap differences. Quarry has its own surveyed lap and a simulator location.
- **Apps → Weather** shows observations and the hourly outlook for each saved location, with the marshal's separate surface report. The weather data are local scenarios. **Map → Find a place** opens the surveyed destinations. In Park you can also tap a place directly on the map.
- Swipe horizontally between **Comfort** and **Airflow** or use the named tabs. Drag the notched temperature scale, then release to set it. The minus and plus controls offer single-degree steps.

## Audio, trip and timing

- **Audio → APEX Sessions** opens six local recordings with touch search by title, artist or album. Choose **Playlists** for a ready-made sequence or add several recordings to **My mix**. From a recording’s options, play it next or append it to the queue. The queue supports reordering and removal in Park. FM presets and the paired demo phone have their own playback controls. A call interrupts music and returns to it afterwards.
- Play **Blue Hour → Lyrics** in Park. The words follow the recorded vocal and show instrumental passages between lines. **Music-reactive light** on the player and **Lighting → Music sync** control the same preference. The three lit trim zones follow the audible music at or below the chosen brightness. Drive, mute, a call or Reduced motion restores steady ambience. Reading lamps and warning lights are independent.
- **Audio → Sound** opens five working EQ bands, four tonal presets and a draggable stereo focus between the two seats. The EQ processes the media bus. The ignition, parking chime and V8 have separate outputs.
- **Apps → Trip** records distance, elapsed, moving and stopped time, average speed including observed stops, and peak speed. Park to compare the current drive with the previous completed drive. Shutting down saves it for the next ignition in this simulation. Simulator route jumps and missing vehicle data are identified separately from measured driving.
- At a saved circuit with the oil ready, choose **Manual stopwatch → Start countdown** and hold stationary through **3–2–1**. The stopwatch starts on **GO**. Move early to trigger a false start, or tap **Cancel countdown** to restage. When already moving, **Start timer now** starts the stopwatch at the touch. **Rolling line → Arm rolling start** waits for the next driven start-line crossing. A full driven lap sets a lap and sector record. Results keep the measured peak speed and standing 0–60 mph and 0–100 km/h times. Operator crossing pulses rehearse the display and stay outside measured lap history.

[See the music, trip and track screens](Docs/Media%20and%20timing.jpg). The media navigation follows the separation between browsing, current playback and the queue in [Google’s automotive guidance](https://developers.google.com/cars/design/automotive-os/apps/media/interaction-model/playing-media). The seat control draws on [Tesla’s documented sound balance](https://www.tesla.com/ownersmanual/model3/en_us/GUID-7A85FB6B-9DF6-4C55-A2F9-793207E48E9D.html) and circuit results on [Porsche Track Precision](https://newsroom.porsche.com/en/2020/digital/porsche-track-precision-app-digital-trainer-20817.html).

Run the Windows player with `-r1-gallery "C:\Temp\R1-full"` for the native walkthrough and screenshots. Add `-r1-flow=presentation` to rehearse a continuous drive from ignition to shutdown. Other individual journeys include `-r1-flow=music-library`, `-r1-flow=soundstage`, `-r1-flow=trip`, `-r1-flow=track`, `-r1-flow=lighting`, `-r1-flow=navigation`, `-r1-flow=interaction` and `-r1-flow=fit`.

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

The shared default branch is **main**. This presentation candidate lives in Farhan’s local **feature/presentation-simulation** checkout. The accompanying editable project ZIP contains the complete candidate. When the candidate reaches main, start new work from the current remote main. For example, to work on cabin audio in your clone:

```sh
git fetch origin
git switch -c feature/cabin-audio origin/main
git push -u origin feature/cabin-audio
```

Make and test your change in Unity, commit it, then run `git push`. Open a pull request against the branch you started from. To collaborate on this exact candidate before it reaches main, use **feature/presentation-simulation** as the base once Farhan publishes it.

Commit each asset with its adjacent **.meta** file. Move assets in Unity’s Project window to preserve their IDs. The repository includes the scene, text-serialized settings, packages and lockfile. Unity recreates Library, Temp, IDE files and local preferences on each workstation. Built players stay in **Builds/**.

Before merging, run **APEX R1 → Verify simulation**, then play through the matching story in the journey map. **APEX R1 → Build Windows demonstration** creates `Builds/Windows/APEX R1.exe` and copies the asset notices. The same build can be run headless with the installed Editor executable followed by `-batchmode -nographics -quit -buildTarget Win64 -projectPath "<project folder>" -executeMethod R1Build.BuildDesktop -logFile "<build log>"`.

## Device scope

The team can compare display size and the vehicle reference under **APEX R1 → Installation dimensions**. The physical assumptions and on-device checks are in the [installation notes](Docs/Display%20installation.md).

The Windows player uses separate driver and companion outputs when Unity detects two displays. One display offers the combined desktop preview. GPS, weather, Bluetooth, FM presets and vehicle signals are local scenarios. The recorded music actually plays. The engine and eight-speed calibration describe the fictional R1. The Ottawa target still needs a device run to check deployment, frame rate, physical touch targets, display order and telltale visibility. See `Licences/Asset credits.txt` for the symbol and artwork references.
