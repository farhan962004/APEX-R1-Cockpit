using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void TrackPerformance(VisualElement card, CircuitDefinition circuit)
        {
            CircuitTrace(card, 17, 142, 374, 157, true, circuit);
            Panel(card, 394, 142, 1, 145, Line);
            Kicker(card, 420, 133, 301, "RUN TIME");
            Live(card, 419, 161, 302, 48, () => CockpitState.TimeText(state.TrackElapsedSeconds),
                39, Ink, true, TextAnchor.MiddleLeft, true).name = "Track run time";
            Kicker(card, 420, 215, 302, "TOP SPEED");
            Live(card, 419, 242, 302, 49, () => state.TrackTopText,
                38, Ink, true, TextAnchor.MiddleLeft, true).name = "Track measured top speed";

            Panel(card, 31, 302, 689, 1, Line);
            Kicker(card, 32, 312, 310, "0–60 MPH");
            Kicker(card, 391, 312, 330, "0–100 KM/H");
            Live(card, 30, 339, 310, 54, () => CockpitState.TrackSprintText(state.TrackZeroSixtySeconds),
                39, Ink, true, TextAnchor.MiddleLeft, true).name = "Track sixty mph sprint";
            Live(card, 389, 339, 330, 54, () => CockpitState.TrackSprintText(state.TrackZeroHundredSeconds),
                39, Ink, true, TextAnchor.MiddleLeft, true).name = "Track hundred kph sprint";
            Live(card, 32, 399, 680, 36, () => state.TrackLaunchCaption, 21, Muted);
        }

        void StandingStartBoard(VisualElement card, bool go)
        {
            Kicker(card, 32, 21, 824, "MANUAL STOPWATCH  /  STANDING START");
            Live(card, 27, 64, 244, 179, () => go ? "GO" : state.TrackCountdownDisplay, 152,
                go ? Track : Ink, true, TextAnchor.MiddleCenter, true).name = "Track countdown numeral";
            Panel(card, 284, 84, 2, 140, Line);
            Text(card, 315, 83, 550, 70, go ? "Clock running" : "Hold stationary", 49, Ink, true, TextAnchor.MiddleLeft, true);
            Text(card, 318, 157, 550, 63, go ? "Sprint times start at first motion." : "The run clock starts on GO.", 29, Muted);
            var lights = new VisualElement[3];
            const float gateWidth = 267;
            for (int i = 0; i < lights.Length; i++)
            {
                var rail = Panel(card, 32 + 284 * i, 265, gateWidth, 9, Line);
                lights[i] = Panel(rail, 0, 0, 0, 9, Track);
            }
            float displayed = -1;
            void PaintGates(float dt)
            {
                float target = state.TrackCountdownProgress * lights.Length;
                float next = Reduced ? Mathf.Min(lights.Length, Mathf.Floor(target + .0001f) + 1) :
                    displayed < 0 ? target : Mathf.MoveTowards(displayed, target, 1.7f * dt);
                if (Mathf.Abs(next - displayed) < .002f) return;
                displayed = next;
                for (int i = 0; i < lights.Length; i++)
                    lights[i].style.width = gateWidth * Mathf.Clamp01(displayed - i);
            }
            PaintGates(0);
            animation.Add(PaintGates);
            if (go)
                Key(card, 31, 346, 414, 74, "Finish session", "Finish session", "flag", Control.Soft);
            else
                Key(card, 31, 346, 414, 74, "Cancel track countdown", "Cancel countdown", "back", Control.Soft);
        }

        void TrackApproach(VisualElement card)
        {
            const float gate = 787;
            const float width = 837;
            float range = (float)System.Math.Max(25, state.DistanceToTimingLine);
            float remaining = (float)state.DistanceToTimingLine;
            float marker = Mathf.Lerp(8, gate - 3, 1 - Mathf.Clamp01(remaining / range));
            var approach = Drawing(card, 32, 211, width, 53, pen => {
                Stroke(pen, Line, 3, P(8, 27), P(gate, 27));
                for (int i = 0; i < 9; i++)
                {
                    float x = 8 + (gate - 8) * i / 8;
                    Stroke(pen, Quiet, 1.4f, P(x, 23), P(x, 33));
                }
                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 2; col++)
                {
                    float x = gate + col * 7, y = 16 + row * 7;
                    Shape(pen, (row + col) % 2 == 0 ? Ink : Line, P(x,y), P(x+7,y), P(x+7,y+7), P(x,y+7));
                }
                if (Reduced) return;
                Stroke(pen, Track, 3, P(8, 27), P(marker, 27));
                Shape(pen, Track, P(marker - 8, 15), P(marker + 5, 27), P(marker - 8, 39));
            });
            approach.name = "Track start line approach";
            if (!Reduced) readings.Add(() => {
                float distance = (float)state.DistanceToTimingLine;
                float next = Mathf.Lerp(8, gate - 3, 1 - Mathf.Clamp01(distance / range));
                if (Mathf.Abs(next - marker) < .35f) return;
                marker = next;
                approach.MarkDirtyRepaint();
            });
        }

        void TrackCrossingCue(VisualElement card)
        {
            const float width = 398;
            var cue = Box(card, 479, 17, width, 45);
            cue.name = "Track start line cue";
            var caption = Text(cue, 0, 0, width - 3, 33, "", 20, Track, true, TextAnchor.MiddleRight);
            float strength = 0;
            var glint = Drawing(cue, 0, 37, width, 4, pen => {
                Stroke(pen, A(Track, .48f), 1.5f, P(0, 2), P(width, 2));
                if (Reduced) return;
                float centre = Mathf.Lerp(0, width, 1 - strength);
                Stroke(pen, Track, 3, P(Mathf.Max(0, centre - 48), 2), P(Mathf.Min(width, centre + 12), 2));
            });
            string last = null;
            void Update(float dt)
            {
                string message = state.TrackStartCue;
                bool changed = message != last;
                if (changed)
                {
                    last = caption.text = message;
                    cue.style.display = message.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
                    strength = state.TrackCueStrength;
                }
                if (message.Length == 0) return;
                float next = Reduced ? 1 : Mathf.MoveTowards(strength, state.TrackCueStrength, 1.7f * dt);
                if (!changed && Mathf.Abs(next - strength) < .001f) return;
                strength = next;
                glint.MarkDirtyRepaint();
            }
            Update(0);
            animation.Add(Update);
        }
    }
}
