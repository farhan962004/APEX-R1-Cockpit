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
            if(Instrument)return;
            glassEdges=Drawing(Root,0,0,1920,720,pen=>{
                float pulse=Mathf.Max(Illumination.ModeLight,Illumination.StarterLight);
                Color enamel=Accent;
                Color light=Illumination.ModeLight>0?Color.Lerp(Road,Track,Illumination.HighlightMix):enamel;
                if(pulse>.002f && state.Scene!="startup")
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
                    var rim=new[]{At(4,95),At(8,119),At(8,560),At(4,584)};
                    Stroke(pen,Color.Lerp(C("#28383c"),enamel,.12f),2,rim);
                    if(pulse>.002f)
                    {
                        Stroke(pen,A(light,.16f*pulse),9,rim);
                        Stroke(pen,A(light,.86f*pulse),3.4f,rim);
                    }
                }
            });
            glassEdges.name="Companion inset glass edges";
        }

        void DriverGrain(VisualElement parent)
        {
            var grain=Picture(parent,0,0,1920,720,"Studio/forged-carbon",Color.white,ScaleMode.StretchToFill);
            grain.name="Driver forged carbon";
            Color charcoal=C("#2c393e"), silver=C("#525f62"), bronze=C("#62594f");
            Color32 previous=default;
            void Expose()
            {
                Color idle=Color.Lerp(charcoal,Color.Lerp(silver,bronze,modeBlend*.7f),Illumination.EngineBreath);
                float glint=Mathf.Max(Illumination.ModeLight*.64f,Illumination.StarterLight*.38f);
                Color32 current=Color.Lerp(idle,Color.Lerp(silver,bronze,Illumination.HighlightMix),glint);
                if(previous.Equals(current))return;
                previous=current;grain.tintColor=current;
            }
            Expose();
            animation.Add(_=>Expose());
        }

        void DriverModeFascia(VisualElement parent)
        {
            var light=Panel(parent,65,82,1790,4,Color.clear);
            light.name="Driver mode illumination";
            Color32 previous=default;
            animation.Add(_=>{
                float intensity=Mathf.Max(Illumination.ModeLight,Illumination.StarterLight*.45f);
                Color32 color=A(Color.Lerp(Road,Track,Illumination.HighlightMix),intensity*.80f);
                if(previous.Equals(color))return;
                previous=color;light.style.backgroundColor=(Color)color;
            });
        }

        void UpdateGlassEdges()
        {
            if(glassEdges==null)return;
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
