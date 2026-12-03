using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal const float WelcomeDuration = 2.45f;

        void WelcomeSequence(VisualElement parent)
        {
            float time = Reduced ? WelcomeDuration : 0;
            Drawing(parent, 0, 0, 1920, 720, pen => {
                Shape(pen, C("#10191c"), P(0, 536), P(314, 650), P(522, 720), P(0, 720));
                Stroke(pen, C("#374446"), 1.4f, P(0, 508), P(423, 666), P(637, 666));
                Stroke(pen, C("#2e393d"), 1.5f, P(1322, 107), P(1480, 107), P(1797, 0));
                Stroke(pen, C("#1f2d30"), 1, P(1427, 134), P(1503, 134), P(1902, 0));
            });
            var mark = Original(parent, 591, 170, 738, 104, "a001");
            var motto = Text(parent, 360, 293, 1200, 67, "Precision creates power.", 43, Ink, true,
                TextAnchor.MiddleCenter, true, 1);
            var flag = Drawing(parent, 648, 394, 624, 55, pen => {
                float front = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / .92f));
                for (int bank = 0; bank < 8; bank++)
                {
                    for (int column = 0; column < 3; column++) for (int row = 0; row < 3; row++)
                    {
                        float phase = (bank * 3 + column + .5f) / 24;
                        float amount = Mathf.Clamp01((front - phase) * 10 + .45f);
                        float x = 6 + bank * 78 + column * 19 - row * 2.2f, y = 4 + row * 11;
                        Color lit = ((bank + column + row) % 2 == 0) ? Accent : Color.Lerp(Accent, Base, .46f);
                        Shape(pen, Color.Lerp(C("#253033"), lit, amount), P(x+3,y), P(x+17,y), P(x+14,y+7), P(x,y+7));
                    }
                }
                Stroke(pen, C("#3c494b"), 1, P(0,46), P(605,46), P(615,40));
            });
            string greeting = F("valet") ? "Valet profile" : F("guest") || string.IsNullOrWhiteSpace(V("account")) ?
                "Welcome" : "Welcome, " + V("account");
            var welcome = Text(parent, 325, 480, 1270, 66, greeting, 40, Ink, false, TextAnchor.MiddleCenter);
            bool CanGreet() => state.VerifiedPark && !F("redFault") && !F("caution");
            void Paint()
            {
                float settle = Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.55f));
                mark.style.opacity = .5f + .5f * settle;
                mark.style.translate = new Translate(0, 9*(1-settle));
                motto.style.opacity = .55f + .45f * settle;
                float arrival = Mathf.SmoothStep(0,1,Mathf.Clamp01((time-.82f)/.37f));
                welcome.style.display = CanGreet() ? DisplayStyle.Flex : DisplayStyle.None;
                welcome.style.opacity = arrival;
                welcome.style.translate = new Translate(0, 7*(1-arrival));
                flag.MarkDirtyRepaint();
            }
            Paint();
            animation.Add(dt => {
                if (time >= WelcomeDuration) return;
                time = Reduced ? WelcomeDuration : Mathf.Min(WelcomeDuration, time + dt);
                Paint();
            });
            Key(parent,1650,594,188,70,"Skip","Skip","right",Control.Ghost);
        }
    }
}
