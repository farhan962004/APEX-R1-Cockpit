using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        // One nose-forward vehicle drawing for pressure readings and parking sensors.
        // Its 4.56 × 1.98 m footprint matches the collision and ranging model.
        static void DrawVehiclePlan(Painter2D pen,Func<float,float,Vector2> at,float pixelsPerMetre)
        {
            float line=Mathf.Clamp(pixelsPerMetre*.035f,1.05f,2.1f);
            var coat=C("#71838a");var trim=C("#bdd0cd");var glass=C("#1d3037");
            var profile=new[]{at(0,2.28f),at(.54f,2.16f),at(.84f,1.92f),at(.98f,1.47f),
                at(.95f,.87f),at(.85f,.45f),at(.81f,-.48f),at(.99f,-1.12f),at(.96f,-1.86f),at(.74f,-2.23f),
                at(0,-2.28f),at(-.74f,-2.23f),at(-.96f,-1.86f),at(-.99f,-1.12f),at(-.81f,-.48f),
                at(-.85f,.45f),at(-.95f,.87f),at(-.98f,1.47f),at(-.84f,1.92f),at(-.54f,2.16f),at(0,2.28f)};
            Shape(pen,coat,profile);Stroke(pen,trim,line,profile);
            Shape(pen,glass,at(-.72f,.91f),at(-.36f,1.12f),at(.36f,1.12f),at(.72f,.91f),
                at(.55f,.37f),at(-.55f,.37f));
            Shape(pen,C("#33464c"),at(-.54f,.29f),at(.54f,.29f),at(.48f,-.55f),at(-.48f,-.55f));
            Shape(pen,glass,at(-.48f,-.64f),at(.48f,-.64f),at(.67f,-1.59f),at(-.67f,-1.59f));
            for(int louvre=0;louvre<4;louvre++){
                float z=-.77f-.19f*louvre,w=.46f+.035f*louvre;
                Stroke(pen,C("#809295"),line,at(-w,z),at(w,z));
            }
            for(int side=-1;side<=1;side+=2){
                Stroke(pen,Ink,line*1.45f,at(side*.80f,1.78f),at(side*.73f,1.96f),at(side*.47f,2.02f));
                Stroke(pen,C("#d89c90"),line*1.25f,at(side*.82f,-1.90f),at(side*.66f,-2.04f),at(side*.24f,-2.08f));
                Stroke(pen,C("#40595e"),line,at(side*.74f,.12f),at(side*.69f,-.45f),at(side*.89f,-1.02f));
            }
        }
    }
}
