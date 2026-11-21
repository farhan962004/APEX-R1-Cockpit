# Build a cockpit feature with the team

Unity runs the car. Visual Studio edits its C# scripts and lets you pause a button press to see what happened. Git records the files you changed. GitHub lets someone else review and combine those changes with the team's `main` branch.

## Open it once

1. After accepting the GitHub invite, open a terminal in the folder where you keep projects and run `git clone https://github.com/farhan962004/APEX-R1-Cockpit.git`. GitHub Desktop’s **File → Clone repository** works too.
2. In Unity Hub use **Projects → Add → Add project from disk** and select the cloned folder containing `Assets`, `Packages` and `ProjectSettings`. Open with **6000.6.8f1** and let the first import finish.
3. In Unity choose **APEX R1 → Open cockpit scene**, press **Play** and click **Game**. To drive, tap **Start engine → Sim → Drive**, then hold **Accelerate** or **W**. **S** brakes. Stop Play when you’re ready to edit.

## Learn the code by pressing one button

Open **Climate → Comfort**. The **High** seat-heating button makes a good first debugging exercise. You can try it in Park.

| Where | What happens |
| --- | --- |
| [ClimateStudio.cs](../Assets/R1/Runtime/UI/Companion/ClimateStudio.cs) | `CabinComfort` creates Off, Low and High. Tapping High sends the action `Seat High`. The selected button reads `seatHeat`. |
| [CockpitPlayer.cs](../Assets/R1/Runtime/CockpitPlayer.cs) | `Dispatch` receives the action and passes it to the vehicle state. |
| [CockpitState.cs](../Assets/R1/Runtime/Simulation/CockpitState.cs) | `ApplyInteraction` sets `seatHeat` to `High`. The next UI refresh shows the selection. Both displays read this shared model. |

**Try a breakpoint on Windows**

1. In Unity choose **Edit → Preferences → External Tools → External Script Editor → Visual Studio**. Double-click `CockpitState.cs` in the Project window.
2. In Visual Studio, find `Set("seatHeat",name.Substring(5))`. Click the left margin of that line to set a breakpoint. Select **Attach to Unity**, choose this Editor, and enable script debugging if Unity prompts.
3. Press **Play** in Unity and tap **Climate → Comfort → High**. Visual Studio pauses at your breakpoint. Hover over `name` to see `Seat High`, look at **Call Stack** to see how the tap got here, then press **F5** to continue. Remove the breakpoint when finished. If **Attach to Unity** is missing, check the **Game development with Unity** workload in Visual Studio Installer. [Microsoft’s Unity debugging guide](https://learn.microsoft.com/en-us/visualstudio/gamedev/unity/get-started/using-visual-studio-tools-for-unity)

For a layout change, stop Play, edit the screen script, save and return to Unity. Unity recompiles C#. Double-click the first red error under **Window → General → Console** to open its source line. Most cockpit controls are created during Play. Use **Window → UI Toolkit → Debugger** to inspect their live size and position. [Unity UI Toolkit Debugger](https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-ui-debugger.html)

## Change an asset

The cabin illustration lives in [Resources/R1/Studio/cabin.png](../Assets/R1/Resources/R1/Studio/cabin.png). The Climate code requests `Studio/cabin` and the [texture loader](../Assets/R1/Runtime/UI/StudioSurface.cs) looks under `Resources/R1`. Replace its image at the same path to keep that reference. For a new illustration, import it through the Unity Project window and update the resource name in the screen that draws it. Move or rename assets in Unity so their `.meta` files travel with them. Commit the asset and its `.meta` together. Check the rendered size in Game view. [Unity asset metadata](https://docs.unity3d.com/6000.0/Documentation/Manual/AssetMetadata.html)

## Ship one feature

From the project folder, start a branch for one user-visible change. This example is for the Climate screen.

```shell
git switch main
git pull --ff-only
git switch -c feature/climate-controls
```

1. Edit the feature and test its [driver or passenger story](Driver%20journeys.md). Run **APEX R1 → Verify simulation**. To produce the standalone player, stop Play and choose **APEX R1 → Build Windows demonstration**. The output is `Builds/Windows/APEX R1.exe`. Keep the whole Windows folder together when sharing the player.
2. In Visual Studio’s **Git Changes**, review the diff, stage your changed files, commit with a description and push the branch. These commands do the same for a change to the Climate script.

```shell
git add -- Assets/R1/Runtime/UI/Companion/ClimateStudio.cs
git commit -m "Clarify climate fan controls"
git push -u origin feature/climate-controls
```

3. On GitHub select **Compare & pull request**, with **main** as the base. Describe what changed and how to try it. For a visual change, attach a Game view screenshot. Have a teammate run that interaction, then merge the PR. Everyone gets it on their next `git switch main` and `git pull --ff-only`. For a conflict, run `git fetch origin` and `git merge origin/main` on the feature branch. Resolve the affected files with the other author, commit, push and replay the interaction. [GitHub flow](https://docs.github.com/en/get-started/using-github/github-flow)

Unity regenerates `Library`, `Temp` and IDE project files locally. The repository already ignores them and compiled builds. Check in source, project settings, package manifests and the assets the feature uses.
