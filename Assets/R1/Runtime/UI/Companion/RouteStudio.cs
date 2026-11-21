using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    [Serializable] internal sealed class RoutePoint { public float x,y; }
    [Serializable] internal sealed class RouteLeg { public float metres;public RoutePoint[] points; }
    [Serializable] internal sealed class GroundsRoute { public RouteLeg[] legs; }

    internal sealed partial class StudioSurface
    {
        static GroundsRoute grounds;
        float zoom=1;
        Vector2 mapPan;
        float cameraZoom, cameraWidth;
        Vector2 cameraOffset;
        internal void ResetPresentationView()
        {
            zoom=1;cameraWidth=0;mapPan=Vector2.zero;detail="";widgetIndex=0;widgetContext="";
            if(simLayer!=null)SetSimOpen(false);
            RequestLayout();
        }
        internal float MapZoom=>zoom;
        internal Vector2 MapPan=>mapPan;
        static Vector2 XY(RoutePoint p)=>new Vector2(p.x,p.y);
        static Vector2 VehiclePosition(double metres,out Vector2 direction)
        {
            var legs=grounds.legs;var leg=legs[legs.Length-1];
            foreach(var candidate in legs){leg=candidate;if(metres<=leg.metres)break;metres-=leg.metres;}
            float length=0;for(int i=1;i<leg.points.Length;i++)length+=Vector2.Distance(XY(leg.points[i-1]),XY(leg.points[i]));
            float along=Mathf.Clamp01((float)metres/leg.metres)*length;
            for(int i=1;i<leg.points.Length;i++){
                var a=XY(leg.points[i-1]);var b=XY(leg.points[i]);float d=Vector2.Distance(a,b);
                if(along<=d || i==leg.points.Length-1){direction=(b-a).normalized;return Vector2.Lerp(a,b,along/d);}along-=d;
            }
            direction=Vector2.right;return XY(leg.points[0]);
        }
        void GroundMap(VisualElement p,float x,float y,float w,float h,bool active,bool follow,bool interactive=true,bool miniature=false)
        {
            if(grounds==null)grounds=JsonUtility.FromJson<GroundsRoute>(Resources.Load<TextAsset>("R1/Studio/grounds-route").text);
            var clip=Panel(p,x,y,w,h,C("#1a2424"),14);clip.style.overflow=Overflow.Hidden;
            float z=Mathf.Max(w/1120,h/510)*(follow?1.52f:zoom);
            var plane=Box(clip,0,0,1120*z,510*z);
            plane.style.transformOrigin=new TransformOrigin(0,0);
            Picture(plane,0,0,1120*z,510*z,"Studio/grounds",Color.white,ScaleMode.StretchToFill);
            Drawing(plane,0,0,1120*z,510*z,pen=>{
                if(active){
                    foreach(float stroke in new[]{9f,5.5f}){
                        pen.strokeColor=stroke>6?C("#142929"):Aqua;pen.lineWidth=stroke*z;pen.lineJoin=LineJoin.Round;pen.lineCap=LineCap.Round;pen.BeginPath();
                        bool first=true;for(int li=0;li<state.Destination.Legs;li++)foreach(var pt in grounds.legs[li].points){if(first){pen.MoveTo(XY(pt)*z);first=false;}else pen.LineTo(XY(pt)*z);}pen.Stroke();
                    }
                }
                var last=grounds.legs[state.Destination.Legs-1].points;
                var end=XY(last[last.Length-1])*z;
                Stroke(pen,Ink,2.8f*z,end,end+P(0,-24)*z);Shape(pen,Road,end+P(1,-24)*z,end+P(24,-24)*z,end+P(17,-15)*z,end+P(1,-15)*z);
            });
            var marker=Drawing(plane,0,0,46,46,pen=>{
                Arc(pen,23,23,18,0,360,C("#18353a"),7);Arc(pen,23,23,15,0,360,Aqua,2.3f);
                Shape(pen,F("gpsLost")?Muted:Ink,P(23,9),P(32,32),P(23,28),P(14,32));
            });
            bool snap=miniature||cameraWidth!=w||cameraZoom<=0;
            void Position(float amount){
                Vector2 point=VehiclePosition(Math.Min(state.Destination.Metres,state.RouteMetres),out var dir);
                float ox=Mathf.Clamp(follow?w*.51f-point.x*z:(w-1120*z)/2+mapPan.x,w-1120*z,0);
                float oy=Mathf.Clamp(follow||miniature?h*.57f-point.y*z:(h-510*z)/2+mapPan.y,h-510*z,0);
                if(interactive&&!follow)mapPan=new Vector2(ox-(w-1120*z)/2,oy-(h-510*z)/2);
                float blend=snap||Reduced?1:amount;
                cameraZoom=Mathf.Lerp(cameraZoom,z,blend);
                cameraOffset=Vector2.Lerp(cameraOffset,new Vector2(ox,oy),blend);
                cameraWidth=w;snap=false;
                float ratio=cameraZoom/z;
                plane.style.scale=new Scale(new Vector3(ratio,ratio,1));
                plane.style.left=cameraOffset.x;plane.style.top=cameraOffset.y;
                marker.style.scale=new Scale(new Vector3(1/ratio,1/ratio,1));
                marker.style.left=point.x*z-23;marker.style.top=point.y*z-23;
                marker.style.rotate=new Rotate(new Angle(Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg+90,AngleUnit.Degree));
            }
            Position(0);animation.Add(dt=>Position(1-Mathf.Exp(-dt*10)));
            if(interactive&&F("park")&&!follow){
                var pad=Box(clip,0,0,w,h);pad.name="Map surface";pad.pickingMode=PickingMode.Position;
                int pointer=-1;Vector2 start=Vector2.zero,origin=Vector2.zero;
                pad.RegisterCallback<PointerDownEvent>(ev=>{if(pointer!=-1||ev.button!=0)return;pointer=ev.pointerId;start=pad.WorldToLocal(ev.position);origin=mapPan;pad.CapturePointer(pointer);});
                pad.RegisterCallback<PointerMoveEvent>(ev=>{if(ev.pointerId!=pointer)return;mapPan=origin+(pad.WorldToLocal(ev.position)-start);Position(1);});
                pad.RegisterCallback<PointerUpEvent>(ev=>{if(ev.pointerId==pointer){pad.ReleasePointer(pointer);pointer=-1;}});
                pad.RegisterCallback<PointerCaptureOutEvent>(_=>pointer=-1);
                Round(clip,w-76,14,58,"Zoom in","plus",()=>{zoom=Mathf.Min(2.5f,zoom+.5f);RequestLayout();},zoom<2.5f);
                Round(clip,w-76,81,58,"Zoom out","minus",()=>{zoom=Mathf.Max(1,zoom-.5f);RequestLayout();},zoom>1);
                var centre=Round(clip,w-76,148,58,"Recenter map","locate",()=>{zoom=1;mapPan=Vector2.zero;RequestLayout();});
                Show(centre,()=>zoom>1||mapPan.sqrMagnitude>4);
            }
            var north=Panel(clip,18,16,66,49,C("#202c2e"),10);Glyph(north,8,14,21,"compass",Ink);Text(north,35,2,28,43,"N",17,Ink,true);
            float length=0;foreach(var leg in grounds.legs)for(int i=1;i<leg.points.Length;i++)length+=Vector2.Distance(XY(leg.points[i-1]),XY(leg.points[i]));
            int metres=z>1.45f?50:100;float bar=metres*length/2400*z;
            var scale=Panel(clip,w-180,h-48,160,34,C("#182425"),5);Panel(scale,12,19,bar,2,Muted);Text(scale,24+bar,0,78,34,metres+" m",15,Muted,true);
        }
        void Navigation(VisualElement p,string id)
        {
            bool lost=F("gpsLost")||id=="gps",arrival=F("arrived")||id=="arrived",preview=id=="nav";
            bool confirm=id=="endRoute",follow=id=="follow"||(confirm&&F("mapFollow"));
            if(detail=="search"&&preview&&F("park")){DestinationSearch(p);return;}
            GroundMap(p,178,91,1122,448,preview||F("guide")||arrival,follow,!confirm);
            Kicker(p,1340,110,500,lost?"GPS SIGNAL LOST":arrival?"DESTINATION REACHED":preview?"SAVED DESTINATION":"ACTIVE ROUTE");
            Text(p,1335,157,548,85,lost?"Guidance paused":state.Destination.Name,58,Ink,true,TextAnchor.MiddleLeft,true);
            Live(p,1340,245,520,58,()=>lost?"Showing last known position":arrival?state.Destination.Area:preview?state.Destination.Area:V("leg"),27,Muted);
            Panel(p,1340,327,510,1,Line);
            Live(p,1340,342,510,61,()=>lost?"Waiting for signal":arrival?"Route complete":preview?V("routeDistance"):V("dRoute")+" remaining",34,lost?Amber:Ink,true);
            if(confirm){
                var dialog=Panel(p,431,200,620,233,C("#172124"),10);
                Text(dialog,32,19,550,70,"End guidance?",46,Ink,true,TextAnchor.MiddleLeft,true);
                Text(dialog,34,85,552,42,"Turn instructions will clear on both screens.",23,Muted);
                Key(dialog,32,143,269,64,"Keep route","Keep route",null,Control.Primary);
                Key(dialog,316,143,269,64,"End route","End route",null);return;
            }
            if(lost){
                if(F("guide"))Key(p,1340,438,240,76,"End route","End route",null);
                return;
            }
            if(arrival){
                bool circuit=state.Destination==GroundsStop.Places[0];
                Key(p,1340,438,268,76,circuit?"Open track preparation":"View completed trip",circuit?"Track prep":"View trip",circuit?"track":"trip",Control.Primary,null,F("park"));
                Key(p,1620,438,238,76,"New destination","New route","map",Control.Soft,()=>{
                    dispatch("New destination");Refresh();placeQuery="";OpenDetail("search");
                },F("park"));
                return;
            }
            if(preview){
                Key(p,1340,433,282,80,"Start route","Start guidance","nav",Control.Primary);
                Key(p,1636,433,222,80,"Search places","Search","map",Control.Soft,()=>{placeQuery="";OpenDetail("search");},F("park"));
                return;
            }
            Live(p,1340,393,510,37,()=>V("nextTurn"),22,Aqua,true);
            Key(p,1340,438,267,76,follow?"Overview":"Follow",follow?"Overview":"Follow car",follow?"map":"locate",follow?Control.Selected:Control.Soft);
            Key(p,1622,438,222,76,"End route","End route",null,Control.Soft);
        }
        void EndGuidance(VisualElement p)=>Navigation(p,"endRoute");

        void TrackSession(VisualElement p,string id)
        {
            Picture(p,177,86,839,448,"Studio/circuit",Color.white);
            Kicker(p,1083,109,710,"APEX Test Circuit");
            string title=id=="track"?"Lap timing":id=="trackArmed"?"Ready at the line":id=="trackLive"?"Current lap":"Session result";
            Text(p,1078,151,784,74,title,54,Ink,true);
            if(id=="trackLive"||id=="results"){
                Live(p,1076,226,780,122,()=>id=="results"?V("best"):V("lap"),96,Ink,true,TextAnchor.MiddleLeft,true);
                Live(p,1086,359,778,52,()=>id=="results"?V("sessionReport")+"   ·   Best completed lap":"Lap "+(Reading(V("laps"))+1).ToString("00")+"   ·   Last "+V("last"),26,Muted);
            }else{
                Text(p,1085,242,730,68,id=="trackArmed"?"Armed":F("trackMode")?"Track preset active":"Road preset active",40,Ink,true,TextAnchor.MiddleLeft,true);
                Text(p,1085,322,785,55,id=="trackArmed"?"Timing starts at the first line crossing.":F("trackMode")?"Arm when parked and guidance has ended.":"Select Track while parked to prepare a session.",25,Muted);
            }
            if(id=="track"){
                if(F("trackMode")){Key(p,1087,441,362,81,"Arm timing","Arm timing","timer",Control.Primary);Key(p,1465,441,342,81,"Drive preset","Drive mode","settings");}
                else{Key(p,1087,441,370,81,"Drive preset","Choose drive mode","settings",Control.Primary);Key(p,1475,441,318,81,"Arm timing","Arm timing","timer",Control.Soft,null,false);}
            }else if(id=="trackArmed"){Key(p,1087,441,402,81,"Cross start line","Cross start line","flag",Control.Primary);Key(p,1511,441,303,81,"Disarm","Disarm",null);}
            else if(id=="trackLive"){Key(p,1087,441,401,81,"Cross lap line","Cross lap line","flag",Control.Primary);Key(p,1508,441,328,81,"Finish session","Finish session",null);}
            else{Key(p,1087,441,374,81,"New session","New session","timer",Control.Soft);Key(p,1482,441,349,81,"Return to Road","Return to Road","vehicle",Control.Primary);}
        }
        void Presets(VisualElement p)
        {
            Text(p,213,85,1000,85,"Drive mode",58,Ink,true);
            void Mode(float x,bool track){
                bool selected=F("trackMode")==track;string id=track?"Apply Track":"Apply Road";
                var b=Touch(p,x,194,785,302,id,()=>dispatch(id),selected?Control.Selected:Control.App,true,16);
                Color c=track?Track:Road;Glyph(b,37,34,52,track?"track":"vehicle",c);
                Text(b,32,105,710,80,track?"Track":"Road",64,Ink,true,TextAnchor.MiddleLeft,true);
                Text(b,36,192,715,54,track?"Lap timing and shift cues":"Route guidance and trip distance",26,Muted);
                Text(b,37,250,689,38,selected?"Selected":F("park")?"Select mode":"Available in Park",20,selected?c:Muted,true);
                if(selected)Glyph(b,708,36,37,"check",c);
            }
            Mode(220,false);Mode(1040,true);
        }
        void AudioLibrary(VisualElement p,string id)
        {
            bool radio=id=="radio";
            Text(p,211,89,1030,85,radio?"FM presets":"APEX Sessions",62,Ink,true);
            if(radio)Text(p,214,168,800,40,"Simulated tuner",24,Muted);
            string[] choices=radio?new[]{"93.9 FM","98.7 FM","104.3 FM"}:new[]{"Night Vector","Coastline","Afterglow"};
            bool sameSource=V("source")==(radio?"FM radio":"Library");
            for(int i=0;i<choices.Length;i++){
                string title=choices[i];
                bool current=sameSource&&V("song")==title;
                var row=Touch(p,220,218+i*100,1598,93,title,()=>dispatch(title),current?Control.Selected:Control.Ghost);
                if(radio) Glyph(row,25,29,34,"signal",current?Accent:Muted);
                else AlbumCover(row,13,8,76,title);
                Text(row,107,2,980,88,title,34,Ink,current);
                if(current)Text(row,1178,2,370,88,F("playing")?"Playing":"Selected",24,Muted,false,TextAnchor.MiddleRight);
                else Glyph(row,1538,37,18,"chevron",Muted);
                if(i<choices.Length-1)Panel(p,302,313+i*100,1480,1,Line);
            }
        }
        static string AudioTime(float seconds) => ((int)seconds/60)+":"+((int)seconds%60).ToString("00");
        void Media(VisualElement p)
        {

            var sleeve=Panel(p,208,105,414,414,C("#1b2428"),10);
            AlbumCover(sleeve,12,12,390,V("song"),V("source")=="FM radio");
            Kicker(p,663,111,510,V("source"));
            Live(p,657,151,640,95,()=>V("song"),70,Ink,true,TextAnchor.MiddleLeft,true);
            Live(p,666,249,603,48,()=>V("artist"),29,Muted);
            bool fm=V("source")=="FM radio";
            if(fm){
                Panel(p,665,326,546,1,Line);
                int preset=V("song")=="98.7 FM"?2:V("song")=="104.3 FM"?3:1;
                Text(p,665,331,546,47,"FM stereo   ·   Preset "+preset+" / 3",24,Muted);
            }else{
                var timeline=Panel(p,665,327,546,5,Line,2);
                var elapsed=Panel(timeline,0,0,0,5,Aqua,2);
                readings.Add(()=>elapsed.style.width=546*Mathf.Clamp01(state.PlaybackPosition));
                Live(p,665,338,544,37,()=>AudioTime(state.PlaybackSeconds)+"    /    "+AudioTime(state.ClipSeconds)+"   ·   Loop",20,Muted);
            }
            Round(p,666,405,77,"Previous","previous");
            string action=fm?(F("playing")?"Mute":"Listen"):V("playText");
            Key(p,765,402,246,82,"Play or pause",action,fm?"volume":F("playing")?"pause":"play",Control.Primary);
            Round(p,1034,405,77,"Next","next");
            Panel(p,1260,108,1,407,Line);Kicker(p,1304,115,493,"AUDIO SOURCES");
            Key(p,1304,168,530,63,"APEX Sessions","APEX Sessions","list");
            Key(p,1304,245,530,63,"FM radio","FM radio","signal");
            Key(p,1304,322,530,63,"Bluetooth audio","Bluetooth","bluetooth");
            Kicker(p,1305,418,464,"VOLUME");MusicVolume(p,1305,451,518);
        }
    }
}
