using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        VisualElement cutlineSignature;
        (bool clear, bool parked, bool track, bool cranking, int floor, float mode, float crank, float release) previousCutline;
        bool hasCutlineSample;

        int CompanionFloor()
        {
            if (Instrument || F("alerts")) return 0;
            if (state.Scene == "home") return 1;
            // Selecting Road returns to Vehicle. Its final telemetry row ends at y534, above the same sill.
            return state.Scene is "track" or "preset" or "vehicle" ? 2 : 0;
        }

        void MountCockpitTransitions()
        {
            cutlineSignature = Drawing(Root, 0, 0, 1920, 720, DrawCockpitSignature);
            cutlineSignature.name = Instrument ? "Driver cutline signature" : "Companion cutline signature";
        }

        void UpdateCockpitTransitions()
        {
            var clock = Illumination;
            var sample = (clock.ClearInstrumentLane, clock.ParkedMotion, clock.TrackSelected, state.Starting,
                CompanionFloor(), clock.ModeTravel, clock.CrankTravel, clock.CatchLight);
            if (hasCutlineSample && previousCutline == sample) return;
            hasCutlineSample = true;
            previousCutline = sample;
            cutlineSignature.MarkDirtyRepaint();
        }

        void DrawCockpitSignature(Painter2D pen)
        {
            var clock = Illumination;
            if (!clock.ClearInstrumentLane) return;
            int floor = CompanionFloor();
            bool driver = Instrument;
            bool parked = clock.ParkedMotion;
            float header = driver ? 81 : 65;
            float xMin = driver ? 69 : 169, xMax = driver ? 1850 : 1860;

            // Fixed enamel seats survive a reduced-motion mode change. They sit off the end of the reading lanes.
            DrawModeSeat(pen, driver ? 1730 : 182, header, driver ? -1 : 1, clock.TrackSelected);
            if (driver)
                DrawModeSeat(pen, 1316, 280, 1, clock.TrackSelected);
            else if (floor == 2)
                DrawModeSeat(pen, 1823, 565, -1, clock.TrackSelected);

            if (clock.ModeTravel < 1)
            {
                float weight = parked ? 1f : .23f;
                DrawModeSeam(pen, xMin, xMax, header, driver ? 10 : 8, weight);
                if (parked && driver)
                {
                    DrawModeSeam(pen, 96, 611, 273, 24, .94f);
                    DrawModeSeam(pen, 1308, 1827, 273, 24, .94f);
                }
                else if (parked && floor > 0)
                {
                    float y = floor == 1 ? 588 : 552;
                    DrawModeSeam(pen, 190, 1853, y, floor == 1 ? 15 : 31, 1);
                }
            }
            if (!parked || !state.Starting && clock.CatchLight <= 0) return;

            // Two genuine shutters travel toward the instrument centre. The Home pair converges beneath the car.
            if (driver)
            {
                DrawStarterBlades(pen, 105, 606, 274, 19);
                DrawStarterBlades(pen, 1819, 1316, 274, 19);
                DrawStarterBlades(pen, 70, 614, 83, 8);
                DrawStarterBlades(pen, 1853, 1305, 83, 8);
            }
            else
            {
                DrawStarterBlades(pen, 169, 770, 65, 8);
                DrawStarterBlades(pen, 1857, 1091, 65, 8);
                if (floor > 0)
                {
                    float y = floor == 1 ? 588 : 552;
                    DrawStarterBlades(pen, 192, 777, y, floor == 1 ? 15 : 23);
                    DrawStarterBlades(pen, 1851, 1097, y, floor == 1 ? 15 : 23);
                }
            }
        }

        static void DrawModeSeat(Painter2D pen, float x, float y, float direction, bool track)
        {
            if (track)
            {
                for (int cut = 0; cut < 3; cut++)
                {
                    float u = x + direction * 15 * cut;
                    Shape(pen, A(Track, .60f - .10f * cut), P(u,y), P(u+direction*10,y),
                        P(u+direction*5,y+5), P(u-direction*5,y+5));
                }
            }
            else
            {
                Stroke(pen, A(Road, .40f), 2.5f, P(x, y+2), P(x+direction*38, y+2), P(x+direction*47, y+5));
            }
        }

        void PaintMeasuredHeat(Painter2D pen,float width,float cy)
        {
            var clock=Illumination;
            if (!state.OilWarming && !clock.ReadyIndication) return;
            float end=4+width;
            float oil=state.OilWarming?Mathf.Clamp01((float)state.WarmupFraction):1;
            float marker=4+width*oil;
            Color temperature=clock.ReadyIndication?Road:Aqua;
            Stroke(pen,C("#445154"),2.4f,P(4,cy),P(end,cy));
            if(marker>4.1f) Stroke(pen,A(temperature,.68f),3.5f,P(4,cy),P(marker,cy));
            // The engraving only sweeps over metal already exposed by the measured oil temperature.
            // Its end marker stays physically pinned to that reading at every speed.
            if (clock.ParkedMotion && clock.WarmActive && marker>12)
            {
                float phase=clock.WarmFlow;
                float sweep=4+(marker-4)*phase;
                float shine=Mathf.Sin(Mathf.PI*phase);
                float foot=Mathf.Max(4,sweep-Mathf.Min(30,(marker-4)*.30f));
                Stroke(pen,A(Ink,.90f*shine),3.4f,P(foot,cy),P(sweep,cy));
            }
            if(clock.ReadyLight>.005f)
                Stroke(pen,A(Road,clock.ReadyLight*.75f),5,P(Mathf.Max(4,end-44),cy),P(end,cy));
            Stroke(pen,A(Road,.83f),2,P(end,cy-3),P(end,cy+3));
            Shape(pen,Ink,P(marker-3.2f,cy),P(marker,cy-3.7f),P(marker+3.2f,cy),P(marker,cy+3.7f));
        }

        void DrawModeSeam(Painter2D pen, float left, float right, float y, float depth, float weight)
        {
            var clock = Illumination;
            bool track = clock.TrackSelected;
            float time = clock.ModeTravel;
            float opening = clock.ModeAperture * weight;
            float height = depth * opening;
            float bevel = Mathf.Min(38, (right-left)*.08f);
            // Two machined lips separate, exposing a dark recess and the new enamel beneath it.
            if (height > .3f)
            {
                Shape(pen, A(C("#05090b"), .85f*opening), P(left,y), P(right,y), P(right-bevel,y+height),
                    P(left+bevel,y+height));
                Stroke(pen, A(C("#81918d"), .54f*opening), 2, P(left,y), P(left+bevel,y+height),
                    P(right-bevel,y+height), P(right,y));
            }
            Color previous = track ? Road : Track, selected = track ? Track : Road;
            float outgoing = (1-Mathf.SmoothStep(0,1,time/.27f))*.64f*weight;
            if (outgoing>.01f) Stroke(pen, A(previous,outgoing), 3, P(left+5,y+1), P(right-5,y+1));

            // The two disjoint 1920px planes are folded about their shared physical bezel.
            // Track travels from that bezel to the outer doors. Road travels home from the doors.
            float outward = Mathf.SmoothStep(-.12f, 1.15f, (time-.075f)/.77f);
            float location = track ? outward : 1-outward;
            float head = Instrument ? Mathf.LerpUnclamped(1895, 55, location) : Mathf.LerpUnclamped(151,1886, location);
            float direction = (Instrument ? -1 : 1) * (track ? 1 : -1);
            float band = (track ? 292 : 355) * (.75f + .25f*weight);
            float centreY = y + height*.59f + 1;
            const int sections = 18;
            for (int i=0; i<sections; i++)
            {
                float s0=i/(float)sections, s1=(i+1)/(float)sections;
                float a=head-direction*band*s0, b=head-direction*band*s1;
                float lo=Mathf.Max(left+bevel*.3f,Mathf.Min(a,b)), hi=Mathf.Min(right-bevel*.3f,Mathf.Max(a,b));
                if (hi<=lo) continue;
                float fall=(1-(s0+s1)*.5f);
                float shine=fall*fall*weight*(.30f+.70f*clock.ModeAperture);
                float thick=Mathf.Max(1,depth*(.12f+.34f*fall)*opening);
                Color tone=Color.Lerp(selected,Ink,.63f*Mathf.Pow(fall,8));
                Shape(pen,A(tone,shine),P(lo,centreY-thick*.5f),P(hi+.2f,centreY-thick*.5f),
                    P(hi+.2f,centreY+thick*.5f),P(lo,centreY+thick*.5f));
                if (shine>.19f)
                    Stroke(pen,A(selected,shine*.32f),thick+4,P(lo,centreY),P(hi,centreY));
            }
        }

        void DrawStarterBlades(Painter2D pen,float start,float stop,float y,float depth)
        {
            var clock=Illumination;
            bool crank=state.Starting;
            float pct=crank?Mathf.SmoothStep(0,1,clock.CrankTravel):1;
            float release=crank?1:clock.CatchLight;
            float direction=Mathf.Sign(stop-start);
            // On catch the lit shoe seats, then its length and light decay into the fixed cut.
            float head=Mathf.Lerp(start+direction*38,stop,pct);
            float length=(64+110*pct)*(crank?1:Mathf.Lerp(.18f,1,release));
            float brightness=(.26f+.74f*pct)*release;
            float heel=head-direction*length;
            float cut=direction*Mathf.Min(21,length*.26f);
            Vector2 At(float x,float h)=>P(x,y+h);
            float tipHeight=depth*(.40f+.52f*pct);
            Shape(pen,A(C("#040708"),.82f*release),At(heel,0),At(head,0),At(head-cut,tipHeight),
                At(heel+cut,tipHeight));
            Shape(pen,A(C("#687b78"),.66f*brightness),At(heel,1),At(head,1),At(head-cut*.36f,tipHeight*.35f),
                At(heel+cut*.5f,tipHeight*.35f));
            Shape(pen,A(Road,brightness*.89f),At(heel+cut,tipHeight*.49f),At(head-cut*.48f,tipHeight*.49f),
                At(head-cut,tipHeight),At(heel+2*cut,tipHeight));
            Stroke(pen,A(Ink,brightness),2.8f,At(head,1),At(head-cut,tipHeight));
        }
    }
}
