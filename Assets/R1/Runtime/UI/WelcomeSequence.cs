using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal const float WelcomeDuration = CockpitState.WelcomeLength;

        static float OpeningEase(float from, float to, float time)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));
        }

        string OpeningProfile()
        {
            if (!state.VerifiedPark) return "";
            return (F("valet") ? "Valet" : F("guest") ? "Guest" : V("account") ?? "").Trim();
        }

        float OpeningSignature(float time)
        {
            return Reduced ? (time < 3.86f ? 1 : 0) : 1 - OpeningEase(3.42f, 3.82f, time);
        }

        float OpeningGreeting(float time, bool holdAtEnd = false)
        {
            float arrival = Reduced ? (time >= 3.86f ? 1 : 0) : OpeningEase(3.86f, 4.18f, time);
            if (holdAtEnd) return arrival;
            float departure = Reduced ? (time >= WelcomeDuration ? 1 : 0) : OpeningEase(5.55f, 5.92f, time);
            return arrival * (1 - departure);
        }

        Image OpeningBadge(VisualElement parent, float x, float y, float visibleWidth, string surface)
        {
            // The team's a001 export has 1440 x 144 px of lettering on a 1560 x 192 px transparent canvas.
            float width = visibleWidth * 1560 / 1440, height = visibleWidth * 192 / 1440;
            var badge = Original(parent, x, y, width, height, "a001");
            badge.name = "Opening " + surface + " badge";
            badge.tintColor = C("#b9c1bc");
            var texture = badge.image;
            var pass = Box(parent, x, y, width, height);
            pass.name = "Opening " + surface + " optical pass";
            float centre = 0;

            // The reflectance samples the same RGBA lettering. Transparent counters and gaps never catch light.
            pass.generateVisualContent += context =>
            {
                if (!texture) return;
                const int columns = 48;
                var mesh = context.Allocate(2 * (columns + 1), 6 * columns, texture);
                for (int column = 0; column <= columns; column++)
                {
                    float u = column / (float)columns;
                    for (int row = 0; row < 2; row++)
                    {
                        float distance = Mathf.Abs(u - centre + (row - .5f) * .043f);
                        float intensity = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(distance / .126f));
                        mesh.SetNextVertex(new Vertex
                        {
                            position = new Vector3(width * u, height * row, Vertex.nearZ),
                            uv = new Vector2(u, 1 - row),
                            tint = new Color32(255, 255, 255, (byte)(255 * intensity))
                        });
                    }
                }
                for (int column = 0; column < columns; column++)
                {
                    ushort top = (ushort)(2 * column), bottom = (ushort)(top + 1);
                    ushort nextTop = (ushort)(top + 2), nextBottom = (ushort)(top + 3);
                    mesh.SetNextIndex(top); mesh.SetNextIndex(nextTop); mesh.SetNextIndex(nextBottom);
                    mesh.SetNextIndex(top); mesh.SetNextIndex(nextBottom); mesh.SetNextIndex(bottom);
                }
            };

            float lastTime = -1;
            bool lastReduced = !Reduced;
            void Reflect()
            {
                float time = state.WelcomePosition;
                if (lastTime == time && lastReduced == Reduced) return;
                lastTime = time;
                lastReduced = Reduced;
                bool lit = !Reduced && time > .48f && time < 2.65f;
                pass.style.display = lit ? DisplayStyle.Flex : DisplayStyle.None;
                if (!lit) return;
                centre = Mathf.Lerp(-.17f, 1.10f, Mathf.InverseLerp(.48f, 2.65f, time));
                pass.MarkDirtyRepaint();
            }
            Reflect();
            animation.Add(_ => Reflect());
            return badge;
        }

        void WelcomeSequence(VisualElement parent)
        {
            var frame = Box(parent, 0, 0, 1920, 720);
            frame.name = "Companion opening artwork";
            frame.style.overflow = Overflow.Hidden;
            frame.style.backgroundColor = Base;
            // Native photo aspect ratio, with the crop taken from the empty garage walls.
            var photo = Picture(frame, -170, 0, 2172 * (720f / 724), 720, R1CabinArtwork.Exterior, Color.white);
            photo.name = "APEX R1 garage photograph";
            OpeningBadge(frame, 82, 84, 368, "companion");

            var precision = Text(frame, 78, 249, 734, 126, "Precision", 108, Ink, true, TextAnchor.MiddleLeft, true);
            var power = Text(frame, 78, 353, 748, 126, "creates power.", 108, Ink, true, TextAnchor.MiddleLeft, true);
            precision.name = "Companion opening signature";
            var welcome = Text(frame, 80, 255, 726, 120, "", 94, Ink, true, TextAnchor.MiddleLeft, true);
            var identity = Text(frame, 80, 351, 737, 123, "", 94, Ink, true, TextAnchor.MiddleLeft, true);
            identity.name = "Companion opening profile";
            float lastTime = -1;
            bool lastReduced = !Reduced;
            string lastName = null;
            void Paint()
            {
                float time = state.WelcomePosition;
                string person = OpeningProfile();
                if (time == lastTime && lastReduced == Reduced && lastName == person) return;
                lastTime = time;
                lastReduced = Reduced;
                lastName = person;
                welcome.text = person.Length == 0 ? "Welcome." : "Welcome,";
                identity.text = person.Length == 0 ? "" : person + ".";
                identity.style.fontSize = person.Length > 14 ? 66 : 94;
                float signature = OpeningSignature(time);
                float salutation = OpeningGreeting(time, holdAtEnd: true);
                precision.style.opacity = power.style.opacity = signature;
                welcome.style.opacity = identity.style.opacity = salutation;
                precision.style.display = power.style.display = signature > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                welcome.style.display = identity.style.display = salutation > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            Paint();
            readings.Add(Paint);
            animation.Add(_ => Paint());
        }
    }
}
