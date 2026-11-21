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
        }
    }
}
