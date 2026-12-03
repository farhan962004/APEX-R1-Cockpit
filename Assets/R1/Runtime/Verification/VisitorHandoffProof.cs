using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        internal void UseStorageForBoothProof(string isolatedPrefix)
        {
            if(!monitorProof || ownerPreferencePrefix!=null && isolatedPrefix!=null ||
                isolatedPrefix!=null && !isolatedPrefix.StartsWith("R1.BoothProof.",StringComparison.Ordinal))
                throw new InvalidOperationException("The visitor proof requires an isolated preference store.");
            ownerPreferencePrefix=isolatedPrefix;
            if(isolatedPrefix!=null)InitializeOwnerMemory();
        }
    }

    public sealed partial class CockpitPlayProof
    {
        IEnumerable ExerciseVisitorHandoff()
        {
            var state=player.State;
            var root=document.rootVisualElement;
            string store="R1.BoothProof."+Guid.NewGuid().ToString("N")+".";
            const string savedDrive="{\"version\":1,\"stoppedUtc\":1795000000,\"distance\":840,\"sampled\":840,\"staged\":0,\"odometer\":12510,\"moving\":45,\"stopped\":3,\"missing\":0,\"peak\":65,\"destination\":\"Ridge Overlook\"}";
            PlayerPrefs.SetString(store+"lastDrive.v1",savedDrive);
            PlayerPrefs.SetString(store+"volume","37%");
            PlayerPrefs.SetString(store+"roadSaved","Ridge Overlook");
            PlayerPrefs.SetString(store+"phoneStars","ridge");
            PlayerPrefs.SetInt(store+"pairedPhone",1);
            player.UseStorageForBoothProof(store);
            IEnumerable NextButton()
            {
                foreach(var frame in SetMonitorOptions(true,"Drive"))yield return frame;
                var next=root.Q<Button>("Next visitor");
                next.GetFirstAncestorOfType<ScrollView>().ScrollTo(next);
                yield return new WaitForEndOfFrame();
                ClickMonitor(next,"request or confirm the next visitor");
                yield return new WaitForEndOfFrame();yield return null;
            }
            try
            {
                Require(state.PreviousTrip.HasValue && state.Flag("paired") && state.Get("roadSaved")=="Ridge Overlook","The isolated proof loads a real saved owner profile");
                state.Set("volume","37%");
                player.Dispatch("Sim/Start");state.Advance(1);
                Require(player.SetPresenterInput("Drive · 60 km/h") && state.Flag("guide"),"The previous visitor left a live road task");
                state.Set("motion","Reduced");state.Set("bright","100%");
                foreach(var frame in NextButton())yield return frame;
                Require(root.Q<Button>("Next visitor").text=="Start next visit","The first click asks for confirmation");
                PressDeskKey(KeyCode.Escape);yield return new WaitForEndOfFrame();
                Require(!state.TransientVisitor && state.Flag("guide") && state.Flag("engine") && state.Get("speed")=="60" &&
                    root.Q<Button>("Next visitor").text=="Next visitor…","Escape cancels without losing the current drive");
                foreach(var frame in NextButton())yield return frame;
                foreach(var frame in NextButton())yield return frame;
                Require(state.TransientVisitor && state.Scene=="startup" && state.WelcomeState==WelcomeTransport.Ready && state.WelcomePosition==0 &&
                    state.VerifiedPark && !state.Flag("engine") && !state.Flag("guide") && !state.Flag("pause") && !state.HasStopWarning &&
                    !state.ThrottleHeld && !state.BrakeHeld && !state.SpeedTarget.HasValue && !state.Flag("paired") && !state.Flag("playing") &&
                    !state.PreviousTrip.HasValue && state.Get("motion")=="Reduced" && state.Get("bright")=="100%" && !Shown(root.Q("Monitor options")),
                    "The confirmed handoff clears the live visit, closes fixtures and holds a clean opening with the station's accessible settings");
                CheckHorizontalPair("The next visitor sees both native screens");
                SaveMonitorFrame("Booth - next visitor.png");
                PressDeskKey(KeyCode.Return);yield return new WaitForEndOfFrame();
                foreach(string action in new[]{"Settings","Wireless devices","Pair new device","R1 demo phone","Codes match"})
                    foreach(var frame in Use(action))yield return frame;
                Require(state.Flag("paired"),"The temporary visitor can connect the handset through its native pairing pages");
                foreach(string action in new[]{"Navigation","Search places","Place Ridge Overlook","Save road destination","Home","Dock · Mute media"})
                    foreach(var frame in Use(action))yield return frame;
                Require(state.Get("roadSaved").Contains("Ridge Overlook"),"The selected native search result can be saved to the visitor directory");
                foreach(string action in new[]{"Settings","Wireless devices","Manage phone","Forget phone","Forget","Home"})
                    foreach(var frame in Use(action))yield return frame;
                Require(!state.Flag("paired"),"The visitor can remove their handset without removing the saved owner's handset");
                player.Dispatch("Sim/Start");state.Advance(1);
                Require(player.SetPresenterInput("Drive · 60 km/h"),"The temporary visitor can drive");
                state.Advance(3);state.Present(CockpitState.PresentationStep.Reset);
                // Complete a second, short drive using genuine measured distance and an engine shutdown.
                player.Dispatch("Sim/Start");state.Advance(1);player.Dispatch("Sim/Drive");
                state.SetPedals(true,false);state.StepDrive(2);state.Advance(2);
                state.SetPedals(false,true);for(int i=0;i<65 && !state.CanPark;i++){state.StepDrive(.2);state.Advance(.2);}
                state.SetPedals(false,false);player.Dispatch("Sim/Park");
                Require(state.StopFromPresenter() && state.PreviousTrip.HasValue && state.PreviousTrip.Value.Distance>0,"A temporary drive closes through the normal owner-history callback");
                Require(PlayerPrefs.GetString(store+"lastDrive.v1")==savedDrive && PlayerPrefs.GetInt(store+"pairedPhone")==1 &&
                    PlayerPrefs.GetString(store+"roadSaved")=="Ridge Overlook" && PlayerPrefs.GetString(store+"phoneStars")=="ridge" &&
                    PlayerPrefs.GetString(store+"volume")=="37%","New-visitor pairing, preferences, directory, full demo reset and completed drives leave the saved owner data intact");
                Debug.Log("APEX BOOTH VISITOR HANDOFF AND OWNER STORAGE ISOLATION VERIFIED");
            }
            finally
            {
                player.UseStorageForBoothProof(null);
                foreach(string key in new[]{"lastDrive.v1","pairedPhone","volume","roadSaved","phoneStars"})
                    PlayerPrefs.DeleteKey(store+key);
                PlayerPrefs.Save();
            }
        }
    }
}
