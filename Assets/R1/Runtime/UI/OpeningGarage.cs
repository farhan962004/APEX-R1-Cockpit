using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        const float GaragePhotoScale = 720f / 724;
        // Centreline of the photographed LED, in the unscaled 2172 x 724 source, outboard to inboard.
        static readonly Vector2[] GarageLamp = {
            new(2038,331),new(2032,329.5f),new(2021,328),new(2004,326.6f),new(1981,326.1f),
            new(1957,326),new(1934,326.2f),new(1911,327),new(1890,328),new(1870,329.5f),
            new(1849,331.4f),new(1830,334),new(1811,336.7f),new(1794,339),new(1784,339.5f)
        };
        static readonly Vector2[] GarageCut = {
            new(-3,314),new(208,314),new(237,289),new(549,289),new(577,266),new(922,266),
            new(959,292),new(1270,292),new(1307,315),new(1664,315),new(1703,299),new(1923,299)
        };

        static void GarageMatte(Painter2D pen, Vector2[] edge, float outerY, Color colour)
        {
            pen.fillColor = colour;
            pen.BeginPath();
            pen.MoveTo(P(edge[0].x, outerY));
            foreach (var point in edge) pen.LineTo(point);
            pen.LineTo(P(edge[edge.Length - 1].x, outerY));
            pen.ClosePath();
            pen.Fill();
        }

        static VisualElement GarageTitleGrade(VisualElement frame)
        {
            // A graduated exposure over the floor reflection. Its upper edge remains clear of the bodywork.
            var grade = Box(frame, 0, 499, 1090, 221);
            grade.name = "Opening photographic title grade";
            float[] x = { 0, 164, 535, 821, 1090 }, y = { 0, 52, 107, 168, 221 };
            float[] across = { .19f, .64f, .87f, .77f, 0 }, down = { 0, .15f, .77f, .88f, .14f };
            grade.generateVisualContent += context =>
            {
                var mesh = context.Allocate(x.Length * y.Length, (x.Length - 1) * (y.Length - 1) * 6);
                for (int row = 0; row < y.Length; row++)
                    for (int column = 0; column < x.Length; column++)
                        mesh.SetNextVertex(new Vertex {
                            position = new Vector3(x[column], y[row], Vertex.nearZ),
                            tint = new Color32(4, 10, 13, (byte)(255 * across[column] * down[row]))
                        });
                for (int row = 0; row < y.Length - 1; row++)
                    for (int column = 0; column < x.Length - 1; column++)
                    {
                        ushort a = (ushort)(row * x.Length + column), b = (ushort)(a + 1);
                        ushort c = (ushort)(a + x.Length), e = (ushort)(c + 1);
                        mesh.SetNextIndex(a); mesh.SetNextIndex(b); mesh.SetNextIndex(e);
                        mesh.SetNextIndex(a); mesh.SetNextIndex(e); mesh.SetNextIndex(c);
                    }
            };
            return grade;
        }

        void GarageOpening(VisualElement frame)
        {
            var camera = Box(frame, 0, 0, 2172, 724);
            camera.name = "Opening companion camera";
            camera.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            var photo = Picture(camera, 0, 0, 2172, 724, R1CabinArtwork.Exterior, Color.white, ScaleMode.StretchToFill);
            photo.name = "APEX R1 garage photograph";

            float time = 0;
            float lampLength = WakePathLength(GarageLamp);
            var lamp = Drawing(camera, 0, 0, 2172, 724, pen =>
            {
                float head = lampLength * OpeningEase(.10f, .94f, time);
                // Only the narrow emitter is masked. The housing, paint reflections and spoiler are the photograph.
                WakeStroke(pen, GarageLamp, head, lampLength, C("#241817"), 3.9f);
                float exposure = 1 - OpeningEase(1.02f, 1.67f, time);
                WakeStroke(pen, GarageLamp, 0, head, A(C("#ee594c"), .31f * exposure), 7.2f);
                WakeStroke(pen, GarageLamp, Mathf.Max(0, head - 50), head, A(C("#ff9778"), exposure), 2.5f);
                WakeStroke(pen, GarageLamp, Mathf.Max(0, head - 13), head, A(C("#ffe4cb"), exposure), 1.4f);
            });
            lamp.name = "Opening companion lamp signature";

            var upper = new Vector2[GarageCut.Length];
            var lower = new Vector2[GarageCut.Length];
            var rail = new Vector2[7];
            var shutter = Drawing(frame, 0, 0, 1920, 720, pen =>
            {
                GarageMatte(pen, upper, -28, C("#10191e"));
                GarageMatte(pen, lower, 749, C("#0b1318"));
                Stroke(pen, C("#3a484c"), 2.4f, upper);
                Stroke(pen, C("#526064"), 2.4f, lower);
            });
            shutter.name = "Opening companion aperture";
            var relay = Drawing(frame, 0, 0, 1920, 720, pen =>
                WakeRelay(pen, rail, -WakePathLength(rail), time));
            relay.name = "Opening companion light relay";

            float previous = -1;
            bool lastReduced = !Reduced;
            void Paint()
            {
                time = state.WelcomePosition;
                if (time == previous && Reduced == lastReduced) return;
                previous = time;
                lastReduced = Reduced;

                // A close detail and a wide frame from the same camera axis. The last 2.8 s have a stable horizon.
                float travel = Reduced ? 1 : OpeningEase(.99f, 3.59f, time);
                float scale = Mathf.Lerp(2.30f, GaragePhotoScale, travel);
                float anchorX = Mathf.Lerp(1310, -170 + 1901 * GaragePhotoScale, travel);
                float anchorY = Mathf.Lerp(343, 327 * GaragePhotoScale, travel);
                float originX = anchorX - 1901 * scale, originY = anchorY - 327 * scale;
                camera.style.left = originX;
                camera.style.top = originY;
                camera.style.scale = new Scale(new Vector3(scale, scale, 1));
                // The wake light leads the shot. The garage exposure recovers as the camera leaves the lamp.
                photo.tintColor = Reduced ? Color.white : Color.Lerp(C("#79868b"), Color.white, OpeningEase(.94f, 2.79f, time));
                bool lampOn = !Reduced && time < 1.67f;
                lamp.style.display = lampOn ? DisplayStyle.Flex : DisplayStyle.None;
                if (lampOn) lamp.MarkDirtyRepaint();

                bool aperture = !Reduced && time < 3.62f;
                shutter.style.display = aperture ? DisplayStyle.Flex : DisplayStyle.None;
                bool relaying = !Reduced && time >= .87f && time <= 1.57f;
                relay.style.display = relaying ? DisplayStyle.Flex : DisplayStyle.None;
                if (!aperture) return;
                for (int i = 0; i < GarageCut.Length; i++)
                {
                    var datum = GarageCut[i];
                    float position = Mathf.Clamp01(datum.x / 1920);
                    float lift = OpeningEase(1.62f - position * .70f, 3.62f - position * .48f, time);
                    upper[i] = P(datum.x, Mathf.Lerp(datum.y - 34 - 37 * position, -24, lift));
                    // A formed recess clears the entire inward end of the lens. Both frames meet at y=351.
                    float recess = 36 * Mathf.InverseLerp(.25f, .47f, position) * (1 - Mathf.InverseLerp(.64f, .81f, position));
                    lower[i] = P(datum.x, Mathf.Lerp(datum.y + 37 + 35 * position + recess, 744, lift));
                }
                shutter.MarkDirtyRepaint();
                if (relaying)
                {
                    // Catch the inboard end of the true LED then move along the aperture's bevel to the adjacent glass.
                    rail[0] = P(originX + 1784 * scale, originY + 339.5f * scale);
                    rail[1] = lower[5];
                    for (int i = 2; i < rail.Length; i++) rail[i] = lower[6 - i];
                    relay.MarkDirtyRepaint();
                }
            }
            Paint();
            animation.Add(_ => Paint());
        }
    }
}
