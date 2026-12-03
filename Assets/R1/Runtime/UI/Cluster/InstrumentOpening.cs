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
            var plate = Panel(canvas, 0, 0, 1920, 720, Base);
            plate.name = "Opening driver plate";
            plate.style.overflow = Overflow.Hidden;
            DriverGrain(plate);

            var badge = OpeningBadge(plate, 518, 126, 884, "driver");
            var greeting = Text(plate, 286, 92, 1348, 147, "", 88, Ink, true, TextAnchor.MiddleCenter, true);
            greeting.name = "Opening driver greeting";

            // This is the very same dial and gear group that drives the road display.
            primary.BringToFront();
            DriverIndicatorLamps(canvas);
            DriverWarningLamps(canvas);

            float lastTime = -1;
            bool lastReduced = !Reduced, lastActive = false;
            string lastName = null;
            void Paint()
            {
                float time = state.WelcomePosition;
                bool active = DriverOpeningActive;
                string person = OpeningProfile();
                if (time == lastTime && Reduced == lastReduced && active == lastActive && person == lastName) return;
                lastTime = time;
                lastReduced = Reduced;
                lastActive = active;
                lastName = person;

                float uncover = Reduced ? (time >= WelcomeDuration ? 1 : 0) : OpeningEase(5.72f, DriverOpeningClearTime, time);
                plate.style.display = DriverShowsOpeningPlate ? DisplayStyle.Flex : DisplayStyle.None;
                plate.style.opacity = 1 - uncover;
                float signature = OpeningSignature(time);
                float salutation = OpeningGreeting(time);
                badge.style.opacity = signature;
                badge.style.display = signature > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                greeting.text = person.Length == 0 ? "Welcome." : "Welcome, " + person + ".";
                greeting.style.fontSize = person.Length > 16 ? 64 : 88;
                greeting.style.opacity = salutation;
                greeting.style.display = salutation > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            Paint();
            readings.Add(Paint);
            animation.Add(_ => Paint());
        }
    }
}
