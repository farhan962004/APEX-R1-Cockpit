using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayProof
    {
        IEnumerable ExerciseDashFraming(Image photo)
        {
            Rect full=photo.worldBound;
            Texture samePhoto=photo.image;
            var button=document.rootVisualElement.Q<Button>("In car framing");
            Require(button?.text=="Inspect dash","F4 opens the full photographed cabin");
            Submit(button);yield return new WaitForSecondsRealtime(.16f);yield return new WaitForEndOfFrame();
            Require(button.text=="Full cabin" && photo.image==samePhoto && photo.worldBound.width>full.width*1.45f,
                "Inspect dash increases the size of the same photograph");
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
            Submit(button);yield return new WaitForSecondsRealtime(.16f);yield return new WaitForEndOfFrame();
            Require(button.text=="Inspect dash" && Vector2.Distance(full.min,photo.worldBound.min)<1.5f &&
                Mathf.Abs(full.width-photo.worldBound.width)<1.5f,"Full cabin restores the original framing");
            CheckGlass(player.Instruments,"Driver glass");CheckGlass(player.Cabin,"Companion glass");
            Registered("Driver glass",new Vector2(457,234));Registered("Companion glass",new Vector2(864,234));
        }
        void DeskKey(KeyCode code,bool down,VisualElement target=null,char character='\0')
        {
            var input=new Event{type=down?EventType.KeyDown:EventType.KeyUp,keyCode=code,character=character};
            var recipient=target??document.rootVisualElement;
            if(down){using var ev=KeyDownEvent.GetPooled(input);ev.target=recipient;recipient.SendEvent(ev);}
            else {using var ev=KeyUpEvent.GetPooled(input);ev.target=recipient;recipient.SendEvent(ev);}
        }
        void PressDeskKey(KeyCode code,VisualElement target=null,char character='\0'){DeskKey(code,true,target,character);DeskKey(code,false,target,character);}
        Button DeskButton(DeskControl command)=>document.rootVisualElement.Q<Button>("Desk "+command);
        IEnumerable ExerciseDriveDesk()
        {
            var savedTarget=capture;
            foreach(var frame in SelectPreview(5))yield return frame;
            foreach(var size in new[]{new Vector2Int(1440,810),new Vector2Int(2400,1000),new Vector2Int(2880,1620)})
            {
                capture=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32);capture.Create();
                document.panelSettings.targetTexture=capture;
                yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();
                var driver=player.Instruments.Root.worldBound;
                var cabin=player.Cabin.Root.worldBound;
                var desk=document.rootVisualElement.Q("Windows drive desk").worldBound;
                bool wide=(float)size.x/size.y>=2.25f;
                Require(Mathf.Abs(driver.width/driver.height-8f/3)<.01f && Mathf.Abs(cabin.width/cabin.height-8f/3)<.01f &&
                    (wide?driver.xMax<cabin.xMin && cabin.yMax<=desk.yMin && driver.width>size.x*.45f:
                    driver.yMax<cabin.yMin && cabin.xMax<=desk.xMin && driver.width>size.x*.6f),
                    "The monitor desk uses both native displays and a distinct operator area at "+size);
                foreach(var control in new[]{DeskControl.Ignition,DeskControl.Brake,DeskControl.Home,DeskControl.Replay})
                    Require(desk.Contains(DeskButton(control).worldBound.center) && DeskButton(control).worldBound.height>=29,
                        "Visible and mouse-sized desk control "+control+" at "+size);
                if(size.y>1400)Require(document.rootVisualElement.Q("Desktop preview controls").worldBound.height>=80 &&
                    DeskButton(DeskControl.Ignition).worldBound.height>=83,"The high-density monitor also enlarges chrome and presenter controls");
                var screenshot=ReadFrame();
                string destination=Path.GetDirectoryName(Path.GetFullPath(output));
                Directory.CreateDirectory(destination);
                string file=wide?"Drive desk - ultrawide.png":size.y>1400?"Drive desk - high density.png":"Drive desk - 16x9.png";
                File.WriteAllBytes(Path.Combine(destination,file),screenshot.EncodeToPNG());
                Destroy(screenshot);
                var previous=capture;
                capture=savedTarget;document.panelSettings.targetTexture=savedTarget;
                yield return null;
                previous.Release();Destroy(previous);
            }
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
            DeskKey(KeyCode.W,true);
            yield return new WaitForSecondsRealtime(.7f);
            Require(state.ThrottleHeld && state.ExactSpeedKph>4,"The focused desktop keyboard accelerates the simulated car");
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
            Require(state.Scene=="stop" && state.Flag("engine"),"I requests shutdown in Park");
            PressDeskKey(KeyCode.D);PressDeskKey(KeyCode.H);yield return null;
            Require(state.Scene=="stop" && state.VerifiedPark && state.Flag("engine"),"The shutdown prompt owns keyboard input");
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
