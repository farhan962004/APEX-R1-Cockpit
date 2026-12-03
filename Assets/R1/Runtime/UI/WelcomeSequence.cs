using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal const float WelcomeDuration = CockpitState.WelcomeLength;
        const float WakeSeamTime = 1.43f;
        static readonly Color WakeIvory = C("#e4e9d6"), WakeAlloy = C("#668080");

        static float OpeningEase(float start, float end, float time) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

        string OpeningProfile()
        {
            if (!state.VerifiedPark) return "";
            return (F("valet") ? "Valet" : F("guest") ? "Guest" : V("account") ?? "").Trim();
        }

        static Image WakeBadge(VisualElement parent, float x, float y, float visibleWidth, string panel)
        {
            // a001 has 1440 x 144 painted pixels in its 1560 x 192 export.
            var badge = Original(parent, x, y, visibleWidth * 1560 / 1440, visibleWidth * 192 / 1440, "a001");
            badge.name = "Opening " + panel + " badge";
            badge.pickingMode = PickingMode.Ignore;
            badge.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            return badge;
        }

        static void WakeStroke(Painter2D pen, Vector2[] path, float from, float to, Color colour, float width)
        {
            if (to <= from || to <= 0 || colour.a <= .001f) return;
            pen.lineCap = LineCap.Round;
            pen.lineJoin = LineJoin.Round;
            pen.lineWidth = width;
            pen.strokeColor = colour;
            float travelled = 0;
            bool started = false;
            for (int i = 1; i < path.Length && travelled < to; i++)
            {
                Vector2 a = path[i - 1], b = path[i];
                float length = Vector2.Distance(a, b);
                float end = travelled + length;
                if (length > .01f && end > from && travelled < to)
                {
                    if (!started)
                    {
                        pen.BeginPath();
                        pen.MoveTo(Vector2.Lerp(a, b, Mathf.Clamp01((from - travelled) / length)));
                        started = true;
                    }
                    pen.LineTo(Vector2.Lerp(a, b, Mathf.Clamp01((to - travelled) / length)));
                }
                travelled = end;
            }
            if (started) pen.Stroke();
        }

        static float WakePathLength(Vector2[] path)
        {
            float length = 0;
            for (int i = 1; i < path.Length; i++) length += Vector2.Distance(path[i - 1], path[i]);
            return length;
        }

        // Distance zero is the physical join. Both panels use the same head and the same direction of travel.
        static void WakeRelay(Painter2D pen, Vector2[] path, float origin, float time)
        {
            float head = (time - WakeSeamTime) * 2040 - origin;
            WakeStroke(pen, path, head - 220, head + 17, A(Road, .13f), 12);
            WakeStroke(pen, path, head - 187, head + 9, A(Road, .68f), 4.5f);
            WakeStroke(pen, path, head - 70, head + 3, WakeIvory, 2.8f);
        }

        void WelcomeSequence(VisualElement parent)
        {
            var frame = Panel(parent, 0, 0, 1920, 720, Base);
            frame.name = "Companion opening artwork";
            frame.style.overflow = Overflow.Hidden;
            GarageOpening(frame);
            var titleGrade = GarageTitleGrade(frame);
            WakeBadge(frame, 82, 84, 368, "companion");

            // The film title rides the lower matte and the garage floor. The car occupies the middle of the shot.
            var titleLead = Box(frame, 81, 568, 290, 105);
            var titleEnd = Box(frame, 378, 568, 490, 105);
            titleLead.style.overflow = titleEnd.style.overflow = Overflow.Hidden;
            var precision = Text(titleLead, 0, -4, 290, 105, "Precision", 82, Ink, true, TextAnchor.MiddleLeft, true);
            var power = Text(titleEnd, 0, -4, 490, 105, "creates power.", 82, Ink, true, TextAnchor.MiddleLeft, true);
            precision.name = "Companion opening signature";
            var firstLine = Box(frame, 79, 251, 755, 113);
            var secondLine = Box(frame, 79, 355, 755, 117);
            firstLine.style.overflow = secondLine.style.overflow = Overflow.Hidden;
            var welcome = Text(firstLine, 0, -1, 750, 113, "Welcome,", 95, Ink, true, TextAnchor.MiddleLeft, true);
            var identity = Text(secondLine, 0, -6, 750, 115, "", 95, Ink, true, TextAnchor.MiddleLeft, true);
            identity.name = "Companion opening profile";

            float previous = -1;
            bool lastReduced = !Reduced;
            string lastName = null;
            void Paint()
            {
                float time = state.WelcomePosition;
                string person = OpeningProfile();
                if (time == previous && lastReduced == Reduced && lastName == person) return;
                previous = time;
                lastReduced = Reduced;
                lastName = person;
                welcome.text = person.Length == 0 ? "Welcome." : "Welcome,";
                identity.text = person.Length == 0 ? "" : person + ".";
                identity.style.fontSize = person.Length > 14 ? 65 : 95;

                bool greeting = time >= 4.08f;
                precision.style.display = power.style.display = !greeting ? DisplayStyle.Flex : DisplayStyle.None;
                welcome.style.display = identity.style.display = greeting ? DisplayStyle.Flex : DisplayStyle.None;
                float grade = Reduced ? (greeting ? 0 : 1) : OpeningEase(2.15f, 2.79f, time) * (1 - OpeningEase(3.78f, 4.08f, time));
                titleGrade.style.display = grade > .001f ? DisplayStyle.Flex : DisplayStyle.None;
                titleGrade.style.opacity = grade;
                if (Reduced)
                {
                    precision.style.translate = power.style.translate = welcome.style.translate = identity.style.translate = new Translate(0, 0);
                    return;
                }
                float leave = OpeningEase(3.72f, 4.08f, time);
                precision.style.translate = new Translate(0, 116 * (1 - OpeningEase(.53f, 1.28f, time)) - 119 * leave);
                power.style.translate = new Translate(0, 119 * (1 - OpeningEase(1.32f, 2.08f, time)) - 121 * leave);
                welcome.style.translate = new Translate(0, 116 * (1 - OpeningEase(4.08f, 4.48f, time)));
                identity.style.translate = new Translate(0, 119 * (1 - OpeningEase(4.19f, 4.68f, time)));
            }
            Paint();
            readings.Add(Paint);
            animation.Add(_ => Paint());
        }
    }
}
