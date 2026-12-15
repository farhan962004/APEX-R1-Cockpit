[APEX R1 Cockpit](../README.md) / Development &nbsp; · &nbsp; [Design](Design.md) · [User stories](Driver%20journeys.md)

# Unity project guide

[Run](#run-the-project) · [Folder structure](#folder-structure) · [Code map](#where-to-edit) · [Shared state](#how-the-displays-share-state) · [Build](#build-the-windows-player) · [Tests](#check-a-journey) · [Troubleshooting](#troubleshooting)

## Run the project

**Windows player.** Extract the full handoff ZIP. Open `Windows/APEX R1.exe`. Keep `APEX R1_Data`, the DLLs and the other folders beside it. Unity is only needed to edit or rebuild the project.

**Unity Editor**

1. Install **Unity 6000.6.9f1** in Unity Hub. The project records this version in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt).
2. In **Projects → Add → Add project from disk**, select the cloned repository or the extracted `Unity` folder. Select the folder containing `Assets`, `Packages` and `ProjectSettings`.
3. Open the project. Once the packages and scripts load, choose **APEX R1 → Open cockpit scene** or double-click [Cockpit.unity](../Assets/R1/Scenes/Cockpit.unity) in the Project window.
4. Press **Play** and click the **Game** tab. Press **Enter** to enter the cockpit, **I** to start the engine and **D** to select Drive. Use **W** and **S** for throttle and brake. See the [full controls](../README.md#controls) for the display shortcuts.
5. Press **Play** again to stop. Edit scripts or assets outside Play mode. Return to Unity, let it recompile and check the **Console** before running again.

## Folder structure

Paths below start at the Unity project root. In the handoff ZIP, `Windows` and `Unity` sit beside each other. A local build goes under `Builds/Windows` inside the project.

```text
Assets/R1/
  Scenes/Cockpit.unity   Startup scene
  Editor/                Unity menus, import and build scripts
  Runtime/
    CockpitPlayer.cs     Startup, input dispatch and update loop
    Simulation/          Car, trips, climate, lighting and phone
    UI/
      Cluster/           Instruments and opening sequence
      Companion/         Centre screen and individual apps
    Audio/               Engine and cabin audio
    Verification/        Scripted checks and screen captures
  Resources/R1/
    Art/  Studio/        Runtime graphics
    Audio/  Fonts/       Recordings and typefaces
    layout.json          Imported screen and control data
    Monitor.uss          Desktop styles
    CockpitTheme.tss     UI Toolkit theme
ArtSource/               Vector masters, icon data and commands
Tools/                   Asset and code generation scripts
Packages/                Unity manifest and dependency lockfile
ProjectSettings/         Editor version and project configuration
Docs/                    Design notes, stories and screenshots
Licences/                Asset credits and third-party notices
LICENSE.md               Project permissions
```

## Where to edit

The scene has a short Hierarchy because [CockpitPlayer](../Assets/R1/Runtime/CockpitPlayer.cs) builds the UI Toolkit panels at runtime. To move a control or change its label, open the script for that screen. To change when the control is available, check the rules in `Simulation`.

| Task | Start here | Responsibility |
| --- | --- | --- |
| Start the cockpit | [CockpitPlayer.cs](../Assets/R1/Runtime/CockpitPlayer.cs) · [MonitorWelcome.cs](../Assets/R1/Runtime/UI/MonitorWelcome.cs) | Load the model, restore preferences, create the displays and play the opening. |
| Change a shortcut or the bottom strip | [MonitorInput.cs](../Assets/R1/Runtime/UI/MonitorInput.cs) · [DesktopDriveDesk.cs](../Assets/R1/Runtime/UI/DesktopDriveDesk.cs) · [DesktopPresenterTray.cs](../Assets/R1/Runtime/UI/DesktopPresenterTray.cs) | Read keys and pedal input. Keep test events outside the car’s apps. |
| Change a vehicle rule | [Simulation](../Assets/R1/Runtime/Simulation/) · [CockpitState.cs](../Assets/R1/Runtime/Simulation/CockpitState.cs) | Own the shared values. The `partial` files split one class across topics such as parking, routes, calls and warnings. |
| Edit the cluster | [InstrumentStudio.cs](../Assets/R1/Runtime/UI/Cluster/InstrumentStudio.cs) · [VehicleWarnings.cs](../Assets/R1/Runtime/Simulation/VehicleWarnings.cs) | Position the dial, RPM strip and lamps. The model decides warning priority. |
| Edit a centre-screen app | [CabinStudio.cs](../Assets/R1/Runtime/UI/Companion/CabinStudio.cs) · [Companion](../Assets/R1/Runtime/UI/Companion/) | `DrawCabin` chooses a page. `Shell` draws shared navigation and the bottom bar. |
| Reuse a control | [StudioSurface.cs](../Assets/R1/Runtime/UI/StudioSurface.cs) · [StudioControls.cs](../Assets/R1/Runtime/UI/StudioControls.cs) | `Touch` creates the button, `Glyph` loads an icon, `Live` updates a label and `Key` combines a label with an action. |
| Change sound | [Audio](../Assets/R1/Runtime/Audio/) · [AudioBrowsing.cs](../Assets/R1/Runtime/Simulation/AudioBrowsing.cs) | Separate the queue, player and source selection from engine sound and equalisation. |
| Build or check | [R1Build.cs](../Assets/R1/Editor/R1Build.cs) · [Verification](../Assets/R1/Runtime/Verification/) | Editor menu commands, simulation checks and scripted player journeys. |

### Centre-screen apps

[CabinStudio.cs](../Assets/R1/Runtime/UI/Companion/CabinStudio.cs) selects the page. The app scripts below draw its contents.

| Screen | Layout and interaction | Related logic |
| --- | --- | --- |
| Climate | [ClimateStudio.cs](../Assets/R1/Runtime/UI/Companion/ClimateStudio.cs) and [ClimateGestures.cs](../Assets/R1/Runtime/UI/Companion/ClimateGestures.cs) | [CockpitState.cs](../Assets/R1/Runtime/Simulation/CockpitState.cs) for fan and outlet selection, [commands.json](../ArtSource/commands.json) for defrost |
| Lighting | [CabinLightingStudio.cs](../Assets/R1/Runtime/UI/Companion/CabinLightingStudio.cs) | [CabinLighting.cs](../Assets/R1/Runtime/Simulation/CabinLighting.cs) for presets, zones and reading lamps |
| Navigation | [RouteStudio.cs](../Assets/R1/Runtime/UI/Companion/RouteStudio.cs) | [PhoneAndPlaces.cs](../Assets/R1/Runtime/Simulation/PhoneAndPlaces.cs) for saved destinations |
| Parking | [ParkingStudio.cs](../Assets/R1/Runtime/UI/Companion/ParkingStudio.cs) and [ParkingCamera.cs](../Assets/R1/Runtime/UI/Companion/ParkingCamera.cs) | [ParkingSimulation.cs](../Assets/R1/Runtime/Simulation/ParkingSimulation.cs) for movement and sensor readings |

## How the displays share state

At startup, `CockpitPlayer.Start` loads [layout.json](../Assets/R1/Resources/R1/layout.json), creates one `CockpitState` and restores saved preferences. Both displays read that state. In `Dispatch`, commands beginning with `Sim/` go to `state.Operate`. Cockpit actions go to `state.Press`. Pedal values update continuously through `SetPedalDemand`.

### Speed and distance

1. [MonitorInput.cs](../Assets/R1/Runtime/UI/MonitorInput.cs) combines keyboard and on-screen pedal inputs in `ApplyDeskPedals`. The model accepts throttle and brake values from 0 to 1.
2. [CockpitPlayer.Update](../Assets/R1/Runtime/CockpitPlayer.cs) calls `StepDrive`. In Drive, [StudioPowertrain.cs](../Assets/R1/Runtime/Simulation/StudioPowertrain.cs) advances [V8Longitudinal.cs](../Assets/R1/Runtime/Simulation/V8Longitudinal.cs) in 1/120-second steps. Reverse uses [ParkingSimulation.cs](../Assets/R1/Runtime/Simulation/ParkingSimulation.cs).
3. Each forward step supplies distance to the trip computer, route progress and track timing. The cluster reads speed and gear. The centre screen reads the remaining distance. Both screens use the same `CockpitState`.

### Answering a call during guidance

When a simulated call arrives during [route guidance](Driver%20journeys.md#15-a-call-before-the-turn), [PresenterInputs.cs](../Assets/R1/Runtime/Simulation/PresenterInputs.cs) checks that the simulated handset can ring. [PhoneAndPlaces.cs](../Assets/R1/Runtime/Simulation/PhoneAndPlaces.cs) remembers the active task and whether music was playing. [CabinStudio.cs](../Assets/R1/Runtime/UI/Companion/CabinStudio.cs) draws the call buttons in the bottom bar.

If the map vanishes, check the active scene and `TaskAfterCall`. If the song restarts, check `SyncOutput` in `CockpitPlayer.cs`. A call pauses the current recording. Loading a different clip would lose its position.

## Artwork and imported screens

- [ArtSource](../ArtSource/) contains the editable artwork, [export index](../ArtSource/art-index.json), icon paths and imported commands. [Resources/R1](../Assets/R1/Resources/R1/) contains the fonts, textures, audio and [layout data](../Assets/R1/Resources/R1/layout.json) Unity loads.
- To change a screen, check its C# builder first. Home, Audio, Climate, Map and Track have custom layouts. Editing an old coordinate in the imported layout may have no visible effect.
- For a command defined in [commands.json](../ArtSource/commands.json), edit that source and run `node Tools/generate-commands.cjs` from the project root. Review the change to [CockpitCommands.generated.cs](../Assets/R1/Runtime/Simulation/CockpitCommands.generated.cs). Normal Unity work does not require Node.
- Move assets in Unity’s Project window and keep their `.meta` files. Update [asset credits](../Licences/Asset%20credits.txt) for new sources. The [package manifest](../Packages/manifest.json) and [lockfile](../Packages/packages-lock.json) belong in Git.

## Build the Windows player

1. Confirm the Editor version against [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). Install Windows build support for that Editor if needed.
2. Stop Play. Choose **APEX R1 → Verify simulation** and check the Console for `APEX R1 VERIFIED`. The checks include shifting, braking, route handoff, defrost, warnings, timing and trip readings.
3. Choose **APEX R1 → Build Windows demonstration**. This repeats verification, builds the 64-bit Windows player and copies the notices and launchers into `Builds/Windows/`.
4. Open `Builds/Windows/APEX R1.exe` and run the relevant [user story](Driver%20journeys.md). Keep the whole Windows folder together. Generated players, `Library`, `Temp` and local preferences stay out of Git.

<details>
<summary>Build from PowerShell with the Unity Editor closed</summary>

Run from the repository root. Set `$unity` to your installed Editor if Unity Hub uses another folder.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe"
$project = (Get-Location).Path
$log = Join-Path $env:TEMP "APEX-R1-build.log"
$buildArgs = "-batchmode -nographics -quit -buildTarget Win64 -projectPath `"$project`" -executeMethod R1Build.BuildDesktop -logFile `"$log`""
$build = Start-Process -FilePath $unity -ArgumentList $buildArgs -WindowStyle Hidden -Wait -PassThru
if ($build.ExitCode -ne 0) { throw "Build failed. See $log" }
Select-String -LiteralPath $log -Pattern "APEX R1 WINDOWS BUILD VERIFIED"
```

</details>

## Check a journey

The Editor checks exercise the model. A player journey runs actual controls in the built application and saves screenshots. For a phone and navigation change, run the following from the repository root in PowerShell after building.

```powershell
$player = (Resolve-Path -LiteralPath ".\Builds\Windows\APEX R1.exe").Path
$out = Join-Path $env:TEMP ("APEX-R1-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
$runArgs = "-r1-gallery `"$out`" -r1-flow=phone-road -logFile `"$out.log`""
$run = Start-Process -FilePath $player -ArgumentList $runArgs -WindowStyle Hidden -Wait -PassThru
if ($run.ExitCode -ne 0) { throw "Playback failed. See $out.log" }
Select-String -LiteralPath "$out.log" -Pattern "APEX STUDIO PLAYBACK VERIFIED"
Get-ChildItem -LiteralPath $out -Filter "*.png"
```

For `phone-road`, expect six frames. Inspect `Navigation 02 - incoming call during guidance.png`. The turn and both call buttons should be visible. If the test fails, search the log for `STUDIO PLAYBACK FAILED` and the first failed check.

| Change | Replace `phone-road` with | What to check |
| --- | --- | --- |
| Media and cabin | `listening-drive` | Library playback, lighting, FM, Bluetooth and the reduced controls in Drive |
| Instruments | `cluster-material` | Opening, dial positions, mode changes and priority warning |

See [StudioPlaybackProof.cs](../Assets/R1/Runtime/Verification/StudioPlaybackProof.cs) for the available journeys and [user stories](Driver%20journeys.md) for the expected behaviour of each feature.

## Troubleshooting

| Symptom | Check first |
| --- | --- |
| The Hierarchy looks almost empty | Press Play in `Cockpit.unity`. UI Toolkit creates the panels at runtime. |
| W types a letter or does nothing | Click the Game tab outside a text field. Enter the cockpit, start the engine and select Drive. |
| The saved phone cannot receive calls | After relaunch, reconnect it in **Phone**. Saved pairing and a live simulated connection are separate states. |
| Track timing is disabled | Check the selected circuit, GPS, engine, Track mode and warnings. The fictional oil range is 70°C up to but excluding 125°C. The engine starts warm in the simulation. |
| Previous settings return after restarting | [CockpitPlayer.cs](../Assets/R1/Runtime/CockpitPlayer.cs) restores preferences through Unity’s `PlayerPrefs`. [OwnerDriveMemory.cs](../Assets/R1/Runtime/Simulation/OwnerDriveMemory.cs) handles the last saved drive. |
| The Windows player fails to start after copying it | Extract the full archive and check that `APEX R1_Data` and `UnityPlayer.dll` are beside the executable. |

[Return to the cockpit](../README.md) · [User stories](Driver%20journeys.md) · [Copyright and permissions](../LICENSE.md)
