using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        // Only the remote handset and motion of the simulated car are supplied by the presenter.
        // Every task on the centre screen uses the same controls available in the ordinary player.
        IEnumerator PhoneNavigationJourney()
        {
            var model=player.State;
            model.Reset();model.Ready();model.Set("motion","Reduced");
            player.Cabin.ResetPresentationView();player.Cabin.Refresh();player.Instruments.Refresh();
            bool Offers(string action)=>player.Cabin.Root.Q<Button>(action)?.enabledInHierarchy==true;
            void Move(double seconds,bool throttle=false)
            {
                model.SetPedals(throttle,false);
                for(int i=0;i<seconds*50;i++){model.StepDrive(.02);model.Advance(.02);}
                model.SetPedals(false,false);
                player.Cabin.Refresh();player.Instruments.Refresh();
            }
            PathThrough("Open phone","Manage devices","Pair new device","R1 demo phone");
            string firstCode=model.PairingCode;
            Check(player.Cabin.Root.Q<Label>("Cockpit pairing code")?.text==firstCode && player.Cabin.Root.Q("Handset pairing code")==null,
                "The cockpit exposes only its code for comparison with the external handset");
            Tap("Different code");
            Check(model.Scene=="pairFail" && !model.Flag("paired"),"A rejected pairing leaves the phone disconnected");
            PathThrough("Try again","R1 demo phone");
            Check(model.PairingCode!=firstCode && player.Cabin.Root.Q<Label>("Cockpit pairing code")?.text==model.PairingCode,
                "A new request offers a fresh pairing code for comparison");
            PathThrough("Codes match","Phone contacts","Favourite contact ridge","Favourite contact paddock");
            Check(model.Scene=="phone" && model.FavouriteContact(CabinContact.Book[2]) && !model.FavouriteContact(CabinContact.Book[1]),
                "Pairing returns to Phone and each saved favourite identifies its original contact");
            foreach(var frame in ServiceFrame("Phone 01 - contact directory"))yield return frame;
            PathThrough("Phone favourites","Dock · Play or pause","Call contact ridge");
            Check(model.CallPhase==CabinCallPhase.Dialling && model.Get("call")=="Ridge operations" &&
                !model.Flag("playing") && model.Flag("wasPlaying"),"Dialling has its own phase and interrupts the selected recording");
            model.Advance(5);player.Cabin.Refresh();
            Check(model.CallPhase==CabinCallPhase.Connected && model.CallDuration.TotalSeconds>=2,"Outgoing call connects after simulated dialling");
            PathThrough("Mute call microphone");Check(model.CallMicMuted,"The microphone toggles only within a connected call");
            foreach(var frame in ServiceFrame("Phone 02 - connected and muted"))yield return frame;
            Tap("End call");
            Check(model.PhoneSection=="Recents" && model.RecentCalls().Count==1 &&
                model.RecentCalls()[0].Outcome=="Outgoing" && model.Flag("playing"),"Hanging up records the answered call and resumes the original media");

            PathThrough("Home","Engine control");
            while(model.Starting)yield return null;
            PathThrough("Navigation","Search places","Road places Recents");
            Check(Offers("Show all road places"),"Destination history starts empty");
            PathThrough("Home","Home page Journey","Home journey details");
            Check(Offers("Place Ridge Overlook") && Offers("Place Circuit Approach"),
                "Home starts a fresh destination search even after the driver left an empty Recents filter");
            var entry=player.Cabin.Root.Q<TextField>("Destination text input");entry.value="East bank";
            Check(Offers("Place Circuit Approach") && !Offers("Place Ridge Overlook"),"A physical query accepts area names");
            Tap("Place Circuit Approach");
            Check(model.Destination==GroundsStop.Places[2] && !model.Flag("guide") &&
                player.Cabin.Root.Q<Label>("Preview first step")?.text.Contains("Ridge Road")==true,
                "Selecting a place previews its actual first turn without sending it to the cluster");
            PathThrough("Save road destination","Route back to results");
            player.Cabin.Root.Q<TextField>("Destination text input").value="";
            Tap("Road places Saved");
            Check(Offers("Place Circuit Approach") && !Offers("Place Ridge Overlook"),"Saved places reflect this driver's explicit choice");
            PathThrough("Place Circuit Approach","Route details");
            foreach(var frame in ServiceFrame("Navigation 01 - selected itinerary"))yield return frame;
            PathThrough("Close route details","Start route");
            Check(model.Flag("guide") && model.Get("driverView")=="Navigate","Starting guidance hands off the next manoeuvre to the cluster");
            PathThrough("Route details");
            Check(player.Cabin.Root.Q<Label>("Itinerary distance 0")!=null && model.Flag("guide"),
                "The parked driver can review the active itinerary directly on Map");
            Tap("Close route details");
            Check(model.Operate("Drive"),"Presenter can move the vehicle along this chosen route");
            Move(3,true);
            Check(model.RouteMetres>0 && player.Cabin.Root.Q<Label>("Roadbook instruction")?.text==model.Get("nextTurn") &&
                player.Instruments.Root.Q<Label>("Driver context value")?.text==model.Get("nextTurn") &&
                player.Cabin.Root.Q<Label>("Roadbook step")?.text=="Step 1 of 2","Both screens agree on the next turn as route progress advances");
            Check(!Offers("Route details"),"The driving Map keeps its immediate manoeuvre without an itinerary browser");
            Check(model.SimulateIncomingCall() && !model.CanSimulateIncomingCall,"The handset rings once while the map is on screen");
            player.Cabin.Refresh();
            Check(Offers("Dock · Answer call") && model.Flag("guide") && model.Scene!="call","Incoming call leaves the live route visible");
            foreach(var frame in ServiceFrame("Navigation 02 - incoming call during guidance"))yield return frame;
            PathThrough("Dock · Answer call","Open phone");
            Check(model.CallPhase==CabinCallPhase.Connected && model.Get("call")=="Paddock office","Driver can answer the simulated incoming call");
            model.Advance(3);
            PathThrough("End call");
            Check(model.Flag("guide") && (model.Scene is "navActive" or "follow") && player.Cabin.Root.Q<Label>("Roadbook instruction")?.text==model.Get("nextTurn"),
                "Finishing the full incoming call returns to the live guidance that was interrupted");
            Tap("Open phone");
            Check(!Offers("Phone contacts") && !Offers("Phone recents") && Offers("Call contact ridge"),"Moving offers saved quick calls and locks browsing");
            model.Press("Call contact paddock");
            Check(!model.Flag("callActive"),"The state model rejects a non-favourite outgoing call while moving");
            PathThrough("Navigation","End route","Keep route");
            Check(model.Flag("guide") && model.Destination==GroundsStop.Places[2],"Keeping guidance preserves its destination and progress");
            model.Operate("GPS unavailable");player.Cabin.Refresh();player.Instruments.Refresh();
            Check(player.Cabin.Root.Q<Label>("Roadbook instruction")?.text=="Guidance paused" &&
                model.Get("dRoute")=="—","No distance or turn estimate is claimed after the GPS fix is lost");
            model.Operate("Restore GPS");player.Cabin.Refresh();
            Check(model.Flag("guide") && model.Operate("Approach"),"GPS recovery resumes the same route");
            for(int i=0;i<3000 && !model.Flag("arrived");i++){model.StepDrive(.02);model.Advance(.02);}
            player.Cabin.Refresh();
            Check(model.Flag("arrived") && model.CanPark && model.Operate("Park"),"Arrival enables Park once the simulated car is stationary");
            PathThrough("Navigation","New destination","Road places Recents");
            Check(Offers("Place Circuit Approach") && !Offers("Place Ridge Overlook"),"Only routes actually started appear in Recents");
            foreach(var frame in ServiceFrame("Navigation 03 - recent destinations"))yield return frame;
            PathThrough("Road places All places","Place APEX Test Circuit","Start route","End route","End route");
            Check(!model.Flag("guide") && model.Get("driverView")=="Drive","Confirmed cancellation clears guidance and restores the previous driver layout");
            PathThrough("Open phone","Phone recents");
            Check(model.RecentCalls()[0].Outcome=="Incoming" && model.RecentCalls()[1].Outcome=="Outgoing",
                "Answered incoming and outgoing calls retain contact, direction and timestamp");
            model.SimulateIncomingCall();player.Cabin.Refresh();Tap("Dock · End call");
            Check(model.RecentCalls()[0].Outcome=="Declined","Explicitly declining has its own call-history outcome");
            model.SimulateIncomingCall();model.Advance(25);player.Cabin.Refresh();
            Check(model.RecentCalls().Count==3 && model.RecentCalls()[0].Outcome=="Missed" && !model.Flag("callActive") &&
                model.Flag("playing") && player.Cabin.Root.Q<Label>("Phone row 1 detail")?.text=="Missed",
                "A missed call resumes the previous recording and immediately becomes the newest visible history row");
            foreach(var frame in ServiceFrame("Phone 03 - recent calls"))yield return frame;
            PathThrough("Open apps","Warnings");
            Check(model.SimulateIncomingCall(),"The paired handset can ring while reviewing Warnings");
            player.Cabin.Refresh();
            PathThrough("Open phone","Answer incoming call","End call");
            Check(model.Scene=="alerts" && player.Cabin.Root.Q<Label>("Primary warning")!=null,
                "The full call returns to the warning review that was interrupted");
            Debug.Log("APEX PHONE AND NAVIGATION JOURNEY VERIFIED");
        }

        void VerifyOwnerDirectories(bool save)
        {
            var model=player.State;
            var ridge=GroundsStop.Places[1];
            bool Owned()=>model.SavedDestination(ridge) && model.Get("roadRecents")==ridge.Name &&
                model.Get("phoneRecents").StartsWith("ridge,Outgoing,",System.StringComparison.Ordinal);
            Check(Owned(),"The owner retains an explicitly saved stop, a route actually started, and the actual outgoing call");
            if(save)
            {
                Check(model.FavouriteContact(CabinContact.Book[2]) && model.RecentCalls().Count==1,
                    "The paired owner has the saved Ridge contact and exactly one recorded call");
                Debug.Log("APEX OWNER DIRECTORY SAVE VERIFIED");return;
            }
            Check(!model.CanUseDirectory && model.RecentCalls().Count==0,"A saved handset stays offline until reconnect");
            PathThrough("Open apps","Phone","Manage devices","Manage phone","Connect / disconnect","Phone recents");
            Check(model.FavouriteContact(CabinContact.Book[2]) && model.RecentCalls().Count==1 &&
                player.Cabin.Root.Q<Label>("Phone row 1 detail")?.text.StartsWith("Outgoing",System.StringComparison.Ordinal)==true,
                "Matching the saved handset restores the correct favourite, history and visible call row");
            PathThrough("Open driver profile","Use guest");
            Check(!model.Flag("paired") && !model.Flag("phone") && model.Get("phoneRecents")=="" &&
                model.Get("roadRecents")=="" && !model.SavedDestination(ridge),"Guest gets its own phone and destination history");
            PathThrough("Navigation","Search places","Place Circuit Approach","Save road destination","Open driver profile","Return to Robert");
            Check(Owned() && model.CanUseDirectory && !model.SavedDestination(GroundsStop.Places[2]) &&
                model.FavouriteContact(CabinContact.Book[2]),"Guest changes leave the owner's saved destinations and phone intact");
            Debug.Log("APEX OWNER DIRECTORY RELOAD AND GUEST VERIFIED");
        }
    }
}
