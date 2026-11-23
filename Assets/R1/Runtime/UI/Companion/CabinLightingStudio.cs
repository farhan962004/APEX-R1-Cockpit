using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        CabinLightProjection previewLights;
        int lightTabDirection;

        static Color CabinLampHue(string preset) => CabinLightProjection.Hue(preset);

        void CabinLightingPage(VisualElement p)
        {
            bool parked = state.CanTuneLighting;
            bool readingPage = parked && detail == "reading";
            bool syncPage = parked && detail == "sync";
            if (!parked && (detail == "reading" || detail == "sync")) detail = "";
            Text(p, 179, 78, 613, 71, "Cabin lighting", 57, Ink, true, TextAnchor.MiddleLeft, true);
            var indicator = Panel(p, 888, 106, 12, 12, Ink, 6);
            Live(p, 910, 86, 214, 54, () => state.AmbientSummary, 23, Muted, true);
            readings.Add(() => indicator.style.backgroundColor = state.AmbientZoneLit("ambientDash") || state.AmbientZoneLit("ambientDoors") || state.AmbientZoneLit("ambientFeet") ? CabinLampHue(V("ambientPreset")) : Quiet);
            const float previewWidth = 926;
            CabinLightingPreview(p, 178, 152, previewWidth, previewWidth * 819f / 1921f);
            var card = SurfaceCard(p, 1124, 89, 736, 456);
            if (!parked) { DrivingLights(card); return; }

            string activeTab = readingPage ? "reading" : syncPage ? "sync" : "";
            void Tab(float x, float width, string id, string title, string next, int ordinal)
            {
                bool on = next == activeTab;
                var tab = Touch(card, x, 9, width, 56, id, () => {
                    if (on) return;
                    int previous = readingPage ? 1 : syncPage ? 2 : 0;
                    lightTabDirection = ordinal > previous ? 1 : -1;
                    OpenDetail(next);
                }, Control.Ghost);
                Text(tab, 0, 0, width, 53, title, 27, on ? Ink : Muted, on, TextAnchor.MiddleCenter);
                if (on) Panel(tab, 22, 51, width - 44, 3, Ink, 2);
            }
            Tab(13, 210, "Cabin ambience tab", "Ambience", "", 0);
            Tab(224, 258, "Cabin reading tab", "Reading lights", "reading", 1);
            Tab(485, 234, "Cabin music tab", "Music sync", "sync", 2);
            Panel(card, 26, 73, 680, 1, Line);
            var body = Box(card, 25, 81, 686, 363);
            if (readingPage) CabinReadingPanel(body);
            else if (syncPage) CabinMusicPanel(body);
            else CabinAmbiencePanel(body);
            if (lightTabDirection != 0 && !Reduced)
            {
                int direction = lightTabDirection;
                float elapsed = 0;
                animation.Add(dt => {
                    if (elapsed >= 1) return;
                    elapsed = Mathf.Min(1, elapsed + dt / .18f);
                    float remaining = (1 - elapsed) * (1 - elapsed);
                    body.style.translate = new Translate(direction * remaining * 15, 0);
                    body.style.opacity = 1 - remaining * .2f;
                });
            }
            lightTabDirection = 0;
        }

        void CabinLightingPreview(VisualElement p, float x, float y, float width, float height)
        {
            var frame = Box(p, x, y, width, height);
            frame.name = "Illuminated R1 interior";
            frame.style.overflow = Overflow.Hidden;
            Corners(frame, 11);
            Picture(frame, 0, 0, width, height, "Studio/cabin-lighting", C("#c5c6c7"), ScaleMode.StretchToFill);
            previewLights ??= new CabinLightProjection(state);
            previewLights.Bind(frame, "cabin-light-", true);
            animation.Add(previewLights.Animate);
            Border(frame, Line);
        }

        void CabinMusicPanel(VisualElement body)
        {
            Text(body, 3, 5, 455, 56, "Follow the music", 34, Ink, true);
            LightingToggle(body, 482, 7, 198, 56, "Toggle music sync", state.MusicSyncEnabled);
            Live(body, 3, 66, 670, 44, () => state.MusicSyncStatus, 25, Muted);
            Panel(body, 2, 128, 677, 1, Line);
            Kicker(body, 4, 145, 650, "AMPLITUDE BY ZONE");
            var names = new[] { "Dashboard", "Doors", "Footwells" };
            var fields = new[] { "ambientDash", "ambientDoors", "ambientFeet" };
            for (int i = 0; i < names.Length; i++)
            {
                int channel = i;
                float y = 193 + 51 * i;
                Text(body, 4, y, 208, 44, names[i], 24, Ink);
                Panel(body, 225, y+18, 446, 7, Line, 3);
                var fill = Panel(body, 225, y+18, 1, 7, CabinLampHue(V("ambientPreset")), 3);
                animation.Add(_ => fill.style.width = state.AmbientZoneLit(fields[channel]) ?
                    446 * state.AmbientLevel / 100f * state.MusicZoneGain(channel) : 0);
            }
        }

        void CabinAmbiencePanel(VisualElement body)
        {
            Text(body, 3, 3, 434, 50, "Ambient lighting", 31, Ink, true);
            LightingToggle(body, 483, 0, 198, 54, "Cabin ambience power", F("ambientPower"));
            float presetWidth = 161;
            for (int i = 0; i < CockpitState.AmbientPresets.Length; i++)
            {
                string preset = CockpitState.AmbientPresets[i];
                var button = Touch(body, 3 + i * 171, 66, presetWidth, 62, "Ambient preset " + preset,
                    () => dispatch("Ambient preset " + preset), V("ambientPreset") == preset ? Control.Selected : Control.Soft);
                Panel(button, 13, 20, 10, 22, CabinLampHue(preset), 5);
                Text(button, 26, 0, presetWidth - 31, 60, preset, 22, Ink, true, TextAnchor.MiddleCenter);
            }
            Text(body, 3, 139, 390, 38, "Brightness", 24, Muted);
            var value = Text(body, 490, 137, 188, 42, state.AmbientLevel + "%", 26, Ink, true, TextAnchor.MiddleRight);
            CabinBrightnessSlider(body, value, 1, 176, 681);
            Panel(body, 2, 239, 680, 1, Line);
            Text(body, 3, 251, 407, 38, "Illuminated zones", 24, Muted);
            void Zone(int index, string action, string title, string field)
            {
                bool on = F(field);
                var control = Touch(body, 3 + 228 * index, 294, 218, 60, action, () => dispatch(action), on ? Control.Selected : Control.Soft);
                var mark = Panel(control, 15, 22, 15, 15, on ? CabinLampHue(V("ambientPreset")) : Color.clear, 8);
                Border(mark, on ? CabinLampHue(V("ambientPreset")) : Muted, 1);
                Text(control, 39, 0, 168, 57, title, 23, Ink, true, TextAnchor.MiddleLeft);
                control.tooltip = title + (on ? " on" : " off");
            }
            Zone(0, "Ambient dashboard", "Dashboard", "ambientDash");
            Zone(1, "Ambient doors", "Doors", "ambientDoors");
            Zone(2, "Ambient footwells", "Footwells", "ambientFeet");
        }

        void CabinBrightnessSlider(VisualElement body, Label value, float x, float y, float width)
        {
            var slider = Box(body, x, y, width, 51);
            slider.name = "Cabin brightness slider";
            slider.pickingMode = PickingMode.Position;
            slider.focusable = true;
            slider.tooltip = "Cabin brightness";
            Panel(slider, 13, 24, width - 26, 5, Line, 3);
            var fill = Panel(slider, 13, 24, 0, 5, CabinLampHue(V("ambientPreset")), 3);
            var knob = Panel(slider, 0, 12, 28, 28, Ink, 14);
            Border(knob, Base, 3);
            void Paint()
            {
                float length = (width - 26) * state.AmbientLevel / 100f;
                fill.style.width = length;
                knob.style.left = length;
                value.text = state.AmbientLevel + "%";
            }
            int pointer = -1;
            void Drag(Vector2 point)
            {
                int level = Mathf.RoundToInt(Mathf.InverseLerp(13, width - 13, slider.WorldToLocal(point).x) * 100);
                state.SetAmbientBrightness(level);
                Paint();
            }
            slider.RegisterCallback<PointerDownEvent>(e => {
                if (e.button != 0 || pointer >= 0) return;
                pointer = e.pointerId; slider.Focus(); slider.CapturePointer(pointer);
                Drag(e.position); e.StopPropagation();
            });
            slider.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == pointer) { Drag(e.position); e.StopPropagation(); } });
            void End(int id)
            {
                if (id != pointer) return;
                pointer = -1;
                if (slider.HasPointerCapture(id)) slider.ReleasePointer(id);
                dispatch("Save cabin brightness");
            }
            slider.RegisterCallback<PointerUpEvent>(e => { if (pointer == e.pointerId) { Drag(e.position); End(e.pointerId); e.StopPropagation(); } });
            slider.RegisterCallback<PointerCancelEvent>(e => End(e.pointerId));
            slider.RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId));
            slider.RegisterCallback<KeyDownEvent>(e => {
                if (e.keyCode != KeyCode.LeftArrow && e.keyCode != KeyCode.RightArrow) return;
                state.SetAmbientBrightness(state.AmbientLevel + (e.keyCode == KeyCode.RightArrow ? 1 : -1));
                dispatch("Save cabin brightness"); Paint(); e.StopPropagation();
            });
            slider.RegisterCallback<FocusInEvent>(_ => Border(knob, Aqua, 3));
            slider.RegisterCallback<FocusOutEvent>(_ => Border(knob, Base, 3));
            Paint(); readings.Add(Paint);
        }

        void LightingToggle(VisualElement card, float x, float y, float width, float height, string action, bool on, bool enabled = true)
        {
            var control = Touch(card, x, y, width, height, action, () => dispatch(action), Control.Soft, enabled);
            Text(control, 10, 0, width - 84, height - 2, on ? "On" : "Off", 24, Ink, true, TextAnchor.MiddleCenter);
            var track = Panel(control, width - 64, (height - 24) / 2, 48, 24, on ? C("#adbd89") : C("#364448"), 12);
            Panel(track, on ? 26 : 3, 3, 18, 18, on ? Base : Ink, 9);
            control.tooltip = action + (on ? " on" : " off");
        }

        void CabinReadingPanel(VisualElement body)
        {
            void Lamp(float y, string title, string input, string field)
            {
                Text(body, 3, y, 443, 50, title, 29, Ink, true);
                LightingToggle(body, 484, y, 196, 54, input, F(field));
                Panel(body, 2, y + 75, 677, 1, Line);
            }
            Lamp(12, "Driver reading light", "Driver reading lamp", "driverReading");
            Lamp(108, "Passenger reading light", "Passenger reading lamp", "passengerReading");
            Text(body, 3, 219, 454, 49, "Door courtesy", 29, Ink, true);
            LightingToggle(body, 484, 215, 196, 54, "Door courtesy lamps", F("ambientCourtesy"));
            Live(body, 3, 289, 670, 57, () => F("door") ?
                (state.CourtesyLit ? "Door open  ·  Courtesy lights on" : "Door open  ·  Courtesy lights off") :
                (F("ambientCourtesy") ? "Driver door closed  ·  Lights follow the door" : "Door-linked lighting is off"), 23, Muted);
        }

        void DrivingLights(VisualElement card)
        {
            Kicker(card, 28, 19, 566, F("valet") ? "VALET CONTROLS" : "DRIVING CONTROLS");
            Text(card, 26, 70, 443, 59, "Ambient lighting", 35, Ink, true);
            LightingToggle(card, 493, 72, 211, 56, "Cabin ambience power", F("ambientPower"));
            Panel(card, 29, 151, 673, 1, Line);
            Text(card, 27, 176, 355, 51, "Brightness", 26, Muted);
            Key(card, 352, 167, 84, 66, "Cabin light dimmer", "−", null, Control.Soft, null, F("ambientPower") && state.AmbientLevel > 0);
            Text(card, 445, 167, 145, 66, state.AmbientLevel + "%", 30, Ink, true, TextAnchor.MiddleCenter);
            Key(card, 604, 167, 99, 66, "Cabin light brighter", "+", null, Control.Soft, null, F("ambientPower") && state.AmbientLevel < 100);
            Panel(card, 29, 251, 673, 1, Line);
            Text(card, 27, 279, 439, 55, "Passenger reading light", 27, Ink, true);
            LightingToggle(card, 493, 278, 211, 55, "Passenger reading lamp", F("passengerReading"));
            if (F("driverReading"))
                Key(card, 28, 366, 676, 58, "Driver reading lamp", "Turn off driver reading light", null, Control.Soft);
            else Text(card, 29, 366, 671, 49, F("valet") ? "Personal lighting settings belong to the driver profile." : "Park to change colours and zones.", 22, Muted);
        }
    }
}
