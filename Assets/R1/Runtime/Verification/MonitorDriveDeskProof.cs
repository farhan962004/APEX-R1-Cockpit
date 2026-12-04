using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using View = Apex.R1.CockpitPlayer.PreviewMode;

namespace Apex.R1
{
    public sealed partial class CockpitPlayProof
    {
        IEnumerable ExerciseDashFraming(Image photo)
        {
            Rect full=photo.worldBound;
            Texture samePhoto=photo.image;
            foreach(var frame in SetMonitorOptions(true))yield return frame;
            var button=document.rootVisualElement.Q<Button>("In car framing");
            Require(Shown(button) && button.text=="Inspect dash","F4 opens the full photographed cabin and offers Inspect dash in More");
            ClickMonitor(button,"inspect the installed dash");yield return new WaitForSecondsRealtime(.16f);yield return new WaitForEndOfFrame();
            Require(!Shown(document.rootVisualElement.Q("Monitor options")) && photo.image==samePhoto && photo.worldBound.width>full.width*1.45f,
                "Inspect dash dismisses More and increases the size of the same photograph");
            CheckGlass(player.Instruments,"Driver glass");CheckGlass(player.Cabin,"Companion glass");
            var visible=document.rootVisualElement.worldBound;
            visible.height=document.rootVisualElement.Q("Desktop preview controls").worldBound.yMin-visible.yMin;
            foreach(Vector2 point in new[]{new Vector2(457,234),new Vector2(1224,348),new Vector2(555,410)})
                Require(visible.Contains(photo.LocalToWorld(point)),"Zoom keeps both openings and the top of the wheel visible");
            void Registered(string name,Vector2 expected)
            {
                var glass=document.rootVisualElement.Q(name);
                Require(Vector2.Distance(glass.worldBound.min,photo.LocalToWorld(expected))<1.5f,"Photograph and glass registration "+name);
            }
            Registered("Driver glass",new Vector2(457,234));Registered("Companion glass",new Vector2(864,234));
            var shot=ReadFrame();
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)),"In car - inspect dash.png"),shot.EncodeToPNG());
            Destroy(shot);
            foreach(var frame in SetMonitorOptions(true))yield return frame;
            button=document.rootVisualElement.Q<Button>("In car framing");
            Require(Shown(button) && button.text=="Full cabin","More offers the original cabin framing");
            ClickMonitor(button,"restore the full cabin");yield return new WaitForSecondsRealtime(.16f);yield return new WaitForEndOfFrame();
            Require(!Shown(document.rootVisualElement.Q("Monitor options")) && Vector2.Distance(full.min,photo.worldBound.min)<1.5f &&
                Mathf.Abs(full.width-photo.worldBound.width)<1.5f,"Full cabin restores the original framing");
            CheckGlass(player.Instruments,"Driver glass");CheckGlass(player.Cabin,"Companion glass");
            Registered("Driver glass",new Vector2(457,234));Registered("Companion glass",new Vector2(864,234));
        }
        void DeskKey(KeyCode code,bool down,VisualElement target=null,char character='\0',EventModifiers modifiers=EventModifiers.None)
        {
            var input=new Event{type=down?EventType.KeyDown:EventType.KeyUp,keyCode=code,character=character,modifiers=modifiers};
            var recipient=target??document.rootVisualElement;
            if(down){using var ev=KeyDownEvent.GetPooled(input);ev.target=recipient;recipient.SendEvent(ev);}
            else {using var ev=KeyUpEvent.GetPooled(input);ev.target=recipient;recipient.SendEvent(ev);}
        }
        void PressDeskKey(KeyCode code,VisualElement target=null,char character='\0'){DeskKey(code,true,target,character);DeskKey(code,false,target,character);}
        Button DeskButton(DeskControl command)=>document.rootVisualElement.Q<Button>("Desk "+command);
        void SaveMonitorFrame(string filename)
        {
            Require(!Shown(document.rootVisualElement.Q("Monitor options")),"The captured monitor view is clear of presenter menus");
            var frame=ReadFrame();
            string directory=Path.GetDirectoryName(Path.GetFullPath(output));
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory,filename),frame.EncodeToPNG());
            Destroy(frame);
        }
        void CheckCompactBar(Vector2Int size)
        {
            var root=document.rootVisualElement;
            var bar=root.Q("Desktop preview controls");
            Require(Shown(bar) && !Shown(root.Q("Monitor options")) && !Shown(root.Q("Windows drive desk")) &&
                root.Q<Button>("Preview 5")==null,"There is one compact presenter bar and three primary views");
            foreach(var name in new[]{"Monitor speed","Monitor state"})
            {
                var value=root.Q<Label>(name);
                Require(Shown(value) && !string.IsNullOrWhiteSpace(value.text) && bar.worldBound.Contains(value.worldBound.center),
                    name+" shows a live readout in the bar at "+size);
            }
            var rows=new System.Collections.Generic.List<float>();
            void ButtonFits(Button button,string name)
            {
                Require(Shown(button),name+" is visible at "+size);
                Rect bounds=button.worldBound;
                bool contained=bounds.xMin>=bar.worldBound.xMin-1 && bounds.xMax<=bar.worldBound.xMax+1 &&
                    bounds.yMin>=bar.worldBound.yMin-1 && bounds.yMax<=bar.worldBound.yMax+1;
                float minHeight=size.x==1440?32:30;
                Require(contained && bounds.height>=minHeight-1 && bounds.width>=minHeight-1,
                    name+" has an unclipped mouse target at "+size+": "+bounds+" inside "+bar.worldBound);
                if(!rows.Exists(y=>Mathf.Abs(y-bounds.center.y)<8))rows.Add(bounds.center.y);
                if(button.enabledInHierarchy)
                {
                    var hit=button.panel.Pick(bounds.center);
                    Require(hit==button || hit!=null && button.Contains(hit),name+" is physically reachable at "+size);
                }
            }
            foreach(var command in new[]{DeskControl.Ignition,DeskControl.Park,DeskControl.Reverse,DeskControl.Drive,DeskControl.Brake,DeskControl.Throttle})
                ButtonFits(DeskButton(command),"Desk "+command);
            foreach(var name in new[]{"Preview 0","Preview 1","Preview 2","Monitor more","Monitor fullscreen"})ButtonFits(root.Q<Button>(name),name);
            Require(rows.Count<=(size.x<1050?2:1),"Presenter controls fit their allotted row count at "+size);
            if(size.x==1440)Require(bar.worldBound.height<=76,"The 1440-pixel bar stays compact: "+bar.worldBound.height);
            if(size.y>1400)Require(DeskButton(DeskControl.Ignition).worldBound.height>=44,
                "The high-density view enlarges the mouse controls");
        }
        void CheckFittedGlass(View mode,Vector2Int size)
        {
            var root=document.rootVisualElement;
            Rect viewport=root.worldBound,bar=root.Q("Desktop preview controls").worldBound;
            Require(Mathf.Abs(viewport.width-size.x)<=1 && Mathf.Abs(viewport.height-size.y)<=1,
                "Native panel has the requested fitted measurements: "+size);
            Rect glass=default;
            int count=0;
            foreach(var surface in new[]{player.Instruments.Root,player.Cabin.Root})
            {
                if(!Shown(surface))continue;
                Rect bounds=surface.worldBound;
                Require(Mathf.Abs(bounds.width/bounds.height-8f/3)<.01f,mode+" preserves each OI glass ratio");
                glass=count==0?bounds:Rect.MinMaxRect(Mathf.Min(glass.xMin,bounds.xMin),Mathf.Min(glass.yMin,bounds.yMin),
                    Mathf.Max(glass.xMax,bounds.xMax),Mathf.Max(glass.yMax,bounds.yMax));
                count++;
            }
            Require(count==(mode==View.SideBySide || mode==View.Stacked?2:1),"The fitted window shows exactly the required glass surfaces");
            Require(Mathf.Abs(glass.xMin-viewport.xMin)<=2 && Mathf.Abs(glass.xMax-viewport.xMax)<=2 &&
                Mathf.Abs(glass.yMin-viewport.yMin)<=2 && Mathf.Abs(bar.yMin-glass.yMax)<=2 && Mathf.Abs(bar.yMax-viewport.yMax)<=2,
                mode+" fitted glass meets the window at the top and sides and the toolbar below: "+glass+", "+bar+" in "+viewport);
        }
        IEnumerable ExerciseDriveDesk()
        {
            var root=document.rootVisualElement;
            var savedTarget=capture;
            player.SetMonitorFocus(true);
            if(DefaultPreviewRequested())
                CheckHorizontalPair("The default Windows preview opens directly on both displays");
            foreach(var frame in SelectPreview(0))yield return frame;
            var pair=CockpitPlayer.FittedMonitorSize(View.SideBySide,1600,900);
            var driver=CockpitPlayer.FittedMonitorSize(View.Instruments,1600,900);
            var companion=CockpitPlayer.FittedMonitorSize(View.Companion,1600,900);
            var stacked=CockpitPlayer.FittedMonitorSize(View.Stacked,1600,700);
            Require(pair.x==1600 && driver.x==1600 && driver.y>pair.y && driver.y<=900 && driver==companion,
                "Both and focused 8:3 views use the available width and request their distinct client heights");
            Require(stacked.x<970 && stacked.y<=700 && 700-stacked.y<=2,"A height-constrained stacked window fits the two-row toolbar");
            foreach(var sample in new (Vector2Int size,View mode,string file,bool fitted)[]{
                (pair,View.SideBySide,"Monitor - fitted window.png",true),
                (new Vector2Int(1440,810),View.SideBySide,"Monitor - both 1440x810.png",false),
                (new Vector2Int(720,600),View.SideBySide,"Monitor - both 720x600.png",false),
                (new Vector2Int(2400,1000),View.SideBySide,"Monitor - both ultrawide.png",false),
                (new Vector2Int(2880,1620),View.SideBySide,"Monitor - both high density.png",false),
                (driver,View.Instruments,null,true),(companion,View.Companion,null,true),(stacked,View.Stacked,null,true)})
            {
                var size=sample.size;
                if(sample.mode!=View.SideBySide)
                    foreach(var frame in SelectPreview((int)sample.mode))yield return frame;
                capture=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32);capture.Create();
                document.panelSettings.targetTexture=capture;
                yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();
                if(sample.mode==View.SideBySide)CheckHorizontalPair("The resized pair fills the width at "+size);
                if(sample.fitted)CheckFittedGlass(sample.mode,size);
                CheckCompactBar(size);
                if(sample.file!=null)SaveMonitorFrame(sample.file);
                if(size.x==1440)
                {
                    foreach(var frame in SetMonitorOptions(true,"Drive"))yield return frame;
                    var options=root.Q("Monitor options");
                    foreach(var command in new[]{DeskControl.Gearbox,DeskControl.Downshift,DeskControl.Upshift})
                        Require(Shown(DeskButton(command)) && options.Contains(DeskButton(command)),"Drive controls contain "+command);
                    foreach(var frame in SetMonitorOptions(true,"Display"))yield return frame;
                    Require(Shown(DeskButton(DeskControl.Replay)) && options.Contains(DeskButton(DeskControl.Replay)), "Display controls provide opening replay");
                    Require(Shown(root.Q<Button>("Preview 3")) && Shown(root.Q<Button>("Preview 4")),"More includes both presentation framings");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    var fit=options.Q<Button>("Fit monitor window");
                    Require(Shown(fit) && fit.enabledInHierarchy,"Fit window is available in More");
                    var fitHit=fit.panel.Pick(fit.worldBound.center);
                    Require(fitHit==fit || fitHit!=null && fit.Contains(fitHit),"The mouse reaches Fit window in More");
#endif
                    foreach(var frame in SetMonitorOptions(false))yield return frame;
                    foreach(var frame in SelectPreview(1))yield return frame;
                    Require(player.Instruments.Root.worldBound.width>=root.worldBound.width*.965f,"Driver fills the focused monitor");
                    CheckCompactBar(size);SaveMonitorFrame("Monitor - driver 1440x810.png");
                    foreach(var frame in SelectPreview(2))yield return frame;
                    PressDeskKey(KeyCode.G);yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();
                    Require(player.State.Scene=="apps" && player.Cabin.Root.worldBound.width>=root.worldBound.width*.965f,
                        "Apps fills the focused monitor with the actual app drawer");
                    CheckCompactBar(size);SaveMonitorFrame("Monitor - apps 1440x810.png");
                    PressDeskKey(KeyCode.H);yield return new WaitForSecondsRealtime(.2f);
                    PressDeskKey(KeyCode.F3);yield return new WaitForEndOfFrame();yield return null;
                    CheckHorizontalPair("F3 returns to Both from focused Apps");
                    PressDeskKey(KeyCode.F1);yield return new WaitForEndOfFrame();yield return null;
                    Require(Shown(player.Instruments.Root) && !Shown(player.Cabin.Root),"F1 focuses the driver");
                    PressDeskKey(KeyCode.F6);yield return new WaitForEndOfFrame();yield return null;
                    CheckHorizontalPair("F6 returns to the same Both view from focused Driver");
                }
                var previous=capture;
                capture=savedTarget;document.panelSettings.targetTexture=savedTarget;
                yield return null;
                previous.Release();Destroy(previous);
            }
            Debug.Log("APEX FITTED GLASS GEOMETRY VERIFIED · panel targets "+pair+", "+driver+", "+stacked);
            foreach(var frame in SelectPreview(0))yield return frame;
            yield return new WaitForSecondsRealtime(.18f);
            var state=player.State;
            player.SetMonitorFocus(true);
            PressDeskKey(KeyCode.N);
            yield return new WaitForSecondsRealtime(.18f);
            Require(state.Scene=="nav","N opens the real companion map");
            foreach(var frame in Use("Search places"))yield return frame;
            var field=player.Cabin.Root.Q<TextField>("Destination text input");
            Require(field!=null,"The map has its native text entry");
            field.Focus();yield return null;
            var focused=field.panel.focusController.focusedElement as VisualElement;
            Require(focused!=null && (focused==field || field.Contains(focused)),"The destination field owns keyboard focus");
            PressDeskKey(KeyCode.I,focused,'i');PressDeskKey(KeyCode.H,focused,'h');PressDeskKey(KeyCode.D,focused,'d');
            Require(state.Scene=="nav" && !state.Flag("engine") && !state.Starting && !state.LiveDrive,
                "Typing H, I and D in destination search neither navigates nor starts the engine");
            focused.Blur();field.Blur();
            PressDeskKey(KeyCode.G);yield return new WaitForSecondsRealtime(.15f);
            Require(state.Scene=="apps","The apps shortcut works after editing");
            PressDeskKey(KeyCode.A);yield return new WaitForSecondsRealtime(.15f);
            Require(state.Scene=="media","A opens Audio");
            PressDeskKey(KeyCode.Escape);yield return new WaitForSecondsRealtime(.15f);
            Require(state.Scene=="apps","Escape returns to the previous companion view");
            PressDeskKey(KeyCode.H);yield return new WaitForSecondsRealtime(.15f);
            Require(state.Scene=="home" && !DeskButton(DeskControl.Drive).enabledSelf,"Home restores the parked controls");
            // Activate the real desk button at its scaled panel coordinates.
            var starter=DeskButton(DeskControl.Ignition);
            var point=starter.worldBound.center;var hit=starter.panel.Pick(point);
            Require(hit==starter || starter.Contains(hit),"The desk starter is under the pointer");
            Pointer(hit,point,true);Pointer(hit,point,false);
            yield return new WaitForSecondsRealtime(.85f);
            Require(state.Flag("engine") && state.VerifiedPark,"The desktop starter performs the ignition sequence");
            PressDeskKey(KeyCode.D);yield return null;
            PressDeskKey(KeyCode.M);yield return null;
            Require(state.LiveDrive && state.Get("transmission")=="Manual","D and M engage live Drive and manual shifting");
            foreach(var frame in SetMonitorOptions(true,"Drive"))yield return frame;
            ClickMonitor(DeskButton(DeskControl.Upshift),"select the next gear in More");yield return null;
            Require(state.Get("gear")=="2","The presenter can upshift through More");
            foreach(var frame in SetMonitorOptions(false))yield return frame;
            PressDeskKey(KeyCode.Q);yield return null;
            Require(state.Get("gear")=="1","Q selects first gear for launch");
            DeskKey(KeyCode.W,true);
            yield return new WaitForSecondsRealtime(.7f);
            Require(state.ThrottleHeld && state.ExactSpeedKph>4,"The focused desktop keyboard accelerates the simulated car");
            string speedText=root.Q<Label>("Monitor speed").text;
            var digits=System.Text.RegularExpressions.Regex.Match(speedText,@"\d+");
            Require(digits.Success && int.TryParse(digits.Value,out int displaySpeed) && displaySpeed>0 &&
                System.Math.Abs(displaySpeed-state.ExactSpeedKph)<15 &&
                root.Q<Label>("Monitor state").text.IndexOf("Live",System.StringComparison.OrdinalIgnoreCase)>=0,
                "The compact readouts follow live speed and driving state: "+speedText+" / "+root.Q<Label>("Monitor state").text);
            PressDeskKey(KeyCode.P);yield return null;
            Require(!state.VerifiedPark,"P cannot select Park while the car is moving");
            player.SetMonitorFocus(false);
            Require(!state.ThrottleHeld && !state.BrakeHeld,"Losing the Windows focus releases every pedal");
            player.SetMonitorFocus(true);DeskKey(KeyCode.W,false);
            var brake=DeskButton(DeskControl.Brake);
            point=brake.worldBound.center;hit=brake.panel.Pick(point);
            Require(hit==brake || brake.Contains(hit),"The dedicated brake is under the pointer");
            Pointer(hit,point,true);yield return new WaitForSecondsRealtime(2.3f);
            Require(state.BrakeHeld && state.CanPark,"The held mouse brake stops the car");
            Pointer(brake,point,false);PressDeskKey(KeyCode.P);yield return null;
            Require(state.VerifiedPark && !state.LiveDrive && !state.BrakeHeld,"Mouse release and P complete the stop");
            PressDeskKey(KeyCode.R);yield return new WaitForSecondsRealtime(.1f);
            Require(state.ParkingActive && state.Get("gear")=="R","R opens the live reverse camera");
            PressDeskKey(KeyCode.P);yield return new WaitForSecondsRealtime(.1f);
            PressDeskKey(KeyCode.I);yield return new WaitForSecondsRealtime(.1f);
            Require(player.DeskShutdownPending && state.Scene=="home" && state.Flag("engine"),"I requests shutdown below the HMI in Park");
            DeskKey(KeyCode.Alpha1,true,modifiers:EventModifiers.Shift);DeskKey(KeyCode.Alpha1,false);
            Require(player.DeskShutdownPending && state.VerifiedPark && !state.LiveDrive,"A staged-drive shortcut cannot bypass a pending shutdown decision");
            PressDeskKey(KeyCode.D);PressDeskKey(KeyCode.H);yield return null;
            Require(player.DeskShutdownPending && state.Scene=="home" && state.VerifiedPark && state.Flag("engine"),"The external shutdown prompt owns driving keys while preserving the customer screen");
            PressDeskKey(KeyCode.Y);yield return new WaitForSecondsRealtime(.18f);
            Require(state.Scene=="home" && state.VerifiedPark && !state.Flag("engine"),"Y confirms the deliberate shutdown");
            state.Set("brake","true");state.Set("abs","true");state.Refresh();
            PressDeskKey(KeyCode.G);yield return new WaitForSecondsRealtime(.15f);
            foreach(var frame in Use("Warnings"))yield return frame;
            foreach(var frame in Use("Inspect warning abs"))yield return frame;
            Require(player.Cabin.Root.Q("Secondary warning advice")!=null,"The parked ABS inspector opens under the brake warning");
            PressDeskKey(KeyCode.Escape);yield return new WaitForSecondsRealtime(.15f);
            Require(state.Scene=="alerts" && player.Cabin.Root.Q("Secondary warning advice")==null &&
                player.Cabin.Root.Q<Label>("Primary warning")?.text=="Brake system warning",
                "Physical Escape closes the secondary inspector and preserves the urgent brake instruction");
            state.Present(CockpitState.PresentationStep.Reset);
            player.Cabin.Refresh();player.Instruments.Refresh();
        }
    }
}
