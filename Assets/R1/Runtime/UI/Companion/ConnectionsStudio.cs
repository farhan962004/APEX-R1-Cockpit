using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DevicesPage(VisualElement p,string id)
        {
            if(F("valet")){ProfilePage(p,"valetBlock");return;}
            if(!CanConfigure){ParkedSettings(p,"Wireless devices");return;}
            if(id=="devices" || id=="managePhone"){DeviceManager(p,id=="managePhone");return;}

            bool compare=id=="pairCode", found=id=="discover", forgetting=id=="forget";
            string title=compare?"Compare codes":found?"Add a phone":forgetting?"Forget phone?":id=="pairFail"?"Pairing cancelled":"Phone not listed";
            ServiceHeading(p,title);
            var info=SurfaceCard(p,ServiceX,ServiceTop,668,ServiceHeight,true);
            ServiceIdentity(info,"bluetooth",compare||forgetting?"R1 demo phone":"Bluetooth pairing",
                compare?"Compare the code on your phone with the code shown here.":forgetting?"Removing this saved device also disconnects it from the cockpit.":
                found?"Open Bluetooth settings on your phone and make it discoverable.":
                id=="pairFail"?"The codes did not match. Start a new pairing request when both devices are ready.":
                "Open Bluetooth settings on the phone. Keep the phone discoverable, then scan again.",Aqua);

            var choice=SurfaceCard(p,903,ServiceTop,950,ServiceHeight);
            if(found)
            {
                Kicker(choice,31,26,812,"NEARBY DEVICES");
                ServiceRow(choice,79,950,"R1 demo phone","R1 demo phone","Available","phone");
                Panel(choice,31,161,888,1,Line);
                ServiceChoice(choice,30,218,418,70,"Nothing found","My phone isn't listed","help",Control.Ghost);
            }
            else if(compare)
            {
                Kicker(choice,32,27,805,"PAIRING CODE");
                Text(choice,28,70,871,112,"482 159",90,Ink,true,TextAnchor.MiddleLeft,true,5);
                ServiceChoice(choice,31,210,281,70,"Codes match","Codes match","check",Control.Primary);
                ServiceChoice(choice,326,210,307,70,"Different code","Different code","close");
                ServiceChoice(choice,647,210,211,70,"Cancel","Cancel",null,Control.Ghost);
            }
            else if(forgetting)
            {
                Text(choice,30,36,854,66,"Remove saved connection",40,Ink,true);
                ServiceNote(choice,32,126,845,78,"You can pair this phone again from Wireless devices.");
                ServiceChoice(choice,31,235,274,72,"Keep phone","Keep phone",null,Control.Primary);
                ServiceChoice(choice,320,235,302,72,"Forget","Forget phone","close");
            }
            else
            {
                Text(choice,30,38,860,73,"Try a fresh scan",42,Ink,true);
                ServiceNote(choice,32,131,830,79,"A new scan lets you review the available devices before connecting.");
                string retry=id=="pairFail"?"Try again":"Search again";
                ServiceChoice(choice,31,235,290,70,retry,"Scan again","bluetooth",Control.Primary);
                ServiceChoice(choice,338,235,346,70,"Back to devices","Wireless devices","back");
            }
        }

        void DeviceManager(VisualElement p,bool managing)
        {
            bool paired=F("paired"),connected=F("phone");
            ServiceHeading(p,managing?"R1 demo phone":"Wireless devices");
            var hero=SurfaceCard(p,ServiceX,ServiceTop,668,ServiceHeight,true);
            ServiceIdentity(hero,"bluetooth",paired?"R1 demo phone":"No saved phone",
                paired?(connected?"Connected for calls and media.":"Saved on this cockpit and ready to reconnect."):
                "Pair a phone to make calls and select Bluetooth as an audio source.",connected?Aqua:Muted);
            var choices=SurfaceCard(p,903,ServiceTop,950,ServiceHeight);
            if(!managing)
            {
                Kicker(choices,31,22,830,"BLUETOOTH");
                if(paired)ServiceRow(choices,60,950,"Manage phone","Manage phone",connected?"Connected":"Saved","phone");
                else ServiceRow(choices,60,950,"Pair new device","Pair a phone","Find devices","plus");
                Panel(choices,31,151,887,1,Line);
                Kicker(choices,31,176,830,"WI-FI");
                bool wifi=V("wifi")!="Off";
                ServiceRow(choices,216,950,"Toggle access point","Demo hotspot",wifi?"On":"Off","signal");
                Text(choices,44,297,839,37,wifi?"Network name   ·   R1 demo network":"Simulated local access point",21,Quiet);
                return;
            }
            Kicker(choices,31,23,830,"SAVED DEVICE");
            ServiceRow(choices,61,950,"Connect / disconnect",connected?"Disconnect phone":"Connect phone",connected?"Connected":"Offline","bluetooth");
            Panel(choices,31,137,887,1,Line);
            bool onCall=F("callActive");
            ServiceRow(choices,145,950,"Use for audio","Use for audio",onCall?"Available after call":connected?"Bluetooth":"Connect first","audio",connected&&!onCall);
            Panel(choices,31,223,887,1,Line);
            ServiceRow(choices,233,950,"Forget phone","Forget saved phone","Remove…","close");
        }

        void PhonePage(VisualElement p,string id)
        {
            if(F("valet")){ProfilePage(p,"valetBlock");return;}
            bool active=id=="call" && F("callActive"),connected=F("phone");
            ServiceHeading(p,active?"Call in progress":"Phone");
            var primary=SurfaceCard(p,ServiceX,ServiceTop,925,ServiceHeight,true);
            if(active || connected)
            {
                var mark=Panel(primary,35,38,86,86,C("#243d42"),27);
                Glyph(mark,21,22,44,"phone",Aqua);
                Kicker(primary,157,39,689,active?"HANDS-FREE CALL":"FAVOURITE CONTACT");
                Text(primary,151,73,714,88,"Circuit desk",61,Ink,true,TextAnchor.MiddleLeft,true);
                if(active)
                {
                    Live(primary,156,160,615,50,()=>state.CallDuration.ToString(@"mm\:ss")+"   ·   R1 demo phone",28,Muted);
                    ServiceChoice(primary,156,239,296,73,"End call","End call","phoneOff");
                }
                else
                {
                    Text(primary,156,163,661,48,"APEX Test Grounds",28,Muted);
                    ServiceChoice(primary,156,240,302,73,"Call circuit desk","Call desk","phone",Control.Primary);
                }
            }
            else
            {
                ServiceIdentity(primary,"phone","Connect your phone",CanConfigure?
                    "Pair a phone once to use hands-free calling.":"Select Park to pair a phone.",Aqua);
                ServiceChoice(primary,32,260,323,67,"Manage devices","Wireless devices","bluetooth",Control.Primary,CanConfigure);
            }
            var secondary=SurfaceCard(p,1161,ServiceTop,692,ServiceHeight);
            Kicker(secondary,30,26,620,active?"AUDIO ROUTING":"CONNECTION");
            ServiceFact(secondary,31,94,623,active?"Output":"Phone",active?"Cabin speakers":connected?"R1 demo phone":"Disconnected");
            Panel(secondary,31,155,626,1,Line);
            ServiceFact(secondary,31,178,623,active?"Media":"Connection type",active?(F("wasPlaying")?"Resumes after call":"Paused"):"Bluetooth");
            if(!active && connected)
                ServiceChoice(secondary,31,253,364,65,"Manage devices","Manage devices","settings",Control.Ghost,CanConfigure);
            else Text(secondary,33,266,611,48,"Simulated hands-free connection",22,Quiet);
        }

        void ProfilePage(VisualElement p,string id)
        {
            if(id=="profile" && F("valet"))id="valetBlock";
            bool valet=F("valet"),isProfile=id=="profile",confirm=id=="valetEnd",blocked=id=="valetBlock";
            ServiceHeading(p,isProfile?"Driver profile":blocked?"Privacy active":confirm?"End valet mode?":"Valet mode");
            if(!CanConfigure && !blocked){ParkedSettings(p,null);return;}
            var identity=SurfaceCard(p,ServiceX,ServiceTop,735,ServiceHeight,true);
            if(isProfile)
            {
                bool guest=F("guest");
                ServiceIdentity(identity,"user",V("account"),guest?"Guest settings use the Overview home page when the cockpit starts.":"Your cabin temperature, units and startup home page follow this profile.",Accent);
                var options=SurfaceCard(p,970,ServiceTop,883,ServiceHeight);
                Kicker(options,30,16,815,"DRIVERS");
                void DriverRow(float y,string action,string driver,bool active)
                {
                    if(!active){ServiceRow(options,y,883,action,driver,"Switch profile","user");return;}
                    var current=Touch(options,14,y,855,69,action,()=>{},Control.Overlay,false);
                    current.style.opacity=1;
                    Glyph(current,13,20,29,"user",Accent);
                    Text(current,56,0,365,67,driver,25,Ink,true);
                    Text(current,462,0,310,67,"Active",25,Ink,true,TextAnchor.MiddleRight);
                    Glyph(current,797,21,25,"check",Accent);
                }
                DriverRow(49,"Return to Robert","Robert",!guest);
                Panel(options,31,119,815,1,Line);
                DriverRow(122,"Use guest","Guest",guest);
                Panel(options,31,198,815,1,Line);
                Text(options,30,204,544,53,"Startup Home page",26,Ink,true);
                if(guest)
                {
                    Text(options,568,204,277,53,"Guest default",23,Muted,false,TextAnchor.MiddleRight);
                    Text(options,31,266,802,61,state.HomeStartupPage,30,Ink,true);
                    return;
                }
                string[] pages={"Overview","Journey","Cabin"};
                for(int i=0;i<pages.Length;i++)
                {
                    string page=pages[i];
                    Key(options,30+i*277,264,265,65,"Home start "+page,page,null,
                        state.HomeStartupPage==page?Control.Selected:Control.Soft);
                }
                return;
            }
            ServiceIdentity(identity,"lock",valet?"Valet mode is on":"Private handover",
                valet?"Personal phone calls and Bluetooth audio are restricted.":"Use valet mode to restrict calls and access to your saved phone.",valet?Amber:Muted);
            var actions=SurfaceCard(p,970,ServiceTop,883,ServiceHeight);
            Kicker(actions,31,26,812,confirm?"DRIVER HANDOVER":"CABIN PRIVACY");
            Text(actions,30,81,822,69,confirm?"Restore phone access":blocked?"Phone access restricted":valet?"Manage access":"Hand over the car",42,Ink,true,TextAnchor.MiddleLeft,true);
            ServiceNote(actions,32,166,790,67,confirm?"The saved phone will be available again.":blocked?"Exit valet mode in Park to use personal devices.":valet?"End valet mode when the car is returned.":"The saved device stays paired. Bluetooth playback stops during handover.");
            if(confirm)
            {
                ServiceChoice(actions,32,255,351,72,"Return to Robert","End valet mode","user",Control.Primary);
                ServiceChoice(actions,397,255,359,72,"Keep valet on","Keep valet on","lock");
            }
            else if(blocked)Key(actions,32,254,331,72,"Valet settings","Valet settings","settings",Control.Soft,()=>{
                if(state.Scene=="valetBlock")dispatch("Valet settings");
                else{dispatch("Settings");dispatch("Vehicle & valet");}
            },CanConfigure);
            else ServiceChoice(actions,32,254,350,72,valet?"End valet":"Enable valet",valet?"End valet mode":"Enable valet","lock",Control.Primary);
        }

        void ParkedSettings(VisualElement p,string title)
        {
            if(title!=null)ServiceHeading(p,title);
            var card=SurfaceCard(p,ServiceX,ServiceTop,1641,ServiceHeight,true);
            Glyph(card,35,43,55,"lock",Amber);
            Text(card,115,27,1400,85,F("core")?"Available in Park":"Vehicle signal unavailable",46,Ink,true);
            ServiceNote(card,117,144,1260,76,F("core")?"Bring the vehicle to a stop and select Park to continue setup.":"Setup will resume once the cockpit has a valid vehicle state.");
        }
    }
}
