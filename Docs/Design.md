[APEX R1 Cockpit](../README.md) / Design &nbsp; · &nbsp; [User stories](Driver%20journeys.md) · [Development](Development.md)

# Designing for two seats

We designed the R1 around two people sharing a small cabin. Robert wants to see speed, gear and the next turn at a glance. Maya wants to change the airflow or lower the cabin lights without asking him to leave the map open. That split shaped what went on each display.

[Meet Robert and Maya](Driver%20journeys.md) · [Components](#component-design) · [Artwork](#where-the-artwork-came-from) · [Safety references](#warning-lamps-and-cmvss-101)

## From Figma to Unity

**Early Figma layout** · The main app links ran across the top of the centre display. Airflow used separate buttons to raise and lower the fan speed.

![Early Figma study with rectangular instruments, a low oil pressure warning and separate fan minus and plus buttons.](Images/figma.jpg)

**Windows simulation** · We moved the app links down the left side and put the simulator controls underneath both displays. An oil warning can appear while Climate is open without sending the user to a separate test page.

![Unity cockpit with the instrument cluster, Climate and the separate simulator panel open to Signals.](Images/presenter.png)

We kept the chequered RPM ribbon from the early design. We added a round dial around the speed reading and kept the gear beside it. In Road mode, the driver can read the next turn there. In Track mode, the same area can show lap timing. Speed and gear stay put.

We used Figma for layouts and vector studies. In Unity we rebuilt the working controls in C# with UI Toolkit. That let us use one temperature setting in the bottom bar, in Climate and on Home. Changing any one of them updates the others.

## Component design

### Driver profile

The person icon identifies the driver profile. The name beside it tells us whether Robert or Guest is active. In the profile list we also show **Active** and a check mark. Both names use the same icon.

In the [top bar](../Assets/R1/Runtime/UI/Companion/CabinStudio.cs), the icon is 26 × 26 inside a 360 × 55 button. Clicking the name works just like clicking the icon. In Reverse, the profile button is unavailable so it cannot cover the camera. Those measurements are in design pixels on a 1920 × 720 canvas.

### Airflow and defrost

![Airflow with fan level 2 selected. The six fan controls run from Off through 5. The outlet diagram shows air directed at the face.](Images/airflow.png)

We replaced the fan’s plus and minus buttons with **Off** and **1–5**. Moving from 1 to 4 now takes one selection. The highlighted number, the small bars and the air outlet illustration all reflect the same setting.

Front defrost is a temporary override. It takes control of the fan and outlets, shows **MAX** and disables conflicting choices. Switching it off restores the earlier setup. [Try the defrost story](Driver%20journeys.md#04-clearing-the-windshield) · [Climate component](../Assets/R1/Runtime/UI/Companion/ClimateStudio.cs)

### Cabin lighting

![The Ambience page shows four colour presets, brightness and independent controls for the dashboard, doors and footwells.](Images/ambience.png)

Maya likes a warm strip across the dash and wants the footwells dark. We gave each zone its own switch. Changing the colour keeps the zone selection. Switching the lights off keeps the brightness setting for next time.

The reading lights work separately. In Drive, Maya can still dim the trim or switch her lamp on. Colour and zone editing return in Park. We apply the same restrictions to anyone using the centre screen.

[Lighting states](../Assets/R1/Runtime/Simulation/CabinLighting.cs) · [Lighting controls](../Assets/R1/Runtime/UI/Companion/CabinLightingStudio.cs)

### Interruptions

![The Paddock office is calling. Answer and Decline occupy the bottom left while the full route and next turn stay visible.](Images/call.png)

The call takes over the playback controls because the music has already paused. Replacing the map would hide the turn Maya and Robert are trying to find. When the call ends, the player resumes only if it was playing beforehand.

| Situation | What changes | What stays available |
| --- | --- | --- |
| Shift from Park to Drive | Music search, lyrics, queue editing and the full phone directory close or become unavailable. | Playback, volume, favourite contacts and the next turn |
| Select Reverse | The camera and distance readings take the centre screen. | Parking controls, defrost and hazards. Park brings the previous app back. |
| Receive a warning | The cluster prioritises the warning. A strip on the centre screen opens details. | Speed and gear when valid, the current app and other active warnings |
| Lose a signal | A missing reading becomes unavailable. Losing GPS suspends turn estimates. | The selected destination and any independent readings that are still valid |

## Type, colour and motion

We used **Barlow Condensed** for large numbers and headings and **Inter** for labels and instructions. On the cluster, check a three-digit speed before judging the spacing. On the centre screen, try a long song title with the warning strip open. Those cases leave less room than the parked screen.

| Use | Values from [StudioSurface.cs](../Assets/R1/Runtime/UI/StudioSurface.cs) | Where to look |
| --- | --- | --- |
| Background and panels | `#0B1012` · `#192124` | The instrument background and raised controls |
| Main and secondary text | `#F1F2E9` · `#B1BDBB` | A reading and its label |
| Road and Track | `#D7F56D` · `#FFAD78` | Mode name, selection highlight and RPM ribbon |
| Guidance and focus | `#78CFFF` | Direction cues and keyboard focus |
| Caution and urgent warnings | `#FFCD63` · `#FF7579` | Warning text and emphasis, alongside a symbol or written instruction |

The thin lines at the outer edges of the cluster follow the shape of the Figma fascia. They move at ignition. A priority warning, Reverse or reduced motion quiets that animation. We kept the space around speed and gear clear.

## Where the artwork came from

| Source | Used for | Files to start from |
| --- | --- | --- |
| Original project artwork | APEX wordmark, chequered ribbon, control outlines and record sleeves | [SVG masters](../ArtSource/Vectors/) and [export index](../ArtSource/art-index.json) |
| Lucide 1.8.0 | Profile, phone, media and navigation icons | [Selected paths](../ArtSource/glyphs.json), [profile texture](../Assets/R1/Resources/R1/Studio/user.png) and [licence](../Licences/Lucide-LICENSE.txt) |
| Unity Technologies, Automotive HMI Industry Sample Project | Fresh air, recirculation and heated seat | [Fresh air](../Assets/R1/Resources/R1/Studio/hvac-fresh.png) · [Recirculation](../Assets/R1/Resources/R1/Studio/hvac-circulate.png) · [Seat](../Assets/R1/Resources/R1/Studio/hvac-seat-heat.png) · [Package notice](../Licences/Unity%20Automotive%20HMI.txt) |
| Canadian identification symbols | The reference set includes 18 traced symbols. | [Paths and original source references](../ArtSource/telltales.json) |
| Concept artwork and music | Generated garage and cabin imagery, projected lighting masks and local recordings | [Asset credits](../Licences/Asset%20credits.txt) and [music scores](../Tools/compose-sessions.py) |

The repository includes the exported artwork and layout data. The editable Figma file is separate. The three Unity climate images are already in the project. Opening the cockpit does not require installing the full sample.

## Warning lamps and CMVSS 101

We used **Canada Motor Vehicle Safety Standard 101 (CMVSS 101)** as a design reference. It covers controls, tell-tales, indicators and illumination. A tell-tale is a lamp or symbol that indicates a condition, such as a brake warning. The [Canadian regulations, Schedule IV, section 101](https://laws-lois.justice.gc.ca/eng/regulations/C.R.C.,_c._1038/section-sched479060.html) include an identification table. [Transport Canada’s overview](https://tc.canada.ca/en/corporate-services/transparency/corporate-management-reporting/evaluation-reports/evaluation-road-safety-programs) explains the standard’s scope.

For example, we used the windshield symbol beside **Front defrost** and kept a separate symbol for the rear glass. The driver display gives the brake, parking brake and ABS lamps their own positions. To compare them in Park, use **F7 → Signals → Parking brake** and **F7 → Faults → Brake system** or **ABS**. Toggle each input off after checking it.

![The driver display keeps speed, gear, the next turn and an oil lamp visible beside the low oil pressure message.](Images/warning.png)

**Our simulation rules.** Low oil pressure takes priority over a high oil temperature reading. The driver gets a short instruction. Both conditions remain in the warning list. The priority order and the restrictions we chose for music and phone browsing are project decisions.

**Limits.** This student simulation makes no claim of CMVSS compliance. The directional arrows, engine malfunction, tyre pressure and door artwork are prototype symbols. The [credits](../Licences/Asset%20credits.txt) identify them separately.

## Design checks

1. Sketch both displays at the same time. Mark what Robert must still see when Maya opens the new screen.
2. Draw the parked, moving and unavailable states. Decide what happens if a call, Reverse or a warning interrupts the task.
3. Build the control from [the shared UI methods](../Assets/R1/Runtime/UI/StudioSurface.cs). Give it a visible label, a clear selected state and one action for the entire target.
4. Try the task in the simulation. Have a teammate interrupt it, then check what the user gets back. Write down the result beside a [user story](Driver%20journeys.md).

## Design references

We compared the [Porsche instrument layout](https://newsroom.porsche.com/en/press-kits/911-GT3/Cockpit-and-interior.html) and [Volvo’s contextual shortcuts](https://www.volvocars.com/us/cars/volvo-car-ux/) when choosing what stays visible. We also reviewed how other interfaces handle vehicle readings, track mode and calls.

[Rivian R1T guide](https://assets.rivian.com/2md5qhoeajym/530xs9hu11xOKefT2JrvA5/dc3aa6d8771044cdbf9f3f8f4ef443dd/r1t-og-en-us-20240205.pdf#page=145) · [Tesla Track Mode](https://www.tesla.com/ownersmanual/models/en_us/GUID-4B41E787-8D69-4338-98B8-2F70A76629A8.html) · [Google Design for Driving](https://developers.google.com/cars/design)

[Developer guide](Development.md) · [Artwork and permissions](../LICENSE.md) · [Return to the cockpit](../README.md)
