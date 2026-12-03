using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using View = Apex.R1.CockpitPlayer.PreviewMode;

namespace Apex.R1
{
    // The monitor toolbar lives outside both native panels and stays put when either display is enlarged.
    internal sealed class DesktopDriveDesk
    {
        readonly CockpitPlayer player;
        readonly VisualElement bar, views, ignitionRow, openingRow, gears, utilities, readout, lamp, options;
        readonly VisualElement shiftSection, replaySection, openingSection;
        readonly ScrollView optionList;
        readonly Label speed, stateLabel;
        readonly Button optionsButton, fullscreen, inspect, start, gas, brake, play, enter, gearbox;
        readonly Dictionary<View, Button> viewButtons = new();
        readonly Dictionary<DeskControl, Button> actions = new();
        readonly Dictionary<DeskControl, int> pedalPointers = new();
        bool optionsOpen, opening, shortLabels, hasLayout;
        float width, height, layoutScale, nextFullscreenRead;
        View view;
        string shownSpeed;
        int shownOpeningSecond = -1;
        static readonly Color LiveLamp = new Color32(190, 221, 119, 255);
        static readonly Color IdleLamp = new Color32(116, 135, 134, 255);
        static readonly Color FaultLamp = new Color32(247, 149, 113, 255);

        public DesktopDriveDesk(CockpitPlayer player, VisualElement root, Action<View> select, Action inspectDash, Action toggleFullscreen, Action fitWindow)
        {
            this.player = player;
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
            utilities = Row(bar, "Monitor utilities");
            optionsButton = MakeButton(utilities, "Monitor more", "More  ▴", "More controls and views", ToggleOptions);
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

            options = Part(bar, "Monitor options", "monitor-menu");
            options.AddToClassList("monitor-key-menu");
            options.pickingMode = PickingMode.Position;
            options.style.display = DisplayStyle.None;
            optionList = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            options.Add(optionList);
            var menuBody = optionList.contentContainer;
            SectionTitle(menuBody, "Views");
            var extraViews = MenuRow(menuBody);
            AddView(extraViews, View.InCar, "In car", "View the mounted display  ·  F4", select).style.width = 130;
            AddView(extraViews, View.Stacked, "Stacked", "Stack the two displays  ·  F5", select).style.width = 130;
            inspect = MakeButton(menuBody, "In car framing", "Inspect dash", "Enlarge the installed glass", inspectDash);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            MakeButton(menuBody, "Fit monitor window", "Fit window", "Fit the window around the current display", fitWindow);
#endif
            shiftSection = Part(menuBody, "Transmission options");
            SectionTitle(shiftSection, "Transmission");
            var shifts = MenuRow(shiftSection);
            gearbox = Command(shifts, DeskControl.Gearbox, "Automatic", "Switch automatic or manual  ·  M");
            gearbox.style.width = 130;
            Command(shifts, DeskControl.Downshift, "Shift −", "Shift down  ·  Q").style.width = 63;
            Command(shifts, DeskControl.Upshift, "Shift +", "Shift up  ·  E").style.width = 63;
            replaySection = Part(menuBody, "Replay options");
            var replay = Command(replaySection, DeskControl.Replay, "Replay opening", "Replay the opening while parked");
            replay.clicked += () => CloseOptions();
            openingSection = Part(menuBody, "Timeline options");
            SectionTitle(openingSection, "Opening timeline");
            var seek = MenuRow(openingSection);
            Command(seek, DeskControl.WelcomeEarlier, "Back 1 s", "Seek back one second  ·  ←").style.width = 130;
            Command(seek, DeskControl.WelcomeLater, "Forward 1 s", "Seek forward one second  ·  →").style.width = 130;
            Command(openingSection, DeskControl.WelcomeRestart, "Restart opening", "Restart the opening  ·  Home");

            root.RegisterCallback<PointerDownEvent>(ev => {
                if (!optionsOpen || ev.target is not VisualElement target || options.Contains(target) ||
                    target == options || target == optionsButton || optionsButton.Contains(target)) return;
                CloseOptions();
            }, TrickleDown.TrickleDown);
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

        internal static float HeightForWidth(float pixels)
        {
            float scale = ScaleForWidth(pixels);
            return RowHeight(pixels / scale) * scale;
        }

        internal float Arrange(float screenWidth, float screenHeight)
        {
            layoutScale = ScaleForWidth(screenWidth);
            width = screenWidth / layoutScale;
            bool twoRows = width < 970;
            shortLabels = width < 650;
            height = RowHeight(width);
            float margin = shortLabels ? 8 : 16;
            float viewWidth = shortLabels ? 213 : 263;
            float utilityWidth = shortLabels ? 96 : 112;
            float shiftWidth = shortLabels ? 84 : 102;
            float driveWidth = shortLabels ? 274 : 354;
            float readingWidth = shortLabels ? 75 : 95;
            float mainY = twoRows ? 51 : 10;
            float middleLeft = twoRows ? margin : margin + viewWidth + 12;
            float middleRight = twoRows ? width - margin - readingWidth - 5 : width - margin - readingWidth - utilityWidth - 16;
            float drivingX = twoRows ? middleLeft : (middleLeft + middleRight - driveWidth) / 2;
            float openWidth = shortLabels ? 221 : 264;
            float openingX = twoRows ? middleLeft : (middleLeft + middleRight - openWidth) / 2;

            Place(bar, 0, screenHeight - height * layoutScale, width, height);
            bar.style.scale = new Scale(new Vector3(layoutScale, layoutScale, 1));
            Place(views, margin, twoRows ? 6 : 10, viewWidth, 36);
            Size(viewButtons[View.SideBySide], shortLabels ? 53 : 66);
            Size(viewButtons[View.Instruments], shortLabels ? 60 : 76);
            Size(viewButtons[View.Companion], shortLabels ? 96 : 117);
            Place(utilities, width - utilityWidth - margin, twoRows ? 6 : 10, utilityWidth, 36);
            Size(optionsButton, utilityWidth - 41);
            Size(fullscreen, 41);

            Place(ignitionRow, drivingX, mainY, driveWidth, 36);
            Size(start, shortLabels ? 73 : 95, 5);
            gears.style.width = shiftWidth + 4;
            gears.style.flexShrink = 0;
            gears.style.marginRight = 5;
            foreach (var item in new[] {DeskControl.Park, DeskControl.Reverse, DeskControl.Drive})
            {
                var key = actions[item];
                Size(key, shiftWidth / 3);
                key.style.paddingLeft = key.style.paddingRight = 0;
            }
            Size(gas, shortLabels ? 58 : 79, 4);
            Size(brake, shortLabels ? 41 : 55);
            Place(openingRow, openingX, mainY, openWidth, 36);
            Size(play, shortLabels ? 109 : 130, 6);
            Size(enter, shortLabels ? 105 : 125);
            Place(readout, width - margin - readingWidth - (twoRows ? 0 : utilityWidth + 8), mainY, readingWidth, 36);
            Place(lamp, 0, 3, 6, 6);
            Place(stateLabel, 11, -4, readingWidth - 9, 20);
            Place(speed, 0, 14, readingWidth, 22);
            options.style.right = margin;
            options.style.bottom = height + 4;
            float menuRoom = screenHeight / layoutScale - height - 32;
            optionList.style.maxHeight = Mathf.Max(40, menuRoom);
            options.style.width = menuRoom < 260 ? 312 : 292;
            hasLayout = true;
            UpdatePhase();
            return height * layoutScale;
        }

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
        void ToggleOptions()
        {
            optionsOpen = !optionsOpen;
            Open(options, optionsOpen);
            optionsButton.EnableInClassList("monitor-selected", optionsOpen);
            optionsButton.text = optionsOpen ? "More  ▾" : "More  ▴";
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
            if (opening != player.MonitorWelcomeShowing) UpdatePhase();
            var state = player.State;
            bool core = state.Flag("core");
            bool engine = state.Flag("engine");
            string activity = opening ? "Opening" : !core ? "No signal" : state.Flag("pause") ? "Paused" :
                state.Flag("redFault") ? "Oil warning" : state.Starting ? "Starting" : state.CanTakeOverDrivingSample ? "Staged" :
                state.LiveDrive || state.ParkingActive ? "Live" : engine ? "Idle" : "Parked";
            if (stateLabel.text != activity)
            {
                stateLabel.text = activity;
                lamp.style.backgroundColor = activity is "Live" or "Idle" ? LiveLamp : activity is "No signal" or "Oil warning" ? FaultLamp : IdleLamp;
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

            start.text = state.Scene == "stop" ? (shortLabels ? "Confirm" : "Confirm stop") : state.Starting ? "Starting" :
                engine ? (shortLabels ? "Stop" : "Stop engine") : (shortLabels ? "Start" : "Start engine");
            start.tooltip = state.Scene == "stop" ? "Confirm shutdown  ·  Y" : engine ? "Stop the engine in Park  ·  I" : "Start the engine in Park  ·  I";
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
