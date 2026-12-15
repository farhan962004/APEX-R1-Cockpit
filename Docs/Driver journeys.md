[APEX R1 Cockpit](../README.md) / User stories &nbsp; · &nbsp; [Design](Design.md) · [Development](Development.md)

# Driver and passenger stories

We created two fictional personas for the R1. Robert owns the car. Maya is a friend who often joins him on weekend drives. They share the centre screen, but they have different priorities.

| | Robert · Driver and owner | Maya · Passenger |
| --- | --- | --- |
| Background | 29, runs a profitable business and has the budget for a high-end sports car. He drives on weekends and books occasional track days. | 28, often travels with Robert to the circuit. She checks the route, keeps an eye on conditions and adjusts the cabin on longer drives. |
| What matters | Acceleration, the sound of the V8 and a well-finished interior. He wants to compare sector times after each run. | Airflow away from her face, a warm strip of light along the dash and a lamp she can use without lighting the driver’s seat. |
| Frustrations | Losing the next turn when someone opens another app. Hunting through menus to clear the windshield. | Having to ask Robert to change the temperature. Having to switch on every cabin light just to find something in her bag. |
| Design choices | A round dial with speed and gear together, turn guidance on the cluster, a defrost shortcut and lap timing. | A temperature control in the bottom bar, selectable air outlets, three lighting zones and a separate passenger reading lamp. |

The cabin has one temperature setting. Either occupant can change it. The reading lights are independent. The centre screen cannot identify who is using it, so the same Park and Drive restrictions apply to both people.

## Scenarios

Each story pairs a user’s goal with a way to check it in the simulation. Unless the story starts with ignition, begin in Park with the engine running. **F3** shows both displays. **F7** supplies simulated calls, weather and faults.

| When | Stories |
| --- | --- |
| Before leaving | [Profile and phone](#01-profile-and-phone) · [Cabin ambience](#11-cabin-lighting-after-dark) · [Saved places](#16-saved-places-and-recent-trips) |
| On the road | [First turn](#02-first-turn) · [Climate during guidance](#03-airflow-during-guidance) · [Incoming call](#15-a-call-before-the-turn) · [Defrost](#04-clearing-the-windshield) · [Warnings](#05-two-oil-warnings) |
| At the circuit | [Track mode](#06-from-guidance-to-lap-timing) · [Parking](#07-reversing-into-a-bay) · [Weather](#08-rain-and-track-conditions) · [Timing](#13-comparing-two-starts) |
| On the way home | [Next trip](#09-a-second-destination) · [Reading light](#10-a-light-for-one-seat) · [Music and lighting](#12-cabin-sound-and-lighting) · [Trip log](#14-reviewing-a-drive) |

## 01 Profile and phone

**Robert** · I want the car to open on my route page. If someone borrows it, I want my settings back when I return.

- **Try** — In Park, select **Robert → Journey** under Startup Home page. Switch to **Guest**, then back to Robert. With an unpaired handset, open **Phone → Connect phone → Pair a phone → R1 demo phone**. If a phone is already saved, reconnect it from Phone and keep the existing pairing.
- **Check** — Guest uses Overview. Robert keeps Journey. The owner’s selection survives a restart.
- **If the codes differ** — Select **Different code**. The phone stays disconnected. Select **Scan again**, choose the handset and compare the new code with **F7 → Phone**. Confirm **Codes match** to return to Phone.

## 02 First turn

**Robert** · I’m driving alone today. I want to know which way to turn out of the garage before I pull away.

- **Try** — Enter the cockpit in Park. Hold **Engine start** on Home until the engine catches. Choose **Map → Find a place**, type **RI** and select **Ridge Overlook**.
- **Check** — The tachometer rises and settles. Previewing a destination lets Robert inspect it. **Start guidance** puts the next turn on the cluster.
- **If GPS drops** — Choose **F7 → Road → Lose GPS**. The map reports paused guidance and stops giving a live distance. **Restore GPS** resumes the same route.

## 03 Airflow during guidance

**Maya** · The air is blowing straight at me. I want to redirect it without interrupting Robert’s directions.

- **Try** — Start guidance to **Circuit Approach** and select Drive. Tap the temperature in the bottom bar, choose **Airflow → Feet** and lower the fan to **2**.
- **Check** — The air outlet diagram points to the floor. The next turn remains on the driver display. Return to Map and change the temperature by one degree in the bottom bar.
- **Back in Climate** — The screen shows the new target temperature, fan level and outlet. The map and Climate share the same cabin setting.

![The Airflow page provides numbered fan settings and separate Face, Feet and Windshield controls.](Images/airflow.png)

## 04 Clearing the windshield

**Robert** · The windshield is fogging up. I want to clear it and get the air back on my feet afterwards.

- **Try** — Open **Apps → Climate → Airflow**, choose fan **4** and **Feet**. Return to Map and press **Front defrost** in the bottom bar.
- **Check** — The map stays open. In Airflow, MAX selects fan **5** and **Windshield**. Manual fan changes are unavailable during the override.
- **Afterwards** — Turn defrost off from the bottom bar. Airflow should show **4** and **Feet** again.

## 05 Two oil warnings

**Robert** · I already know the oil is hot. If the pressure drops too, I need to know which warning to act on first.

- **Try** — Leave **Climate → Airflow** open. In **F7 → Faults**, select **132°C**, then **Low pressure**.
- **Check** — Low oil pressure becomes the main warning. Speed and gear remain readable. The centre screen keeps Airflow in place. Open the warning details to see both conditions.
- **Afterwards** — Go back to Airflow. Closing the details leaves the fault active. **Restore oil** clears the simulated oil faults.

## 06 From guidance to lap timing

**Robert** · The entrance to the paddock is easy to miss. I still need directions after I select Track.

- **Try** — In Park with the warm engine running, start guidance to **Circuit Approach**. Select **Road mode → Select Track**. Open **Apps → Track** with APEX selected.
- **Check** — The mode changes and guidance continues. Timing stays unavailable away from the circuit. Choose **F7 → Track → APEX paddock**, then **Rolling line → Arm rolling start**.
- **At the confirmation** — **Keep route** leaves the turn visible and the timer idle. Try again and choose **End route & arm**. Guidance ends. The clock waits for the crossing.

## 07 Reversing into a bay

**Robert** · The back of the car is clear, but the bay is narrow. I want to know how close each side is.

- **Try** — From Climate, with the engine running and the car stopped, select **R**. Use **F7 → Parking → Lined bay**. Hold **W** briefly to creep straight back, then brake.
- **Check** — Parking replaces Climate. As the car enters the bay, left and right clearances can appear while the rear still says **No detection**. Compare the sides on both displays.
- **If the camera fails** — Choose **Cut camera feed**. The camera reports the loss and the independent sensors keep working. Restore the feed. Stop fully, release the pedals and select **P**. Climate returns.

## 08 Rain and track conditions

**Maya** · It’s raining here. I want to know whether anyone has checked the track itself before we head over.

- **Try** — Choose **F7 → Road → Rain**, open **Home → Journey** and inspect the weather. Then choose **Age reading**.
- **Check** — A fresh rain report appears on Journey. An old observation drops off the page. Rain alone does not establish the condition of the circuit.
- **If the station goes offline** — Choose **Wet surface report**, then **Station offline**. The marshal’s separate report remains available while fresh.

## 09 A second destination

**Robert** · We’ve added a stop on the way home. I still want to know how far we’ve driven since leaving the circuit.

- **Try** — Drive a short distance, stop and select Park. Open **Apps → Trip** and note the distance. Choose a destination farther ahead in Map and start guidance. Reopen Trip.
- **Check** — Trip names the active destination. Selecting Park and changing routes keep the distance already driven in this ignition cycle.
- **Without guidance** — End the route, drive a little farther and park. Trip still adds the distance even though there is no destination.

## 10 A light for one seat

**Maya** · I’m trying to read the paddock schedule. I only need the light above my seat.

- **Try** — In Park, open **Apps → Lighting**, select **Glacier** and lower the brightness. Under **Reading lights**, leave the driver light off and switch the passenger light on.
- **Check** — The passenger light is warm. Changing the trim colour or brightness leaves the reading light alone. Look at the cabin using **F4**, then return with **F3**.
- **On the road** — Select Drive with the engine running. The passenger light can still be switched off. Editing the full set of colours and zones waits for Park.

![The Reading lights page shows independent switches for the two seats and a separate door courtesy setting.](Images/reading.png)

## 11 Cabin lighting after dark

**Maya** · I like the warm light across the dash. On the way home I’d rather have the footwells dark.

- **Try** — In Park, open **Apps → Lighting → Ambience**. Select **Ember**, set brightness near **40%** and leave **Dashboard** and **Doors** on. Turn **Footwells** off.
- **Check** — The preview shows the two lit zones. Press **F4** to compare the cabin view, then **F3** to return. Switch ambient lighting off and on. The colour, brightness and zone choices should return.
- **In Drive** — Lower the brightness one step. The trim dims, the footwells stay dark and the instrument colours stay the same. Changing the preset or individual zones requires Park.

![Ambience settings. Each marker on the cabin preview corresponds to a lighting zone.](Images/ambience.png)

## 12 Cabin sound and lighting

**Maya** · We’re parked waiting for the next session. I want the trim to follow the music while we wait and settle back to a steady light when we leave.

- **Try** — In Park with normal motion enabled, turn on the cabin lighting and play a local recording at an audible volume. In **Audio**, turn on **Music sync**. Open **Lighting → Music sync**.
- **Check** — The active zones respond to the recording. The brightness slider limits the light output. The reading lamps remain steady.
- **On departure** — Pause the recording and the trim settles. Resume playback and select Drive. The song continues and the lights stay steady. Quick play and volume are still available.

![The player in Drive retains transport controls and shows that Music sync can resume in Park.](Images/audio.png)

## 13 Comparing two starts

**Robert** · I want to compare laps. I need to know whether the timer included my run up to the line.

- **Try** — With the warm car at the APEX paddock in Track mode, arm **Rolling line**. Select Drive and accelerate over the line. Complete a lap, finish the session, stop and park.
- **Check** — The first crossing starts timing. The next completes a lap with three sectors. Using **F7 → Track → Cross timing line** supplies a test signal. It cannot set a measured best lap.
- **Second run** — Start a new session after reviewing the results. Choose **Manual stopwatch**, select **D** at rest and press **Start countdown**. Wait for **GO**. The run clock includes the out lap. The standing acceleration times begin with the first movement.

## 14 Reviewing a drive

**Robert** · We spent a while parked with the engine running. I want to know how much of the trip we actually spent moving.

- **Try** — After starting the engine, wait several seconds, drive and come to a stop. Park and open **Apps → Trip**. Note the distance, moving time, stopped time and top speed.
- **Check** — Stopped time includes the wait. The moving time covers the drive. Selecting Park lets Robert read the details without ending the trip.
- **Next ignition** — Switch off with **I**, then **Y**. Start again. In Trip, **Current drive** starts at zero distance and **Last drive** retains the previous distance and peak speed.

## 15 A call before the turn

**Maya** · The paddock office is calling. I want to answer without covering the exit Robert needs to take.

- **Try** — With the demo phone connected, play a song, start guidance to **Circuit Approach** and select Drive. Leave Map open. Choose **F7 → Phone → Ring cockpit**, then **Answer** in the bottom bar.
- **Check** — The turn remains on the map and cluster. The song pauses. **End call** restores the playback position. A song that was already paused should stay paused.
- **If nobody answers** — Let another call ring out. In Park, open **Phone → Recents** and check that the second call is marked missed.

![The incoming Paddock office call leaves the map and right turn onto Ridge Road visible.](Images/call.png)

## 16 Saved places and recent trips

**Maya** · I found a stop for next weekend. I want to save it without starting a trip there today.

- **Try** — In Park with Robert’s profile and no active route, open **Map → Find a place**, choose **Circuit Approach**, select **Save** and read the **Itinerary**. Return to the search list.
- **Check** — The place appears in Saved. Previewing it alone does not add a new entry to Recents.
- **When we drive there** — Start guidance to the saved place. End the route and reopen the search. The destination now appears in Recents as well.

---

[Run the cockpit](../README.md#run-the-cockpit) · [How we designed the controls](Design.md) · [Run a playback check](Development.md#check-a-journey)
