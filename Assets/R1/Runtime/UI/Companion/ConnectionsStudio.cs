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
            string title=compare?"Compare codes":found?"Add a phone":forgetting?"Forget phone?":id=="pairFail"?"Pairing cancelled":"Can't find your phone?";
            ServiceHeading(p,title);
            var info=SurfaceCard(p,ServiceX,ServiceTop,668,ServiceHeight,true);
            if(compare)
            {
                Glyph(info,33,29,36,"phone",Aqua);Kicker(info,90,28,530,"REQUESTING DEVICE");
                Text(info,29,94,603,59,"R1 demo phone",40,Ink,true,TextAnchor.MiddleLeft,true);
                ServiceNote(info,33,181,585,100,"Check the code on your handset. Confirm only when it matches the cockpit code.");
            }
            else ServiceIdentity(info,"bluetooth",forgetting?"R1 demo phone":"Bluetooth pairing",
                forgetting?"Removing this device erases its call history and saved favourite choices.":
                found?"Select the phone you want to connect.":
                id=="pairFail"?"Pairing stopped. Scan again to request a fresh code.":
                "Enable Bluetooth discovery on your phone, keep its settings open and scan again.",Aqua);

            var choice=SurfaceCard(p,903,ServiceTop,950,ServiceHeight);
            if(found)
            {
                Kicker(choice,31,26,812,"NEARBY DEVICES");
                ServiceRow(choice,79,950,"R1 demo phone","R1 demo phone","Available","phone");
                Panel(choice,31,161,888,1,Line);
                ServiceChoice(choice,30,218,418,70,"Nothing found","Pairing help","help",Control.Ghost);
            }
            else if(compare)
            {
                Kicker(choice,32,27,805,"COCKPIT CODE");
                Text(choice,28,70,871,112,state.PairingCode,90,Ink,true,TextAnchor.MiddleLeft,true,5).name="Cockpit pairing code";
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
                ServiceRow(choices,216,950,"Toggle access point","Vehicle hotspot",wifi?"On":"Off","signal");
                if(wifi)Text(choices,44,297,839,37,"Network name   ·   R1 demo network",21,Quiet);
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
            var area=Panel(p,146,69,1774,F("alerts")?483:539,C("#101a1d"));
            bool connected=state.CanUseDirectory;
            if(id=="call" && F("callActive")){HandsFreeCall(area);return;}
            Text(area,43,13,947,72,"Phone",59,Ink,true,TextAnchor.MiddleLeft,true);
            if(!connected)
            {
                var screen=Panel(area,51,112,501,321,C("#17252a"),12);
                var handset=Panel(screen,65,35,134,245,C("#203238"),22);Border(handset,C("#62818a"),2);
                Panel(handset,52,11,31,4,Muted,2);Glyph(handset,41,93,52,"phone",Ink);
                Panel(handset,47,228,40,3,Muted,2);
                for(int i=0;i<4;i++)Panel(screen,229+i*17,156,7,3,A(Aqua,.35f+i*.14f),1);
                Glyph(screen,319,116,75,"bluetooth",Aqua);
                Kicker(area,658,122,773,"HANDS-FREE");
                bool paired=F("paired");
                Text(area,652,163,990,83,paired?"Reconnect your phone":"Pair your phone",62,Ink,true,TextAnchor.MiddleLeft,true);
                ServiceNote(area,658,263,961,68,CanConfigure?
                    paired?"Your R1 demo phone is saved. Reconnect to open its contacts and call history.":
                    "Connect a phone to use its contacts, favourites and recent calls.":
                    "Select Park to connect the handset.");
                Key(area,658,356,358,69,"Manage devices",paired?"Reconnect phone":"Connect phone","bluetooth",Control.Primary,null,CanConfigure);
                return;
            }
            Glyph(area,1490,38,24,"bluetooth",Aqua);
            Text(area,1530,24,190,54,"R1 demo phone",24,Muted);
            bool parked=state.VerifiedPark;
            string section=parked?state.PhoneSection:"Favourites";
            Panel(area,355,121,1,Mathf.Min(351,area.style.height.value.value-148),Line);
            void Tab(int index,string name,string action,string symbol)
            {
                float y=126+index*82;
                bool selected=section==name,enabled=parked || name=="Favourites";
                var tab=Touch(area,42,y,284,70,action,()=>dispatch(action),selected?Control.Selected:Control.Ghost,enabled,9);
                if(symbol=="star")PhoneStar(tab,20,18,32,selected?Accent:Muted,selected);
                else Glyph(tab,20,18,32,symbol,selected?Accent:Muted);
                Text(tab,73,0,197,68,name,26,selected?Ink:Muted,true);
                if(!enabled){tab.tooltip="Select Park for "+name.ToLowerInvariant();Glyph(tab,247,25,18,"lock",Amber);}
            }
            Tab(0,"Favourites","Phone favourites","star");Tab(1,"Recents","Phone recents","clock");Tab(2,"Contacts","Phone contacts","user");
            Key(area,43,389,285,61,"Manage devices","Devices","bluetooth",Control.Ghost,null,parked);
            Kicker(area,410,116,882,section=="Favourites"?"QUICK CALL":section=="Contacts"?"PHONEBOOK":"CALL HISTORY");
            if(section=="Contacts")Text(area,984,113,711,40,"Star a contact to use it while driving.",20,Muted,false,TextAnchor.MiddleRight);
            int row=0;
            void ContactRow(CabinContact contact,string action,string description,string when,bool editable)
            {
                float y=166+row++*96;
                float width=editable?1101:1284;
                var call=Touch(area,395,y,width,86,action,()=>dispatch(action),Control.Overlay,true,9);
                ContactMonogram(call,9,10,66,contact);
                Text(call,98,3,706,47,contact.Name,35,Ink,true,TextAnchor.MiddleLeft,true);
                Text(call,99,48,737,31,description,21,Muted).name="Phone row "+row+" detail";
                if(!string.IsNullOrEmpty(when))Text(call,806,3,345,76,when,22,Muted,false,TextAnchor.MiddleRight);
                Glyph(call,width-57,25,30,"phone",Aqua);
                call.tooltip="Call "+contact.Name;
                if(editable)
                {
                    bool favourite=state.FavouriteContact(contact);
                    string starAction="Favourite contact "+contact.Key;
                    var star=Touch(area,1531,y+6,152,75,starAction,()=>dispatch(starAction),Control.Soft);
                    PhoneStar(star,16,22,29,favourite?Accent:Muted,favourite);
                    Text(star,59,0,88,74,favourite?"Saved":"Save",21,favourite?Ink:Muted,true);
                    star.tooltip=favourite?"Remove from favourites":"Save for quick calling";
                }
                Panel(area,402,y+91,1288,1,Line);
            }
            if(section=="Recents")
            {
                var calls=state.RecentCalls();
                var used=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<calls.Count;i++)
                {
                    var record=calls[i];
                    var action=used.Add(record.Contact.Key)?record.Contact.CallAction:"Call history "+i;
                    ContactRow(record.Contact,action,record.Summary,record.When(V("clockMode")=="12 hour"),false);
                }
            }
            else foreach(var person in CabinContact.Book)
                if(section=="Contacts" || state.FavouriteContact(person))ContactRow(person,person.CallAction,person.Area,null,section=="Contacts");
            if(row==0)
            {
                Text(area,407,201,1124,69,section=="Recents"?"No calls yet":"No favourites yet",45,Ink,true,TextAnchor.MiddleLeft,true);
                Text(area,411,287,1145,52,section=="Recents"?"Your next incoming or outgoing call will appear here.":
                    parked?"Open Contacts and save someone for quick calling.":"Select Park to add a favourite.",25,Muted);
            }
        }

        static void PhoneStar(VisualElement parent,float x,float y,float size,Color tone,bool filled)
        {
            Drawing(parent,x,y,size,size,pen=>{
                var points=new Vector2[11];
                for(int i=0;i<10;i++){
                    float r=(i%2==0?.46f:.21f)*size,angle=(i*36-90)*Mathf.Deg2Rad;
                    points[i]=P(size*.5f+Mathf.Cos(angle)*r,size*.5f+Mathf.Sin(angle)*r);
                }
                points[10]=points[0];
                if(filled)Shape(pen,tone,points);else Stroke(pen,tone,2,points);
            });
        }

        static void ContactMonogram(VisualElement parent,float x,float y,float size,CabinContact person)
        {
            var badge=Panel(parent,x,y,size,size,person.Key=="paddock"?C("#2c3834"):person.Key=="ridge"?C("#343044"):C("#203e47"),size*.5f);
            Text(badge,0,0,size,size,person.Initials,size*.43f,Ink,true,TextAnchor.MiddleCenter,true);
        }

        void HandsFreeCall(VisualElement area)
        {
            var person=state.CurrentContact??CabinContact.Book[0];
            bool ringing=state.CallPhase==CabinCallPhase.Ringing,live=state.CallPhase==CabinCallPhase.Connected;
            Kicker(area,56,42,870,"PHONE   /   HANDS-FREE");
            var seal=Panel(area,90,134,190,190,C("#14272b"),95);
            Border(seal,A(Aqua,.55f),2);ContactMonogram(seal,26,26,138,person);
            Text(area,338,118,1020,101,person.Name,75,Ink,true,TextAnchor.MiddleLeft,true);
            Text(area,342,223,978,48,person.Area,27,Muted);
            Live(area,343,289,1001,56,()=>live?(state.CallMicMuted?"Microphone muted":"Connected")+"   ·   "+state.CallStatusText:
                state.CallStatusText,34,ringing?Road:Aqua,true).name="Phone call status";
            if(ringing)
            {
                Key(area,342,378,312,69,"Answer incoming call","Answer","phone",Control.Primary);
                Key(area,671,378,318,69,"Decline incoming call","Decline","phoneOff");
            }
            else
            {
                Key(area,342,378,316,69,"End call",live?"End call":"Cancel call","phoneOff",Control.Soft);
                if(live)Key(area,675,378,350,69,"Mute call microphone",state.CallMicMuted?"Unmute mic":"Mute mic",
                    null,state.CallMicMuted?Control.Selected:Control.Ghost);
            }
            Panel(area,1304,135,1,267,Line);
            Kicker(area,1350,147,374,"AUDIO OUTPUT");
            Text(area,1348,197,364,69,"Cabin speakers",36,Ink,true,TextAnchor.MiddleLeft,true);
            Text(area,1351,274,359,42,F("wasPlaying")?"Audio resumes after call":"Audio stays paused",21,Muted);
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
            ServiceNote(actions,32,166,790,67,confirm?"Ending valet restores access to the saved phone and its call history.":blocked?"Exit valet mode in Park to use personal devices.":valet?"End valet mode when the car is returned.":"The phone stays paired. Calls and Bluetooth audio are restricted until someone confirms the return in Park.");
            if(confirm)
            {
                ServiceChoice(actions,32,255,351,72,"Keep valet on","Keep valet on","lock",Control.Primary);
                ServiceChoice(actions,397,255,359,72,"Return to Robert","End valet mode","user");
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
