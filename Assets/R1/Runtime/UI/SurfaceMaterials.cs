using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static Texture2D recessedFinish;
        static Texture2D raisedFinish;

        // A single small texture per finish keeps the continuous highlight visible on wide panels.
        static Texture2D FaceFinish(bool raised)
        {
            var cached=raised?raisedFinish:recessedFinish;
            if(cached)return cached;
            var texture=new Texture2D(2,48,TextureFormat.RGBA32,false) {
                name=raised?"R1 raised finish":"R1 recessed finish",hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            var bottom=C(raised?"#192227":"#11181b");
            var top=C(raised?"#2c393d":"#202b2f");
            var pixels=new Color32[96];
            for(int y=0;y<48;y++) {
                var tone=Color.Lerp(bottom,top,Mathf.Pow(y/47f,1.45f));
                pixels[2*y]=tone;pixels[2*y+1]=tone;
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            if(raised)raisedFinish=texture;else recessedFinish=texture;
            return texture;
        }

        static VisualElement SurfaceCard(VisualElement p,float x,float y,float w,float h,bool raised=false)
        {
            if(raised)Panel(p,x+1,y+4,w,h,A(Color.black,.32f),13);
            var body=Panel(p,x,y,w,h,Color.white,12);
            body.style.backgroundImage=FaceFinish(raised);
            body.style.backgroundSize=new BackgroundSize(Length.Percent(100),Length.Percent(100));
            Border(body,raised?C("#3a464b"):C("#2c383d"));
            body.style.borderTopColor=raised?C("#566166"):C("#404e52");
            body.style.borderBottomColor=C("#101619");
            return body;
        }

        static void MaterialBackdrop(VisualElement p)
        {
            var field=Box(p,146,69,1774,539);
            field.style.backgroundImage=FaceFinish(false);
            field.style.backgroundSize=new BackgroundSize(Length.Percent(100),Length.Percent(100));
            field.style.unityBackgroundImageTintColor=C("#a0a8aa");
            // The Figma cockpit keeps its static etching at the edges, clear of labels and telemetry.
            Drawing(field,0,0,1774,539,pen=>{
                Shape(pen,C("#1d292e"),P(1580,0),P(1774,0),P(1774,88));
                Stroke(pen,C("#35434a"),1,P(1580,0),P(1656,31),P(1674,31),P(1738,59));
                Shape(pen,C("#1c272b"),P(0,477),P(127,539),P(0,539));
                for(int col=0;col<10;col++) for(int row=0;row<4;row++){
                    float x=1634+col*13,y=6+row*12;
                    if(y<(x-1580)*.45f) Shape(pen,C("#394449"),P(x,y),P(x+1.7f,y),P(x+1.7f,y+1.7f),P(x,y+1.7f));
                }
            });
        }
    }
}
