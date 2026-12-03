# APEX R1 · Monitor rehearsal

On one Windows monitor, the window opens fitted around the driver display on the left, infotainment on the right and a compact strip underneath. Use this view for the navigation handoff, a shift or a warning. Enlarge either screen when the audience needs to read a control.

## A five-minute drive

| Moment | Presenter action | What the audience should see |
| --- | --- | --- |
| Welcome | Play the opening with **Space**, pause at the signature, then press **Enter**. | The driver display stays live throughout the welcome. Opening playback waits for the presenter. |
| Leave the garage | Start with **I**. On the infotainment map select Ridge Overlook and start guidance. Select **D** and hold **W**. | The next turn moves from the route planner to the fixed cluster slot. Speed, gear and the chequered RPM ribbon respond to the same car. |
| Show an adjustment | Choose **Infotainment (F2)** on the bottom strip. Open **Apps → Climate**, select fan level 4 and enable front MAX. Release MAX. | All twelve apps are visible together. Climate restores the earlier fan and outlet selections. Home remains one touch from Apps. |
| Read the cluster | Choose **Driver (F1)**. Inject an oil signal from **Sim → Test signals** on infotainment before switching, or stage it with a teammate. Restore the signal afterwards. | A critical warning takes priority while gear, speed and telltales keep their places. The restored flag grid follows engine speed through the 7,500 rpm redline. |
| Park | Select **Both (F3)**. Hold **S** to stop, then press **P**. From Park select **R**, try the parking view and return to Park. | The audience sees both screens during the manoeuvre. A camera outage keeps available proximity sensors visible. Park restores the previous task. |

The compact strip provides view selection, ignition, gear selection and mouse pedals. It also carries playback controls during the introduction. **More** opens transmission and replay controls, the **F4** cabin and the **F5** stack. **F6** is an additional shortcut to Both. With automatic sizing on, **F1 / F2 / F3** adjust the frame for the selected glass. A manual resize or maximize keeps the presenter’s dimensions. **More → Fit window** restores automatic sizing, and **F11** toggles full screen. The companion's **Sim** control remains available on touch hardware. [Driver journeys](Driver%20journeys.md)

## What changed in this revision

| Surface | Decision | Acceptance in the player |
| --- | --- | --- |
| Monitor | Fit the window around the two native 1920 × 720 outputs, with presenter controls underneath. | Both stays horizontal at ordinary and ultrawide sizes. A single-screen selection fits the selected glass. A manually resized window keeps its dimensions on a view change. Switching views preserves the current app and drive. |
| Driver | Restore the flag-like RPM cells and scale from the team's `8b1bd29` design. Keep the existing speed, gear, telltales, thermal reading and warning priorities. | At idle the lowest cells illuminate. A manual upshift drops the fill. A held run to the limiter crosses the marked redline. Signal loss clears the live RPM indication. |
| Apps | Put twelve recognizable icons and their names in a fixed grid of two rows. Keep Home and Apps beside each other on the rail. | Each app opens its original module. Trip and Roadside retain their positions and show their Park requirement in Drive. Warnings reflects active notices. |
| Infotainment footer | Keep volume, the temperature rocker, front defrost and hazards in stable positions. Give a call its own contact and hang-up targets. | Opening Climate from the temperature readout preserves the previous app. The player shows one main transport and a Cabin sound shortcut. |
| Home | Keep the Overview, Journey and Cabin pages, their artwork and the context-sensitive lead widget. | An active route brings the next turn to Home. The Cabin page retains access to music and lighting. Switching monitor views preserves the selected page. |

The previous monitor release, `0cef8cf`, used a separate presentation desk and grouped app rows. In the offline review, **Before** means that release. **After** means the paired-view player supplied with the review. The earlier Figma and OI work informed the driver/companion split. [Google Design for Driving](https://developers.google.com/cars/design) · [Lamborghini Revuelto HMI](https://www.lamborghini.com/de-en/nachrichten/the-new-human-machine-interface-of-lamborghini-revuelto)

## Evidence and sign-off

The share kit's **APEX R1 - Cockpit review.html** contains native captures from both releases, current walkthrough results and the screen-by-screen control ledger. The ledger reports which visible controls could be selected at their centre. Separate driving journeys exercise holds, text entry, audio, countdowns and signal recovery. Each release computes its own screen and control counts.

For the live presentation, read one turn and one oil warning from the farthest audience seat. Ask a teammate to drive to Ridge Overlook and clear the windscreen without a walkthrough. The OI unit still needs a physical check of display mapping, reach and telltale visibility. [Installation dimensions](Display%20installation.md)
