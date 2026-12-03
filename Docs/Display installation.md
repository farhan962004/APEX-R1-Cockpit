# R1 display installation

In the desktop player, **In car · F4** puts the running driver cluster and companion into the freestanding APEX dashboard unit. Choose **Inspect dash** to enlarge the two active screens together with the top of the wheel. **Full cabin** restores the seating view. **F2** opens the same companion at full size and **F6** returns to the monitor desk. The Unity Editor command **APEX R1 → Installation dimensions** shows the display and vehicle reference at one engineering scale.

![The two live displays on their freestanding mount, captured in the Windows player](Installed%20cockpit.jpg)

Under **Apps → Lighting**, switch from **Ember** to **Glacier** and watch the trim on both doors, the footwells and the dashboard. Home Cabin, the Lighting configurator and F4 use the same photograph, projected masks and brightness state. Garage, Road mode and the opening use one graphite R1 exterior. The nose-forward schematic is shared by tyre pressures and both parking displays. [Compare both presets in the running cockpit](Cabin%20lighting%20presets.jpg)

| Packaging input | Value | Basis |
| --- | --- | --- |
| Each active screen | 1920 × 720 pixels, 8:3 | Sean’s Ottawa Infotainment kickoff, slide 2. Two screens share one pane of glass. |
| Standard screen diagonal | 12.3 in per screen | Ottawa Infotainment lists standard and custom configurations. Confirm the installed variant. |
| Standard active width × height | 292.53 × 109.70 mm per screen | Calculated from the published diagonal and the 8:3 aspect ratio, assuming square pixels. |
| Two active widths | 585.06 mm total | Add the measured center gap and both side bezels to obtain the housing width. |
| 480-pixel horizontal test line | 73.13 mm nominal | A quarter of one standard active width at native resolution. |
| Reference front shoulder / hip room | 1,382 / 1,321 mm | Chevrolet’s 2025 Corvette Stingray coupe. These describe space at the occupants’ shoulders and hips. Dash width, steering axis, eye position and mount height require their own measurements. |

The Stingray provides a documented comparison for a two-seat, mid-engine V8 interior. The APEX cabin uses a low two-foot mount, a cluster on the driver’s side, a companion toward the center, physical paddle and climate-control details, and graphite, stone and titanium finishes. The top-mounted unit’s feet, center bezel and sightline in the photograph are concept geometry. [Ottawa Infotainment DragonFire Pro](https://ottawainfotainment.com/products/in-vehicle-cockpit) · [Chevrolet Canada Stingray dimensions](https://www.chevrolet.ca/byo-vc/client/en/CA/chevrolet/corvette/2025/corvette/config/specifications/2)

## Check on the fitted device

1. With the car parked, open **Settings → System information → Demo controls → Display fit**. Confirm that each display shows all four corners and that the driver screen is on the left. Measure the marked 480-pixel line. A standard panel should read about 73.1 mm when output uses its whole active area. Record the measured housing, active glass, center bezel and mounting feet.
2. From the intended driving position, check the gauge and telltale rows through the steering wheel at the extremes of seat and steering adjustment. Check the view of the road over the top edge. Record eye-to-screen distance, driver centerline, bezel height and panel angle. Repeat with a second person of different stature.
3. Run the turn signals, high beam, oil warning and seat belt scenes. Check recognition in daylight, dim conditions and with cabin lighting active. The instrument colours and warning layer are independent of the ambient presets. Operate the common companion controls while belted and record missed or obstructed targets.

Canadian Motor Vehicle Safety Standard 101 addresses the controls, indicators, telltales and illumination fitted to the vehicle. The team’s symbol traces and Windows tests support the design review. The approval and visibility of a physical vehicle installation require its own engineering assessment. Google's automotive guidance also emphasizes readable content and generously sized, separated touch targets. Its dp guidance needs the actual display density for comparison. [Canadian Motor Vehicle Safety Regulations, Standard 101](https://tc.canada.ca/en/corporate-services/acts-regulations/list-regulations/motor-vehicle-safety-regulations-crc-c-1038) · [Google’s visual design principles](https://developers.google.com/cars/design/design-foundations/visual-principles)
