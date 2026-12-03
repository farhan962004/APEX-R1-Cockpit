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
                },selected?Control.Selected:Control.Rail,!reversing,10);
                var g=Glyph(b,41,10,40,icon,selected?Accent:Muted);
                Text(b,1,52,117,39,title,25,selected?Ink:Muted,selected,TextAnchor.MiddleCenter);
                if(reversing)b.tooltip="Select Park to open " + title;
                if(selected){var mark=Panel(b,0,26,3,46,Accent);animation.Add(_=>{g.tintColor=Accent;mark.style.backgroundColor=Accent;});}
            }
            Rail(100,"Home","Home","house",In(id,"home","stop"));Rail(212,"Navigation","Map","map",map);
            Rail(324,"Dock · Open media","Audio","audio",audio);Rail(436,"Open apps","Apps","apps",!In(id,"home","stop")&&!map&&!audio&&!settings);
            var sim=Touch(p,12,545,122,56,"Simulation strip",()=>SetSimOpen(!simOpen),Control.Soft);
            Glyph(sim,10,14,28,"demo",Aqua);Text(sim,45,0,72,54,"Sim",23,Ink,true);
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
            Panel(p,146,CompanionDockTop,1774,112,C("#121a1c"));Panel(p,146,CompanionDockTop,1774,1,Line);
            if (F("callActive"))
            {
                var current=Touch(p,160,620,394,88,"Dock · Play or pause",()=>dispatch("Dock · Open media"),Control.Ghost,!reversing);
                Glyph(current,16,26,32,"phone",Aqua);
                Live(current,70,6,278,41,()=>V("call"),27,Ink,true);
                Live(current,70,48,282,29,()=>"In call  ·  "+state.CallDuration.ToString(@"mm\:ss"),21,Muted);
                if (!reversing) Glyph(current,347,33,18,"chevron",Muted);
                current.tooltip="Open current call";
                var end=Touch(p,566,623,266,82,"Dock · End call",()=>dispatch("Dock · End call"),Control.Soft);
                Glyph(end,34,24,33,"phoneOff",Ink);
                Text(end,81,0,167,80,"End call",26,Ink,true);
            }
            else
            {
                if(id=="media")
                {
                    var sound=Touch(p,159,621,224,84,"Audio sound settings",()=>dispatch("Audio sound settings"),Control.Ghost,state.VerifiedPark);
                    Glyph(sound,13,24,31,"audio",Aqua);
                    Text(sound,59,4,160,36,"Cabin sound",23,Ink,true);
                    Live(sound,59,42,154,31,()=>state.SoundPreset,18,Muted);
                    sound.tooltip=state.VerifiedPark?"Open equalizer and stereo focus":"Park to adjust sound";
                }
                else
                {
                    var now=Touch(p,159,621,216,87,"Audio source",()=>dispatch("Dock · Open media"),Control.Ghost,!reversing);
                    Live(now,10,2,198,32,AudioSummary,18,Muted);
                    Live(now,9,32,200,43,()=>V("song"),25,Ink,true);
                    AudioPlaybackProgress(now,11,78,189);
                    Round(p,389,631,64,"Dock · Play or pause",V("source")=="FM radio" ? "power" : F("playing") ? "pause" : "play")
                        .tooltip = V("source")=="FM radio" ? (F("playing") ? "Radio off" : "Radio on") : V("playText");
                    bool dockCanSkip = state.CanSkipRecording, dockPlaying = F("playing");
                    Round(p,475,631,64,"Dock · ›","next",null,dockCanSkip)
                        .tooltip = V("source")=="FM radio" ? "Next preset" : dockCanSkip ? "Next track" : "End of queue";
                    readings.Add(() => { if (dockCanSkip != state.CanSkipRecording || dockPlaying != F("playing")) RequestLayout(); });
                }
                var mute=Touch(p,id=="media"?395:555,623,80,82,"Dock · Mute media",ToggleMediaMute,Control.Ghost);
                Glyph(mute,22,12,32,"volume",Ink);
                Live(mute,0,47,78,29,()=>Reading(V("volume"))>0?"Mute":"Unmute",18,Aqua,true,TextAnchor.MiddleCenter);
                mute.tooltip="Mute or restore media volume";
                float volumeX=id=="media"?489:644;
                MusicVolume(p,volumeX,627,853-volumeX,true);
            }
            Panel(p,871,631,1,66,Line);
            {
                var cc=Touch(p,881,620,120,87,"Dock · Open climate",()=>dispatch("Dock · Open climate"),Control.Ghost,!reversing);
                Glyph(cc,44,9,31,"fan",F("defrost") ? Aqua : Muted);
                Text(cc,0,46,118,33,"Climate",21,Ink,true,TextAnchor.MiddleCenter);
                Round(p,1017,631,64,"Dock · −","minus",null,Reading(V("cabin"))>16);
                var temp=Touch(p,1090,622,106,80,"Cabin temperature",()=>dispatch("Dock · Open climate"),Control.Ghost,!reversing);
                ClimateTemperatureFeedback(Text(temp,0,4,104,72,V("tempDisplay"),37,Ink,true,TextAnchor.MiddleCenter,true));
                Round(p,1203,631,64,"Dock · +","plus",null,Reading(V("cabin"))<28);
            }
            Panel(p,1298,631,1,66,Line);
            FooterSwitch(p,1310,310,"Dock · Toggle front max defrost","Front defrost","a034",F("defrost"),F("defrost")?"MAX":"Off");

            FooterSwitch(p,1657,235,"Dock · Hazard flashers","Hazards","a035",F("hazard"),F("hazard")?"On":"Off");
        }
        void FooterSwitch(VisualElement p,float x,float w,string id,string title,string art,bool on,string value)
        {
            var b=Touch(p,x,622,w,85,id,()=>dispatch(id),on?Control.Selected:Control.Ghost);
            Original(b,13,23,37,37,art);
            Text(b,64,on?6:0,w-68,on?38:83,title,25,on?Ink:Muted,on);
            if(on)Text(b,65,47,w-70,28,value,21,Ink,true);
        }
    }
}
