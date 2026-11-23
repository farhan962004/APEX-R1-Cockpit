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
        string placeQuery = "";
        bool returnToResults;
        internal void ResetPresentationView()
        {
            zoom=1;mapPan=Vector2.zero;detail="";placeQuery="";returnToResults=false;
            ResetHomePages();
            SetClimateTab(false);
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
            bool overview = miniature && !follow && (F("park") || F("arrived")) && !F("gpsLost");
            bool trackVehicle = follow || (miniature && !overview);
            var clip = Panel(p, x, y, w, h, C("#172122"), 14);
            clip.name = overview ? "Route overview viewport" : trackVehicle ? "Route follow viewport" : "Route map viewport";
            clip.style.overflow = Overflow.Hidden;
            float z = Mathf.Max(w / 1120, h / 510) * (follow ? 1.52f : miniature ? 1 : zoom);
            float scaleY = z;
            float carSize = miniature ? Mathf.Clamp(h * .17f, 26, 41) : 46;
            float flagSize = miniature ? Mathf.Clamp(h * .11f, 16, 23) : 24 * z;
            Vector2 overviewOffset = Vector2.zero;
            if (overview)
            {
                Vector2 min = XY(grounds.legs[0].points[0]), max = min;
                for (int i = 0; i < state.Destination.Legs; i++)
                    foreach (var routePoint in grounds.legs[i].points)
                    {
                        Vector2 point = XY(routePoint);
                        min = Vector2.Min(min, point);
                        max = Vector2.Max(max, point);
                    }
                // Pitch the preview to fit a very wide widget. The route and roads share
                // one projection; type, vehicle and flag keep their physical screen size.
                float insetX = Mathf.Max(carSize * .5f, flagSize) + 10;
                float insetTop = flagSize + 8, insetBottom = carSize * .5f + 7;
                float atlasCover = Mathf.Max(w / 1120, h / 570);
                z = Mathf.Clamp((w - 2 * insetX) / Mathf.Max(1, max.x - min.x), atlasCover, z * 1.35f);
                float usableHeight = h - insetTop - insetBottom;
                scaleY = Mathf.Clamp(usableHeight / Mathf.Max(1, max.y - min.y), h / 570, z);
                overviewOffset.x = Mathf.Clamp((w - (min.x + max.x) * z) * .5f, w - 1120 * z, 0);
                // The overview atlas has 30 survey units of bleed on each vertical edge.
                float centreY = insetTop + usableHeight * .5f - (min.y + max.y) * scaleY * .5f;
                overviewOffset.y = Mathf.Clamp(centreY, h - 540 * scaleY, 30 * scaleY);
            }
            Vector2 Project(Vector2 point) => new Vector2(point.x * z, point.y * scaleY);
            Vector2 MapPoint(RoutePoint point) => Project(XY(point));
            var plane = Box(clip, 0, 0, 1120 * z, 510 * scaleY);
            if (!miniature) Border(clip, Line);
            if (overview)
            {
                Picture(plane, 0, -30 * scaleY, 1120 * z, 570 * scaleY, "Studio/grounds-overview", Color.white, ScaleMode.StretchToFill);
                if (w > 600)
                {
                    var water = Project(P(374, 384));
                    Text(plane, water.x, water.y, 190, 19, "WILLOW CREEK", h > 180 ? 15 : 12, C("#94aaa9"), true);
                    if (h > 180)
                    {
                        var bank = Project(P(902, 403));
                        Text(plane, bank.x, bank.y, 135, 18, "EAST BANK", 13, C("#9faea4"), true);
                    }
                }
            }
            else Picture(plane, 0, 0, 1120*z, 510*z, "Studio/grounds", Color.white, ScaleMode.StretchToFill);
            if (active)
            {
                Drawing(plane, 0, 0, 1120*z, 510*scaleY, pen =>
                {
                    foreach (float stroke in new[] { 9f, 5.5f })
                    {
                        pen.strokeColor = stroke > 6 ? C("#142929") : F("gpsLost") ? Muted : Aqua;
                        pen.lineWidth = overview ? Mathf.Clamp(stroke * z, stroke * .56f, stroke) : stroke * z;
                        pen.lineJoin = LineJoin.Round; pen.lineCap = LineCap.Round; pen.BeginPath();
                        bool first = true;
                        for (int li = 0; li < state.Destination.Legs; li++)
                            foreach (var pt in grounds.legs[li].points)
                            {
                                if (first) { pen.MoveTo(MapPoint(pt)); first = false; }
                                else pen.LineTo(MapPoint(pt));
                            }
                        pen.Stroke();
                    }
                    if (!miniature)
                        for (int li = 0; li < state.Destination.Legs - 1; li++)
                        {
                            var points = grounds.legs[li].points;
                            Vector2 junction = MapPoint(points[points.Length - 1]);
                            Arc(pen, junction.x, junction.y, 6*z, 0, 360, C("#1b3137"), 6*z);
                            Arc(pen, junction.x, junction.y, 6*z, 0, 360, F("gpsLost") ? Muted : Ink, 2*z);
                        }
                });
            }
            var destination = grounds.legs[state.Destination.Legs - 1].points;
            Vector2 end = MapPoint(destination[destination.Length - 1]);
            var flag = Drawing(plane, end.x - 2, end.y - flagSize - 2, flagSize + 4, flagSize + 4, pen =>
            {
                Stroke(pen, Ink, Mathf.Max(1.6f, flagSize * .117f), P(2, flagSize + 2), P(2, 2));
                Shape(pen, Road, P(3, 2), P(flagSize + 2, 2), P(flagSize * .71f + 2, flagSize * .39f + 2), P(3, flagSize * .39f + 2));
            });
            flag.name = "Destination map flag";
            if(active&&!miniature && F("guide")){
                var covered=Drawing(plane,0,0,1120*z,510*z,pen=>{
                    double remaining=state.RouteMetres;
                    if(remaining<=0)return;
                    pen.strokeColor=C("#64848a");pen.lineWidth=4*z;pen.lineJoin=LineJoin.Round;
                    pen.BeginPath();pen.MoveTo(XY(grounds.legs[0].points[0])*z);
                    for(int i=0;i<state.Destination.Legs && remaining>0;i++){
                        var leg=grounds.legs[i];var points=leg.points;
                        float length=0;
                        for(int j=1;j<points.Length;j++)length+=Vector2.Distance(XY(points[j-1]),XY(points[j]));
                        float along=length*Mathf.Clamp01((float)(remaining/leg.metres));
                        for(int j=1;j<points.Length && along>0;j++){
                            var a=XY(points[j-1]);var step=XY(points[j])-a;
                            pen.LineTo((a+step.normalized*Mathf.Min(step.magnitude,along))*z);along-=step.magnitude;
                        }
                        remaining-=leg.metres;
                    }
                    pen.Stroke();
                });
                int lastPosition=-1;
                animation.Add(_=>{
                    int position=(int)(state.RouteMetres/4);
                    if(position!=lastPosition){lastPosition=position;covered.MarkDirtyRepaint();}
                });
            }
            float k = carSize / 46;
            var marker = Drawing(plane, 0, 0, carSize, carSize, pen =>
            {
                Arc(pen, 23*k, 23*k, 18*k, 0, 360, C("#18353a"), 7*k);
                Arc(pen, 23*k, 23*k, 15*k, 0, 360, Aqua, 2.3f*k);
                Shape(pen, F("gpsLost") ? Muted : Ink, P(23,9)*k, P(32,32)*k, P(23,28)*k, P(14,32)*k);
            });
            marker.name = "Vehicle map marker";
            // Every map keeps its own interpolation. Only the full map owns manual pan.
            Vector2 cameraOffset = Vector2.zero;
            bool snap = true;
            void Position(float amount)
            {
                Vector2 point = Project(VehiclePosition(state.MapMetres, out var dir));
                Vector2 target = overviewOffset;
                if (!overview)
                {
                    Vector2 manual = miniature ? Vector2.zero : mapPan;
                    target.x = Mathf.Clamp(trackVehicle ? w*.51f - point.x : (w - 1120*z)*.5f + manual.x, w - 1120*z, 0);
                    target.y = Mathf.Clamp(trackVehicle ? h*.57f - point.y : (h - 510*z)*.5f + manual.y, h - 510*z, 0);
                    if (interactive && !miniature && !follow) mapPan = target - P((w - 1120*z)*.5f, (h - 510*z)*.5f);
                }
                cameraOffset = Vector2.Lerp(cameraOffset, target, snap || Reduced ? 1 : amount);
                snap = false;
                plane.style.left = cameraOffset.x; plane.style.top = cameraOffset.y;
                marker.style.left = point.x - carSize*.5f; marker.style.top = point.y - carSize*.5f;
                marker.style.rotate = new Rotate(new Angle(Mathf.Atan2(dir.y * scaleY, dir.x * z) * Mathf.Rad2Deg + 90, AngleUnit.Degree));
            }
            Position(0);animation.Add(dt=>Position(1-Mathf.Exp(-dt*10)));
            if(interactive&&state.VerifiedPark&&!follow){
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
            if(miniature)return;
            var north=Panel(clip,18,16,66,49,C("#202c2e"),10);Glyph(north,8,14,21,"compass",Ink);Text(north,35,2,28,43,"N",17,Ink,true);
            float length=0;foreach(var leg in grounds.legs)for(int i=1;i<leg.points.Length;i++)length+=Vector2.Distance(XY(leg.points[i-1]),XY(leg.points[i]));
            int metres=z>1.45f?50:100;float bar=metres*length/2400*z;
            var scale=Panel(clip,w-180,h-48,160,34,C("#182425"),5);
            Panel(scale,12,19,bar,2,Muted);
            Text(scale,24+bar,0,78,34,state.NavigationDistance(metres),15,Muted,true).name="Map distance scale";
        }
        bool TryMediaMapBack()
        {
            if (state.Scene == "nav" && detail == "search")
            {
                OpenDetail("");
                return true;
            }
            if (In(state.Scene, "nav", "navActive", "follow", "arrived") && detail == "itinerary")
            {
                OpenDetail("");
                return true;
            }
            if (state.Scene == "nav" && returnToResults && state.VerifiedPark)
            {
                returnToResults = false;
                OpenDetail("search");
                return true;
            }
            if (detail == "laps" && In(state.Scene, "trackLive", "results"))
            {
                OpenDetail("");
                return true;
            }
            return false;
        }

        void Navigation(VisualElement p, string id)
        {
            bool confirm = id == "endRoute", lost = F("gpsLost") || id == "gps";
            bool arrived = F("arrived") || id == "arrived", preview = id == "nav" && !lost && !arrived;
            bool follow = id == "follow" || (confirm && F("mapFollow"));
            if (!state.VerifiedPark)
            {
                if (detail is "search" or "itinerary") detail = "";
                placeQuery = "";
                returnToResults = false;
                zoom = 1;
                mapPan = Vector2.zero;
            }
            if (preview && detail == "search" && state.VerifiedPark) { DestinationSearch(p); return; }
            const float mapX = 178, top = 89, mapW = 1028, height = 448;
            GroundMap(p, mapX, top, mapW, height, preview || F("guide") || arrived, follow, !confirm);
            var card = SurfaceCard(p, 1224, top, 637, height, true);

            if (confirm)
            {
                Glyph(card, 30, 27, 40, "nav", Aqua);
                bool armTiming = state.RouteToTimingConfirmation;
                Kicker(card, 88, 30, 480, armTiming ? "CLOSED COURSE" : "ROUTE GUIDANCE");
                Text(card, 27, 99, 579, 88, armTiming ? "Arm lap timing?" : "End guidance?", 59, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 32, 197, 571, 51, state.Destination.Name, 32, Ink, true);
                Text(card, 32, 249, 571, 57, armTiming ? "Arming ends guidance to this destination." : "Turn prompts will clear on both displays.", 24, Muted);
                Key(card, 30, 343, 282, 73, "Keep route", "Keep route", "nav", Control.Primary);
                Key(card, 324, 343, 281, 73, "End route", armTiming ? "End route & arm" : "End route", armTiming ? "timer" : null);
                return;
            }
            if (detail == "itinerary" && !lost && state.VerifiedPark)
            {
                RouteItinerary(card);
                return;
            }
            string glyph = lost ? "signal" : arrived ? "flag" : preview ? "pin" : ManoeuvreGlyph(V("nextTurn"));
            Color tint = lost ? Amber : arrived ? Road : Aqua;
            var indicator = Panel(card, 28, 23, 55, 55, A(tint, .12f), 10);
            var symbol = Glyph(indicator, 12, 12, 31, glyph, tint);
            if (!lost && !arrived && !preview)
            {
                readings.Add(() => {
                    string next = ManoeuvreGlyph(V("nextTurn"));
                    if (next != glyph) { glyph = next; symbol.image = Load("Studio/" + glyph); }
                });
            }
            Kicker(card, 98, 34, 500, lost ? "GPS SIGNAL LOST" : arrived ? "DESTINATION REACHED" : preview ? "ROUTE PREVIEW" : "NEXT MANOEUVRE");
            string destination = state.Destination.Name;
            Live(card, 26, 95, 586, 96, () => lost ? (F("guide") ? "Guidance paused" : "Position unavailable") : arrived || preview ? destination : V("nextTurn"),
                63, Ink, true, TextAnchor.MiddleLeft, true);
            var location = Live(card, 30, 194, 580, 43, () => lost ?
                (state.LastValidFixUtc.HasValue ? "Last known position · " + state.LastFixTime : "Waiting for the first position fix") :
                arrived || preview ? state.Destination.Area : V("leg"), 27, Muted);
            if (lost) location.name = "Last GPS fix";
            Panel(card, 30, 254, 575, 1, Line);
            if (lost)
            {
                Text(card, 31, 272, 574, 44, "Waiting for a location fix", 28, Ink, true);
                if (F("guide")) Key(card, 31, 344, 282, 73, "End route", "End route", null);
                return;
            }
            if (arrived)
            {
                Text(card, 31, 268, 574, 53, state.VerifiedPark ? "Route complete" : "Park to review the trip", 29, Ink, true);
                bool circuit = state.Destination == GroundsStop.Places[0];
                Key(card, 30, 343, 279, 73, circuit ? "Open track preparation" : "View completed trip", circuit ? "Track prep" : "View trip",
                    circuit ? "track" : "trip", Control.Primary, null, state.VerifiedPark);
                Key(card, 322, 343, 283, 73, "New destination", "New route", "map", Control.Soft, () => {
                    dispatch("New destination"); Refresh(); placeQuery = ""; returnToResults = false; OpenDetail("search");
                }, state.VerifiedPark);
                return;
            }
            if (preview)
            {
                Text(card, 31, 262, 269, 66, V("routeDistance"), 39, Ink, true, TextAnchor.MiddleLeft, true);
                Key(card, 300, 266, 306, 61, "Route details", "Itinerary", "list", Control.Ghost, () => OpenDetail("itinerary"), state.VerifiedPark);
                bool canStart = state.VerifiedPark && V("session") != "Armed" && V("session") != "Timing";
                if (!canStart)
                {
                    string reason = !F("core") ? "Vehicle data unavailable" : !state.VerifiedPark ? "Select Park to plan a route" : "End lap timing to start guidance";
                    Text(card, 31, 345, 574, 71, reason, 27, Muted);
                    return;
                }
                Key(card, 30, 343, 283, 73, "Start route", "Start guidance", "nav", Control.Primary, () => {
                    returnToResults = false; dispatch("Start route");
                });
                string idSearch = returnToResults ? "Route back to results" : "Search places";
                Key(card, 325, 343, 280, 73, idSearch, returnToResults ? "Results" : "Search places",
                    returnToResults ? "back" : "map", Control.Soft, () => {
                        if (!returnToResults) placeQuery = "";
                        returnToResults = false; OpenDetail("search");
                    });
                return;
            }
            Live(card, 30, 260, 573, 49, () => destination, 29, Ink, true);
            Live(card, 31, 307, 571, 35, () => V("dRoute") + " remaining", 23, Muted);
            Key(card, 30, 351, 283, 68, follow ? "Overview" : "Follow", follow ? "Overview" : "Follow car",
                follow ? "map" : "locate", follow ? Control.Selected : Control.Soft);
            Key(card, 325, 351, 280, 68, "End route", "End route", null, Control.Ghost);
        }

        static string ManoeuvreGlyph(string nextTurn) =>
            nextTurn.StartsWith("Right", StringComparison.Ordinal) ? "routeRight" :
            nextTurn.StartsWith("Left", StringComparison.Ordinal) ? "routeLeft" : "flag";

        void RouteItinerary(VisualElement card)
        {
            Kicker(card, 32, 24, 275, "ITINERARY");
            Key(card, 378, 17, 225, 59, "Close route details", "Route", "back", Control.Ghost, () => OpenDetail(""));
            Text(card, 27, 80, 575, 68, state.Destination.Name, 48, Ink, true, TextAnchor.MiddleLeft, true);
            var legs = grounds.legs;
            double distance = 0;
            for (int i = 0; i < state.Destination.Legs; i++)
            {
                distance += legs[i].metres;
                bool last = i == state.Destination.Legs - 1;
                float y = 170 + i * 84;
                Glyph(card, 32, y + 10, 32, last ? "flag" : i == 0 ? "routeRight" : "routeLeft", last ? Road : Aqua);
                Text(card, 84, y, 401, 53, last ? state.Destination.Area : i == 0 ? "Circuit Approach" : "North paddock", 26, Ink, true);
                Text(card, 475, y, 127, 53, state.RouteDistance(distance), 22, Muted, false, TextAnchor.MiddleRight);
                if (!last) Panel(card, 83, y + 65, 519, 1, Line);
            }
        }
        void EndGuidance(VisualElement p) => Navigation(p, "endRoute");
    }
}
