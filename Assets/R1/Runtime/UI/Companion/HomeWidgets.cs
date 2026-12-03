using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        VisualElement HomeTile(VisualElement parent, float x, float y, float w, float h, bool lead = false)
        {
            var tile = SurfaceCard(parent, x, y, w, h, lead);
            tile.style.overflow = Overflow.Hidden;
            return tile;
        }

        void TileTarget(VisualElement tile, float width, float height, string id, string title, Action action)
        {
            var target = Touch(tile, 1, 1, width - 2, height - 2, id, action, Control.Overlay, true, 10);
            target.tooltip = title;
        }

        static void TileLabel(VisualElement tile, float x, float y, float width, string name, string glyph, Color accent)
        {
            Glyph(tile, x, y + 5, 24, glyph, accent);
            Text(tile, x + 36, y, width - 36, 33, name, 20, Muted, true);
        }

        static void TileLink(VisualElement tile, float right, float y, string action)
        {
            const float width = 210;
            Text(tile, right - width - 28, y, width, 40, action, 23, Ink, true, TextAnchor.MiddleRight);
            Glyph(tile, right - 18, y + 11, 18, "chevron", Muted);
        }

        void HomeDepartureCard(VisualElement parent,float x,float y,float w,float h)
        {
            var tile=Panel(parent,x,y,w,h,C("#141a1a"),13);
            tile.style.overflow=Overflow.Hidden;
            const float telemetry=78;
            float imageHeight=h-telemetry;
            var car=Picture(tile,0,0,w,imageHeight,R1CabinArtwork.Exterior,Color.white,w/imageHeight>=3?ScaleMode.ScaleAndCrop:ScaleMode.ScaleToFit);
            car.name="R1 departure photograph";
            Text(tile,32,21,442,34,F("trackMode")?"V8  /  TRACK":"V8  /  ROAD",21,C("#d8ddce"),true);
            Text(tile,27,57,455,125,"R1",118,Ink,true,TextAnchor.MiddleLeft,true);
            string mode=F("trackMode")?"Track":"Road";
            Panel(tile,32,imageHeight-70,29,3,Accent,1);
            var status=Live(tile,31,imageHeight-62,455,48,()=>state.Starting?"Starting V8":F("engine")?"Engine running  ·  "+mode:"Engine off  ·  Park",30,Ink,true);
            status.name="Home departure state";
            Panel(tile,0,imageHeight,w,telemetry,C("#151d1e"));
            Panel(tile,0,imageHeight,w,1,C("#516057"));
            Text(tile,30,imageHeight+8,120,28,"Fuel",19,Muted);
            Live(tile,29,imageHeight+31,114,39,()=>F("core")?V("fuel"):"—",34,Ink,true,TextAnchor.MiddleLeft,true);
            for(int i=0;i<8;i++)
            {
                int cell=i;
                var bar=Panel(tile,142+i*13,imageHeight+32,9,12,C("#414a45"),1);
                readings.Add(()=>bar.style.backgroundColor=F("core") && Reading(V("fuel"))>12.5f*cell ?
                    F("lowFuel")?Amber:Accent:C("#414a45"));
            }
            Panel(tile,270,imageHeight+16,1,46,Line);
            var metricName=Text(tile,299,imageHeight+8,232,28,"",19,Muted);
            var metricValue=Text(tile,298,imageHeight+31,217,39,"",34,Ink,true,TextAnchor.MiddleLeft,true);
            bool showedSpeed=false;
            string previousSample=null;
            void PresentMetric()
            {
                bool showSpeed=HomeShowsOilSequence();
                string sample=!F("core")?"—":showSpeed?V("rpm"):!F("oilUnknown")?V("oilTemp"):"—";
                if(showedSpeed==showSpeed && previousSample==sample)return;
                showedSpeed=showSpeed;previousSample=sample;
                metricName.text=showSpeed?"Engine speed":"Oil temperature";
                metricValue.text=showSpeed?sample+" rpm":sample;
            }
            PresentMetric();animation.Add(_=>PresentMetric());
            TileLink(tile,w-30,imageHeight+20,"Vehicle status");
            var statusLink=Touch(tile,1,imageHeight+1,w-2,telemetry-2,"Home vehicle",()=>dispatch("Vehicle"),Control.Overlay,true,8);
            statusLink.tooltip="Open vehicle status";
        }

        void HomeActiveGuidance(VisualElement parent, float w, float h)
        {
            var tile = HomeTile(parent, 0, 0, w, h, true);
            const float pane = 667;
            bool lost = !state.PositionAvailable, arrived = F("arrived");
            GroundMap(tile, pane - 7, 1, w - pane + 6, h - 2, true, !lost && !arrived && !state.VerifiedPark, false, true);
            var sign=Panel(tile,0,0,pane,h,C("#19292b"));
            Panel(sign,pane-2,0,2,h,C("#556963"));
            Color accent = lost ? Amber : arrived ? Road : Aqua;
            Panel(sign,0,0,9,h,accent);
            Text(sign,32,17,pane-64,35,lost?"POSITION SIGNAL":arrived?"ARRIVAL":"NEXT MANOEUVRE",20,accent,true,TextAnchor.MiddleLeft,false,1.1f);
            Panel(sign,32,61,pane-68,1,C("#49605c"));
            var marker=Panel(sign,32,86,104,104,C("#273a38"),13);
            var glyph=Glyph(marker,16,16,72,lost?"signal":arrived?"flag":ManoeuvreGlyph(V("nextTurn")),accent);
            string lastGlyph = "";
            readings.Add(() => {
                string key = lost ? "signal" : arrived ? "flag" : ManoeuvreGlyph(V("nextTurn"));
                if (lastGlyph != key) { glyph.image = Load("Studio/" + key); lastGlyph = key; }
            });
            Live(sign,156,73,pane-182,82,()=>lost?"GPS unavailable":arrived?"Arrived":V("nextTurn"),
                59,Ink,true,TextAnchor.MiddleLeft,true).name="Home guidance instruction";
            Live(sign,159,154,pane-185,43,()=>lost?state.LastValidFixUtc.HasValue?
                "Last fix  "+state.LastFixTime:"Waiting for a position":V("leg"),27,Muted);
            float footer=h-109;
            Panel(sign,9,footer,pane-11,109,C("#162324"));
            Panel(sign,32,footer,pane-68,1,C("#53675f"));
            Glyph(sign,32,footer+21,23,"flag",Road);
            Text(sign,70,footer+10,pane-240,52,state.Destination.Name,29,Ink,true);
            Text(sign,pane-207,footer+5,172,24,lost?"Position":arrived?"Route":"Remaining",17,Muted,false,TextAnchor.MiddleRight);
            Live(sign,pane-207,footer+30,172,36,()=>lost?"Last fix":arrived?"Complete":V("dRoute"),26,lost?Amber:Ink,true,TextAnchor.MiddleRight);
            var rail=Panel(sign,34,footer+76,pane-72,5,C("#42534e"),2);
            var progress=Panel(rail,0,0,0,5,accent,2);
            readings.Add(()=>progress.style.width=(pane-72)*state.RouteProgress);
            if(!lost)
            {
                double distance=0;
                for(int i=0;i<state.Destination.Legs-1;i++)
                {
                    distance+=grounds.legs[i].metres;
                    if(distance>state.RouteOrigin && state.PlannedMetres>0)
                        Panel(rail,(pane-72)*(float)((distance-state.RouteOrigin)/state.PlannedMetres),-3,3,11,Muted,1);
                }
            }
            var mapAction = Panel(tile, w - 208, h - 72, 182, 51, A(Base, .90f), 10);
            Glyph(mapAction, 15, 13, 25, "map", Aqua);
            Text(mapAction, 54, 0, 122, 51, "Open map", 22, Ink, true);
            TileTarget(tile, w, h, "Plan route", "Open guidance", () => dispatch("Navigation"));
        }

        void HomeTrackCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            bool finished = V("session") == "Finished";
            bool TimedLap() => F("runningLap");
            bool RunOnly() => state.ManualOutLap || finished && state.TimedLaps.Count == 0;
            readings.Add(() => { if ((V("session") == "Finished") != finished) RequestLayout(); });
            TileLabel(tile, 31, 23, w * .55f, state.SelectedCircuit.Name, "track", Track);
            CircuitTrace(tile, w * .58f, 44, w * .37f, h - 143, false, state.SelectedCircuit);
            Live(tile, 32, 102, w * .55f, 43, () => RunOnly() ? "Run time" : TimedLap() ? "Current lap" : finished ? "Best lap" : "Lap timer", 29, Muted);
            Live(tile, 27, 144, w * .56f, 92,
                () => RunOnly() ? CockpitState.TimeText(state.TrackElapsedSeconds) : TimedLap() ? V("lap") : finished ? V("best") : "Armed",
                77, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 33, 242, w * .54f, 40,
                () => state.ManualOutLap ? "Out lap   ·   " + state.TrackLineDistance + " to the line" :
                    TimedLap() ? "Lap " + (Reading(V("laps"), 0) + 1).ToString("00") + "   ·   S" + (state.CurrentSector + 1) :
                    finished ? RunOnly() && state.TrackTopKph.HasValue ? "Top speed  " + state.TrackTopText : V("sessionReport") :
                    state.TrackLineDistance + " to the start line", 25, Muted);
            Panel(tile, 30, h - 65, w - 60, 1, Line);
            TileLink(tile, w - 32, h - 54, finished ? "View results" : "Open lap timing");
            TileTarget(tile, w, h, "Home track session", "Open track session", () => dispatch("Track"));
        }

        void HomeAttentionCard(VisualElement parent, float x, float y, float w, float h, VehicleWarning warning)
        {
            bool critical = warning.Level==WarningLevel.Stop;
            Color colour = critical ? Danger : Amber;
            var tile = HomeTile(parent, x, y, w, h, true);
            Panel(tile, 0, 0, 6, h, colour);
            if(warning.Symbol!=null)Original(tile,36,28,55,51,warning.Symbol);
            else Glyph(tile,38,30,49,"signal",colour);
            Text(tile,105,28,w-143,51,critical?"STOP SAFELY":"VEHICLE SIGNAL",26,colour,true);
            string name=state.WarningName(warning);
            Text(tile,33,96,w-72,83,name,name.Length>21?55:66,Ink,true,TextAnchor.MiddleLeft,true).name="Home priority warning";
            var advice=Text(tile,38,180,w-79,h-259,state.WarningAdvice(warning),27,Muted);
            advice.style.whiteSpace=WhiteSpace.Normal;advice.style.unityTextAlign=TextAnchor.UpperLeft;
            Panel(tile, 35, h - 71, w - 70, 1, Line);
            TileLink(tile,w-36,h-57,"Warning details");
            TileTarget(tile,w,h,"Home vehicle alert","Open warning details",()=>dispatch("Read warning details"));
        }

        void HomeMapCard(VisualElement parent,float x,float y,float w,float h,bool compact,bool journey=false)
        {
            var tile=Panel(parent,x,y,w,h,C("#142226"),12);
            tile.style.overflow=Overflow.Hidden;
            bool lost=!state.PositionAvailable, active=F("guide"), arrived=F("arrived");
            float caption=journey?80:compact?90:145;
            if (!journey && !lost && !active && !arrived && state.VerifiedPark && state.AtSelectedCircuit)
            {
                var circuit = state.SelectedCircuit;
                CircuitTrace(tile, 20, 10, w-40, h-caption-19, true, circuit);
                Panel(tile, 0, h-caption, w, caption, C("#172427"));
                Panel(tile, 0, h-caption, w, 2, C("#637c77"));
                Text(tile, 27, h-caption+10, w-55, 26, "AT THE CIRCUIT", 17, Road, true, TextAnchor.MiddleLeft, false, 1);
                Text(tile, 24, h-caption+37, w-50, compact?42:57, circuit.Name, compact?35:46, Ink, true, TextAnchor.MiddleLeft, true);
                if (!compact)
                {
                    Text(tile, 27, h-44, w-235, 35, circuit.Locality, 21, Muted);
                    TileLink(tile, w-28, h-49, "Open Track");
                }
                TileTarget(tile, w, h, "Home paddock track", "Open Track", () => dispatch("Track"));
                return;
            }
            GroundMap(tile,0,0,w,h-caption,active||arrived,active&&!lost&&!state.VerifiedPark,false,true);
            Panel(tile,0,h-caption,w,caption,C("#172427"));
            Panel(tile,0,h-caption,w,2,lost?Amber:active?Aqua:C("#637c77"));
            if(journey)
            {
                Text(tile,27,h-67,w-264,56,state.OnMappedRoadNetwork?"APEX Test Grounds":"Outside APEX survey",39,Ink,true,TextAnchor.MiddleLeft,true);
                TileLink(tile,w-28,h-60,"Open map");
            }
            else
            {
                string category=lost?"GPS SIGNAL":active?"NEXT TURN":arrived?"DESTINATION REACHED":"SUGGESTED DESTINATION";
                Text(tile,27,h-caption+10,w-55,26,category,17,lost?Amber:active?Aqua:Muted,true,TextAnchor.MiddleLeft,false,1);
                Live(tile,24,h-caption+37,w-50,compact?42:57,()=>lost?active?"Guidance paused":"Position unavailable":active?V("nextTurn"):state.Destination.Name,
                    compact?35:46,Ink,true,TextAnchor.MiddleLeft,true);
                if(!compact)
                {
                    Live(tile,27,h-44,w-235,35,()=>lost?state.LastValidFixUtc.HasValue?"Last fix  "+state.LastFixTime:"Waiting for GPS":
                        active?V("dRoute")+" remaining":state.PlaceDistance(state.Destination)+"  ·  "+state.Destination.Area,21,Muted);
                    TileLink(tile,w-28,h-49,arrived&&state.VerifiedPark?V("homeAction"):active||lost?"Open map":state.VerifiedPark?"Preview route":"Open map");
                }
            }
            TileTarget(tile,w,h,"Plan route",journey?"Open map":"Open navigation",()=>dispatch(!journey&&arrived&&state.VerifiedPark?"Plan route":"Navigation"));
        }

        void HomeJourneyRoadbook(VisualElement parent,float x,float y,float w,float h)
        {
            var board=Panel(parent,x,y,w,h,C("#192223"),11);
            bool active=F("guide"),arrived=F("arrived"),lost=!state.PositionAvailable,condition=state.ShowJourneyConditions;
            float lineX=38,bodyLeft=74;
            Text(board,28,17,w-55,31,active?"ACTIVE JOURNEY":arrived?"AFTER ARRIVAL":"ROUTE PLANNER",19,active?Aqua:Muted,true,TextAnchor.MiddleLeft,false,.8f);
            Panel(board,28,58,w-56,1,Line);
            float originY=81,destinationY=152;
            Drawing(board,lineX-10,originY+9,21,destinationY-originY+24,pen=>{
                Stroke(pen,C("#647e7b"),2,P(10,9),P(10,destinationY-originY+9));
                Arc(pen,10,9,6,0,360,Aqua,3);
                Shape(pen,active?Aqua:Road,P(10,destinationY-originY+2),P(17,destinationY-originY+9),P(10,destinationY-originY+16),P(3,destinationY-originY+9));
            });
            Text(board,bodyLeft,originY-6,w-bodyLeft-28,31,lost?"GPS signal":"Vehicle position",22,Muted);
            Live(board,bodyLeft,originY+22,w-bodyLeft-28,37,()=>lost?state.LastValidFixUtc.HasValue?"Last fix  "+state.LastFixTime:"Waiting for GPS":
                state.NearbyCircuit?.Locality??(state.MapMetres<3?"APEX Test Grounds":state.MapMetres<GroundsStop.Places[1].Metres?"Harbor Road":
                state.MapMetres<GroundsStop.Places[2].Metres?"Ridge Road":"Circuit Approach"),29,Ink,true).name="Home roadbook origin";
            Text(board,bodyLeft,destinationY-6,w-bodyLeft-28,29,arrived?"Last destination":active?"Destination":"Suggested destination",21,Muted);
            Text(board,bodyLeft,destinationY+20,w-bodyLeft-27,60,state.Destination.Name,43,Ink,true,TextAnchor.MiddleLeft,true);
            float actionY=h-68, noteY=h-125;
            if(condition)
            {
                var weather=Touch(board,24,noteY-5,w-48,52,"Widget Weather",()=>dispatch("Outside conditions"),Control.Ghost);
                Glyph(weather,8,12,25,state.SurfaceReportFresh?"flag":"rain",state.SurfaceReportFresh?Track:Aqua);
                Text(weather,46,0,w-126,49,state.SurfaceReportFresh?"Wet on "+state.SurfaceArea(state.WeatherRegion):"Rain at "+state.WeatherRegion.Name,23,Ink,true);
                Glyph(weather,w-90,16,17,"chevron",Muted);
            }
            else
            {
                Live(board,29,noteY,w-56,42,()=>lost?"Waiting for a position fix":active?V("dRoute")+" remaining":arrived?"Route completed":
                    state.ForwardRouteIssue.Length>0?state.ForwardRouteIssue:state.RouteDistance(state.PlannedMetres)+" from here",25,Muted).name="Home roadbook distance";
            }
            Panel(board,27,actionY-7,w-54,1,Line);
            bool planning=state.VerifiedPark&&!lost&&!active && V("session")!="Armed"&&V("session")!="Timing";
            bool itinerary=active&&state.VerifiedPark&&!lost;
            string label=planning?"Find destination":itinerary?"Open itinerary":"Open map";
            var button=Touch(board,22,actionY,w-44,59,"Home journey details",()=>OpenHomeRouteDetails(planning),Control.Ghost);
            Glyph(button,8,16,24,itinerary?"list":"map",Aqua);
            Text(button,48,0,w-139,56,label,25,Ink,true);
            Glyph(button,w-110,18,19,"chevron",Muted);
        }

        void OpenHomeRouteDetails(bool search)
        {
            dispatch("Navigation");
            if (!state.VerifiedPark) return;
            if (search && state.Scene == "arrived") dispatch("New destination");
            // Apply the new app root before restoring a detail inside it.
            Refresh();
            if (search && state.Scene == "nav")
            {
                StartPlaceSearch();
            }
            else if (!search && F("guide") && state.PositionAvailable && (state.Scene == "nav" || state.Scene == "navActive" || state.Scene == "follow"))
                OpenDetail("itinerary");
        }

        void HomeRouteDetails(VisualElement parent, float x, float y, float w, float h, bool allowAction = true)
        {
            var tile = HomeTile(parent, x, y, w, h);
            bool guiding = F("guide"), lost = !F("nav") || F("gpsLost"), arrived = F("arrived");
            bool compact = h < 270;
            allowAction &= state.VerifiedPark;
            bool next = arrived && state.VerifiedPark;
            string heading = next ? "Next journey" : guiding ? "Destination" : "Suggested destination";
            TileLabel(tile, 28, 18, w - 60, heading, next ? "pin" : "nav", lost ? Amber : Aqua);
            string title = next ? "Choose a destination" : state.Destination.Name;
            Text(tile, 24, compact ? 51 : 67, w - 50, compact ? 62 : 85, title, compact ? 39 : 51, Ink, true, TextAnchor.MiddleLeft, true);
            string note = next ? "Search the test grounds" : state.Destination.Area;
            if (!compact) Text(tile, 29, 154, w - 60, 40, note, 25, Muted);

            if (!next && guiding && !lost)
            {
                float trackWidth = w - 63, railY = compact ? 110 : h - (allowAction ? 168 : 104);
                var rail = Panel(tile, 30, railY, trackWidth, 5, Line, 2);
                var progress = Panel(rail, 0, 0, 0, 5, Aqua, 2);
                readings.Add(() => progress.style.width = trackWidth * state.RouteProgress);
                Live(tile, 29, railY + 13, w - 58, 41, () => V("dRoute") + " remaining", 29, Ink, true);
            }
            else if (!compact && !next)
            {
                string detail = lost ? (guiding ? "Destination retained" : "Waiting for GPS") :
                    arrived ? "Select Park to review the drive" : state.ForwardRouteIssue.Length!=0 ? state.ForwardRouteIssue : state.RouteDistance(state.PlannedMetres) + " from here";
                Text(tile, 29, h - 156, w - 59, 52, detail, 31, lost ? Amber : Ink, true);
            }
            if (!allowAction) return;
            bool plan = !guiding && (!arrived || next);
            bool canPlan = plan && state.VerifiedPark && V("session") != "Armed" && V("session") != "Timing";
            string action = canPlan ? "Find destination" : state.VerifiedPark && !lost && !arrived ? "Itinerary" : "Open map";
            Panel(tile, 28, h - 63, w - 56, 1, Line);
            TileLink(tile, w - 28, h - 55, action);
            TileTarget(tile, w, h, "Home journey details", action, () => OpenHomeRouteDetails(canPlan));
        }

        void HomeTripCard(VisualElement parent, float x, float y, float w, float h, bool arrival)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            TileLabel(tile, 32, 24, w - 60, arrival ? "Destination reached" : "This drive", arrival ? "flag" : "trip", arrival ? Road : Aqua);
            if (arrival)
                Text(tile, 28, 78, w - 59, 112, state.Destination.Name, 72, Ink, true, TextAnchor.MiddleLeft, true);
            else
                Live(tile, 28, 78, w - 59, 112, () => state.TripDistanceText(state.TripMetres), 86, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 33, 199, w - 68, 52, () => arrival ? V("tripDistance") + " driven" :
                state.CurrentTrip.HasSpeed ? CockpitState.TripDuration(state.CurrentTrip.DisplaySeconds.Moving) + " moving   ·   " +
                    state.TripSpeed(state.CurrentTrip.AverageKph) + " average" :
                F("core") ? "Waiting for first movement" : "Vehicle data unavailable", 31, Muted);
            Panel(tile, 31, h - 73, w - 62, 1, Line);
            if (state.VerifiedPark)
            {
                string action = arrival ? V("homeAction") : "View trip";
                TileLink(tile, w - 32, h - 60, action);
                TileTarget(tile, w, h, arrival ? "Plan route" : "Home trip", action, () => dispatch(arrival ? "Plan route" : "Home trip summary"));
            }
            else Text(tile, 32, h - 60, w - 64, 41, "Park to review this drive", 23, Muted);
        }

        void HomeAudioCard(VisualElement parent,float x,float y,float w,float h)
        {
            var frame=Panel(parent,x,y,w,h,C("#1d2323"),11);
            frame.style.overflow=Overflow.Hidden;
            float art=Mathf.Min(h-84,w*.36f),body=art+37;
            AlbumCover(frame,17,18,art,V("song"),V("source")=="FM radio");
            Live(frame,body,27,w-body-26,34,AudioSummary,21,Muted,true);
            Live(frame,body-2,69,w-body-27,75,()=>V("song"),54,Ink,true,TextAnchor.MiddleLeft,true);
            Live(frame,body,148,w-body-28,39,()=>V("artist"),24,Muted);
            AudioPlaybackProgress(frame,body,Mathf.Min(h-83,210),w-body-35);
            TileTarget(frame,w,h-67,"Widget Now playing","Open audio player",()=>dispatch("Dock · Open media"));
            float footer=h-63,half=(w-49)*.5f;
            Panel(frame,19,footer-5,w-38,1,Line);
            Key(frame,17,footer,half,53,"Home music library",state.VerifiedPark?"Library":"Quick play","list",Control.Ghost);
            Key(frame,29+half,footer,half,53,"Home FM presets","FM presets","signal",Control.Ghost);
        }

        void HomeInterior(VisualElement p,float x,float y,float w,float h)
        {
            var interior=Panel(p,x,y,w,h,C("#182020"),11);
            interior.style.overflow=Overflow.Hidden;
            float photoWidth=Mathf.Min(w-231,h*16/9f),rx=photoWidth+9,rw=w-rx-9,half=h*.5f;
            var image=Box(interior,0,0,photoWidth,h);
            image.name="Home R1 cabin";
            var lightingProjection=R1CabinArtwork.Mount(image,state);
            animation.Add(lightingProjection.Animate);
            Panel(interior,photoWidth,0,1,h,C("#495953"));
            var climate=Touch(interior,rx,5,rw,half-11,"Widget Climate",()=>dispatch("Dock · Open climate"),Control.Ghost);
            Glyph(climate,15,18,30,"fan",Aqua);
            Glyph(climate,rw-35,23,17,"chevron",Muted);
            Text(climate,15,53,rw-32,32,"Climate",24,Muted);
            var temp=Live(climate,13,84,rw-28,50,()=>V("tempDisplay"),44,Ink,true,TextAnchor.MiddleLeft,true);
            ClimateTemperatureFeedback(temp);
            Text(climate,15,half-47,rw-30,29,ClimateSummary(),18,Muted);
            Panel(interior,rx+14,half,rw-26,1,Line);
            var lighting=Touch(interior,rx,half+4,rw,half-9,"Home cabin lighting",()=>dispatch("Cabin lighting"),Control.Ghost);
            Color hue=CabinLampHue(V("ambientPreset"));
            AmbientMark(lighting,15,18,33,hue);
            Glyph(lighting,rw-35,23,17,"chevron",Muted);
            Text(lighting,15,53,rw-30,32,"Lighting",24,Muted);
            Live(lighting,13,84,rw-28,50,()=>state.AmbientOutputLevel==0?"Off":V("ambientPreset"),39,Ink,true,TextAnchor.MiddleLeft,true);
            Live(lighting,15,half-46,rw-30,29,()=>state.AmbientOutputLevel==0?state.AmbientSummary:state.AmbientLevel+"% brightness",18,Muted);
        }

        void HomeWeatherCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            bool surface = state.SurfaceReportFresh;
            TileLabel(tile, 28, 15, w - 70, surface ? "Track marshal" : "Route conditions", surface ? "track" : "rain", surface ? Track : Aqua);
            Text(tile, 25, h * .28f, w - 72, 62, surface ? "Wet on " + state.SurfaceArea(state.WeatherRegion) : "Rain at " + state.WeatherRegion.Name,
                40, Ink, true, TextAnchor.MiddleLeft, true);
            string detail = surface ? "Surface report  ·  " + state.SurfaceTime : "Station report  ·  " + state.WeatherTime;
            Text(tile, 28, h - 48, w - 75, 34, detail, 23, Muted);
            Glyph(tile, w - 44, h * .45f, 21, "chevron", Muted);
            TileTarget(tile, w, h, "Widget Weather", "Open local conditions", () => dispatch("Outside conditions"));
        }

        void HomeVehicleReadings(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h);
            TileLabel(tile, 27, 16, w - 86, "Vehicle status", "vehicle", Accent);
            Glyph(tile, w - 45, 22, 20, "chevron", Muted);
            float middle = w * .50f;
            Panel(tile, middle, 65, 1, h - 87, Line);
            float labelY = Mathf.Min(62, h * .34f);
            Text(tile, 28, labelY, middle - 47, 31, "Fuel level", 21, Muted);
            Text(tile, middle + 26, labelY, middle - 50, 31, "Oil temperature", 21, Muted);
            Live(tile, 25, labelY + 32, middle - 45, 58, () => F("core") ? V("fuel") : "—",
                47, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, middle + 23, labelY + 32, middle - 48, 58, () => F("core") && !F("oilUnknown") ? V("oilTemp") : "—",
                47, F("caution") ? Amber : Ink, true, TextAnchor.MiddleLeft, true);
            TileTarget(tile, w, h, "Home vehicle readings", "Open vehicle status", () => dispatch("Vehicle"));
        }

        void HomeCallCard(VisualElement parent, float x, float y, float w, float h)
        {
            var tile = HomeTile(parent, x, y, w, h, true);
            TileLabel(tile, 29, 29, w - 64, "Hands-free call", "phone", Aqua);
            Live(tile, 26, h * .24f, w - 76, 94, () => V("call"), 73, Ink, true, TextAnchor.MiddleLeft, true);
            Live(tile, 29, h * .54f, w - 93, 40, () => state.CallStatusText + "   ·   R1 demo phone", 25, Muted);
            Panel(tile, 28, h - 70, w - 56, 1, Line);
            TileLink(tile, w - 34, h - 57, "Call controls");
            TileTarget(tile, w, h, "Home current call", "Open call controls", () => dispatch("Home phone"));
        }

        static void AmbientMark(VisualElement host, float x, float y, float size, Color color)
        {
            Drawing(host, x, y, size, size, pen => {
                Vector2 Pt(float px, float py) => P(px * size, py * size);
                pen.strokeColor = color; pen.lineWidth = size * .06f; pen.lineCap = LineCap.Round;
                pen.BeginPath(); pen.MoveTo(Pt(.11f, .62f));
                pen.BezierCurveTo(Pt(.27f, .53f), Pt(.31f, .32f), Pt(.52f, .32f));
                pen.LineTo(Pt(.73f, .32f)); pen.LineTo(Pt(.9f, .51f)); pen.Stroke();
                Stroke(pen, color, size * .06f, Pt(.13f, .74f), Pt(.48f, .62f), Pt(.88f, .62f));
            });
        }

        void HomePhoneCard(VisualElement parent,float x,float y,float w,float h)
        {
            var phone=Touch(parent,x,y,w,h,"Home phone",()=>dispatch("Home phone"),Control.Soft);
            Glyph(phone,23,19,33,"phone",F("phone")?Aqua:Muted);
            Text(phone,74,0,193,h-2,"Phone",25,Ink,true);
            string status=F("valet")?"Valet privacy":F("phone")?"R1 demo phone connected":F("paired")?"Phone disconnected":state.VerifiedPark?"Pair a phone":"Park to pair";
            Text(phone,200,0,w-260,h-2,status,23,Muted,false,TextAnchor.MiddleRight);
            Glyph(phone,w-40,25,18,"chevron",Muted);
        }
    }
}
