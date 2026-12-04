using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using View = Apex.R1.CockpitPlayer.PreviewMode;

namespace Apex.R1
{
    // The monitor toolbar lives outside both native panels and stays put when either display is enlarged.
    internal sealed partial class DesktopDriveDesk
    {
        readonly CockpitPlayer player;
        readonly VisualElement bar, views, ignitionRow, openingRow, gears, utilities, readout, lamp, options;
        readonly VisualElement shiftSection, replaySection, openingSection;
        readonly Action layoutChanged;
        readonly bool dedicated;
        readonly ScrollView optionList;
        readonly Label speed, stateLabel;
        readonly Button optionsButton, fullscreen, inspect, start, gas, brake, play, enter, gearbox;
        readonly Dictionary<View, Button> viewButtons = new();
        readonly Dictionary<DeskControl, Button> actions = new();
        readonly Dictionary<DeskControl, int> pedalPointers = new();
        readonly Label keyboardHint;
        bool optionsOpen, opening, shortLabels, hasLayout;
        float width, height, layoutScale, nextFullscreenRead;
        View view;
        string shownSpeed;
        int shownOpeningSecond = -1;
        static readonly Color LiveLamp = new Color32(190, 221, 119, 255);
        static readonly Color IdleLamp = new Color32(116, 135, 134, 255);
        static readonly Color FaultLamp = new Color32(247, 149, 113, 255);

        public DesktopDriveDesk(CockpitPlayer player, VisualElement root, Action<View> select, Action inspectDash, Action toggleFullscreen, Action fitWindow, Action layoutChanged, bool dedicated = false)
        {
            this.player = player;
            this.layoutChanged = layoutChanged;
            this.dedicated = dedicated;
            root.styleSheets.Add(Resources.Load<StyleSheet>("R1/Monitor"));
            bar = Part(root, "Desktop preview controls", "monitor-bar");
            bar.style.position = Position.Absolute;
            bar.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            bar.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("R1/Fonts/Interface"));

            views = Row(bar, "Screen selector");
            views.AddToClassList("monitor-views");
            AddView(views, View.SideBySide, "Both", "Show both displays side by side  ·  F3", select);
            AddView(views, View.Instruments, "Driver", "Enlarge the driver display  ·  F1", select);
            AddView(views, View.Companion, "Infotainment", "Enlarge the infotainment display  ·  F2", select);

            openingRow = Row(bar, "Opening controls");
            play = Command(openingRow, DeskControl.WelcomePlay, "Play opening", "Play or pause the opening  ·  Space");
            play.AddToClassList("monitor-go");
            enter = Command(openingRow, DeskControl.WelcomeEnter, "Enter cockpit", "Enter the cockpit  ·  Enter");

            ignitionRow = Row(bar, "Driving controls");
            start = Command(ignitionRow, DeskControl.Ignition, "Start engine", "Start the engine in Park  ·  I");
            gears = Row(ignitionRow, "Gear selector");
            gears.AddToClassList("monitor-gears");
            foreach (var item in new[] {(DeskControl.Park,"P","Park"), (DeskControl.Reverse,"R","Reverse"), (DeskControl.Drive,"D","Drive")})
            {
                var button = Command(gears, item.Item1, item.Item2, item.Item3 + "  ·  " + item.Item2);
                button.AddToClassList("monitor-gear");
            }
            gas = Command(ignitionRow, DeskControl.Throttle, "Accelerate", "Hold the accelerator  ·  W or ↑");
            brake = Command(ignitionRow, DeskControl.Brake, "Brake", "Hold the brake  ·  S or ↓");
            WirePedal(gas, DeskControl.Throttle);
            WirePedal(brake, DeskControl.Brake);

            readout = Part(bar, "Monitor readings");
            lamp = Part(readout, "Monitor signal");
            lamp.style.borderBottomLeftRadius = lamp.style.borderBottomRightRadius = 4;
            lamp.style.borderTopLeftRadius = lamp.style.borderTopRightRadius = 4;
            stateLabel = Readout(readout, "Monitor state", "monitor-state");
            speed = Readout(readout, "Monitor speed", "monitor-speed");
            keyboardHint=Readout(bar,"Presenter key hint","monitor-hint");
            utilities = Row(bar, "Monitor utilities");
            optionsButton = MakeButton(bar, "Monitor more", "Simulator  ▴", "Open the presenter controls  ·  F7", ToggleOptions);
            optionsButton.AddToClassList("monitor-utility");
            fullscreen = MakeButton(utilities, "Monitor fullscreen", "", "Enter full screen  ·  F11", toggleFullscreen);
            fullscreen.AddToClassList("monitor-utility");
            var expand = new Image {
                image = Resources.Load<Texture2D>("R1/Studio/expand"), scaleMode = ScaleMode.ScaleToFit,
                tintColor = new Color32(221, 230, 222, 255), pickingMode = PickingMode.Ignore
            };
            expand.style.width = expand.style.height = 20;
            expand.style.alignSelf = Align.Center;
            fullscreen.style.justifyContent = Justify.Center;
            fullscreen.Add(expand);

            options = Part(bar, "Monitor options", "presenter-tray");
            options.pickingMode = PickingMode.Position;
            options.style.display = DisplayStyle.None;
            var tabs = Row(options, "Simulator categories");
            tabs.AddToClassList("presenter-tabs");
            optionList = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            optionList.AddToClassList("presenter-body");
            options.Add(optionList);
            CreatePresenterSections(tabs);
            var driveBody = sectionPages["Drive"];
            shiftSection = GroupLine(driveBody, "Transmission");
            gearbox = Command(shiftSection, DeskControl.Gearbox, "Automatic", "Switch automatic or manual  ·  M");
            Command(shiftSection, DeskControl.Downshift, "Shift −", "Shift down  ·  Q");
            Command(shiftSection, DeskControl.Upshift, "Shift +", "Shift up  ·  E");
            AddPresenterFixtures();
            var displayBody = sectionPages["Display"];
            var extraViews = GroupLine(displayBody, "Window");
            AddView(extraViews, View.InCar, "In car", "View the mounted display  ·  F4", select);
            AddView(extraViews, View.Stacked, "Stacked", "Stack the two displays  ·  F5", select);
            inspect = MakeButton(extraViews, "In car framing", "Inspect dash", "Enlarge the installed glass", inspectDash);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            MakeButton(extraViews, "Fit monitor window", "Fit window", "Fit the window around the current display", fitWindow);
#endif
            Open(extraViews, !dedicated);
            replaySection = GroupLine(displayBody, "Welcome");
            var replay = Command(replaySection, DeskControl.Replay, "Replay opening", "Replay the opening while parked");
            replay.clicked += () => CloseOptions();
            openingSection = GroupLine(displayBody, "Playback");
            Command(openingSection, DeskControl.WelcomeEarlier, "Back 1 s", "Seek back one second  ·  ←");
            Command(openingSection, DeskControl.WelcomeLater, "Forward 1 s", "Seek forward one second  ·  →");
            Command(openingSection, DeskControl.WelcomeRestart, "Restart", "Restart the opening  ·  Home");
            BuildOpeningTimeline(openingRow);
            ShowCategory("Drive");
        }
        static VisualElement Part(VisualElement parent, string name, string css = null)
        {
            var element = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            if (css != null) element.AddToClassList(css);
            parent.Add(element);
            return element;
        }
        static VisualElement Row(VisualElement parent, string name) => Part(parent, name, "monitor-row");
        static VisualElement MenuRow(VisualElement parent) => Part(parent, null, "monitor-option-row");
        static void SectionTitle(VisualElement parent, string text)
        {
            var title = new Label(text) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("monitor-section");
            parent.Add(title);
        }
        static Label Readout(VisualElement parent, string name, string css)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("monitor-readout");
            label.AddToClassList(css);
            parent.Add(label);
            return label;
        }
        static Button MakeButton(VisualElement parent, string name, string text, string hint, Action action)
        {
            var button = new Button { name = name, text = text, tooltip = hint };
            if (action != null) button.clicked += action;
            button.AddToClassList("monitor-button");
            parent.Add(button);
            return button;
        }
        Button AddView(VisualElement parent, View mode, string text, string hint, Action<View> select)
        {
            var button = MakeButton(parent, "Preview " + (int)mode, text, hint, () => select(mode));
            if (parent == views) button.AddToClassList("monitor-switch");
            viewButtons.Add(mode, button);
            return button;
        }
        Button Command(VisualElement parent, DeskControl command, string text, string hint)
        {
            bool pedal = command is DeskControl.Throttle or DeskControl.Brake;
            var button = MakeButton(parent, "Desk " + command, text, hint, pedal ? null : () => player.UseDeskControl(command));
            actions.Add(command, button);
            return button;
        }

        void WirePedal(Button button, DeskControl command)
        {
            void Release()
            {
                if (!pedalPointers.Remove(command, out var pointer)) return;
                player.SetDeskPedal(command == DeskControl.Throttle, false);
                if (button.HasPointerCapture(pointer)) button.ReleasePointer(pointer);
            }
            button.RegisterCallback<PointerDownEvent>(ev => {
                if (ev.button != 0 || pedalPointers.ContainsKey(command) || !player.DeskAvailable(command)) return;
                pedalPointers.Add(command, ev.pointerId);
                button.CapturePointer(ev.pointerId);
                player.SetDeskPedal(command == DeskControl.Throttle, true);
            }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerUpEvent>(ev => {
                if (pedalPointers.TryGetValue(command, out var pointer) && pointer == ev.pointerId) Release();
            }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCancelEvent>(_ => Release());
            button.RegisterCallback<PointerCaptureOutEvent>(_ => Release());
            button.RegisterCallback<DetachFromPanelEvent>(_ => Release());
        }

        internal void ReleasePedals()
        {
            foreach (var command in new[] {DeskControl.Throttle, DeskControl.Brake})
            {
                var button = actions[command];
                if (pedalPointers.Remove(command, out var pointer) && button.HasPointerCapture(pointer))
                    button.ReleasePointer(pointer);
                player.SetDeskPedal(command == DeskControl.Throttle, false);
            }
        }

        static void Place(VisualElement item, float x, float y, float w, float h)
        {
            item.style.position = Position.Absolute;
            item.style.left = x;
            item.style.top = y;
            item.style.width = w;
            item.style.height = h;
        }
        static void Size(Button item, float w, float margin = 0)
        {
            item.style.width = w;
            item.style.marginRight = margin;
        }
        static void Open(VisualElement item, bool show) => item.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        static float ScaleForWidth(float pixels) => pixels < 420 ? pixels / 420 : Mathf.Clamp(pixels / 1520, 1, 2.25f);
        static float RowHeight(float logicalWidth) => logicalWidth < 970 ? 98 : 58;

        internal static float HeightForWidth(float pixels,bool expanded=false)
        {
            float scale = ScaleForWidth(pixels);
            return (RowHeight(pixels / scale)+(expanded?TrayHeight(pixels/scale):0))*scale;
        }

        internal float Arrange(float screenWidth, float screenHeight)
        {
            layoutScale = ScaleForWidth(screenWidth);
            width = screenWidth / layoutScale;
            bool twoRows = width < 970;
            shortLabels = width < 650;
            float stripHeight = RowHeight(width);
            float trayHeight = optionsOpen ? Mathf.Min(TrayHeight(width), Mathf.Max(70, screenHeight / layoutScale * .52f)) : 0;
            height = stripHeight + trayHeight;
            float margin = shortLabels ? 7 : 15;
            float viewWidth = shortLabels ? 213 : 257;
            float driveWidth = shortLabels ? 274 : 354;
            float readingWidth = shortLabels ? 72 : 98;
            float shiftWidth = shortLabels ? 84 : 102;
            float simWidth = shortLabels ? 94 : 111;
            float firstY = trayHeight + (twoRows ? 6 : 10);
            float actionY = trayHeight + (twoRows ? 51 : 10);
            float actionX = twoRows ? margin : margin + simWidth + 19;
            float end = width - margin;
            Place(bar, 0, screenHeight - height * layoutScale, width, height);
            bar.style.scale = new Scale(new Vector3(layoutScale, layoutScale, 1));
            Place(options, 0, 0, width, trayHeight);
            Place(optionsButton, margin, firstY, simWidth, 36);
            Place(views, end - viewWidth - 48, firstY, viewWidth, 36);
            Size(viewButtons[View.SideBySide], shortLabels ? 53 : 63);
            Size(viewButtons[View.Instruments], shortLabels ? 60 : 75);
            Size(viewButtons[View.Companion], shortLabels ? 96 : 115);
            Place(utilities, end-41, firstY, 41, 36); Size(fullscreen, 41);
            Open(views, !dedicated); Open(utilities, !dedicated);
            Place(ignitionRow, actionX, actionY, driveWidth, 36);
            Size(start, shortLabels ? 73 : 95, 5);
            gears.style.width = shiftWidth+4; gears.style.flexShrink=0; gears.style.marginRight=5;
            foreach (var item in new[] {DeskControl.Park, DeskControl.Reverse, DeskControl.Drive})
            {
                var key=actions[item]; Size(key,shiftWidth/3); key.style.paddingLeft=key.style.paddingRight=0;
            }
            Size(gas,shortLabels?58:79,4); Size(brake,shortLabels?41:55);
            float timeWidth = twoRows ? Mathf.Min(107, Mathf.Max(0,width-554)) : 122;
            float openWidth = (shortLabels ? 207 : 244) + (timeWidth > 20 ? timeWidth+6 : 0);
            Place(openingRow,actionX,actionY,openWidth,36);
            Size(play,shortLabels?99:116,4); Size(enter,shortLabels?100:115,6);
            timeline.style.width = timeWidth;
            Open(timeline,timeWidth > 20);
            float readX = twoRows ? end-readingWidth : actionX+(player.MonitorWelcomeShowing?openWidth:driveWidth)+18;
            Place(readout,readX,actionY,readingWidth,36);
            float hintX=readX+readingWidth+18;
            float hintWidth=(dedicated?end:end-viewWidth-58)-hintX;
            Place(keyboardHint,hintX,actionY,Mathf.Max(0,hintWidth),36);
            Open(keyboardHint,!twoRows && hintWidth>=260);
            Place(lamp,0,3,6,6); Place(stateLabel,11,-4,readingWidth-9,20); Place(speed,0,14,readingWidth,22);
            hasLayout = true;
            UpdatePhase();
            return height * layoutScale;
        }

        internal bool Expanded => optionsOpen;
        static float TrayHeight(float logicalWidth) => logicalWidth < 650 ? 244 : 202;
        internal void SetView(View mode, bool inspectDash)
        {
            view = mode;
            foreach (var item in viewButtons)
                item.Value.EnableInClassList("monitor-selected", item.Key == mode);
            inspect.text = inspectDash ? "Full cabin" : "Inspect dash";
            inspect.tooltip = inspectDash ? "Return to the full cabin" : "Enlarge both displays in the mounted cockpit";
            Open(inspect, view == View.InCar);
        }

        void UpdatePhase()
        {
            opening = player.MonitorWelcomeShowing;
            Open(openingRow, opening);
            Open(ignitionRow, !opening);
            Open(openingSection, opening);
            Open(shiftSection, !opening);
            Open(replaySection, !opening);
        }
        internal void ToggleOptions()
        {
            optionsOpen = !optionsOpen;
            Open(options, optionsOpen);
            optionsButton.EnableInClassList("monitor-selected", optionsOpen);
            optionsButton.text = optionsOpen ? "Simulator  ▾" : "Simulator  ▴";
            if (optionsOpen)
            {
                ShowCategory(player.MonitorWelcomeShowing ? "Display" : category);
                RefreshFixtures();
            }
            else CancelSessionRequest();
            layoutChanged?.Invoke();
        }
        internal bool CloseOptions()
        {
            if (!optionsOpen) return false;
            ToggleOptions();
            return true;
        }

        internal void Refresh()
        {
            if (!hasLayout) return;
            if (opening != player.MonitorWelcomeShowing)
            {
                UpdatePhase();
                layoutChanged?.Invoke();
            }
            if (optionsOpen && Time.unscaledTime >= nextFixtureRefresh) RefreshFixtures();
            if (opening) SyncOpeningTimeline();
            var state = player.State;
            bool core = state.InstrumentFeedAvailable;
            bool engine = state.Flag("engine");
            bool stop = state.HasStopWarning;
            string activity = opening ? "Opening" : player.DeskShutdownPending ? "Confirm stop" : !core ? "No signal" : stop ? "Stop warning" :
                state.Flag("pause") ? "Paused" : state.Starting ? "Starting" : state.CanTakeOverDrivingSample ? "Staged" :
                state.LiveDrive || state.ParkingActive ? "Live" : engine ? "Idle" : "Parked";
            string keys=opening ? "Space  Play / pause    ·    Enter  Cockpit" : player.DeskShutdownPending ? "Y  Confirm    ·    Esc  Cancel" : state.ParkingActive ? "W  Creep    ·    S  Brake    ·    P  Park" : state.LiveDrive ? "W  Accelerate    ·    S  Brake    ·    M  Gearbox" : engine ? "D  Drive    ·    R  Reverse" : "I  Start engine    ·    F7  Simulator";
            if(!core)keys="F7  Simulator  ·  Faults  ·  Restore parked feed";
            else if(stop)keys=state.LiveDrive?"S  Brake    ·    P  Park once stopped":"F7  Simulator  ·  Faults";
            else if(state.Flag("pause"))keys="F7  Simulator  ·  Drive  ·  Resume";
            if(keyboardHint.text!=keys)keyboardHint.text=keys;
            if (stateLabel.text != activity)
            {
                stateLabel.text = activity;
                lamp.style.backgroundColor = activity is "Live" or "Idle" ? LiveLamp : activity is "No signal" or "Stop warning" ? FaultLamp : IdleLamp;
            }
            if (opening)
            {
                int second = Mathf.FloorToInt(state.WelcomePosition);
                if (second != shownOpeningSecond)
                    speed.text = "0:0" + second + " / 0:0" + Mathf.FloorToInt(CockpitState.WelcomeLength);
                shownOpeningSecond = second;
            }
            else
            {
                // Match the primary speedometer, including its missing-signal state.
                string raw = core ? state.Get("speed") : "—";
                if (shownOpeningSecond >= 0 || raw != shownSpeed) speed.text = raw + " km/h";
                shownOpeningSecond = -1;
                shownSpeed = raw;
            }

            start.text = player.DeskShutdownPending || state.Scene == "stop" ? (shortLabels ? "Confirm" : "Confirm stop") : state.Starting ? "Starting" :
                engine ? (shortLabels ? "Stop" : "Stop engine") : (shortLabels ? "Start" : "Start engine");
            start.tooltip = player.DeskShutdownPending || state.Scene == "stop" ? "Confirm shutdown  ·  Y" : engine ? "Stop the engine in Park  ·  I" : "Start the engine in Park  ·  I";
            gas.text = state.ParkingActive ? "Creep" : shortLabels ? "Accel" : "Accelerate";
            actions[DeskControl.Drive].tooltip = state.CanTakeOverDrivingSample ? "Take control of this staged speed  ·  D" : "Select Drive  ·  D";
            gearbox.text = state.Get("transmission") == "Manual" ? "Manual" : "Automatic";
            play.text = state.WelcomeState switch {
                WelcomeTransport.Playing => "Pause", WelcomeTransport.Paused => "Resume", WelcomeTransport.Finished => "Play again", _ => "Play opening"
            };
            foreach (var action in actions)
            {
                var button = action.Value;
                var available = player.DeskAvailable(action.Key);
                if (button.enabledSelf != available) button.SetEnabled(available);
            }
            actions[DeskControl.Drive].EnableInClassList("monitor-selected", state.LiveDrive);
            actions[DeskControl.Reverse].EnableInClassList("monitor-selected", state.ParkingActive);
            actions[DeskControl.Park].EnableInClassList("monitor-selected", state.VerifiedPark);
            gas.EnableInClassList("monitor-pedal-held", state.ThrottleHeld);
            brake.EnableInClassList("monitor-pedal-held", state.BrakeHeld);
            if (Time.unscaledTime >= nextFullscreenRead)
            {
                nextFullscreenRead = Time.unscaledTime + .5f;
                fullscreen.tooltip = player.MonitorFullscreen ? "Leave full screen  ·  F11" : "Enter full screen  ·  F11";
            }
        }
    }
}
