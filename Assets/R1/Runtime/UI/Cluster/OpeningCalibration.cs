using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static readonly Vector2[] WakeDriverRail = {
            new(1922,351),new(1754,351),new(1723,320),new(1466,320),new(1418,274),
            new(1177,274),new(1122,230),new(598,230),new(564,258),new(278,258),new(241,292),new(63,292)
        };
        static readonly Vector2 WakeDialCentre = new(836,432);
        static readonly Color WakeFace = C("#536366"), WakePaleEdge = C("#a8b4ac"), WakeShadow = C("#19272c");

        static Vector2 WakePolar(float angle, float radius)
        {
            float radians = angle * Mathf.Deg2Rad;
            return WakeDialCentre + radius * P(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        static void WakeVaneFace(Painter2D pen, Vector2[] outer, Vector2[] inner, Color colour, float depth)
        {
            Vector2 offset = P(0, depth);
            pen.fillColor = colour;
            pen.BeginPath();
            pen.MoveTo(outer[0] + offset);
            for (int j = 1; j < outer.Length; j++) pen.LineTo(outer[j] + offset);
            for (int j = inner.Length - 1; j >= 0; j--) pen.LineTo(inner[j] + offset);
            pen.ClosePath();
            pen.Fill();
        }

        void OpeningCalibration(VisualElement parent)
        {
            float time = 0;
            var horizon = Drawing(parent, 0, 0, 1920, 720, pen =>
            {
                float release = 1 - OpeningEase(1.94f, 2.35f, time);
                if (release <= 0) return;
                Stroke(pen, A(WakeAlloy, .46f * release), 2.7f, WakeDriverRail);
                if (time < 1.43f)
                    WakeStroke(pen, WakeDriverRail, 0, 51, A(WakeIvory, .45f), 2);
                WakeRelay(pen, WakeDriverRail, 0, time);
            });
            horizon.name = "Opening driver horizon";

            // Six edges per side of a blade let the exact same skewed piece curve into an annular sector.
            var outer = new Vector2[7];
            var inner = new Vector2[7];
            var banks = Drawing(parent, 0, 0, 1920, 720, pen =>
            {
                for (int side = 0; side < 2; side++)
                {
                    float hand = side == 0 ? -1 : 1;
                    for (int index = 0; index < 4; index++)
                    {
                        int fromCrown = 3 - index;
                        float delay = fromCrown * .073f;
                        float local = time - delay;
                        float appear = OpeningEase(1.19f, 1.63f, local);
                        float dissolve = 1 - OpeningEase(3.85f, 4.18f, time);
                        float strength = appear * dissolve;
                        if (strength <= .006f) continue;

                        float approach = OpeningEase(1.72f, 2.49f, local);
                        float fold = OpeningEase(2.12f, 2.90f, local);
                        float register = OpeningEase(2.38f, 3.02f, local);
                        float seat = OpeningEase(3.34f, 4.14f, time);
                        float bankX = side == 0 ? 101 + index * 150 : 1819 - index * 150;
                        float inbound = bankX + hand * 248 * (1 - appear);
                        float topX = WakeDialCentre.x + hand * (62 + fromCrown * 45);
                        float x = Mathf.Lerp(inbound, topX, approach);
                        float y = Mathf.Lerp(206 + fromCrown * 20, 210 + fromCrown * 8, approach)
                            - 29 * Mathf.Sin(Mathf.PI * approach);
                        float width = Mathf.Lerp(118, 83, approach);
                        float height = Mathf.Lerp(40, 29, approach);
                        float rOuter = Mathf.Lerp(190, 157, seat);
                        float rInner = Mathf.Lerp(169, 155, seat);

                        for (int j = 0; j < outer.Length; j++)
                        {
                            float u = j / (float)(outer.Length - 1);
                            float sourceX = x - hand * (u - .5f) * width;
                            var flatOuter = P(sourceX - hand * 12, y - height / 2);
                            var flatInner = P(sourceX + hand * 12, y + height / 2);
                            float startAngle = 9 + fromCrown * 7 + (1 - u) * 15;
                            float calibrated = fromCrown * 29.25f + Mathf.Lerp(27.3f, 1.95f, u);
                            float angle = -90 + hand * Mathf.Lerp(startAngle, calibrated, register);
                            outer[j] = Vector2.Lerp(flatOuter, WakePolar(angle, rOuter), fold);
                            inner[j] = Vector2.Lerp(flatInner, WakePolar(angle + hand * 1.35f, rInner), fold);
                        }

                        float light = .14f + .23f * (1 - Mathf.Abs(fromCrown - 1.5f) / 2);
                        var alloy = Color.Lerp(WakeFace, WakePaleEdge, light);
                        WakeVaneFace(pen, outer, inner, A(WakeShadow, strength), (1 - seat) * 5);
                        WakeVaneFace(pen, outer, inner, A(alloy, strength), 0);
                        Stroke(pen, A(WakeIvory, strength * (.65f + .17f * fold)), 2.35f, outer);
                        Stroke(pen, A(WakeShadow, strength), 1.8f, inner);
                        // A narrow inlay at each heel follows the metal, then disappears into the production bezel.
                        Color edge = Color.Lerp(WakePaleEdge, Road, .42f + .30f * register);
                        Stroke(pen, A(edge, strength), 3, outer[0], inner[0]);
                    }
                }
            });
            banks.name = "Opening driver vane banks";

            var indices = Drawing(parent, 0, 0, 1920, 720, pen =>
            {
                float stamp = OpeningEase(2.91f, 3.40f, time);
                float seat = OpeningEase(3.34f, 4.14f, time);
                float strength = stamp * (1 - OpeningEase(3.85f, 4.18f, time));
                if (strength <= .002f) return;
                float edge = Mathf.Lerp(193, 158, seat);
                float top = Mathf.Lerp(163, 153, seat);
                for (int i = 0; i <= 8; i++)
                {
                    // Every witness line is centred on an existing 40 km/h graduation of the actual road instrument.
                    float angle = SpeedDialAngle(i * 40);
                    Stroke(pen, A(WakeIvory, .71f * strength), 2.8f,
                        WakePolar(angle, edge), WakePolar(angle, Mathf.Lerp(edge, top, stamp)));
                }
                float span = 117 * stamp;
                Arc(pen, WakeDialCentre.x, WakeDialCentre.y, edge + 4, -90 - span, -90, A(WakeAlloy, .89f * strength), 1.8f);
                Arc(pen, WakeDialCentre.x, WakeDialCentre.y, edge + 4, -90, -90 + span, A(WakeAlloy, .89f * strength), 1.8f);
            });
            indices.name = "Opening driver dial registration";

            float previous = -1;
            bool lastReduced = !Reduced;
            void Paint()
            {
                time = state.WelcomePosition;
                if (time == previous && lastReduced == Reduced) return;
                previous = time;
                lastReduced = Reduced;
                void Stage(VisualElement layer, bool active)
                {
                    bool visible = !Reduced && active;
                    layer.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                    if (visible) layer.MarkDirtyRepaint();
                }
                Stage(horizon, time < 2.35f);
                Stage(banks, time >= 1.19f && time < 4.18f);
                Stage(indices, time >= 2.91f && time < 4.18f);
            }
            Paint();
            animation.Add(_ => Paint());
        }
    }
}
