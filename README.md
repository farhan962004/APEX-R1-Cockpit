# APEX R1 Cockpit

**Dual-display automotive HMI** · Unity 6000.6.9f1 · C# · UI Toolkit · Windows x64

![APEX R1 opening screen in Unity. A graphite R1 in the garage greets Robert.](Docs/Images/welcome.png)

[Overview](#overview) · [Run](#run-the-cockpit) · [Controls](#controls) · [Screenshots](#screenshots) · [Development](#development) · [Docs](#documentation) · [Permissions](#copyright-and-permissions)

## Overview

The R1 is a fictional two-seat V8 sports car. We built its instrument cluster and infotainment system for the Ottawa Infotainment challenge at the University of Windsor. Each display has a 1920 × 720 layout.

The driver can follow a turn beside the speedometer while the passenger adjusts the temperature or dims the cabin lights. Both displays read the same simulated vehicle state. A change of gear, an incoming call or a warning can affect both screens.

![The Windows player in Park. Instruments are on the left, the centre screen is on the right and simulation controls are below.](Docs/Images/cockpit.png)

| System | Features |
| --- | --- |
| Driver display | Speed, gear, chequered RPM ribbon, route guidance, vehicle warnings and lap timing |
| Infotainment | Maps, saved destinations, phone calls, local music, FM presets and five-band EQ |
| Cabin | Climate, front and rear defrost, ambient lighting zones, independent reading lights and parking cameras |
| Simulation | V8 and eight-speed transmission, engine temperatures, trip computer, parking sensors and timed circuits |

The desktop simulation uses a keyboard and mouse. It plays recorded music and synthesizes engine sound. GPS, phone connections, weather, cameras and vehicle signals are simulated. This student prototype has not been validated for road use.

## Run the cockpit

### Windows player

On **64-bit Windows**, extract the full handoff ZIP and open `Windows/APEX R1.exe`. Keep the data folder and DLLs beside the executable. The player comes with the handoff ZIP. To run the project from a Git clone, use Unity.

### Unity project

Install **Unity 6000.6.9f1** through Unity Hub. The [project version file](ProjectSettings/ProjectVersion.txt) records the exact Editor build. Use the `Unity` folder from the handoff or clone the repository if you have access.

```sh
git clone https://github.com/farhan962004/APEX-R1-Cockpit.git
```

1. In Unity Hub, choose **Projects → Add → Add project from disk**. Select the cloned folder or the handoff’s `Unity` folder. It should contain `Assets`, `Packages` and `ProjectSettings`.
2. Wait for Unity to import the assets and restore the packages. Choose **APEX R1 → Open cockpit scene**.
3. Press **Play** and click the **Game** tab. The scene is [Cockpit.unity](Assets/R1/Scenes/Cockpit.unity).

### Start and stop the car

Press **Enter** to enter the parked cockpit and **I** to start the engine. Select **D** and hold **W** to accelerate. To switch off, hold **S** until the car stops, release the brake and select **P**. Press **I**, then **Y** to confirm.

## Controls

| Action | Keys |
| --- | --- |
| Play or pause the opening, step and restart | **Space** · **← / →** · **Home** |
| Enter the cockpit and start the engine | **Enter** · **I** |
| Park, Reverse and Drive | **P** · **R** · **D** |
| Accelerate and brake | **W / S** or **↑ / ↓** |
| Switch transmission mode, shift down or up | **M** · **Q / E** |
| Home, Map, Audio, Apps and Back | **H** · **N** · **A** · **G** · **Esc** |
| Instruments, infotainment, both, cabin and stacked views | **F1** through **F5** |
| Simulation controls and full screen | **F7** · **F11** |

The bottom strip also accepts mouse input. While a search field has focus, typing takes priority over driving shortcuts.

## Screenshots

| [Cabin ambience](Docs/Driver%20journeys.md#11-cabin-lighting-after-dark) | [A call during guidance](Docs/Driver%20journeys.md#15-a-call-before-the-turn) |
| --- | --- |
| [![Cabin lighting controls for colour, brightness and three independent zones.](Docs/Images/ambience.png)](Docs/Images/ambience.png) | [![Map showing a right turn in 840 m with Answer and Decline below.](Docs/Images/call.png)](Docs/Images/call.png) |
| Dashboard, doors and footwells can be lit independently. | The map stays open when the call controls appear. |
| **[Reverse parking](Docs/Driver%20journeys.md#07-reversing-into-a-bay)** | **[Road to Track](Docs/Driver%20journeys.md#06-from-guidance-to-lap-timing)** |
| [![Rear camera, projected path and independent parking sensors.](Docs/Images/parking.png)](Docs/Images/parking.png) | [![Orange Track instruments showing lap timing on standby at the APEX Test Circuit.](Docs/Images/track.png)](Docs/Images/track.png) |
| The sensors keep reporting distances if the camera feed drops. | Track mode brings lap timing alongside the speedometer. |

## Development

The scene starts [CockpitPlayer](Assets/R1/Runtime/CockpitPlayer.cs). It creates a shared [CockpitState](Assets/R1/Runtime/Simulation/CockpitState.cs) and builds both displays in C# using Unity UI Toolkit.

| Directory | Contents |
| --- | --- |
| [Assets/R1/Runtime](Assets/R1/Runtime/) | Vehicle simulation, interface, audio and playback checks |
| [Assets/R1/Editor](Assets/R1/Editor/) | Scene setup, simulation verification and Windows build commands |
| [Assets/R1/Resources/R1](Assets/R1/Resources/R1/) | Layout data, textures, music and fonts |
| [ArtSource](ArtSource/) · [Tools](Tools/) | Editable vectors, icon paths, imported commands and asset scripts |
| [Packages](Packages/) · [ProjectSettings](ProjectSettings/) | Unity dependencies, lockfile and project configuration |

**Build and test.** Stop Play mode and run **APEX R1 → Verify simulation**. Choose **APEX R1 → Build Windows demonstration** to create `Builds/Windows/APEX R1.exe`. See [build and playback checks](Docs/Development.md#build-the-windows-player) for details.

**Contributing.** Team members with permission to modify the project work on branches from `main`. Include each asset’s `.meta` file, the affected user story and the result of the relevant checks in the pull request.

### Documentation

| Guide | What’s inside |
| --- | --- |
| [Design decisions](Docs/Design.md) | Figma studies, component layouts, icon sources and Canadian safety references |
| [Driver and passenger stories](Docs/Driver%20journeys.md) | Robert and Maya’s priorities and 16 scenarios with expected behaviour |
| [Developer guide](Docs/Development.md) | Folder structure, shared vehicle state, build commands and playback checks |

Connecting the dashboard to a driving simulator with a steering wheel and pedals is a possible future project. The current version has no wheel integration.

## Project credits

**Primary developer** · [Farhan Khan](https://github.com/farhan962004)<br>
**Course teammates** · Manav Mani · Ali Al-Wahsh · Tariq Asmaiel<br>
**Supervisor** · Dr. Ziad Kobti<br>
Human–Machine Interaction with Automobiles · University of Windsor

## Copyright and permissions

**Copyright © 2026 Farhan Khan. All rights reserved.**

This notice covers Farhan Khan’s original work on APEX R1 Cockpit. Commercial, academic and personal reuse requires his express written permission or a licence. Do not present this work as your own.

[Permission requests and full terms](LICENSE.md) · [Third-party assets and licences](Licences/Asset%20credits.txt)
