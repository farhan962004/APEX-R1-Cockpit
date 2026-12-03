using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        VisualElement glassEdges;
        float previousEdgeMix=-1, previousEdgeLight=-1;

        void MountGlassEdges()
        {
            glassEdges=Drawing(Root,0,0,1920,720,pen=>{
                float pulse=Mathf.Max(Illumination.ModeLight,Illumination.StarterLight);
                Color enamel=Accent;
                Color light=Illumination.ModeLight>0?Color.Lerp(Road,Track,Illumination.HighlightMix):enamel;
                if(!Instrument && pulse>.002f && state.Scene!="startup")
                {
                    // Wash the header and dock's stamped flanges. The body, reading faces and touch targets stay clear.
                    for(int layer=0;layer<6;layer++)
                    {
                        float width=16-layer*2.5f;
                        Color ink=A(light,(.045f+layer*.023f)*pulse);
                        Shape(pen,ink,P(149,69),P(1919,69),P(1919,69-width),P(1510,69-width*.55f),
                            P(1124,69-width),P(597,69-width*.54f),P(149,69-width));
                        Shape(pen,ink,P(149,606),P(1919,606),P(1919,606+width),P(1440,606+width*.5f),
                            P(643,606+width),P(149,606+width*.56f));
                    }
                    Stroke(pen,A(light,.86f*pulse),3.5f,P(153,67),P(557,67),P(576,63),P(1116,63),P(1135,67),P(1913,67));
                }
                for(int side=0;side<2;side++)
                {
                    Vector2 At(float x,float y)=>P(side==0?x:1920-x,y);
                    if(Instrument)
                    {
                        // Anodised side flanges are outboard of the flag, telltales and speed aperture.
                        Shape(pen,C("#19252a"),At(0,88),At(11,97),At(37,161),At(26,238),At(10,269),At(10,499),At(31,539),At(25,579),At(0,600));
                        Shape(pen,C("#253237"),At(0,100),At(8,109),At(29,165),At(19,236),At(4,267),At(4,504),At(23,542),At(17,574),At(0,583));
                        for(int row=0;row<12;row++)
                        {
                            float y=137+row*8;
                            float depth=10+8*Mathf.Sin(row*Mathf.PI/11);
                            Stroke(pen,row%2==0?C("#405057"):C("#34444a"),1.5f,At(3,y+5),At(depth,y));
                        }
                        Stroke(pen,C("#566166"),1.3f,At(10,99),At(37,160),At(26,238));
                    }
                    // Keep the companion reveal on the edge of the glass. It never crosses the app or its tap targets.
                    float outer=Instrument?9:4, inner=Instrument?22:8;
                    var rim=new[]{At(outer,Instrument?279:95),At(inner,Instrument?304:119),
                        At(inner,Instrument?472:560),At(outer,Instrument?493:584)};
                    Stroke(pen,Color.Lerp(C("#28383c"),enamel,Instrument?.19f:.12f),Instrument?3.5f:2,rim);
                    if(pulse>.002f)
                    {
                        Stroke(pen,A(light,.16f*pulse),Instrument?12:9,rim);
                        Stroke(pen,A(light,.86f*pulse),Instrument?4.5f:3.4f,rim);
                    }
                }
            });
            glassEdges.name=Instrument?"Driver inset glass edges":"Companion inset glass edges";
        }

        void DriverModeFascia(VisualElement p)
        {
            var finish=Drawing(p,0,0,1920,720,pen=>{
                float level=Mathf.Max(Illumination.ModeLight,Illumination.StarterLight*.46f);
                if(level<.002f)return;
                Color c=Color.Lerp(Road,Track,Illumination.HighlightMix);
                // These are physical faces behind the content; the ribbon, speed, gear, alerts and lamps are painted above them.
                Shape(pen,A(c,.20f*level),P(48,291),P(522,291),P(546,312),P(520,341),P(360,322),P(219,305),P(48,314));
                Shape(pen,A(c,.20f*level),P(1356,292),P(1830,292),P(1866,309),P(1866,335),P(1750,314),P(1491,327),P(1347,339));
                Shape(pen,A(c,.135f*level),P(43,102),P(1836,102),P(1877,128),P(1851,124),P(1717,110),P(228,110),P(45,130));
                Shape(pen,A(c,.16f*level),P(653,281),P(1240,281),P(1290,318),P(1288,338),P(1232,292),P(666,292),P(588,359),P(586,346));
                Shape(pen,A(c,.19f*level),P(54,600),P(1860,600),P(1830,609),P(1449,607),P(1262,614),P(572,614),P(355,607),P(54,611));
                Stroke(pen,A(c,.75f*level),3,P(47,129),P(67,102),P(505,102));
                Stroke(pen,A(c,.75f*level),3,P(1414,102),P(1836,102),P(1874,128));
                Stroke(pen,A(c,.75f*level),3,P(586,349),P(652,283),P(805,283));
                Stroke(pen,A(c,.75f*level),3,P(1081,283),P(1240,283),P(1289,320));
            });
            finish.name="Driver illuminated castings";
            float old=-1,oldHue=-1;
            animation.Add(_=>{
                float now=Mathf.Max(Illumination.ModeLight,Illumination.StarterLight*.46f);
                if(now==old && Illumination.HighlightMix==oldHue)return;
                old=now;oldHue=Illumination.HighlightMix;finish.MarkDirtyRepaint();
            });
        }

        void UpdateGlassEdges()
        {
            float level=Mathf.Max(Illumination.ModeLight,Illumination.StarterLight);
            if(previousEdgeMix==modeBlend && previousEdgeLight==level)return;
            previousEdgeMix=modeBlend;previousEdgeLight=level;
            glassEdges.MarkDirtyRepaint();
        }

        bool DriverOpeningActive=>state.Scene=="startup" && state.CanShowWelcome && !state.ShowRoadGuidance && !state.ParkingActive;

        VisualElement DriverEngineTemperatures(VisualElement p)
        {
            var wing=Box(p,1377,309,472,172);
            wing.name="Driver powertrain temperatures";
            Text(wing,0,0,463,38,"ENGINE TEMPERATURES",20,Quiet,true,TextAnchor.MiddleLeft,false,.8f);
            Panel(wing,216,58,1,85,C("#3b4a4c"));
            Text(wing,0,51,205,34,"Oil",24,Muted);
            Text(wing,243,51,215,34,"Coolant",24,Muted);
            var oil=Live(wing,0,82,212,69,()=>F("core")&&!F("oilUnknown")?V("oilTemp"):"—",47,Ink,true,TextAnchor.MiddleLeft,true);
            oil.name="Driver measured oil";
            Live(wing,241,82,227,69,()=>F("core")?V("coolant"):"—",47,Ink,true,TextAnchor.MiddleLeft,true).name="Driver measured coolant";
            var line=Panel(wing,1,157,417,2,C("#354346"));
            var ready=Panel(line,0,0,44,2,Muted);
            readings.Add(()=>{ready.style.backgroundColor=state.OilWarming?Aqua:state.PerformanceThermallyReady?Accent:Muted;});
            return wing;
        }
    }
}
