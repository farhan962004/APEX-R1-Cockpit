using System;
using System.Collections.Generic;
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
        static readonly List<(double metres, Vector2 point)> surveyVertices=new List<(double,Vector2)>();
        float zoom=1;
        float pendingMapZoom = 1;
        Vector2 mapPan;
        string placeQuery = "";
        string placeScope = "All places";
        bool returnToResults;
        internal void ResetPresentationView()
        {
            zoom=1;pendingMapZoom=1;mapPan=Vector2.zero;detail="";placeQuery="";placeScope="All places";returnToResults=false;
            musicNumberKeys=false;musicTouchKeys=false;
            ResetHomePages();
            SetClimateTab(false);
            if(simLayer!=null)SetSimOpen(false);
            RequestLayout();
        }
        internal float MapZoom=>zoom;
        internal Vector2 MapPan=>mapPan;
        static Vector2 XY(RoutePoint p)=>new Vector2(p.x,p.y);
        static void LoadGrounds()
        {
            if(grounds!=null)return;
            grounds=JsonUtility.FromJson<GroundsRoute>(Resources.Load<TextAsset>("R1/Studio/grounds-route").text);
            double start=0;
            foreach(var leg in grounds.legs)
            {
                float length=0, covered=0;
                for(int i=1;i<leg.points.Length;i++)length+=Vector2.Distance(XY(leg.points[i-1]),XY(leg.points[i]));
                for(int i=1;i<leg.points.Length;i++)
                {
                    covered+=Vector2.Distance(XY(leg.points[i-1]),XY(leg.points[i]));
                    surveyVertices.Add((start+leg.metres*covered/length,XY(leg.points[i])));
                }
                start+=leg.metres;
            }
        }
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
            LoadGrounds();
            double routeStart=state.RouteOrigin, routeEnd=state.Destination.Metres;
            bool overview = miniature && !follow && (F("park") || F("arrived")) && !F("gpsLost");
            bool trackVehicle = follow || (miniature && !overview);
            var clip = Panel(p, x, y, w, h, C("#172122"), miniature ? 14 : 0);
            clip.name = overview ? "Route overview viewport" : trackVehicle ? "Route follow viewport" : "Route map viewport";
            clip.style.overflow = Overflow.Hidden;
            float z = Mathf.Max(w / 1120, h / 510) * (follow ? 1.52f : miniature ? 1 : zoom);
            float scaleY = z;
            float carSize = miniature ? Mathf.Clamp(h * .17f, 26, 41) : 46;
            float flagSize = miniature ? Mathf.Clamp(h * .11f, 16, 23) : 24 * z;
            Vector2 overviewOffset = Vector2.zero;
            if (overview)
            {
                Vector2 origin=VehiclePosition(routeStart,out _),endPoint=VehiclePosition(routeEnd,out _);
                Vector2 min=Vector2.Min(origin,endPoint),max=Vector2.Max(origin,endPoint);
                foreach(var vertex in surveyVertices)
                    if(vertex.metres>Math.Min(routeStart,routeEnd) && vertex.metres<Math.Max(routeStart,routeEnd))
                    {
                        min=Vector2.Min(min,vertex.point);
                        max=Vector2.Max(max,vertex.point);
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
            void StrokeRoad(Painter2D pen,double from,double to)
            {
                if(to<=from)return;
                pen.BeginPath();pen.MoveTo(Project(VehiclePosition(from,out _)));
                foreach(var vertex in surveyVertices)
                    if(vertex.metres>from && vertex.metres<to)pen.LineTo(Project(vertex.point));
                pen.LineTo(Project(VehiclePosition(to,out _)));pen.Stroke();
            }
            var canvas = Box(clip, 0, 0, w, h);
            var plane = Box(canvas, 0, 0, 1120 * z, 510 * scaleY);
            if (!miniature && !Mathf.Approximately(pendingMapZoom, 1))
            {
                float initialScale = pendingMapZoom, elapsed = 0;
                pendingMapZoom = 1;
                canvas.style.scale = new Scale(Vector3.one * initialScale);
                animation.Add(dt => {
                    if (elapsed >= .21f) return;
                    elapsed = Reduced ? .21f : Mathf.Min(.21f, elapsed + dt);
                    float remaining = 1 - elapsed / .21f;
                    canvas.style.scale = new Scale(Vector3.one * (1 + (initialScale - 1) * remaining * remaining * remaining));
                });
            }
            if (overview)
            {
                Picture(plane, 0, -30 * scaleY, 1120 * z, 570 * scaleY, "Studio/grounds-overview", Color.white, ScaleMode.StretchToFill);
                if (w > 600)
                {
                    void MapName(Vector2 surveyPoint, float width, string text, float size, Color ink)
                    {
                        var position = Project(surveyPoint);
                        var local = position + overviewOffset;
                        if (local.x > 3 && local.x + width < w - 3 && local.y > 3 && local.y + 19 < h - 3)
                            Text(plane, position.x, position.y, width, 19, text, size, ink, true);
                    }
                    MapName(P(374, 384), 156, "WILLOW CREEK", h > 180 ? 15 : 12, C("#94aaa9"));
                    if (h > 180) MapName(P(902, 403), 100, "EAST BANK", 13, C("#9faea4"));
                }
            }
            else Picture(plane, 0, 0, 1120*z, 510*z, "Studio/grounds", Color.white, ScaleMode.StretchToFill);
            if (active && routeEnd>routeStart && state.OnMappedRoadNetwork)
            {
                Drawing(plane, 0, 0, 1120*z, 510*scaleY, pen =>
                {
                    foreach (float stroke in new[] { 9f, 5.5f })
                    {
                        pen.strokeColor = stroke > 6 ? C("#142929") : F("gpsLost") || !F("guide") && !F("arrived") ? C("#92a6a7") : Aqua;
                        pen.lineWidth = overview ? Mathf.Clamp(stroke * z, stroke * .56f, stroke) : stroke * z;
                        pen.lineJoin = LineJoin.Round; pen.lineCap = LineCap.Round;
                        StrokeRoad(pen,routeStart,routeEnd);
                    }
                    if (!miniature)
                    {
                        double junctionMetres=0;
                        for (int li = 0; li < state.Destination.Legs - 1; li++)
                        {
                            junctionMetres+=grounds.legs[li].metres;
                            if(junctionMetres<=routeStart)continue;
                            var points = grounds.legs[li].points;
                            Vector2 junction = MapPoint(points[points.Length - 1]);
                            Arc(pen, junction.x, junction.y, 6*z, 0, 360, C("#1b3137"), 6*z);
                            Arc(pen, junction.x, junction.y, 6*z, 0, 360, F("gpsLost") ? Muted : Ink, 2*z);
                        }
                    }
                }).name="Survey route line";
            }
            var destination = grounds.legs[state.Destination.Legs - 1].points;
            Vector2 end = MapPoint(destination[destination.Length - 1]);
            var flag = Drawing(plane, end.x - 2, end.y - flagSize - 2, flagSize + 4, flagSize + 4, pen =>
            {
                Stroke(pen, Ink, Mathf.Max(1.6f, flagSize * .117f), P(2, flagSize + 2), P(2, 2));
                Shape(pen, Road, P(3, 2), P(flagSize + 2, 2), P(flagSize * .71f + 2, flagSize * .39f + 2), P(3, flagSize * .39f + 2));
            });
            flag.name = "Destination map flag";
            bool canPick = interactive && !miniature && state.Scene == "nav" && state.VerifiedPark &&
                state.PositionAvailable && !F("guide");
            if (canPick) flag.style.display = DisplayStyle.None;
            if (!miniature && active && !canPick)
            {
                var caption = Panel(plane, end.x - 206, end.y - flagSize - 31, 196, 34, A(Base, .88f), 6);
                Text(caption, 5, 0, 186, 32, state.Destination.Name, 19, Ink, true, TextAnchor.MiddleCenter);
            }
            if(active&&!miniature && F("guide")){
                var covered=Drawing(plane,0,0,1120*z,510*z,pen=>{
                    pen.strokeColor=C("#64848a");pen.lineWidth=4*z;pen.lineJoin=LineJoin.Round;
                    StrokeRoad(pen,routeStart,state.RouteMetres);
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
            bool hasMapFix = state.OnMappedRoadNetwork && (state.PositionAvailable || state.LastValidFixUtc.HasValue);
            if (!hasMapFix) marker.style.display = DisplayStyle.None;
            var fixLabel = !miniature && hasMapFix ? Text(plane, 0, 0, 97, 31,
                state.PositionAvailable ? "R1" : "Last fix", 18, state.PositionAvailable ? Ink : Amber, true) : null;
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
                if (fixLabel != null)
                {
                    fixLabel.style.left = point.x + carSize * .57f;
                    fixLabel.style.top = point.y - 16;
                }
                marker.style.rotate = new Rotate(new Angle(Mathf.Atan2(dir.y * scaleY, dir.x * z) * Mathf.Rad2Deg + 90, AngleUnit.Degree));
            }
            Position(0);animation.Add(dt=>Position(1-Mathf.Exp(-dt*10)));
            if (interactive && state.VerifiedPark && !follow)
            {
                var pad = Box(canvas, 0, 0, w, h);
                pad.name = "Map surface";
                pad.pickingMode = PickingMode.Position;
                if (canPick)
                {
                    var places = Box(pad, 0, 0, 1120 * z, 510 * scaleY);
                    void PositionPlaces() { places.style.left = cameraOffset.x; places.style.top = cameraOffset.y; }
                    PositionPlaces();
                    animation.Add(_ => PositionPlaces());
                    foreach (var stop in GroundsStop.Places)
                    {
                        var targetStop = stop;
                        var points = grounds.legs[stop.Legs - 1].points;
                        Vector2 point = MapPoint(points[points.Length - 1]);
                        bool selected = stop == state.Destination;
                        float badgeW = stop == GroundsStop.Places[0] ? 202 : 191;
                        var hit = Touch(places, point.x - badgeW + 23, point.y - 62, badgeW, 65, "Map pin " + stop.Name,
                            () => SelectMapPlace(targetStop), Control.Overlay, true, 9);
                        hit.userData = stop;
                        var plaque = Panel(hit, 0, 0, badgeW, 44, selected ? C("#334144") : C("#162427"), 8);
                        Border(plaque, selected ? Road : C("#60797c"));
                        Glyph(plaque, 10, 11, 23, stop == GroundsStop.Places[0] ? "flag" : "pin", selected ? Road : Aqua);
                        Text(plaque, 41, 0, badgeW - 45, 43, stop.Name, 21, Ink, true, TextAnchor.MiddleLeft, true);
                        Drawing(hit, badgeW - 32, 41, 18, 23, pen => {
                            Stroke(pen, selected ? Road : Aqua, 2, P(9, 0), P(9, 16));
                            Arc(pen, 9, 18, 3, 0, 360, selected ? Road : Aqua, 4);
                        });
                    }
                }
                int pointer = -1;
                bool dragging = false;
                Vector2 start = Vector2.zero, origin = Vector2.zero;
                Button pressedPin = null;
                pad.RegisterCallback<PointerDownEvent>(ev => {
                    if (pointer != -1 || ev.button != 0) return;
                    pointer = ev.pointerId; start = pad.WorldToLocal(ev.position); origin = mapPan; dragging = false;
                    var target = ev.target as VisualElement;
                    while (target != null && target != pad && !(target is Button)) target = target.parent;
                    pressedPin = target as Button;
                    pad.CapturePointer(pointer); ev.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
                pad.RegisterCallback<PointerMoveEvent>(ev => {
                    if (ev.pointerId != pointer) return;
                    Vector2 distance = pad.WorldToLocal(ev.position) - start;
                    dragging |= distance.sqrMagnitude >= 144;
                    if (dragging) { mapPan = origin + distance; Position(1); }
                    ev.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
                pad.RegisterCallback<PointerUpEvent>(ev => {
                    if (ev.pointerId != pointer) return;
                    var chosen = !dragging && pressedPin != null && pressedPin.worldBound.Contains(ev.position)
                        ? pressedPin.userData as GroundsStop : null;
                    pointer = -1; pressedPin = null;
                    if (pad.HasPointerCapture(ev.pointerId)) pad.ReleasePointer(ev.pointerId);
                    if (chosen != null) SelectMapPlace(chosen);
                    ev.StopImmediatePropagation();
                }, TrickleDown.TrickleDown);
                pad.RegisterCallback<PointerCaptureOutEvent>(_ => { pointer = -1; pressedPin = null; });
                pad.RegisterCallback<WheelEvent>(ev => {
                    if (pointer >= 0 || Mathf.Abs(ev.delta.y) < .01f) return;
                    float next = Mathf.Clamp(zoom + (ev.delta.y < 0 ? .5f : -.5f), 1, 2.5f);
                    if (Mathf.Approximately(next, zoom)) return;
                    Vector2 anchor = pad.WorldToLocal(ev.mousePosition) - new Vector2(w, h) * .5f;
                    mapPan = anchor + (mapPan - anchor) * (next / zoom);
                    ChangeMapZoom(next);
                    ev.StopPropagation();
                });
                Round(clip, w - 81, 19, 60, "Zoom in", "plus", () => ChangeMapZoom(Mathf.Min(2.5f, zoom + .5f)), zoom < 2.5f);
                Round(clip, w - 81, 89, 60, "Zoom out", "minus", () => ChangeMapZoom(Mathf.Max(1, zoom - .5f)), zoom > 1);
                var centre = Round(clip, w - 81, 159, 60, "Recenter map", "locate", () => { mapPan = Vector2.zero; ChangeMapZoom(1); });
                Show(centre, () => zoom > 1 || mapPan.sqrMagnitude > 4);
            }
            if(miniature)return;
            var north=Panel(clip,18,16,66,49,C("#202c2e"),10);Glyph(north,8,14,21,"compass",Ink);Text(north,35,2,28,43,"N",17,Ink,true);
            float length=0;foreach(var leg in grounds.legs)for(int i=1;i<leg.points.Length;i++)length+=Vector2.Distance(XY(leg.points[i-1]),XY(leg.points[i]));
            int metres=z>1.45f?50:100;float bar=metres*length/2400*z;
            var scale=Panel(clip,w-180,h-48,160,34,C("#182425"),5);
            Panel(scale,12,19,bar,2,Muted);
            Text(scale,24+bar,0,78,34,state.NavigationDistance(metres),15,Muted,true).name="Map distance scale";
        }
        void ChangeMapZoom(float value)
        {
            pendingMapZoom = Reduced ? 1 : zoom / value;
            zoom = value;
            RequestLayout();
        }

        void SelectMapPlace(GroundsStop stop)
        {
            if (!state.PositionAvailable || !state.SelectDestination(stop)) return;
            returnToResults = detail == "search";
            OpenDetail("");
        }

        void StartPlaceSearch()
        {
            placeQuery="";placeScope="All places";returnToResults=false;
            OpenDetail("search");
        }

        bool TryMediaMapBack()
        {
            if (state.Scene == "nav" && detail == "typing")
            {
                OpenDetail("search");
                return true;
            }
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
                if (detail is "search" or "typing" or "itinerary") detail = "";
                placeQuery = "";
                returnToResults = false;
                zoom = 1;
                mapPan = Vector2.zero;
            }
            if (preview && (detail == "search" || detail == "typing") && state.VerifiedPark) { DestinationSearch(p); return; }
            const float mapX = 146, top = 69, mapW = 1135, cardW = 639;
            float height = F("alerts") ? 483 : 539;
            GroundMap(p, mapX, top, mapW, height, preview || F("guide") || arrived, follow, !confirm);
            bool canSearch = state.VerifiedPark && V("session") != "Armed" && V("session") != "Timing";
            if (preview && detail != "itinerary" && canSearch)
            {
                var search = Touch(p, mapX + 96, top + 13, 321, 58, "Search places", StartPlaceSearch, Control.Soft, true, 10);
                search.style.backgroundColor = C("#1b292a");
                Border(search, C("#71847b"));
                MusicMark(search, 17, 15, 27, "search", Aqua);
                Text(search, 61, 0, 242, 57, "Find a place", 26, Ink, true);
            }
            else
            {
                var atlas = Panel(p, mapX + 94, top + 16, 293, 49, A(Base, .91f), 8);
                Glyph(atlas, 12, 14, 22, "layers", Aqua);
                Text(atlas, 47, 0, 232, 48, "APEX Test Grounds", 20, Ink, true);
            }
            var card = Panel(p, mapX + mapW, top, cardW, height, C("#142027"));
            Panel(card, 0, 0, 1, height, C("#637477"));
            float buttonY = height - 91;

            if (confirm)
            {
                bool armTiming = state.RouteToTimingConfirmation, manual = armTiming && state.ManualTimingStart;
                TileLabel(card, 33, 33, 575, armTiming ? "Track preparation" : "Navigation", armTiming ? "flag" : "nav", armTiming ? Track : Aqua);
                Text(card, 31, 107, 576, 94, manual ? "Start timer now?" : armTiming ? "Arm rolling start?" : "End guidance?", 64, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 35, 220, 565, 51, state.Destination.Name, 31, Ink, true);
                Text(card, 35, 275, 567, 60, manual ? "Starting the clock ends this road route." : armTiming ? "Arming ends this road route." : "Directions will close on both displays.", 25, Muted);
                Key(card, 31, buttonY, 276, 67, "Keep route", "Keep route", "nav", Control.Primary);
                Key(card, 320, buttonY, 285, 67, "End route", manual ? "End & start timer" : armTiming ? "End route & arm" : "End route", armTiming ? "timer" : null);
                return;
            }
            if (detail == "itinerary" && !lost && state.VerifiedPark)
            {
                RouteItinerary(card);
                return;
            }

            string glyph = lost ? "signal" : arrived ? "flag" : preview ? "pin" : ManoeuvreGlyph(V("nextTurn"));
            Color tint = lost ? Amber : arrived ? Road : Aqua;
            string role = lost ? "GPS SIGNAL" : arrived ? "ARRIVAL" : preview ? "ROUTE PREVIEW" : "NEXT MANOEUVRE";
            var mast = Panel(card, 1, 0, cardW - 1, 217, lost ? C("#2d2820") : preview ? C("#1b2d34") : C("#1d343d"));
            Kicker(mast, 32, 24, 565, role);
            if(preview && state.CanSaveDestination)
            {
                bool saved=state.SavedDestination(state.Destination);
                var save=Touch(mast,439,14,165,52,"Save road destination",()=>dispatch("Save road destination"),Control.Overlay);
                PhoneStar(save,9,13,25,saved?Road:Muted,saved);
                Text(save,49,0,108,50,saved?"Saved":"Save",22,saved?Road:Ink,true);
                save.tooltip=saved?"Remove from saved places":"Save this destination";
            }
            if(!lost && !arrived && !preview)
                Live(mast,395,22,208,35,()=>state.RouteStepCaption,20,Muted,true,TextAnchor.MiddleRight).name="Roadbook step";
            var icon = Panel(mast, 32, 87, 78, 78, A(tint, .10f), 13);
            var symbol = Glyph(icon, 16, 16, 46, glyph, tint);
            if (!lost && !arrived && !preview)
            {
                readings.Add(() => {
                    string next = ManoeuvreGlyph(V("nextTurn"));
                    if (next != glyph) { glyph = next; symbol.image = Load("Studio/" + glyph); }
                });
            }
            Live(mast, 129, 65, 485, 87, () => lost ? (F("guide") ? "Guidance paused" : "GPS unavailable") :
                arrived || preview ? state.Destination.Name : V("nextTurn"), 55, Ink, true, TextAnchor.MiddleLeft, true).name = "Roadbook instruction";
            var location = Live(mast, 132, 149, 475, 42, () => lost ?
                (state.LastValidFixUtc.HasValue ? "Last fix  " + state.LastFixTime : "Waiting for a position fix") :
                arrived || preview ? state.Destination.Area : state.NextRoadCue, 25, Muted);
            if (lost) location.name = "Last GPS fix";
            Panel(card, 1, 217, cardW - 1, 2, A(tint, .60f));
            if (lost)
            {
                Text(card, 35, 254, 560, 55, F("guide") ? state.Destination.Name : "No current position", 33, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 36, 315, 568, 50, F("guide") ? "Guidance resumes with a fresh fix." : "Waiting for a new GPS fix.", 24, Muted);
                if (F("guide")) Key(card, 31, buttonY, 275, 67, "End route", "End route", null);
                return;
            }
            if (arrived)
            {
                Text(card, 33, 255, 570, 60, state.VerifiedPark ? "Route complete" : "Park to review", 42, Ink, true, TextAnchor.MiddleLeft, true);
                Text(card, 35, 321, 566, 43, state.RouteDistance(state.PlannedMetres)+" route", 25, Muted).name="Arrival route distance";
                bool circuit = state.Destination == GroundsStop.Places[0];
                Key(card, 31, buttonY, 277, 67, circuit ? "Open track preparation" : "View completed trip", circuit ? "Track prep" : "View trip",
                    circuit ? "flag" : "trip", Control.Primary, null, state.VerifiedPark);
                Key(card, 322, buttonY, 283, 67, "New destination", "New route", "map", Control.Soft, () => {
                    dispatch("New destination"); Refresh(); StartPlaceSearch();
                }, state.VerifiedPark);
                return;
            }
            if (preview)
            {
                Text(card, 35, 228, 300, 35, "From your position", 22, Muted);
                Text(card, 32, 257, 303, 66, state.ForwardRouteIssue.Length==0?state.RouteDistance(state.PlannedMetres):"—", 52, Ink, true, TextAnchor.MiddleLeft, true);
                Key(card, 356, 247, 251, 65, "Route details", "Itinerary", "trip", Control.Ghost, () => OpenDetail("itinerary"), state.VerifiedPark && state.ForwardRouteIssue.Length==0);
                bool canStart = canSearch && state.ForwardRouteIssue.Length==0;
                if(canStart)
                {
                    Text(card,35,325,570,51,state.PreviewFirstStep,23,Muted).name="Preview first step";
                }
                else
                {
                    string reason = !F("core") ? "Vehicle data unavailable" : !state.VerifiedPark ? "Select Park to plan a route" :
                        state.ForwardRouteIssue.Length!=0 ? state.ForwardRouteIssue : "End lap timing to start guidance";
                    Text(card, 35, buttonY - 62, 567, 50, reason, 24, Amber);
                }
                Key(card, 31, buttonY, returnToResults ? 280 : 574, 67, "Start route", "Start guidance", "nav", Control.Primary, () => {
                    returnToResults = false; dispatch("Start route");
                }, canStart);
                if (returnToResults)
                    Key(card, 322, buttonY, 283, 67, "Route back to results", "Results", "back", Control.Soft, () => {
                        returnToResults = false; OpenDetail("search");
                    }, canSearch);
                return;
            }
            Text(card,34,236,state.VerifiedPark?377:568,52,state.Destination.Name,30,Ink,true);
            if(state.VerifiedPark)
                Key(card,407,232,203,61,"Route details","Itinerary","list",Control.Ghost,()=>OpenDetail("itinerary"));
            const float progressWidth = cardW - 72;
            var rail = Panel(card, 35, 308, progressWidth, 5, C("#40565a"), 2);
            var travelled = Panel(rail, 0, 0, 0, 5, Aqua, 2);
            readings.Add(() => travelled.style.width = progressWidth * state.RouteProgress);
            double distance = 0;
            for (int i = 0; i < state.Destination.Legs - 1; i++)
            {
                distance += grounds.legs[i].metres;
                if(distance>state.RouteOrigin && state.PlannedMetres>0)
                    Panel(rail,progressWidth*(float)((distance-state.RouteOrigin)/state.PlannedMetres),-2,3,9,C("#e0ebdf"),1);
            }
            Live(card, 34, 328, 567, 45, () => state.NavigationDistance(Math.Max(0,state.Destination.Metres-state.RouteMetres))+" remaining", 26, Muted);
            Key(card, 31, buttonY, 280, 67, follow ? "Overview" : "Follow", follow ? "Overview" : "Follow car",
                follow ? "map" : "locate", follow ? Control.Selected : Control.Soft);
            Key(card, 322, buttonY, 283, 67, "End route", "End route", null, Control.Ghost);
        }

        static string ManoeuvreGlyph(string nextTurn) =>
            nextTurn.StartsWith("Right", StringComparison.Ordinal) ? "routeRight" :
            nextTurn.StartsWith("Left", StringComparison.Ordinal) ? "routeLeft" : "flag";

        void RouteItinerary(VisualElement card)
        {
            Kicker(card, 32, 24, 275, "ITINERARY");
            Key(card, 378, 17, 225, 59, "Close route details", "Map", "back", Control.Ghost, () => OpenDetail(""));
            Text(card, 27, 80, 575, 68, state.Destination.Name, 48, Ink, true, TextAnchor.MiddleLeft, true);
            var legs = grounds.legs;
            double distance = 0;
            int row=0;
            bool navigating=F("guide"),markedNext=false;
            for (int i = 0; i < state.Destination.Legs; i++)
            {
                distance += legs[i].metres;
                if(distance<=state.RouteOrigin)continue;
                bool last = i == state.Destination.Legs - 1;
                float y = 170 + row++ * 84;
                bool passed=navigating && distance<=state.RouteMetres;
                bool next=navigating && !passed && !markedNext;
                if(next)markedNext=true;
                Glyph(card,32,y+10,32,passed?"check":last?"flag":i==0?"routeRight":"routeLeft",passed?Muted:last?Road:Aqua);
                Text(card,84,y,393,53,state.RoadStepName(i),25,passed?Muted:Ink,true);
                string remaining=passed?"Passed":state.RouteDistance(distance-(navigating?state.RouteMetres:state.RouteOrigin));
                Text(card,455,y,148,53,remaining,22,next?Aqua:Muted,next,TextAnchor.MiddleRight).name="Itinerary distance "+i;
                if(next)Panel(card,16,y+13,3,29,Aqua,1);
                if (!last) Panel(card, 83, y + 65, 519, 1, Line);
            }
        }
        void EndGuidance(VisualElement p) => Navigation(p, "endRoute");
    }
}
