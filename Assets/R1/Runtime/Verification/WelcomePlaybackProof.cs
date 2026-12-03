using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayProof
    {
        IEnumerable VerifyWelcomeTransport()
        {
            while(player.State==null)yield return null;
            var model=player.State;
            document=player.GetComponentInChildren<UIDocument>();
            var film=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            film.Create();
            var settings=document.panelSettings;
            var previous=settings.targetTexture;
            settings.targetTexture=film;
            string dir=Path.GetDirectoryName(Path.GetFullPath(output));
            Directory.CreateDirectory(dir);
            void Frame(string name)
            {
                var previousTarget=RenderTexture.active;
                RenderTexture.active=film;
                var tex=new Texture2D(film.width,film.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,film.width,film.height),0,0);tex.Apply();
                RenderTexture.active=previousTarget;
                File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
                Destroy(tex);
            }
            yield return new WaitForSecondsRealtime(3.0f);
            yield return new WaitForEndOfFrame();
            Require(model.Scene=="startup" && model.WelcomeState==WelcomeTransport.Ready && model.WelcomePosition==0,"The launch waits for the presenter");
            player.SetMonitorFocus(true);
            Frame("Opening 01 - ready");
            Require(DeskButton(DeskControl.WelcomePlay).parent.resolvedStyle.display!=DisplayStyle.None && DeskButton(DeskControl.WelcomePlay).enabledInHierarchy &&
                DeskButton(DeskControl.Ignition).parent.resolvedStyle.display==DisplayStyle.None,"The opening desk offers transport and reserves vehicle controls for the drive");
            PressDeskKey(KeyCode.F2);yield return new WaitForEndOfFrame();yield return null;
            Require(!player.UsesMonitorDesk && player.Instruments.Root.resolvedStyle.display==DisplayStyle.None &&
                player.Cabin.Root.resolvedStyle.display!=DisplayStyle.None && model.WelcomeState==WelcomeTransport.Ready && model.WelcomePosition==0,
                "F2 enlarges the opening on the companion without advancing");
            Frame("Opening 01b - projected companion");
            PressDeskKey(KeyCode.I);PressDeskKey(KeyCode.D);PressDeskKey(KeyCode.H);
            Require(!model.Flag("engine") && !model.Starting && !model.LiveDrive && model.Scene=="startup",
                "Driving and navigation keys stay inactive across opening views");
            PressDeskKey(KeyCode.F6);yield return new WaitForEndOfFrame();yield return null;
            Require(player.UsesMonitorDesk && model.WelcomeState==WelcomeTransport.Ready && model.WelcomePosition==0,
                "F6 returns to both displays with the same held opening");
            PressDeskKey(KeyCode.Space);
            yield return new WaitForSecondsRealtime(.45f);
            PressDeskKey(KeyCode.Space);
            float held=model.WelcomePosition;
            Require(model.WelcomeState==WelcomeTransport.Paused && held>0,"Space pauses a running opening");
            yield return new WaitForSecondsRealtime(.25f);
            Require(model.WelcomePosition==held,"A paused opening keeps its exact frame");
            var track=player.Cabin.Root.Q("Opening timeline");
            var seek=track.LocalToWorld(new Vector2(track.layout.width*.83f,track.layout.height*.5f));
            var picked=track.panel.Pick(seek);
            Require(picked==track || track.Contains(picked),"Timeline is physically pickable");
            Pointer(picked,seek,true);Pointer(picked,seek,false);
            Require(model.WelcomePosition>5 && model.WelcomeState==WelcomeTransport.Paused,"Dragging the visible rail scrubs while paused");
            yield return new WaitForEndOfFrame();
            Frame("Opening 02 - paused welcome");
            PressDeskKey(KeyCode.LeftArrow);yield return null;
            Require(model.WelcomePosition<4.9f,"A left arrow rewinds the film");
            PressDeskKey(KeyCode.Home);yield return null;
            Require(model.WelcomePosition<.5f && model.WelcomeState==WelcomeTransport.Playing,"Restart rewinds to the signature");
            yield return new WaitForSecondsRealtime(1.35f);
            yield return new WaitForEndOfFrame();Frame("Opening 03 - signature");
            yield return new WaitForSecondsRealtime(5.6f);
            Require(model.Scene=="startup" && model.WelcomeState==WelcomeTransport.Finished,"The last frame waits for Enter");
            yield return new WaitForEndOfFrame();Frame("Opening 04 - driver welcome");
            PressDeskKey(KeyCode.Return);yield return null;
            Require(model.Scene=="home" && model.VerifiedPark && !model.Flag("engine"),"Entering the HMI preserves parked ignition");
            player.Dispatch("Dock · Open climate");yield return null;
            string before=model.Get("cabin");
            player.ReplayMonitorWelcome();yield return null;
            Submit(Find("Skip"));yield return null;
            Require(model.Scene=="climate" && model.Get("cabin")==before,"Replaying in Park returns to the same active app");
            player.Dispatch("Home");
            settings.targetTexture=previous;film.Release();Destroy(film);
            Debug.Log("APEX MONITOR OPENING VERIFIED · held launch, transport, physical timeline, replay, greeting and parked return");
        }
    }
}
