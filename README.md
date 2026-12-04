# APEX R1 Cockpit

An editable Unity project for the Ottawa Infotainment challenge. One vehicle state drives the instrument cluster and the touch companion. The Windows presenter drives with the keyboard or mouse from a strip beneath the two car displays.

## Open the project

1. Clone the team repository or extract the project archive. In Unity Hub choose **Projects → Add → Add project from disk**. Select the folder that directly contains **Assets**, **Packages** and **ProjectSettings**.
2. Use **Unity 6000.6.9f1**. Hub can install that Editor if needed. Let Unity finish its first import and package restore.
3. Select **APEX R1 → Open cockpit scene**, press **Play ▶** and click the **Game** tab to give it keyboard focus. The scene is `Assets/R1/Scenes/Cockpit.unity`. The driver display opens on the left and infotainment on the right, just as in the Windows player. Stop Play before editing.

Unity Hub may show a deprecation notice for the built-in render pipeline used by this UI Toolkit project. The pinned Editor version is in `ProjectSettings/ProjectVersion.txt`.

For the Windows demonstration, extract the entire ZIP and double-click **APEX R1.exe**. The window opens fitted around the wide pair and its bottom strip. In a fitted window, **F1 / F2 / F3** resize the window for the selected glass. Drag an edge or maximize to keep a size of your choosing across view changes. **Simulator → Display → Fit window** restores automatic sizing. **F11** enters or leaves full screen. For two separate outputs, set Windows to **Extend** and run **Open dual displays.cmd**.

## First drive on a monitor

Press **Space** to play or pause the opening. Drag the timeline below the displays, use **← / →** to step through it, or press **Home** to replay from the beginning. **Enter** admits you to the parked cockpit. Start the engine with **I** or hold the starter on the car’s Home screen until the engine catches.

| Task | Controls |
| --- | --- |
| Drive, reverse, park | **D** selects Drive, **R** selects Reverse, **P** selects Park after stopping. Hold **W** or **↑** for throttle, **S** or **↓** for brake. The pedals in the bottom strip also work with the mouse. |
| Shift | In Drive, **M** changes automatic/manual. **Q / E** shift down/up. Click **Simulator → Drive** for the selector, paddles, speed hold, temperature fixtures and reset. |
| Open an app | **H** Home, **N** Map, **A** Audio, **G** Apps, **Esc** Back. Typing in a search box takes priority over vehicle shortcuts. |
| Change the presentation | **F1** Driver, **F2** Infotainment, **F3** Both, **F4** installed cockpit, **F5** stacked. **F11** toggles full screen. Drag a window edge to choose your own size. |
| Supply a vehicle event | **F7** opens or folds **Simulator** below the glass. Use **Signals**, **Faults**, **Road**, **Track**, **Parking** or **Phone**. The named tabs keep vehicle inputs accessible while visitors use an app. |
| Finish or replay | In Park, press **I**, then **Y** to shut down or **Esc** to cancel. **Simulator → Display → Replay opening** returns to the same parked app after the introduction. |

For a ten-minute presentation, pair a phone, play a recording, start a route, answer a call during guidance, stage a warning and switch the car into Track. The walkthrough includes the actions and expected results for both screens.

[Ten-minute rehearsal and review](Docs/Monitor%20presentation%20review.md) · [Driver and passenger journey map](Docs/Driver%20journeys.md) · [Installation dimensions](Docs/Display%20installation.md)

## Try the cockpit

- **Audio** has local recordings, playlists, a queue, favourites, search, parked lyrics, EQ and speaker focus. Listen to a track, change to an FM preset, then resume the library’s saved position. A call interrupts playback and restores its previous state.
- **Phone and Map** share the attention of the driver. In Park, compare handset codes, save a favourite, browse the phonebook, plan a destination, inspect its itinerary or save the stop. Starting guidance hands the same turn to the cluster. The dock offers Answer and Decline while the map stays in view.
- **Climate and Lighting** are independent. Automatic fan demand follows the cabin target and outside temperature. MAX and AUTO can be reversed. Ambient presets, reading lamps and the optional music-sync mixer each have their own control. **F4** shows the trim through the mounted cockpit.
- **Weather** reports the local station and saved circuits. Hourly rain probabilities, observation age and marshal surface reports serve different decisions. Inspecting a circuit from Weather leaves the car at its current position.
- **Track** uses the parked drive-mode control, oil readiness and the car’s circuit position. Browse APEX or Quarry, stage the car with the presenter's Track tab, then use a manual countdown or rolling start. A measured lap supplies sectors and peak speed. Timing-line fixtures are recorded as rehearsals.
- **Parking** takes over on selecting Reverse. Choose a camera and toggle guidance lines on the screen. The external pedals control creep and brake. **Simulator → Parking** supplies the steering, camera and sensor inputs. Park restores the previous car app.
- **Trip, Vehicle, Instruments and Warnings** report shared vehicle state. The driver can explore Drive, Navigate and Powertrain views. The trip computer distinguishes genuine simulated travel from position shortcuts. Oil pressure, a lost feed or an active warning takes priority over decorative motion.

The default car starts warm. For a cold start, switch off in Park and select **Simulator → Drive → Cold engine**, then start the V8. Oil and coolant follow engine time and load. The fictional calibration permits timing from 70°C up to 125°C exclusive with a valid oil signal and clear oil warnings. **Warm engine** stages operating temperatures for a shorter rehearsal.

## Verify a build

Build from **APEX R1 → Build Windows demonstration**. The normal menu checks the drivetrain, HVAC, timing, route handoff, warnings and trip calculations. To capture a current run, start the built player with `-r1-gallery "C:\Temp\R1-review"`. Individual journeys include `-r1-flow=listening-drive`, `-r1-flow=phone-road`, `-r1-flow=cluster-material` and `-r1-flow=presentation-review`. `-r1-flow=cockpit-film` records a fixed-rate silent sequence of the two actual displays. Historical touch-workshop walkthroughs require `-r1-touch-workshop`.

## Where to edit

| Work on | Location |
| --- | --- |
| Scene and display startup | `Assets/R1/Scenes/Cockpit.unity` and `Assets/R1/Runtime/CockpitPlayer.cs` |
| Desktop views, controls and key bindings | `Assets/R1/Runtime/UI/MonitorLayout.cs`, `DesktopDriveDesk.cs`, `DesktopPresenterTray.cs` and `MonitorInput.cs` |
| Speed, shifting, ignition, warning and route state | `Assets/R1/Runtime/Simulation/` |
| Speedometer, RPM flag and telltales | `Assets/R1/Runtime/UI/Cluster/InstrumentStudio.cs` |
| Home, widgets, climate, maps, audio and weather | `Assets/R1/Runtime/UI/Companion/` |
| Optional touch workshop and reusable controls | `Assets/R1/Runtime/UI/TouchDriveStrip.cs`, `StudioSurface.cs` and `StudioControls.cs` |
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

The Windows player opens in the paired monitor view and supports separate full-screen outputs through the dual-display launcher. GPS, weather, Bluetooth, FM presets and vehicle signals are local scenarios. The recorded music plays through the actual audio output. The engine and eight-speed calibration describe the fictional R1. The Ottawa target needs a device run to check deployment, frame rate, physical touch targets, display order and telltale visibility. See `Licences/Asset credits.txt` for symbol and artwork references.
