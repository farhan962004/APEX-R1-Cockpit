# APEX R1 · Monitor rehearsal

The presentation takes place on a Windows monitor with a keyboard and mouse. The audience follows the same drive a driver would experience. The operator also needs to be able to stop, explain a decision and repeat it without resetting the car.

## What the installed build showed

| Journey | What broke the experience | Acceptance check |
| --- | --- | --- |
| Walk up, wake the cockpit | The companion dismissed its opening after 2.45 seconds. Someone looking for the Unity Game tab could miss it entirely. The only control was Skip. | The first frame holds until input. Play, pause, scrub, replay and enter work. Replaying in Park preserves the car and its current task. |
| Start and drive | Two ultrawide device surfaces became tiny on a conventional monitor. A new operator had to enter a simulator menu to discover the pedals. | Both displays and the presenter controls fit a resizable monitor. Ignition, selector and pedals work with the mouse and keyboard. Focus loss releases pedals. |
| Understand the driver display | The old thin speed strip gave little scale. The RPM pattern read as eight banks of dots. The oil-warming message had no visual indication of progress. | The numeric speed remains authoritative. A graduated speed scale, chequered RPM field, measured thermal band and distinct redline remain legible in Road and Track. Critical signals keep their positions. |
| Recognize the same vehicle | The drive-mode chooser showed a different car from Home. The lighting preview showed a different steering wheel, vents and centre tunnel from the installation view. | Garage, introduction and drive-mode imagery depict one exterior. Home, Lighting and the in-car view share one interior photograph and one set of registered emission masks. |
| Set off and return Home | The parked, on-route and cabin pages repeated content. It was hard to tell which action advanced the journey. | Ignition, route preview, active guidance and return-to-cabin have distinct priorities. Home tabs, pointer gestures and persistent controls remain predictable. |
| Find an app or a destination | The launcher gave everything equal weight. Map and music searches used on-screen input on a computer with a physical keyboard. | Apps have stable positions and readable availability. Search accepts ordinary text and backspace without selecting a gear or opening another app. |
| Assess conditions and choose a circuit | A static circuit photo competed with local conditions. Off-circuit, GPS loss, a rolling line crossing and a standing start need different guidance. | Local conditions are immediately readable, parked users can browse forecasts, and timing clearly distinguishes location, arming, countdown, line crossing and recorded results. |
| Adjust sound, air and light | Fan control, audio transport and cabin settings had competing controls. Configured lighting could be mistaken for what was illuminated. | Primary controls respond directly. Music, station, call interruption, airflow and actual cabin output agree with the underlying state. |
| Reverse, park and review | The camera shared too much space with operator controls. Stale readings and warning recovery are important parts of this project. | Reverse takes visual priority, a lost feed is explicit, Park returns to the relevant task, and a fault pre-empts lower-priority information. |
| Repeat the presentation | The shared build, editor version, startup scene and controls needed one repeatable rehearsal path. | Build the editable checkout with its pinned editor. Exercise a normal Windows launch, automatic checks and representative screenshots. Provide the player, controls and record of what was tested. |

## Sequence of work

1. Capture the installed player and compare it with Farhan's original Figma cluster, the OI workshop examples and the actual reference photo of DragonFire.
2. Fix the opening and monitor controls first. Then refine the two existing surfaces, their state transitions and the common car artwork.
3. Drive the Windows build through ignition, route, climate, media, weather, track timing, warnings, loss of signal, reverse, parking and recovery. Review screens at their presentation size.
4. Package the tested player and editable Unity source. The companion evidence report records results and exceptions.

## Design decisions

The driver gets speed, gear, telltales and the next relevant instruction. The companion owns exploration and setup. The monitor desk holds simulator-only inputs so the audience can see what changes in the real HMI. This follows the workshop's user-story approach and the separation of driver and companion tasks visible in Lamborghini's cockpit. [Google Design for Driving](https://developers.google.com/cars/design) · [Lamborghini Revuelto HMI](https://www.lamborghini.com/de-en/nachrichten/the-new-human-machine-interface-of-lamborghini-revuelto)

Track recording needs a known circuit, a real crossing or an explicit manual start, and a result a driver can explain. The data here comes from the project’s local simulated car and course. [Porsche Track Precision](https://newsroom.porsche.com/en/2021/innovation/porsche-track-precision-app-panamera-cayenne-taycan-26649.html)

The freestanding display stays in the original APEX interior. The cluster occupies the driver-side glass above the steering wheel. The companion sits immediately to its right. The installation drawing records the assumptions behind the OI display and Corvette cabin reference. Physical sightlines, reach and glare require a measured vehicle and seated evaluation. [Installation dimensions](Display%20installation.md)

## Rehearsal results

- [x] Built the versioned Cockpit scene with Unity **6000.6.9f1**. The normal Windows executable opens at the held signature. Opening transport and parked replay passed in the native player.
- [x] Exercised the desk at **1440 × 810**, **2400 × 1000** and **2880 × 1620**. Keyboard text entry, Escape, mouse selection, focus loss, brake-to-Park, reverse, shutdown and switching views passed. F2 projects the opening at its current time. F4 enlarges both live screens in the same cabin.
- [x] Captured **78 screens before and after**. The final census measured **1,878 visible button placements**. All **1,848 enabled placements** were pickable at their centre. The 30 disabled placements reflected the state of the fixture. A separate driving walkthrough exercised holds, drags, real audio, progression and recovery.
- [x] Ran the journey from warm Park through navigation, a fault on the climate screen, arrival, standing-start countdown, recorded acceleration, reverse and shutdown. In a separate cold-start scenario the cluster showed measured oil warm-up.
- [x] Verified that an independently selected side fault can be read in Park while the primary stop instruction remains visible. Leaving Park closes detailed browsing and retains live warnings.
- [x] Compared Ember and Glacier in the mounted cockpit. Pixel checks confirmed the dash strip changes while both active screens and the sampled windshield remain free of the lighting effect.
- [x] Verified a complete save and relaunch in two Windows processes. The last owner drive and demo-phone pairing returned. A fresh connection is required for audio and calls.
- [ ] At the presentation location, read a direction and an oil warning from the farthest audience seat. Use F1 or F2 if the projector makes the native text difficult to read. A first-time teammate’s unaided rehearsal remains the test of discoverability.

The team ZIP includes the offline **APEX R1 - Monitor review.html** with before/after screenshots, user journeys and the control ledger for each screen. [Driver journeys](Driver%20journeys.md) · [Installed cockpit](Installed%20cockpit.jpg)
