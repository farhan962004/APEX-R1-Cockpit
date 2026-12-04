using System.Collections.Generic;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        readonly List<string> returnPages=new List<string>();
        internal static bool OpensClimate(string action) => action is "Climate" or "Open climate" or "Dock · Open climate";
        static bool ParkedSetup(string page) => page is "devices" or "discover" or "noDevices" or "pairCode" or "pairFail" or "managePhone" or "forget" or "profile" or "valet" or "valetEnd" or "screen" or "audio" or "tripReport";
        static bool Dialog(string page) => page is "endRoute" or "stop" or "finish" or "newSession" or "reset" or "forget" or "valetEnd";
        static bool Notice(string page) => page is "parkOnly" or "routeBlocked" or "demistInfo" or "trackGate" or "warningRules" or "arrivalGate" or "selectorGate" or "speedGate" or "valetBlock";

        // A shared settings task keeps the section the occupant entered from, even two screens into pairing.
        internal string RailSection(string page)
        {
            static bool SharedDevicePage(string id) => id is "devices" or "discover" or "noDevices" or "pairCode" or "pairFail" or "managePhone" or "forget";
            bool contextual=SharedDevicePage(page) || page=="audio" || Notice(page);
            if (contextual)
            {
                for (int i=returnPages.Count-1;i>=0;i--)
                {
                    string origin=returnPages[i];
                    if (SharedDevicePage(origin) || Dialog(origin) || Notice(origin) || origin=="audio") continue;
                    if (Notice(page) || origin=="settings" || origin=="phone" || origin=="call" || IsMusicPage(origin))
                        page=origin;
                    break;
                }
            }
            if (IsMusicPage(page)) return "Audio";
            return page switch {
                "home" or "stop" => "Home",
                "nav" or "navActive" or "follow" or "gps" or "arrived" or "endRoute" => "Map",
                "phone" or "call" => "Phone",
                "settings" or "screen" or "audio" or "devices" or "discover" or "noDevices" or "pairCode" or "pairFail" or
                "managePhone" or "forget" or "profile" or "valet" or "valetEnd" or "valetBlock" or "system" => "Settings",
                "reverse" or "startup" or "startupFailed" => "",
                _ => "Apps"
            };
        }

        void RememberReverseTask(string page)
        {
            // Only resume driver-facing tasks. Pairing, confirmations and operator menus expire.
            if (IsMusicPage(page) && page.StartsWith("music", System.StringComparison.Ordinal)) page = "media";
            taskBeforeReverse = page switch {
                "nav" or "navActive" or "follow" or "arrived" or "gps" or
                "track" or "trackArmed" or "trackLive" or "results" or
                "climate" or "cabinLighting" or "weather" or "media" or "collection" or "radio" or "phone" or "call" or
                "apps" or "settings" or "vehicle" or "alerts" => page,
                _ => "home"
            };
        }

        void ReturnFromReverse()
        {
            Scene = CurrentVersionOf(taskBeforeReverse ?? "home");
            taskBeforeReverse = null;
        }

        string CurrentVersionOf(string previous)
        {
            if(previous=="lamps" && !VerifiedPark)return "alerts";
            if(previous is "nav" or "navActive" or "follow" or "arrived" or "gps")
                return Flag("gpsLost")?"gps":Flag("guide")?(Flag("mapFollow")?"follow":"navActive"):Flag("arrived")?"arrived":"nav";
            if(previous is "track" or "trackArmed" or "trackLive" or "results")
                return Get("session")=="Timing"?"trackLive":Get("session")=="Armed"?"trackArmed":Get("session")=="Finished"?"results":"track";
            if (Flag("callActive") && (previous == "phone" || IsMusicPage(previous))) return "call";
            if (ParkedMusicPage(previous) && !CanExploreMusic) return "media";
            if(previous=="call" && !Flag("callActive"))return "phone";
            if(previous=="reverse" && Get("gear")!="R")return "home";
            if(ParkedSetup(previous) && !VerifiedPark)return "settings";
            if(Flag("valet") && (previous is "devices" or "discover" or "managePhone" or "phone"))return "settings";
            if(previous is "discover" or "pairCode" or "pairFail" or "noDevices")return "devices";
            if(previous=="managePhone" && !Flag("paired"))return "devices";
            return previous;
        }

        public void Press(string name)
        {
            if(name=="Dock · End call")
            {
                if(!Flag("callActive"))return;
                if(Scene!="call"){ApplySignal("call","End call");return;}
                name="End call";
            }
            if(name=="Cockpit back"){ReturnToPreviousPage();return;}
            if(name=="Warning lamp guide" && !VerifiedPark)return;
            if(ParkedSetup(Scene) && !VerifiedPark && name is not ("Home" or "Settings" or "Navigation" or "Open apps" or "Demo") &&
                !name.StartsWith("Dock ·",System.StringComparison.Ordinal))
            {
                Scene="parkOnly";return;
            }
            if(Scene=="reverse" && Get("gear")=="R" &&
                !name.StartsWith("Park ",System.StringComparison.Ordinal) &&
                name!="Select Park" && name!="Camera signal" && name!="Dock · Hazard flashers" &&
                !(!Flag("callActive") && (name=="Dock · Play or pause" || name=="Dock · ›")) &&
                name!="Dock · Toggle front max defrost" && name!="Dock · −" && name!="Dock · +")return;
            string from=Scene;
            bool switchingProfile=from=="profile" && (name=="Use guest" || name=="Return to Robert") && VerifiedPark && !Flag("valet");
            bool wasGuest=Flag("guest");
            if(switchingProfile && !wasGuest && name=="Use guest") SaveOwnerDisplayAndSound();
            ApplyInteraction(name);
            if(ParkedSetup(Scene) && !VerifiedPark)Scene="parkOnly";
            if(switchingProfile) FinishProfileSwitch(wasGuest);
            if(from==Scene)return;
            if((from=="pairCode" || from=="managePhone") && (Scene=="phone" || Scene=="media") &&
                (name=="Codes match" || name=="Connect / disconnect")){
                int origin=returnPages.LastIndexOf(Scene);
                if(origin>=0)returnPages.RemoveRange(origin,returnPages.Count-origin);
                return;
            }
            if(Scene=="home" || Scene=="startup"){returnPages.Clear();return;}
            if(from=="reverse" && Get("gear")!="R")return;
            if(returnPages.Count>0 && returnPages[returnPages.Count-1]==Scene) {
                returnPages.RemoveAt(returnPages.Count-1);
                if (Scene != "climate" || !OpensClimate(name)) return;
            }
            if(Dialog(from) || Notice(from) || from=="startup")return;
            int repeated=returnPages.LastIndexOf(from);
            if(repeated>=0)returnPages.RemoveRange(repeated,returnPages.Count-repeated);
            if(returnPages.Count>=32)returnPages.RemoveAt(0);
            returnPages.Add(from);
        }

        void ReturnToPreviousPage()
        {
            if(Scene=="home" || Scene=="startup" || Scene=="reverse" && Get("gear")=="R")return;
            string cancel=Scene switch {
                "endRoute"=>"Keep route", "stop"=>"Keep engine running", "finish"=>"Keep timing",
                "newSession"=>"Keep results", "reset"=>"Keep simulation", "forget"=>"Keep phone",
                "valetEnd"=>"Keep valet on", "pairCode"=>"Cancel", _=>null
            };
            if(cancel!=null){
                ApplyInteraction(cancel);
                if(returnPages.Count>0 && CurrentVersionOf(returnPages[returnPages.Count-1])==Scene)
                    returnPages.RemoveAt(returnPages.Count-1);
                return;
            }
            while(returnPages.Count>0){
                int last=returnPages.Count-1;
                string page=CurrentVersionOf(returnPages[last]);returnPages.RemoveAt(last);
                if(page==Scene || Dialog(page) || Notice(page))continue;
                Scene=page;Refresh();return;
            }
            Scene="home";Refresh();
        }
    }
}
