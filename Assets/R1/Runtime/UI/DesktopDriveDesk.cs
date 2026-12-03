using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // The Windows workstation surrounds the native 1920 × 720 displays. It never crops or recreates either HMI.
    internal sealed class DesktopDriveDesk
    {
        static readonly Color Back=new(.075f,.102f,.11f), Face=new(.13f,.17f,.18f), Edge=new(.23f,.29f,.30f),
            Ink=new(.94f,.95f,.91f), Muted=new(.70f,.76f,.75f), Accent=new(.84f,.96f,.43f);
        readonly CockpitPlayer player;
        readonly VisualElement pane,canvas,header,power,driving,pages,welcomePlayback,welcomeSeek,welcomeView;
        readonly Label status;
        readonly Dictionary<DeskControl,Button> controls=new();
        readonly Dictionary<DeskControl,Label> names=new(), keys=new();
        readonly Dictionary<DeskControl,int> pointers=new();
        readonly Dictionary<DeskControl,int> appearance=new();
        readonly Font font;
        bool visible,hasGeometry,lastWide,showingWelcome;
        Rect lastRect;

        static void Position(VisualElement e,float x,float y,float w,float h)
        {
            e.style.position=UnityEngine.UIElements.Position.Absolute;e.style.left=x;e.style.top=y;e.style.width=w;e.style.height=h;
        }
        static VisualElement Group(VisualElement parent)
        {
            var element=new VisualElement{pickingMode=PickingMode.Ignore};parent.Add(element);return element;
        }
        Label Type(VisualElement parent,string value,float x,float y,float w,float h,int size,Color color,bool bold=false)
        {
            var label=new Label(value){pickingMode=PickingMode.Ignore};
            Position(label,x,y,w,h);label.style.color=color;label.style.fontSize=size;
            label.style.unityTextAlign=TextAnchor.MiddleLeft;label.style.unityFontDefinition=FontDefinition.FromFont(font);
            label.style.unityFontStyleAndWeight=bold?FontStyle.Bold:FontStyle.Normal;
            label.style.marginLeft=label.style.marginRight=label.style.marginTop=label.style.marginBottom=0;
            label.style.paddingLeft=label.style.paddingRight=label.style.paddingTop=label.style.paddingBottom=0;
            label.style.whiteSpace=WhiteSpace.NoWrap;label.style.overflow=Overflow.Hidden;label.style.textOverflow=TextOverflow.Ellipsis;
            parent.Add(label);return label;
        }
        internal DesktopDriveDesk(CockpitPlayer player,VisualElement parent)
        {
            this.player=player;font=Resources.Load<Font>("R1/Fonts/Interface");
            pane=Group(parent);pane.name="Windows drive desk";pane.style.backgroundColor=Back;pane.style.overflow=Overflow.Hidden;
            pane.style.borderTopColor=Edge;pane.style.borderTopWidth=1;
            canvas=Group(pane);canvas.style.transformOrigin=new TransformOrigin(Length.Percent(0),Length.Percent(0));
            header=Group(canvas);power=Group(canvas);driving=Group(canvas);pages=Group(canvas);
            Type(header,"Drive desk",0,0,214,39,29,Ink,true);
            status=Type(header,"",0,43,337,42,17,Muted);
            status.style.whiteSpace=WhiteSpace.Normal;status.style.unityTextAlign=TextAnchor.UpperLeft;
            status.name="Drive desk status";
            Add(header,DeskControl.Replay,"Replay intro","",223,0,114,36);
            Heading(power,"Powertrain");
            Add(power,DeskControl.Ignition,"Start engine","I",0,32,337,45);
            Add(power,DeskControl.Drive,"Drive","D",0,85,108,45);
            Add(power,DeskControl.Reverse,"Reverse","R",115,85,109,45);
            Add(power,DeskControl.Park,"Park","P",231,85,106,45);
            Heading(driving,"Driving");
            Add(driving,DeskControl.Throttle,"Accelerate","W / ↑",0,32,165,59);
            Add(driving,DeskControl.Brake,"Brake","S / ↓",172,32,165,59);
            Add(driving,DeskControl.Gearbox,"Automatic","M",0,100,145,43);
            Add(driving,DeskControl.Downshift,"Shift −","Q",152,100,89,43);
            Add(driving,DeskControl.Upshift,"Shift +","E",248,100,89,43);
            Heading(pages,"Companion");
            Add(pages,DeskControl.Home,"Home","H",0,32,165,43);
            Add(pages,DeskControl.Navigation,"Map","N",172,32,165,43);
            Add(pages,DeskControl.Audio,"Audio","A",0,82,165,43);
            Add(pages,DeskControl.Apps,"Apps","G",172,82,165,43);
            Add(pages,DeskControl.Back,"Back","Esc",0,132,337,43);
            welcomePlayback=Group(canvas);welcomeSeek=Group(canvas);welcomeView=Group(canvas);
            Heading(welcomePlayback,"Opening playback");
            Add(welcomePlayback,DeskControl.WelcomePlay,"Play opening","Space",0,32,337,48);
            Add(welcomePlayback,DeskControl.WelcomeEnter,"Enter cockpit","Enter",0,88,337,48);
            Heading(welcomeSeek,"Timeline");
            Add(welcomeSeek,DeskControl.WelcomeEarlier,"Back 1 s","←",0,32,165,45);
            Add(welcomeSeek,DeskControl.WelcomeLater,"Forward 1 s","→",172,32,165,45);
            Add(welcomeSeek,DeskControl.WelcomeRestart,"Restart opening","Home",0,85,337,45);
            Heading(welcomeView,"Projection");
            Add(welcomeView,DeskControl.ProjectCompanion,"Full-size companion","F2",0,32,337,47);
            Type(welcomeView,"F6 returns to both displays.",0,85,337,32,15,Muted);
        }
        void Heading(VisualElement group,string title)
        {
            var line=Group(group);Position(line,0,0,337,1);line.style.backgroundColor=Edge;
            Type(group,title,0,4,337,24,15,Muted,true);
        }
        void Add(VisualElement parent,DeskControl action,string caption,string key,float x,float y,float w,float h)
        {
            bool pedal=action is DeskControl.Throttle or DeskControl.Brake;
            var b=new Button{name="Desk "+action,tooltip=key==""?caption:caption+"  ·  "+key};
            Position(b,x,y,w,h);b.style.marginLeft=b.style.marginRight=b.style.marginTop=b.style.marginBottom=0;
            b.style.paddingLeft=b.style.paddingRight=b.style.paddingTop=b.style.paddingBottom=0;
            b.style.backgroundImage=new StyleBackground(StyleKeyword.None);b.style.backgroundColor=Face;
            b.style.borderLeftWidth=b.style.borderRightWidth=b.style.borderTopWidth=b.style.borderBottomWidth=1;
            b.style.borderLeftColor=b.style.borderRightColor=b.style.borderTopColor=b.style.borderBottomColor=Edge;
            b.style.borderTopLeftRadius=b.style.borderTopRightRadius=b.style.borderBottomLeftRadius=b.style.borderBottomRightRadius=5;
            parent.Add(b);controls[action]=b;
            if(!pedal)b.clicked+=()=>player.UseDeskControl(action);
            bool compact=w<151;
            float keyWidth=key.Length>3?55:key.Length>1?44:20;
            if(pedal)
            {
                names[action]=Type(b,caption,12,7,w-22,25,18,Ink,true);
                keys[action]=Type(b,"Hold  "+key,12,31,w-22,23,14,Muted);
                WirePedal(b,action);
            }
            else
            {
                names[action]=Type(b,caption,compact?8:12,0,key==""?w-14:w-keyWidth-(compact?14:21),h-2,compact?15:17,Ink,true);
                keys[action]=Type(b,key,w-keyWidth-8,0,keyWidth,h-2,13,Muted,true);
                keys[action].style.unityTextAlign=TextAnchor.MiddleRight;
            }
            b.RegisterCallback<PointerEnterEvent>(_=>{if(b.enabledInHierarchy)b.style.borderLeftColor=b.style.borderRightColor=b.style.borderTopColor=b.style.borderBottomColor=Muted;});
            b.RegisterCallback<PointerLeaveEvent>(_=>b.style.borderLeftColor=b.style.borderRightColor=b.style.borderTopColor=b.style.borderBottomColor=Edge);
            b.RegisterCallback<FocusInEvent>(_=>b.style.borderBottomColor=Accent);
            b.RegisterCallback<FocusOutEvent>(_=>b.style.borderBottomColor=Edge);
        }
        void WirePedal(Button button,DeskControl action)
        {
            bool gas=action==DeskControl.Throttle;
            void End()
            {
                if(!pointers.Remove(action,out int id))return;
                player.SetDeskPedal(gas,false);
                if(button.HasPointerCapture(id))button.ReleasePointer(id);
                button.style.backgroundColor=Face;
            }
            button.RegisterCallback<PointerDownEvent>(ev=>{
                if(ev.button!=0 || pointers.ContainsKey(action) || !player.DeskAvailable(action))return;
                pointers[action]=ev.pointerId;button.CapturePointer(ev.pointerId);
                button.style.backgroundColor=new Color(.24f,.33f,.27f);player.SetDeskPedal(gas,true);
            },TrickleDown.TrickleDown);
            button.RegisterCallback<PointerUpEvent>(ev=>{if(pointers.TryGetValue(action,out int id)&&ev.pointerId==id)End();},TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCancelEvent>(_=>End());
            button.RegisterCallback<PointerCaptureOutEvent>(_=>End());
            button.RegisterCallback<DetachFromPanelEvent>(_=>End());
        }
        internal void ReleasePedals()
        {
            foreach(var action in new[]{DeskControl.Throttle,DeskControl.Brake})
            {
                if(pointers.Remove(action,out int id) && controls[action].HasPointerCapture(id))controls[action].ReleasePointer(id);
                controls[action].style.backgroundColor=Face;player.SetDeskPedal(action==DeskControl.Throttle,false);
            }
        }
        internal void SetVisible(bool show)
        {
            if(visible && !show)ReleasePedals();
            visible=show;pane.style.display=show?DisplayStyle.Flex:DisplayStyle.None;
            if(show)Refresh();
        }
        internal void Arrange(Rect rect,bool horizontal)
        {
            lastRect=rect;lastWide=horizontal;hasGeometry=true;
            showingWelcome=player.MonitorWelcomeShowing;
            var usual=showingWelcome?DisplayStyle.None:DisplayStyle.Flex;
            var opening=showingWelcome?DisplayStyle.Flex:DisplayStyle.None;
            power.style.display=driving.style.display=pages.style.display=controls[DeskControl.Replay].style.display=usual;
            welcomePlayback.style.display=welcomeSeek.style.display=welcomeView.style.display=opening;
            Position(pane,rect.x,rect.y,rect.width,rect.height);
            float w=horizontal?1087:337, h=showingWelcome?(horizontal?209:527):(horizontal?252:595);
            float scale=Mathf.Min((rect.width-18)/w,(rect.height-14)/h);
            scale=Mathf.Clamp(scale,.05f,3.8f);
            Position(canvas,(rect.width-w*scale)/2,(rect.height-h*scale)/2,w,h);
            canvas.style.scale=new Scale(new Vector3(scale,scale,1));
            Position(header,0,0,horizontal?1087:337,83);
            Position(power,0,horizontal?71:94,337,138);
            Position(driving,horizontal?373:0,horizontal?71:247,337,149);
            Position(pages,horizontal?750:0,horizontal?71:418,337,177);
            Position(welcomePlayback,0,horizontal?71:94,337,138);
            Position(welcomeSeek,horizontal?373:0,horizontal?71:249,337,134);
            Position(welcomeView,horizontal?750:0,horizontal?71:405,337,118);
            if(horizontal)
            {
                Position(status,193,0,615,39);
                status.style.unityTextAlign=TextAnchor.MiddleLeft;
                Position(controls[DeskControl.Replay],950,0,137,36);
            }
            else
            {
                Position(status,0,43,337,42);status.style.unityTextAlign=TextAnchor.UpperLeft;
                Position(controls[DeskControl.Replay],223,0,114,36);
            }
        }
        internal void Refresh()
        {
            if(!visible)return;
            if(hasGeometry && player.MonitorWelcomeShowing!=showingWelcome)Arrange(lastRect,lastWide);
            var state=player.State;
            if(status.text!=player.DeskStatus)status.text=player.DeskStatus;
            string ignition=state.Scene=="stop"?"Confirm stop":state.Starting?"Starting…":state.Flag("engine")?"Stop engine":"Start engine";
            names[DeskControl.Ignition].text=ignition;
            keys[DeskControl.Ignition].text=state.Scene=="stop"?"Y":"I";
            names[DeskControl.Drive].text=state.CanTakeOverDrivingSample?"Take over":"Drive";
            names[DeskControl.Gearbox].text=state.Get("transmission")=="Manual"?"Manual":"Automatic";
            names[DeskControl.Throttle].text=state.ParkingActive?"Reverse creep":"Accelerate";
            names[DeskControl.WelcomePlay].text=state.WelcomeState switch {
                WelcomeTransport.Playing=>"Pause opening",WelcomeTransport.Paused=>"Resume opening",WelcomeTransport.Finished=>"Play again",_=>"Play opening"
            };
            foreach(var entry in controls)
            {
                var control=entry.Value;
                bool enabled=player.DeskAvailable(entry.Key);
                bool selected=entry.Key switch {
                    DeskControl.Park=>state.VerifiedPark, DeskControl.Drive=>state.LiveDrive, DeskControl.Reverse=>state.ParkingActive,
                    DeskControl.Brake=>state.BrakeHeld, DeskControl.Throttle=>state.ThrottleHeld, _=>false
                };
                int style=(enabled?1:0)|(selected?2:0);
                if(appearance.TryGetValue(entry.Key,out int old) && old==style)continue;
                appearance[entry.Key]=style;
                control.SetEnabled(enabled);
                control.style.opacity=enabled || selected?1:.52f;
                control.style.backgroundColor=selected?new Color(.19f,.27f,.23f):Face;
                names[entry.Key].style.color=selected?Accent:Ink;
            }
        }
    }
}
