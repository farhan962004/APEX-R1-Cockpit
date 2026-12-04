using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    [Serializable]
    internal sealed class CircuitSurvey
    {
        public Vector2[] points;
        [NonSerialized] internal Vector2 min, max;
        [NonSerialized] float[] distances;

        internal void Measure()
        {
            distances = new float[points.Length];
            min = max = points[0];
            for (int i = 1; i < points.Length; i++)
            {
                distances[i] = distances[i - 1] + Vector2.Distance(points[i - 1], points[i]);
                min = Vector2.Min(min, points[i]);
                max = Vector2.Max(max, points[i]);
            }
        }

        internal Vector2 At(float fraction)
        {
            float metres = Mathf.Clamp01(fraction) * distances[distances.Length - 1];
            int next = Array.BinarySearch(distances, metres);
            if (next >= 0) return points[next];
            next = ~next;
            if (next >= distances.Length) return points[points.Length - 1];
            int previous = next - 1;
            float t = Mathf.InverseLerp(distances[previous], distances[next], metres);
            return Vector2.Lerp(points[previous], points[next], t);
        }
    }

    internal sealed partial class StudioSurface
    {
        static readonly Dictionary<CircuitDefinition, CircuitSurvey> surveys = new Dictionary<CircuitDefinition, CircuitSurvey>();

        void CircuitTrace(VisualElement host, float x, float y, float width, float height, bool detail, CircuitDefinition circuit = null)
        {
            circuit ??= state.SelectedCircuit;
            if (!surveys.TryGetValue(circuit, out var survey))
            {
                survey = JsonUtility.FromJson<CircuitSurvey>(Resources.Load<TextAsset>("R1/Studio/" + circuit.SurveyResource).text);
                survey.Measure();
                surveys.Add(circuit, survey);
            }
            var map = Box(host, x, y, width, height);
            map.style.overflow = Overflow.Hidden;
            float margin = detail ? 26 : 8;
            var size = survey.max - survey.min;
            float scale = Mathf.Min((width - 2 * margin) / size.x, (height - 2 * margin) / size.y);
            var origin = new Vector2((width - size.x * scale) / 2, (height - size.y * scale) / 2);
            Vector2 OnMap(Vector2 point) => (point - survey.min) * scale + origin;
            var start = OnMap(survey.points[0]);
            var second = OnMap(survey.At(circuit.SectorTwo));
            var third = OnMap(survey.At(circuit.SectorThree));
            bool live = detail && F("runningLap") && state.LiveDrive && state.SelectedCircuit == circuit;
            bool modeSurvey = detail && !live && state.Scene == "track" && state.SelectedCircuit == circuit;
            var courseLine = Drawing(map, 0, 0, width, height, pen => {
                if (detail)
                {
                    for (int col = 0; col < width / 52; col++)
                    for (int row = 0; row < height / 47; row++)
                    {
                        float left = col * 52 + 20, top = row * 47 + 18;
                        Stroke(pen, A(Muted, .16f), 1, P(left - 2, top), P(left + 2, top));
                    }
                }
                void Outline(Color tint, float lineWidth)
                {
                    pen.strokeColor = tint; pen.lineWidth = lineWidth;
                    pen.lineJoin = LineJoin.Round; pen.lineCap = LineCap.Round;
                    pen.BeginPath();
                    pen.MoveTo(start);
                    for (int i = 1; i < survey.points.Length; i++) pen.LineTo(OnMap(survey.points[i]));
                    pen.ClosePath(); pen.Stroke();
                }
                Outline(C("#0c1214"), detail ? 15 : 8);
                Outline(C("#57626a"), detail ? 9 : 5);
                Outline(Track, detail ? 3 : 2);
                // Illuminate the real survey engraving as Track seats. A position marker is reserved for a live lap.
                if (modeSurvey && Illumination.ParkedMotion && Illumination.TrackSelected && Illumination.ModeTravel < 1)
                {
                    float progress = Mathf.SmoothStep(0, 1, (Illumination.ModeTravel - .13f) / .67f);
                    float glow = Illumination.ModeAperture;
                    void TraceSelected(float width, Color colour)
                    {
                        if (progress < .002f || glow < .014f) return;
                        pen.strokeColor = colour; pen.lineWidth = width;
                        pen.lineJoin = LineJoin.Round; pen.lineCap = LineCap.Round;
                        pen.BeginPath(); pen.MoveTo(start);
                        int steps = Mathf.Max(2, Mathf.CeilToInt(100 * progress));
                        for (int i = 1; i <= steps; i++) pen.LineTo(OnMap(survey.At(progress * i / steps)));
                        pen.Stroke();
                    }
                    TraceSelected(12, A(Track, .38f * glow));
                    TraceSelected(5, A(C("#ffe2bd"), .98f * glow));
                }
                if (detail)
                {
                    void Gate(float fraction, Color tint, float length)
                    {
                        var a = OnMap(survey.At(fraction));
                        var along = (OnMap(survey.At(Mathf.Repeat(fraction + .001f, 1))) - a).normalized;
                        var across = new Vector2(-along.y, along.x) * length;
                        Stroke(pen, C("#11191b"), 8, a - across, a + across);
                        Stroke(pen, tint, 4, a - across, a + across);
                    }
                    if (live)
                    {
                        int sector = state.CurrentSector;
                        float from = sector == 0 ? 0 : sector == 1 ? circuit.SectorTwo : circuit.SectorThree;
                        float to = sector == 0 ? circuit.SectorTwo : sector == 1 ? circuit.SectorThree : 1;
                        pen.strokeColor = Ink; pen.lineWidth = 4;
                        pen.BeginPath(); pen.MoveTo(OnMap(survey.At(from)));
                        for (int sample = 1; sample <= 96; sample++) pen.LineTo(OnMap(survey.At(Mathf.Lerp(from, to, sample / 96f))));
                        pen.Stroke();
                    }
                    Gate(0, Ink, 14); Gate(circuit.SectorTwo, Aqua, 9); Gate(circuit.SectorThree, Aqua, 9);
                }
            });
            if (modeSurvey)
            {
                float lastTravel = -1;
                animation.Add(_ => {
                    if (lastTravel == Illumination.ModeTravel) return;
                    lastTravel = Illumination.ModeTravel;
                    courseLine.MarkDirtyRepaint();
                });
            }
            if (!detail) return;
            var label = Panel(map, Mathf.Max(3, start.x - 132), Mathf.Max(0, start.y - 56), 129, 31, C("#1a2528"), 4);
            Text(label, 2, 0, 125, 30, "Start / finish", 18, Ink, true, TextAnchor.MiddleCenter);
            Text(map, second.x + 15, second.y - 32, 48, 28, "S2", 16, Muted, true);
            Text(map, third.x + 13, third.y + 6, 48, 28, "S3", 16, Muted, true);

            if (!live) return;
            int lastSector = state.CurrentSector;
            readings.Add(() => {
                if (lastSector != state.CurrentSector) { lastSector = state.CurrentSector; courseLine.MarkDirtyRepaint(); }
            });
            var marker = Drawing(map, 0, 0, 28, 28, pen => {
                pen.fillColor = C("#142126");pen.BeginPath();pen.Arc(P(14,14),11,0,360);pen.Fill();
                Arc(pen,14,14,11,0,360,Ink,2);
                pen.fillColor = Track;pen.BeginPath();pen.Arc(P(14,14),5,0,360);pen.Fill();
            });
            Vector2 last = new Vector2(-100,-100);
            void UpdateMarker()
            {
                var point = OnMap(survey.At((float)state.TimedCircuitFraction));
                if ((last - point).sqrMagnitude < .2f) return;
                marker.style.left = point.x - 14;
                marker.style.top = point.y - 14;
                last = point;
            }
            UpdateMarker();
            readings.Add(UpdateMarker);
        }
    }
}
