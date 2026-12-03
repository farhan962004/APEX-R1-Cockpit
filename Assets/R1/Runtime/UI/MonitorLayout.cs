using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        static PreviewMode InitialPreview()
        {
            if(Argument("-r1-interior"))return PreviewMode.InCar;
            if(Argument("-r1-stacked"))return PreviewMode.Stacked;
            if(Argument("-r1-side-by-side"))return PreviewMode.SideBySide;
            if(Argument("-r1-instruments"))return PreviewMode.Instruments;
            if(Argument("-r1-companion"))return PreviewMode.Companion;
            return PreviewMode.DriveDesk;
        }

        void ConfigureDesktopPreview(VisualElement root,VisualElement wall,VisualElement instruments,VisualElement companion)
        {
            currentPreview=InitialPreview();
            driveDesk=new DesktopDriveDesk(this,root);
            var bar=new VisualElement{name="Desktop preview controls"};
            bar.style.position=Position.Absolute;bar.style.bottom=bar.style.left=bar.style.right=0;
            bar.style.height=PreviewBarHeight;bar.style.flexDirection=FlexDirection.Row;bar.style.justifyContent=Justify.Center;
            bar.style.alignItems=Align.Center;bar.style.backgroundColor=new Color(.055f,.074f,.078f);
            root.Add(bar);
            var buttons=new Dictionary<PreviewMode,Button>();
            bool inspectDash=false;
            foreach(var mode in new[]{PreviewMode.DriveDesk,PreviewMode.Instruments,PreviewMode.Companion,PreviewMode.SideBySide,PreviewMode.InCar,PreviewMode.Stacked})
            {
                var pick=mode;
                var button=new Button(()=>previewLayout(pick)){name="Preview "+(int)pick,tooltip=PreviewLabels[(int)pick]};
                button.style.height=36;
                button.style.fontSize=15;
                button.style.backgroundImage=new StyleBackground(StyleKeyword.None);
                button.style.borderBottomWidth=button.style.borderTopWidth=button.style.borderLeftWidth=button.style.borderRightWidth=0;
                button.style.borderBottomLeftRadius=button.style.borderBottomRightRadius=button.style.borderTopLeftRadius=button.style.borderTopRightRadius=6;
                buttons.Add(pick,button);bar.Add(button);
            }
            var zoom=new Button{name="In car framing"};
            zoom.clicked+=()=>{inspectDash=!inspectDash;Arrange(root.contentRect.width,root.contentRect.height);};
            zoom.style.height=36;zoom.style.fontSize=15;zoom.style.marginLeft=8;
            zoom.style.backgroundImage=new StyleBackground(StyleKeyword.None);
            zoom.style.backgroundColor=new Color(.15f,.21f,.22f);zoom.style.color=Color.white;
            bar.Add(zoom);
            void Arrange(float w,float h)
            {
                if(w<=1 || h<=1 || float.IsNaN(w) || float.IsNaN(h))return;
                float chromeScale=Mathf.Clamp(Mathf.Min(w/1920f,h/1080f),1,2.5f);
                bar.style.height=PreviewBarHeight*chromeScale;
                float usable=Mathf.Max(1,h-PreviewBarHeight*chromeScale);
                bool desk=currentPreview==PreviewMode.DriveDesk, inCar=currentPreview==PreviewMode.InCar;
                bool side=currentPreview==PreviewMode.SideBySide, stacked=currentPreview==PreviewMode.Stacked;
                desktopInterior.Show(inCar);
                zoom.style.display=inCar?DisplayStyle.Flex:DisplayStyle.None;
                zoom.text=inspectDash?"Full cabin":"Inspect dash";
                zoom.tooltip=inspectDash?"Return to the full cabin":"Enlarge the installed instrument cluster and companion";
                zoom.style.height=36*chromeScale;zoom.style.fontSize=15*chromeScale;zoom.style.marginLeft=8*chromeScale;
                Rect screens=new(0,0,w,usable);
                root.style.backgroundColor=desk?new Color(.045f,.062f,.068f):Color.black;
                if(desk)
                {
                    const float gutter=12;
                    bool wide=w/usable>=2.25f && w>=1040;
                    side=wide;stacked=!wide;
                    if(wide)
                    {
                        float controlsHeight=Mathf.Clamp(usable*.34f,200,450);
                        float screenHeight=Mathf.Min((w-2*gutter)*ScreenHeight/(2*ScreenWidth+PreviewGap),Mathf.Max(1,usable-controlsHeight-3*gutter));
                        screens=new Rect(gutter,gutter,w-2*gutter,screenHeight);
                        driveDesk.Arrange(new Rect(gutter,screens.yMax+gutter,w-2*gutter,Mathf.Max(1,usable-screens.yMax-2*gutter)),true);
                    }
                    else
                    {
                        // Two equal 8:3 displays use the monitor height. Give the remaining width to the operator.
                        float minControls=Mathf.Min(w*.42f,Mathf.Clamp(w*.26f,260,490));
                        float screenWidth=Mathf.Min((usable-2*gutter)*ScreenWidth/(2*ScreenHeight+PreviewGap),Mathf.Max(1,w-minControls-3*gutter));
                        screens=new Rect(gutter,gutter,screenWidth,Mathf.Max(1,usable-2*gutter));
                        driveDesk.Arrange(new Rect(screens.xMax+gutter,gutter,Mathf.Max(1,w-screens.xMax-2*gutter),screens.height),false);
                    }
                }
                driveDesk.SetVisible(desk);
                instruments.style.display=currentPreview==PreviewMode.Companion?DisplayStyle.None:DisplayStyle.Flex;
                companion.style.display=currentPreview==PreviewMode.Instruments?DisplayStyle.None:DisplayStyle.Flex;
                float designWidth=inCar?InteriorPreview.Width:side?2*ScreenWidth+PreviewGap:ScreenWidth;
                float designHeight=inCar?InteriorPreview.Height:stacked?2*ScreenHeight+PreviewGap:ScreenHeight;
                if(inCar) {InteriorPreview.FitGlass(instruments,true);InteriorPreview.FitGlass(companion,false);}
                else {InteriorPreview.PlaceSurface(instruments,0,0);InteriorPreview.PlaceSurface(companion,side?ScreenWidth+PreviewGap:0,stacked?ScreenHeight+PreviewGap:0);}
                var framing=inCar && inspectDash?InteriorPreview.DashInspection:new Rect(0,0,designWidth,designHeight);
                float scale=Mathf.Min(screens.width/framing.width,screens.height/framing.height);
                wall.style.width=designWidth;wall.style.height=designHeight;wall.style.scale=new Scale(new Vector3(scale,scale,1));
                wall.style.left=screens.x+(screens.width-framing.width*scale)/2-framing.x*scale;
                wall.style.top=screens.y+(screens.height-framing.height*scale)/2-framing.y*scale;
                foreach(var entry in buttons)
                {
                    bool active=entry.Key==currentPreview, compact=w<1000;
                    var button=entry.Value;
                    button.text=compact?CompactPreviewLabels[(int)entry.Key]:PreviewLabels[(int)entry.Key];
                    button.style.paddingLeft=button.style.paddingRight=(compact?6:12)*chromeScale;
                    button.style.height=36*chromeScale;button.style.fontSize=(w/chromeScale<630?11:15)*chromeScale;
                    button.style.backgroundColor=active?new Color(.21f,.27f,.21f):Color.clear;
                    button.style.color=active?new Color(.84f,.95f,.47f):Color.white;
                }
            }
            previewLayout=pick=>{
                if(currentPreview!=pick)driveDesk.ReleasePedals();
                if(pick!=PreviewMode.InCar)inspectDash=false;
                currentPreview=pick;
                Arrange(root.contentRect.width,root.contentRect.height);
            };
            root.RegisterCallback<GeometryChangedEvent>(e=>Arrange(e.newRect.width,e.newRect.height));
            Arrange(root.contentRect.width,root.contentRect.height);
        }
    }
}
