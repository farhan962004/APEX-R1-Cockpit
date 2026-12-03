using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        const float CompanionContentTop=69, CompanionWarningTop=552, CompanionDockTop=608;
        void DrawCabin(VisualElement p,string id)
        {
            switch(id)
            {
                case "home": case "stop": Home(p);break;
                case "weather": Weather(p);break;
                case "climate": Climate(p);break;
                case "cabinLighting": CabinLightingPage(p);break;
                case "apps": Apps(p);break;
                case "settings": SettingsOverview(p);break;
                case "nav":case "navActive":case "follow":case "gps":case "arrived": Navigation(p,id);break;
                case "media": Media(p);break;
                case "radio": case "collection": case "musicSearch": case "musicPlaylists": case "musicPlaylist":
                case "musicMixEdit": case "musicOptions": case "musicQueue": case "musicLyrics": AudioLibrary(p,id);break;
                case "view": DriverViews(p);break;
                case "endRoute": EndGuidance(p);break;
                case "track":case "trackArmed":case "trackLive":case "results":case "finish":case "newSession": TrackSession(p,id);break;
                case "preset": Presets(p);break;
                case "vehicleBench": DriveBench(p);break;
                default:
                    if(!DrawServicePage(p,id) && !DrawOperatorPage(p,id)) LegacyBody(p,id);
                    break;
            }
        }
        static bool In(string id,params string[] group)=>Array.IndexOf(group,id)>=0;
        internal void NavigateBack()
        {
            if(state.Scene=="alerts" && detail.StartsWith("warning/",StringComparison.Ordinal)){SelectWarningDetail(null);return;}
            if(TryMediaMapBack())return;
            if(state.Scene=="climate" && climateAirflow){SetClimateTab(false);return;}
            dispatch("Cockpit back");
        }
        void Shell(VisualElement p,string id)
        {
            Panel(p,0,0,146,720,C("#111719"));Panel(p,145,0,1,720,Line);
            bool reversing=id=="reverse" && V("gear")=="R";
            if(id=="home" || reversing) Original(p,16,31,114,21,"a001");
            else {
                var back=Touch(p,11,11,123,58,"Cockpit back",NavigateBack,Control.Soft);
                Glyph(back,13,18,24,"back",Ink);Text(back,47,0,71,56,"Back",21,Ink,true);
            }
            bool map=In(id,"nav","navActive","follow","gps","arrived","endRoute"),audio=CockpitState.IsMusicPage(id);
            bool settings=In(id,"settings","screen","audio","devices","discover","noDevices","pairCode","pairFail","managePhone","forget","profile","valet","valetEnd","system");
            void Rail(float y,string action,string title,string icon,bool selected)
            {
                var b=Touch(p,12,y,122,102,action,()=>{
                    if(action=="Home" && state.Scene=="home"){ResetHomePages();RequestLayout();}
                    else dispatch(action);
                },selected?Control.Selected:Control.Rail,!reversing && (action!="Open phone" || id!="startupFailed"),10);
                var g=Glyph(b,41,10,40,icon,selected?Accent:Muted);
                Text(b,1,52,117,39,title,25,selected?Ink:Muted,selected,TextAnchor.MiddleCenter);
                if(reversing)b.tooltip="Select Park to open " + title;
                else if(action=="Open phone" && id=="startupFailed")b.tooltip="Retry cockpit initialization to use Phone";
                if(selected){var mark=Panel(b,0,26,3,46,Accent);animation.Add(_=>{g.tintColor=Accent;mark.style.backgroundColor=Accent;});}
            }
            float first=state.TouchWorkshop?100:85, step=state.TouchWorkshop?112:104;
            Rail(first,"Home","Home","house",In(id,"home","stop"));
            Rail(first+step,"Open apps","Apps","apps",id=="apps");
            Rail(first+2*step,"Navigation","Map","map",map);
            Rail(first+3*step,"Dock · Open media","Audio","audio",audio);
            if(state.TouchWorkshop)
            {
                var sim=Touch(p,12,545,122,56,"Simulation strip",()=>SetSimOpen(!simOpen),Control.Soft);
                Glyph(sim,10,14,28,"demo",Aqua);Text(sim,45,0,72,54,"Sim",23,Ink,true);
            }
            else Rail(first+4*step,"Open phone","Phone","phone",id is "phone" or "call");
            var gear=Touch(p,13,612,119,94,"Settings",()=>dispatch("Settings"),settings?Control.Selected:Control.Rail,!reversing);
            Glyph(gear,44,12,31,"settings",Muted);Text(gear,0,50,119,31,"Settings",20,Muted,false,TextAnchor.MiddleCenter);
            Panel(p,146,0,1774,CompanionContentTop,C("#101618"));
            Panel(p,146,68,1774,1,Line);
            var profile=Touch(p,168,5,360,55,"Open driver profile",()=>dispatch("Open driver profile"),Control.Ghost,!reversing);
            Glyph(profile,19,16,26,"user",Muted);Live(profile,65,1,280,52,()=>F("valet")?"Valet":V("account"),23,Muted);

            var modes=Touch(p,701,5,347,57,"Drive modes",()=>dispatch("Choose drive preset"),Control.Ghost,!reversing);
            var iconMode=Glyph(modes,56,15,24,F("trackMode")?"track":"vehicle",Accent);
            Text(modes,96,0,222,55,F("trackMode")?"Track mode":"Road mode",23,Ink,true);Glyph(modes,248,20,16,"chevron",Quiet);
            animation.Add(_=>iconMode.tintColor=Accent);
            if(F("passenger")){
                var occupant=Touch(p,1245,3,349,61,"Passenger airbag status",()=>dispatch("Passenger airbag status"),Control.Ghost,!reversing);
                Original(occupant,3,10,43,40,"a183");Text(occupant,55,0,291,59,"Passenger airbag OFF",21,Amber,true);
            }else{
                var outside=Touch(p,1358,5,250,55,"Outside conditions",()=>{
                    if (id=="weather") OpenDetail("");
                    else dispatch("Outside conditions");
                },Control.Ghost,!reversing);
                Glyph(outside,7,15,26,state.WeatherFresh ? (state.Raining ? "rain" : "light") : "signal",Muted);
                Live(outside,49,0,185,53,()=>id=="weather"?"Here  "+state.AmbientText:state.AmbientText,21,Muted);
            }
            Live(p,1632,5,230,54,()=>V("time"),31,Ink,true,TextAnchor.MiddleRight,true);
            if(F("alerts") && id!="alerts"){
                Panel(p,146,CompanionWarningTop,1774,56,F("redFault")?C("#49252a"):C("#3c3420"));
                var warn=reversing ? Box(p,146,CompanionWarningTop,1774,56) :
                    Touch(p,146,CompanionWarningTop,1774,56,"Read warning details",()=>dispatch("Read warning details"),Control.Overlay,true,0);
                var sym=F("redFault")?"a024":"a029";Original(warn,50,8,40,37,sym);
                Text(warn,111,0,1270,55,V("banner"),25,Ink,true);Text(warn,1340,0,365,55,reversing ? "Park for warning details" : "Warning details   ›",23,Ink,true,TextAnchor.MiddleRight);
            }
            QuickControls(p,id,reversing);
        }

        void QuickControls(VisualElement parent,string id,bool reversing)
        {
            var dock=Panel(parent,146,CompanionDockTop,1774,112,C("#11191b"));
            dock.name="Companion quick controls";
            Panel(dock,0,0,1774,1,C("#45504e"));
            Panel(dock,801,26,1,60,Line);
            Panel(dock,1226,26,1,60,Line);

            if(F("callActive"))
            {
                bool incoming=state.CallPhase==CabinCallPhase.Ringing;
                if(id!="call")
                {
                    var caller=Touch(dock,21,12,incoming?347:443,86,"Dock · Play or pause",()=>dispatch("Dock · Open media"),Control.Overlay,!reversing);
                    Glyph(caller,10,25,33,"phone",Aqua);
                    Live(caller,62,7,incoming?265:365,42,()=>V("call"),27,Ink,true);
                    Live(caller,63,52,incoming?269:368,28,()=>state.CallStatusText,20,Muted);
                    caller.tooltip="Open current call";
                    if(incoming)Key(dock,370,20,193,72,"Dock · Answer call","Answer","phone",Control.Primary,null,!reversing);
                    Key(dock,incoming?575:485,20,incoming?193:253,72,"Dock · End call",incoming?"Decline":"End call","phoneOff");
                }
                else
                {
                    Glyph(dock,31,39,32,"audio",Muted);
                    Text(dock,82,18,355,43,V("song"),26,Ink,true);
                    Text(dock,83,62,355,29,F("wasPlaying")?"Paused for call":"Media paused",19,Muted);
                    Glyph(dock,519,39,29,"bluetooth",Muted);
                    Text(dock,568,23,208,66,"R1 demo phone",21,Muted);
                }
            }
            else
            {
                if(id=="media")
                {
                    var sound=Touch(dock,21,12,408,86,"Audio sound settings",()=>dispatch("Audio sound settings"),Control.Overlay,state.VerifiedPark);
                    Glyph(sound,10,27,31,"audio",Aqua);
                    Text(sound,61,6,308,41,"Cabin sound",26,Ink,true);
                    Live(sound,62,48,307,31,()=>state.VerifiedPark?state.SoundPreset:"Park to adjust",20,Muted);
                    sound.tooltip=state.VerifiedPark?"Open equalizer and stereo focus":"Park to adjust sound";
                }
                else
                {
                    var now=Touch(dock,18,12,250,86,"Audio source",()=>dispatch("Dock · Open media"),Control.Overlay,!reversing);
                    Live(now,9,6,233,40,()=>V("song"),26,Ink,true);
                    Live(now,10,49,230,31,AudioSummary,19,Muted);
                    now.tooltip="Open audio player";
                    var transport=Panel(dock,279,20,168,72,C("#1e292b"),18);
                    Panel(transport,84,19,1,34,C("#394443"));
                    bool playing=F("playing"), canSkip=state.CanSkipRecording, fm=V("source")=="FM radio";
                    var play=Touch(transport,0,0,82,72,"Dock · Play or pause",()=>dispatch("Dock · Play or pause"),Control.Overlay,true,18);
                    Glyph(play,25,19,33,fm?"power":playing?"pause":"play",Ink);
                    play.tooltip=fm?(playing?"Radio off":"Radio on"):V("playText");
                    var next=Touch(transport,86,0,82,72,"Dock · ›",()=>dispatch("Dock · ›"),Control.Overlay,canSkip,18);
                    Glyph(next,25,19,32,"next",Ink);
                    next.tooltip=fm?"Next preset":canSkip?"Next track":"End of queue";
                    readings.Add(()=>{if(playing!=F("playing")||canSkip!=state.CanSkipRecording)RequestLayout();});
                }
                var mute=Touch(dock,469,17,78,78,"Dock · Mute media",ToggleMediaMute,Control.Overlay,true,12);
                Glyph(mute,22,22,33,"volume",Ink);
                var slash=Drawing(mute,19,19,40,40,pen=>{
                    Stroke(pen,C("#11191b"),6,P(4,35),P(35,4));
                    Stroke(pen,Amber,3,P(4,35),P(35,4));
                });
                Show(slash,()=>Reading(V("volume"),0)==0);
                readings.Add(()=>mute.tooltip=Reading(V("volume"),0)>0?"Mute media":"Restore media volume");
                MusicVolume(dock,547,19,228,true);
            }

            var climate=Panel(dock,837,18,355,76,C("#202c2d"),18);
            Border(climate,C("#3d4b49"));
            Panel(climate,77,18,1,40,C("#45524e"));
            Panel(climate,277,18,1,40,C("#45524e"));
            void TemperatureStep(float x,string id,string symbol,bool allowed,string tip)
            {
                var step=Touch(climate,x,0,76,74,id,()=>dispatch(id),Control.Overlay,allowed,16);
                Glyph(step,24,23,28,symbol,Ink);
                step.tooltip=tip;
            }
            TemperatureStep(0,"Dock · −","minus",Reading(V("cabin"))>16,"Cooler");
            var open=Touch(climate,79,0,196,74,"Dock · Open climate",()=>dispatch("Dock · Open climate"),Control.Overlay,!reversing);
            Glyph(open,13,22,30,"fan",F("defrost")?Aqua:Muted);
            Text(open,58,4,126,24,"Climate",17,Muted);
            var temperature=Live(open,56,26,132,43,()=>V("tempDisplay"),36,Ink,true,TextAnchor.MiddleLeft,true);
            temperature.name="Cabin temperature";
            ClimateTemperatureFeedback(temperature);
            open.tooltip=reversing?"Select Park to open Climate":"Open climate controls";
            TemperatureStep(279,"Dock · +","plus",Reading(V("cabin"))<28,"Warmer");
            FooterSwitch(dock,1247,258,"Dock · Toggle front max defrost","Front defrost","a034",F("defrost"),"MAX",Aqua);
            FooterSwitch(dock,1519,225,"Dock · Hazard flashers","Hazards","a035",F("hazard"),"On",Danger);
        }

        void FooterSwitch(VisualElement dock,float x,float width,string id,string title,string art,bool on,string active,Color tone)
        {
            var hit=Touch(dock,x,17,width,78,id,()=>dispatch(id),Control.Overlay,true,13);
            if(on)
            {
                var face=Panel(hit,1,1,width-2,76,Color.Lerp(C("#192023"),tone,.11f),12);
                Border(face,A(tone,.58f));
            }
            Original(hit,17,20,39,38,art);
            Text(hit,70,on?7:0,width-78,on?35:77,title,24,on?Ink:Muted,true);
            if(on)Text(hit,71,44,width-82,27,active,18,tone,true);
            hit.tooltip=on?"Turn "+title.ToLowerInvariant()+" off":"Turn "+title.ToLowerInvariant()+" on";
        }
    }
}
