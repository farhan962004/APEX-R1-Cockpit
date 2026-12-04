using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal readonly VisualElement Root;
        internal readonly bool Instrument;
        readonly VisualElement contentRoot;
        readonly Action<float,bool> volumeControl;
        internal readonly ClusterIllumination Illumination;
        readonly CockpitState state;
        readonly Action<string> dispatch;
        readonly List<Action> readings=new List<Action>();
        readonly List<Action<float>> animation=new List<Action<float>>();
        static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        static Font ui,numbers,smallNumbers;
        static readonly Color Base=C("#0b1012"), Ink=C("#f1f2e9"), Muted=C("#b1bdbb"), Quiet=C("#a0afad");
        static readonly Color Surface=C("#192124"), Line=C("#344144"), Road=C("#D7F56D"), Track=C("#ffad78");
        static readonly Color Aqua=C("#78CFFF"), Danger=C("#ff7579"), Amber=C("#ffcd63");
        string previous="", detail="", previousWarningKey;
        int lastStructure=-1, lastContentSignature=-1, warningListPage;
        bool rebuild=true;
        float modeBlend;
        VisualElement page;
        bool Reduced=>V("motion")=="Reduced";
        Color Accent=>Color.Lerp(Road,Track,modeBlend);
        string V(string key)=>state.Get(key);
        bool F(string key)=>state.Flag(key);
        static Color C(string hex){ColorUtility.TryParseHtmlString(hex,out var c);return c;}
        static Color A(Color c,float alpha){c.a=alpha;return c;}
        static Texture2D Load(string name)
        {
            if(!textures.TryGetValue(name,out var texture)){texture=Resources.Load<Texture2D>("R1/"+name);textures[name]=texture;}
            return texture;
        }
        internal StudioSurface(VisualElement root,CockpitState s,bool instrument,Action<string> onAction,Action<float,bool> volumeControl,ClusterIllumination illumination)
        {
            Root=root;state=s;Instrument=instrument;dispatch=onAction;this.volumeControl=volumeControl;contentRoot=Box(Root,0,0,1920,720);
            if(!ui){ui=Resources.Load<Font>("R1/Fonts/Interface");numbers=Resources.Load<Font>("R1/Fonts/Instruments");smallNumbers=Resources.Load<Font>("R1/Fonts/InstrumentsSemibold");}
            Root.style.overflow=Overflow.Hidden;Root.style.backgroundColor=Base;
            Illumination=illumination;illumination.Prime(s);modeBlend=illumination.Mix;
            MountCockpitTransitions();
        }
        internal static VisualElement Box(VisualElement parent,float x,float y,float w,float h)
        {
            var el=new VisualElement();Place(el,x,y,w,h);el.pickingMode=PickingMode.Ignore;parent.Add(el);return el;
        }
        static void Place(VisualElement el,float x,float y,float w,float h)
        {
            el.style.position=Position.Absolute;el.style.left=x;el.style.top=y;el.style.width=w;el.style.height=h;
        }
        static void Corners(VisualElement e,float r){e.style.borderTopLeftRadius=r;e.style.borderTopRightRadius=r;e.style.borderBottomRightRadius=r;e.style.borderBottomLeftRadius=r;}
        static void Border(VisualElement e,Color color,float w=1)
        {
            e.style.borderTopColor=color;e.style.borderBottomColor=color;e.style.borderLeftColor=color;e.style.borderRightColor=color;
            e.style.borderTopWidth=w;e.style.borderBottomWidth=w;e.style.borderLeftWidth=w;e.style.borderRightWidth=w;
        }
        static VisualElement Panel(VisualElement p,float x,float y,float w,float h,Color color,float radius=0)
        {
            var e=Box(p,x,y,w,h);e.style.backgroundColor=color;if(radius>0)Corners(e,radius);return e;
        }
        static Label Text(VisualElement p,float x,float y,float w,float h,string text,float size,Color color,
            bool bold=false,TextAnchor align=TextAnchor.MiddleLeft,bool condensed=false,float spacing=0)
        {
            var l=new Label(text);Place(l,x,y,w,h);l.pickingMode=PickingMode.Ignore;l.style.paddingLeft=0;l.style.paddingRight=0;l.style.paddingTop=0;l.style.paddingBottom=0;
            l.style.marginLeft=0;l.style.marginRight=0;l.style.marginTop=0;l.style.marginBottom=0;l.style.fontSize=size;l.style.color=color;
            var font=condensed?(bold?numbers:smallNumbers):ui;l.style.unityFont=font;l.style.unityFontDefinition=FontDefinition.FromFont(font);
            l.style.unityFontStyleAndWeight=bold&&!condensed?FontStyle.Bold:FontStyle.Normal;l.style.unityTextAlign=align;l.style.letterSpacing=spacing;l.style.whiteSpace=WhiteSpace.NoWrap;l.style.overflow=Overflow.Hidden;l.style.textOverflow=TextOverflow.Ellipsis;p.Add(l);return l;
        }
        Label Live(VisualElement p,float x,float y,float w,float h,Func<string> value,float size,Color color,bool bold=false,
            TextAnchor align=TextAnchor.MiddleLeft,bool condensed=false)
        {
            var l=Text(p,x,y,w,h,value(),size,color,bold,align,condensed);readings.Add(()=>{string v=value();if(l.text!=v)l.text=v;});return l;
        }
        static Image Picture(VisualElement p,float x,float y,float w,float h,string name,Color tint,ScaleMode fit=ScaleMode.ScaleToFit)
        {
            var e=new Image{image=Load(name),scaleMode=fit,tintColor=tint};Place(e,x,y,w,h);e.pickingMode=PickingMode.Ignore;p.Add(e);return e;
        }
        static Image Glyph(VisualElement p,float x,float y,float s,string name,Color color)=>Picture(p,x,y,s,s,"Studio/"+name,color);
        static Image Original(VisualElement p,float x,float y,float w,float h,string code)=>Picture(p,x,y,w,h,"Art/"+code,Color.white);
        void Show(VisualElement e,Func<bool> test){void Apply(){e.style.display=test()?DisplayStyle.Flex:DisplayStyle.None;}readings.Add(Apply);Apply();}
        static void Kicker(VisualElement p,float x,float y,float w,string label)=>Text(p,x,y,w,32,label,21,Quiet,true,TextAnchor.MiddleLeft,false,.7f);
        enum Control { Ghost, Soft, Primary, Selected, App, Rail, Overlay }
        Button Touch(VisualElement p,float x,float y,float w,float h,string id,Action action,Control kind=Control.Ghost,bool enabled=true,float radius=8)
        {
            var b=new Button{ name=id,focusable=true };b.text="";Place(b,x,y,w,h);
            b.style.marginTop=0;b.style.marginLeft=0;b.style.marginRight=0;b.style.marginBottom=0;b.style.paddingLeft=0;b.style.paddingRight=0;b.style.paddingTop=0;b.style.paddingBottom=0;
            b.style.backgroundImage=new StyleBackground(StyleKeyword.None);b.style.unityBackgroundImageTintColor=Color.white;Corners(b,radius);
            bool pressed=false,focus=false,hover=false;
            float compression=0,submitFeedback=0;
            Color face=Color.clear,rim=Color.clear;float rimWidth=1;
            bool cut=kind==Control.Primary;
            VisualElement cutFace=null;
            if(cut)cutFace=Drawing(b,0,0,w,h,pen=>{
                var outline=new[]{P(1,3),P(3,1),P(w-1,1),P(w-1,h-11),P(w-11,h-1),P(1,h-1)};
                Shape(pen,face,outline);Stroke(pen,rim,rimWidth,outline[0],outline[1],outline[2],outline[3],outline[4],outline[5],outline[0]);
            });
            void Paint(){
                Color bg=Color.clear,edge=Color.clear;
                if(kind==Control.Soft){bg=C("#253136");edge=C("#3c484c");}
                if(kind==Control.App){bg=C("#161e21");edge=C("#293638");}
                if(kind==Control.Primary){bg=Accent;edge=Accent;}
                if(kind==Control.Selected){bg=Color.Lerp(Base,Accent,.16f);edge=Color.Lerp(Line,Accent,.56f);}
                if(hover&&enabled)bg=Color.Lerp(bg.a<.01f?Base:bg,Ink,.075f);
                if(pressed&&enabled)bg=kind==Control.Primary?Color.Lerp(Accent,Color.black,.19f):Color.Lerp(Surface,Accent,.21f);
                if(kind==Control.Overlay)bg=pressed?A(Accent,.14f):hover?A(Accent,.07f):Color.clear;
                if(focus&&enabled)edge=Aqua;
                if(cut){face=bg;rim=edge;rimWidth=focus?2:1;b.style.backgroundColor=Color.clear;Border(b,Color.clear,0);cutFace.MarkDirtyRepaint();}
                else{
                    b.style.backgroundColor=bg;Border(b,edge,focus?2:1);
                    if(!focus && kind==Control.Soft){
                        b.style.borderTopColor=C("#4b595e");b.style.borderBottomColor=C("#1a2225");
                    }
                }
            }
            b.RegisterCallback<PointerEnterEvent>(_=>{hover=true;Paint();});b.RegisterCallback<PointerLeaveEvent>(_=>{hover=false;pressed=false;Paint();});
            b.RegisterCallback<PointerDownEvent>(_=>{pressed=true;Paint();},TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_=>{pressed=false;Paint();},TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(_=>{pressed=false;Paint();});b.RegisterCallback<PointerCaptureOutEvent>(_=>{pressed=false;Paint();});
            b.RegisterCallback<FocusInEvent>(_=>{focus=true;Paint();});b.RegisterCallback<FocusOutEvent>(_=>{focus=false;Paint();});
            b.RegisterCallback<NavigationSubmitEvent>(_ => submitFeedback = .09f, TrickleDown.TrickleDown);
            if(kind!=Control.Overlay)animation.Add(dt=>{
                submitFeedback=Mathf.Max(0,submitFeedback-dt);
                float target=!Reduced && (pressed || submitFeedback>0) ? 1 : 0;
                if(compression==target)return;
                compression=Mathf.Lerp(compression,target,1-Mathf.Exp(-dt*(target>0?36:23)));
                if(Reduced || Mathf.Abs(compression-target)<.007f)compression=target;
                float travel=Mathf.Min(2,Mathf.Min(w,h)*.024f)*compression;
                b.style.scale=new Scale(new Vector3(1-2*travel/w,1-travel/h,1));
                b.style.translate=new Translate(0,travel*.6f);
            });
            b.clicked+=()=>{if(enabled)action();};b.SetEnabled(enabled);if(!enabled)b.style.opacity=.59f;
            Paint();p.Add(b);
            if(kind==Control.Primary||kind==Control.Selected){float old=modeBlend;animation.Add(_=>{if(!Mathf.Approximately(old,modeBlend)){old=modeBlend;Paint();}});}
            return b;
        }
        Button Key(VisualElement p,float x,float y,float w,float h,string id,string title,string glyph,Control kind=Control.Soft,Action action=null,bool enabled=true)
        {
            var b=Touch(p,x,y,w,h,id,action??(()=>dispatch(id)),kind,enabled);
            Color ink=kind==Control.Primary?Base:Ink;
            if(glyph!=null)Glyph(b,22,(h-30)/2,30,glyph,ink);
            float l=glyph!=null?67:15;Text(b,l,0,w-l-(glyph==null?15:10),h,title,25,ink,true,glyph==null?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft);return b;
        }
        Button Round(VisualElement p,float x,float y,float size,string id,string glyph,Action action=null,bool enabled=true)
        {
            bool fixedDock = id.StartsWith("Dock ·",StringComparison.Ordinal);
            float w = fixedDock ? Mathf.Max(76,size) : size;
            float h = fixedDock ? Mathf.Max(80,size) : size;
            var b=Touch(p,x-(w-size)/2,y-(h-size)/2,w,h,id,action??(()=>dispatch(id)),Control.Soft,enabled,10);
            b.tooltip=id.Replace("Dock · ","");
            Glyph(b,(w-31)/2,(h-31)/2,31,glyph,Ink);return b;
        }
        internal void RequestLayout(){rebuild=true;}
        void OpenDetail(string name)
        {
            if (name != detail) SetPageDirection(string.IsNullOrEmpty(name) ? -1 : 1, true);
            detail=name;
            RequestLayout();
        }
        internal void Refresh()
        {
            string id=Instrument?(state.Scene=="startup"?"boot":"driver"):state.Scene;
            int structure=Instrument?0:(F("alerts")?1:0)|(F("redFault")?2:0)|(F("passenger")?4:0)|(F("trackMode")?8:0)|
                (id=="home"&&F("homeMap")?16:0)|(id=="home"&&F("arrived")?32:0)|(id=="home"&&F("engine")?64:0)|(id=="home"&&state.Starting?128:0)|
                (state.VerifiedPark?512:0)|(F("core")?1024:0)|(F("guide")?2048:0)|(F("gpsLost")?4096:0)|
                (state.WeatherFresh?8192:0)|(state.SurfaceReportFresh?16384:0)|((int)state.CallPhase<<15);
            int contentSignature=id switch {
                "alerts" or "vehicle" or "apps"=>state.WarningDisplaySignature,
                "phone"=>state.DirectoryRevision,
                "home"=>HashCode.Combine(state.AtSelectedCircuit ? state.SelectedCircuit.Id : "",state.WarningDisplaySignature),
                _=>0
            };
            string warningKey=Instrument ? null : state.CompanionWarning?.Key;
            bool contentChanged=contentSignature!=lastContentSignature || warningKey!=previousWarningKey;
            if(previous!=id||rebuild||lastStructure!=structure||contentChanged)
            {
                bool changed=previous!=id;
                string focused=(Root.panel?.focusController?.focusedElement as Button)?.name;
                bool wasFocused=focused!=null&&Root.Q<Button>(focused)!=null;
                if(changed)
                {
                    if (previous=="reverse") ResetParkingView();
                    detail="";
                }
                if(id=="alerts" && (changed || contentChanged)) warningListPage=0;
                BeginPageChange(id, changed, lastStructure != structure || contentChanged);
                lastContentSignature=contentSignature;previousWarningKey=warningKey;
                previous=id;lastStructure=structure;rebuild=false;readings.Clear();animation.Clear();contentRoot.Clear();
                if (departingSurface != null) contentRoot.Add(departingSurface);
                page=Box(contentRoot,0,0,1920,720);
                if(id=="boot"||id=="startup")Boot(page);
                else if(Instrument)DrawInstruments(page);
                else{MaterialBackdrop(page);DrawCabin(page,id);Shell(contentRoot,id);}
                if (!Instrument) PaintPageChange(0);
                if(wasFocused&&!changed)Root.Q<Button>(focused)?.Focus();
            }
            foreach(var read in readings)read();
            if(!Instrument){ApplyDisplayBrightness();SyncStrip();}
            SyncDisplayFit();
        }
        internal void Animate(float dt)
        {
            if (!Instrument)
            {
                AdvanceClimateFeedback(dt);
                AdvanceAudioFeedback(dt);
            }
            if(rebuild||previous!=(Instrument?(state.Scene=="startup"?"boot":"driver"):state.Scene))Refresh();
            modeBlend=Illumination.Mix;
            UpdateCockpitTransitions();
            if (!Instrument) PaintPageChange(dt);
            if (fitLayer != null || state.DisplayFitOpen) SyncDisplayFit();
            foreach(var draw in animation)draw(dt);
        }
        void Boot(VisualElement p)
        {
            if (Instrument) DriverOpening(p);
            else WelcomeSequence(p);
        }
    }
}
