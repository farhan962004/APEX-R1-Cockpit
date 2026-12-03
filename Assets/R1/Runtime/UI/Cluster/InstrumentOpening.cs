using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        const float DriverOpeningClearTime = 6.34f;
        bool DriverShowsOpeningPlate => DriverOpeningActive &&
            state.WelcomePosition < (Reduced ? WelcomeDuration : DriverOpeningClearTime);

        void DriverOpening(VisualElement canvas)
        {
            DrawInstruments(canvas, false);
            var primary = canvas.Q("Driver primary instruments");
            var plate = Box(canvas, 0, 0, 1920, 720);
            plate.name = "Opening driver plate";
            plate.style.overflow = Overflow.Hidden;
            var shutter = Box(plate, 0, 0, 1920, 720);
            shutter.name = "Opening instrument shutter";
            shutter.style.overflow = Overflow.Hidden;
            var finish = Panel(shutter, 0, 0, 1920, 720, Base);
            DriverIntakeSurface(finish);

            float revealEdge = 0;
            var lip = Drawing(plate, 0, 0, 1920, 720, pen =>
            {
                // A single folded edge uncovers the real header, then the RPM flag, then the lower readings.
                var edge = new[] {
                    P(0,revealEdge),P(309,revealEdge),P(331,revealEdge-13),P(642,revealEdge-13),
                    P(662,revealEdge-24),P(1192,revealEdge-24),P(1213,revealEdge-13),
                    P(1589,revealEdge-13),P(1615,revealEdge),P(1920,revealEdge)
                };
                pen.fillColor = Base;
                pen.BeginPath();
                pen.MoveTo(P(0, revealEdge + 1));
                foreach (var point in edge) pen.LineTo(point);
                pen.LineTo(P(1920, revealEdge + 1));
                pen.ClosePath();
                pen.Fill();
                if (revealEdge > 264 && revealEdge < 611)
                {
                    // The two wing edges pass beside the permanent sight window, including the counters of 0 and P.
                    WakeStroke(pen, edge, 0, 647, C("#46575a"), 2);
                    WakeStroke(pen, edge, 1334, 2010, C("#46575a"), 2);
                }
                else Stroke(pen, C("#46575a"), 2, edge);
            });
            lip.name = "Opening instrument shutter edge";
            OpeningCalibration(plate);
            const float signatureWidth = 660;
            var badge = WakeBadge(plate, 0, 0, signatureWidth, "driver");
            var greetingWindow = Box(plate, 67, 334, 578, 115);
            greetingWindow.style.overflow = Overflow.Hidden;
            var greeting = Text(greetingWindow, 0, 0, 572, 108, "", 54, C("#c4ceca"), false, TextAnchor.MiddleLeft, true);
            greeting.name = "Opening driver greeting";

            // The actual road instruments and their telltales stay above the entire film.
            primary.BringToFront();
            DriverIndicatorLamps(canvas);
            DriverWarningLamps(canvas);

            float previous = -1;
            bool lastReduced = !Reduced, lastActive = false;
            string lastName = null;
            void Paint()
            {
                float time = state.WelcomePosition;
                bool active = DriverOpeningActive;
                string person = OpeningProfile();
                if (time == previous && Reduced == lastReduced && active == lastActive && person == lastName) return;
                previous = time;
                lastReduced = Reduced;
                lastActive = active;
                lastName = person;
                plate.style.display = DriverShowsOpeningPlate ? DisplayStyle.Flex : DisplayStyle.None;
                if (!DriverShowsOpeningPlate) return;

                float dock = Reduced ? 0 : OpeningEase(2.12f, 3.54f, time);
                badge.style.left = Mathf.Lerp((1920 - signatureWidth) / 2, 66, dock);
                badge.style.top = Mathf.Lerp(104, 34.9f, dock);
                float badgeScale = Mathf.Lerp(1, 226.15f / signatureWidth, dock);
                badge.style.scale = new Scale(new Vector3(badgeScale, badgeScale, 1));
                badge.tintColor = Reduced ? C("#bac3bc") : Color.Lerp(C("#839095"), Color.white, OpeningEase(1.45f, 2.17f, time));
                // Once aligned, the paint on the real header takes over in the same position.
                bool badgeOn = time < (Reduced ? 4.08f : 3.92f);
                badge.style.display = badgeOn ? DisplayStyle.Flex : DisplayStyle.None;
                revealEdge = Reduced ? 0 : 94 * OpeningEase(3.50f, 3.90f, time)
                    + 220 * OpeningEase(3.76f, 4.38f, time)
                    + 440 * OpeningEase(5.53f, DriverOpeningClearTime, time);
                shutter.style.top = revealEdge;
                shutter.style.height = Mathf.Max(0, 720 - revealEdge);
                finish.style.top = -revealEdge;
                bool edgeOn = revealEdge > 1 && revealEdge < 744 && (time < 4.38f || time > 5.53f);
                lip.style.display = edgeOn ? DisplayStyle.Flex : DisplayStyle.None;
                if (edgeOn) lip.MarkDirtyRepaint();

                greeting.text = person.Length == 0 ? "Welcome." : "Welcome, " + person + ".";
                greeting.style.fontSize = person.Length > 13 ? 42 : 54;
                bool greeted = time >= 4.08f && (Reduced || time < 5.73f);
                greeting.style.display = greeted ? DisplayStyle.Flex : DisplayStyle.None;
                float enter = OpeningEase(4.08f, 4.48f, time), leave = OpeningEase(5.39f, 5.73f, time);
                greeting.style.translate = new Translate(0, Reduced ? 0 : 112 * (1 - enter - leave));
            }
            Paint();
            readings.Add(Paint);
            animation.Add(_ => Paint());
        }
    }
}
