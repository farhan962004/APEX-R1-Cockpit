using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        static readonly string[] ExtraBoothStates = {
            "driver-powertrain","driver-route","driver-manual","driver-reverse","driver-core-lost","driver-brake-feed","driver-indicators","driver-track",
            "homeBrakeWarning","climateWarning","mapWarning","audioWarning","homePaddock","alertsClear",
            "reverseFront","reverseSide","roadTyping","roadNoMatches","mediaCall","musicSearchKeys","roadItineraryActive","trackStoppedBrake"
        };
        static bool DriverAudit(string id) => id is "boot" or "driver" || id.StartsWith("driver-",StringComparison.Ordinal);

        void AuditArrival()
        {
            var car=player.State;
            Check(car.Operate("Drive") && car.Operate("Approach"),"Approach a real selected destination");
            for(int i=0;i<1800 && !(car.Flag("arrived") && car.CanPark);i++){car.StepDrive(.04);car.Advance(.04);}
            Check(car.Flag("arrived") && car.CanPark && car.TripMetres>0,"The recorded arrival must have travelled the route");
            car.Operate("Park");
        }

        void ExtraFixture(string id)
        {
            var car=player.State;
            void Paint(){car.Refresh();player.Cabin.RequestLayout();player.Cabin.Refresh();player.Instruments.Refresh();player.Cabin.Animate(0);player.Instruments.Animate(0);}
            void Search(){PathThrough("Navigation","Search places");}
            if(id is "driver-powertrain" or "driver-route" or "driver-manual" or "driver-reverse" or "driver-indicators" or "driver-track" or "reverseFront" or "reverseSide" or "roadItineraryActive" or "trackStoppedBrake"){
                car.Operate("Start");car.Advance(.61);car.Advance(1.2);
            }
            switch(id)
            {
                case "driver-powertrain": car.AuditPage("view");car.Press("Powertrain");break;
                case "driver-route": case "roadItineraryActive": car.AuditPage("nav");car.Press("Start route");break;
                case "driver-manual":
                    car.Operate("Drive");car.Operate("Gearbox");car.Operate("Faster");
                    for(int i=0;i<40;i++){car.StepDrive(.04);car.Advance(.04);} break;
                case "driver-reverse": case "reverseFront": case "reverseSide":car.Operate("Reverse");break;
                case "driver-core-lost":car.ApplyPresenterInput("Core data lost");break;
                case "driver-brake-feed":car.ApplyPresenterInput("Lamp brake");car.ApplyPresenterInput("Core data lost");break;
                case "driver-indicators":car.Operate("Hazards");car.Operate("High beam");break;
                case "driver-track":case "trackStoppedBrake":car.ApplyPresenterInput("Load track setup");car.AuditPage("track");
                    if(id=="trackStoppedBrake")car.ApplyPresenterInput("Lamp brake");break;
                case "homePaddock":car.ApplyPresenterInput("Position at APEX");break;
                case "alertsClear":car.AuditPage("alerts");break;
                case "homeBrakeWarning":case "climateWarning":case "mapWarning":case "audioWarning":
                    car.AuditPage(id switch {"climateWarning"=>"climate","mapWarning"=>"nav","audioWarning"=>"media",_=>"home"});
                    car.ApplyPresenterInput("Lamp brake");break;
                case "mediaCall":
                    car.Set("paired","true");car.Set("phone","true");car.AuditPage("collection");car.Press("Blue Hour");
                    car.SimulateIncomingCall();car.AuditPage("media");break;
                case "musicSearchKeys":car.AuditPage("musicSearch");break;
            }
            Paint();
            switch(id)
            {
                case "reverseFront":Tap("Parking view Front");break;
                case "reverseSide":Tap("Parking view Left");break;
                case "roadTyping":Search();Tap("Destination query");break;
                case "roadNoMatches":Search();player.Cabin.Root.Q<TextField>("Destination text input").value="unmapped road";break;
                case "musicSearchKeys":Tap("Music touch keys");break;
                case "roadItineraryActive":Tap("Route details");break;
            }
            player.Cabin.Animate(0);player.Instruments.Animate(0);
        }

        void SubmitPresenterFixture(ControlReview control, VisualElement bar, string category)
        {
            var car=player.State;
            if(!control.key.StartsWith("Presenter ",StringComparison.Ordinal) || control.key=="Presenter reset")return;
            string command=control.key.Substring("Presenter ".Length);
            string basis=category switch {"Parking"=>"reverse","Phone"=>"phoneContacts",_=>"home"};
            if(command=="Timing pulse")basis="trackArmed";
            if(command=="Restore parked data")basis="driver-core-lost";
            if(command=="Restore GPS")basis="gps";
            if(command=="Release lamps")basis="lampTest";
            Fixture(basis);
            if(command is "Slower" or "Hold" or "Faster" or "Approach" or "Set arrival" or "Drive · 60 km/h")
            {
                car.Operate("Start");car.Advance(.61);car.Advance(1.2);
                car.AuditPage("nav");car.Press("Start route");
                if(command is not ("Set arrival" or "Drive · 60 km/h"))car.Operate("Drive");
            }
            player.RefreshAuditMonitor();
            var button=bar.Q<Button>(control.key);
            if(button==null || !button.enabledInHierarchy)return;
            string before=car.AuditValues();
            SubmitOnce(button);
            player.RefreshAuditMonitor();
            string change=before!=car.AuditValues()?"model changed":"command accepted; see dedicated journey";
            control.destination=car.Scene;
            control.result=(control.enabled?"Submitted in presenter":"Gated here; submitted with prerequisites")+" ("+change+")";
        }

        IEnumerator BoothConsistency()
        {
            var car=player.State;
            var cabin=player.Cabin.Root;
            void Section(string control)
            {
                var selected=cabin.Query<Button>(className:"r1-current-section").ToList();
                Check(selected.Count==1 && selected[0].name==control,car.Scene+" expected selected rail control "+control);
            }
            Fixture("home");Section("Home");
            PathThrough("Open apps","Track","Browse circuits");Section("Open apps");
            Tap("Cockpit back");Check(car.Scene=="track" && Find("Browse circuits")!=null,"The first Back closes the circuit atlas");
            PathThrough("Navigation","Search places");Section("Navigation");
            PathThrough("Dock · Open media","APEX Sessions");Section("Dock · Open media");
            Fixture("trackGate");Tap("Gate next step");Check(car.Scene=="home","Unpowered Track offers ignition");
            Fixture("arrivalGate");Tap("Gate next step");Check(car.Scene=="nav","Arrival without guidance offers Map");
            Fixture("climateWarning");
            Check(car.CompanionWarning?.Key=="brake" && car.ClusterInterruption?.Key=="brake","Climate and the cluster agree which condition needs the driver");
            Tap("Read warning details");Check(car.Scene=="alerts","The warning stripe opens the actual active warnings");

            var document=JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text);
            var pages=document.scenes.Select(scene=>scene.id).Where(id=>!WorkshopPages.Contains(id) && id is not ("driver" or "boot" or "startup" or "startupFailed"))
                .Concat(CustomerVariants).Concat(new[]{"musicPlaylists","musicSearch","musicPlaylist","musicQueue","musicMixEdit","musicLyrics","musicOptions","cabinLighting"}).Distinct();
            var rows=new List<string>{"state,control"};
            int presentations=0;
            foreach(string id in pages)
            {
                Fixture(id);
                if(car.CompanionWarning?.Key!="brake")car.ApplyPresenterInput("Lamp brake");
                player.Cabin.Refresh();player.Cabin.Animate(0);yield return null;yield return new WaitForEndOfFrame();
                var banner=cabin.Q<Button>("Read warning details");
                if(banner==null)continue;
                presentations++;
                foreach(var b in cabin.Query<Button>().ToList())
                {
                    if(b==banner || !b.enabledInHierarchy || !InViewport(b,new Rect(0,0,1920,720)) || !banner.worldBound.Contains(b.worldBound.center))continue;
                    var picked=cabin.panel.Pick(b.worldBound.center);
                    if(picked==banner || picked!=null && banner.Contains(picked))
                        rows.Add(id+",\""+(b.name??"").Replace("\"","\"\"")+"\"");
                }
            }
            File.WriteAllLines(Path.Combine(directory,"warning-coverage.csv"),rows);
            Check(rows.Count==1,"Warning covers button centres in "+(rows.Count-1)+" placements: "+string.Join(", ",rows.Skip(1).Take(4)));
            Debug.Log("APEX BOOTH CONSISTENCY VERIFIED "+presentations+" warning-band screens, no stolen control centres");
        }
    }
}
