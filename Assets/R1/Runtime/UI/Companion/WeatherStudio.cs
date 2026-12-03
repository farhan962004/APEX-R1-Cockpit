using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool IsRain => state.WeatherFresh && state.Raining;
        static readonly Dictionary<int, Texture2D> skyFinishes = new Dictionary<int, Texture2D>();
        CircuitDefinition weatherReturnStation;
        static bool WeatherNight(DateTime utc) => utc.ToLocalTime().Hour < 7 || utc.ToLocalTime().Hour >= 18;

        static Texture2D WeatherFinish(StationSky sky, bool fresh, bool night)
        {
            int key = (int)sky + (fresh ? 0 : 4) + (night ? 8 : 0);
            if (skyFinishes.TryGetValue(key, out var cached)) return cached;
            Color upper = !fresh ? C("#222d35") : night ? C("#19283c") : sky == StationSky.Clear ? C("#294c61") : C("#293e4c");
            Color lower = !fresh ? C("#394044") : sky == StationSky.Clear
                ? (night ? C("#5c646e") : C("#b5a886")) : sky == StationSky.Cloud ? C("#899196") : C("#758c93");
            var texture = new Texture2D(80, 60, TextureFormat.RGBA32, false) {
                name = "Circuit weather sky", hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[80 * 60];
            for (int y = 0; y < 60; y++)
                for (int x = 0; x < 80; x++)
                {
                    var atmosphere = Color.Lerp(lower, upper, Mathf.Pow(y / 59f, .73f));
                    float reveal = Mathf.SmoothStep(.02f, .9f, x / 79f);
                    pixels[y * 80 + x] = Color.Lerp(C("#14222b"), atmosphere, reveal);
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            skyFinishes[key] = texture;
            return texture;
        }

        static void WeatherSymbol(VisualElement parent, float x, float y, float size, StationSky sky, bool night, Color ink)
        {
            Drawing(parent, x, y, size, size, pen => {
                float k = size / 100;
                Vector2 Pt(float px, float py) => P(px * k, py * k);
                if (sky == StationSky.Clear && night)
                {
                    pen.fillColor = ink; pen.BeginPath(); pen.MoveTo(Pt(68, 12));
                    pen.BezierCurveTo(Pt(20, 10), Pt(7, 56), Pt(33, 81));
                    pen.BezierCurveTo(Pt(50, 96), Pt(78, 91), Pt(90, 70));
                    pen.BezierCurveTo(Pt(53, 77), Pt(38, 37), Pt(68, 12)); pen.ClosePath(); pen.Fill();
                }
                else if (sky == StationSky.Clear)
                {
                    Arc(pen, size * .5f, size * .5f, size * .22f, 0, 360, ink, 4 * k);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        Vector2 d = P(Mathf.Cos(angle), Mathf.Sin(angle));
                        Stroke(pen, ink, 4 * k, Pt(50, 50) + d * (34 * k), Pt(50, 50) + d * (44 * k));
                    }
                }
                else
                {
                    pen.strokeColor = ink; pen.lineWidth = 4 * k; pen.lineCap = LineCap.Round;
                    pen.BeginPath(); pen.MoveTo(Pt(25, 65));
                    pen.BezierCurveTo(Pt(0, 63), Pt(7, 34), Pt(28, 35));
                    pen.BezierCurveTo(Pt(33, 9), Pt(70, 7), Pt(77, 36));
                    pen.BezierCurveTo(Pt(96, 36), Pt(100, 64), Pt(78, 65));
                    pen.LineTo(Pt(25, 65)); pen.ClosePath(); pen.Stroke();
                    if (sky == StationSky.Rain)
                        for (int i = 0; i < 3; i++)
                            Stroke(pen, ink, 4 * k, Pt(35 + i * 16, 76), Pt(30 + i * 16, 88));
                }
            });
        }

        void WeatherHorizon(VisualElement host, float w, float h, StationReport report, bool quarry)
        {
            bool night = WeatherNight(report.ObservedUtc ?? DateTime.UtcNow);
            var sky = Panel(host, 0, 0, w, h, Color.white);
            sky.style.backgroundImage = WeatherFinish(report.Sky, report.Fresh, night);
            sky.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            if (report.Fresh)
            {
                var ink = report.Sky == StationSky.Clear ? C("#f1deaa") : C("#d0e6e8");
                WeatherSymbol(sky, w * .77f, h * .12f, Mathf.Min(105, h * .46f), report.Sky, night, ink);
            }
            Drawing(sky, 0, 0, w, h, pen => {
                void Ridge(float lift, Color color)
                {
                    pen.fillColor = color; pen.BeginPath(); pen.MoveTo(P(0, h)); pen.LineTo(P(0, h * .95f));
                    if (quarry)
                    {
                        pen.LineTo(P(w * .42f, h * .95f - lift)); pen.LineTo(P(w * .54f, h * .86f - lift));
                        pen.LineTo(P(w * .65f, h * .86f - lift)); pen.LineTo(P(w * .67f, h * .77f - lift));
                        pen.LineTo(P(w * .76f, h * .77f - lift)); pen.LineTo(P(w * .78f, h * .70f - lift));
                        pen.LineTo(P(w, h * .70f - lift));
                    }
                    else
                    {
                        pen.BezierCurveTo(P(w * .25f, h * .96f), P(w * .42f, h * .73f - lift), P(w * .57f, h * .79f - lift));
                        pen.BezierCurveTo(P(w * .74f, h * .88f - lift), P(w * .78f, h * .64f - lift), P(w, h * .72f - lift));
                    }
                    pen.LineTo(P(w, h)); pen.ClosePath(); pen.Fill();
                }
                Ridge(11, C("#41535b")); Ridge(-9, C("#293c44")); Ridge(-25, C("#1c2c34"));
            });
        }

        static string ReportAge(DateTime? utc)
        {
            if(!utc.HasValue)return "No report";
            int minutes=Math.Max(0,(int)(DateTime.UtcNow-utc.Value).TotalMinutes);
            return minutes<1?"Just now":minutes<60?minutes+" min ago":minutes/60+" h ago";
        }

        void Weather(VisualElement parent)
        {
            bool parked=state.VerifiedPark;
            if(weatherReturnStation!=null)
            {
                if(parked) detail="weather "+weatherReturnStation.Id;
                weatherReturnStation=null;
            }
            if(!parked && detail.StartsWith("weather ",StringComparison.Ordinal))detail="";
            CircuitDefinition location=state.WeatherRegion;
            if(parked)foreach(var circuit in CircuitDirectory.Saved)
                if(detail=="weather "+circuit.Id)location=circuit;
            var report=state.WeatherAt(location);
            bool fresh=report.Fresh,surfaceFresh=report.FreshSurface;
            bool atCircuit=state.NearbyCircuit==location;
            float h=F("alerts")?379:425;
            Text(parent,184,78,535,77,"Weather",62,Ink,true,TextAnchor.MiddleLeft,true);
            if(parked)
            {
                Kicker(parent,555,86,420,"CHANCE OF RAIN");
                Text(parent,555,116,418,38,state.RainOutlook(report),24,Ink,true).name="Station rain outlook";
                float tabX=1002;
                foreach(var circuit in CircuitDirectory.Saved)
                {
                    var station=circuit;bool selected=station==location;
                    var tab=Touch(parent,tabX,87,426,60,"Weather location "+station.Id,()=>OpenDetail("weather "+station.Id),
                        selected?Control.Selected:Control.Ghost,true,9);
                    Glyph(tab,15,17,24,station==state.WeatherRegion?"locate":"flag",selected?Aqua:Muted);
                    Text(tab,56,0,349,57,station.Name,23,selected?Ink:Muted,selected);
                    tabX+=444;
                }
            }
            bool local=location==state.WeatherRegion;
            var reading=Panel(parent,177,157,parked?735:960,h,C("#1a292e"),12);
            reading.name="Weather observation";reading.style.overflow=Overflow.Hidden;
            float w=parked?735:960,skyH=h-81;
            WeatherHorizon(reading,w,skyH,report,location==CircuitDirectory.Quarry);
            Text(reading,26,17,w-64,30,local?"LOCAL STATION":"SAVED STATION",19,C("#bdd4d2"),true,TextAnchor.MiddleLeft,false,.9f);
            Text(reading,24,54,w-57,56,location.Name,parked?44:52,Ink,true,TextAnchor.MiddleLeft,true).name="Weather location name";
            Text(reading,20,111,316,119,fresh?state.FormatWeatherTemp(report.Celsius):"—",
                105,Ink,true,TextAnchor.MiddleLeft,true).name="Weather reading";
            Text(reading,29,skyH-72,w-61,65,report.Condition,parked?45:54,Ink,true,TextAnchor.MiddleLeft,true);
            Panel(reading,0,skyH,w,81,C("#1a292b"));
            Panel(reading,0,skyH,w,1,C("#5f7270"));
            Text(reading,26,skyH+7,262,26,fresh?"Observation":"Last observation",18,Muted);
            Live(reading,26,skyH+31,w*.48f-26,40,()=>report.ObservedUtc.HasValue?
                ReportAge(report.ObservedUtc)+"  ·  "+state.ObservationTime(report.ObservedUtc):"Unavailable",24,Ink,true);
            Panel(reading,w*.50f,skyH+15,1,51,C("#465958"));
            Text(reading,w*.50f+24,skyH+7,w*.50f-41,26,"Wind  /  humidity",18,Muted);
            Text(reading,w*.50f+24,skyH+31,w*.50f-39,40,fresh?state.FormatWind(report)+"   ·   "+report.Humidity+"%":"No current reading",24,Ink,true);
            float right=parked?935:1161, width=1886-right;
            var board=Panel(parent,right,157,width,h,C("#182222"),12);
            Panel(board,0,0,width,2,C("#516461"));
            int first=0;
            while(first<report.Hours.Length && report.ForecastHourUtc(first)<=DateTime.UtcNow)first++;
            int count=report.ForecastUtc.HasValue?report.Hours.Length-first:0;
            if(parked)
            {
                Text(board,24,11,width-320,50,"Hourly outlook",36,Ink,true,TextAnchor.MiddleLeft,true).name="Weather hourly outlook";
                Text(board,width-300,14,273,37,report.ForecastUtc.HasValue?(fresh?"Issued ":"Cached  ·  ")+state.ObservationTime(report.ForecastUtc):"No forecast",
                    20,fresh?Muted:Amber,false,TextAnchor.MiddleRight);
                WeatherTimeline(board,width,report,first,count,h);
                WeatherSurfaceBand(board,0,h-102,width,102,location,report);
            }
            else
            {
                Text(board,27,13,width-55,55,atCircuit?"Circuit conditions":"Along your drive",41,Ink,true,TextAnchor.MiddleLeft,true).name="Weather driving outlook";
                void ForecastRow(float y,int offset,string title)
                {
                    Panel(board,27,y-6,width-54,1,Line);
                    Text(board,30,y+6,width-59,30,title,19,Muted,true,TextAnchor.MiddleLeft,false,.8f);
                    if(offset>=count)
                    {
                        Text(board,29,y+49,width-59,52,"Forecast unavailable",32,Muted);
                        return;
                    }
                    int hour=first+offset;
                    var observation=report.Hours[hour];
                    WeatherSymbol(board,29,y+54,60,observation.Sky,WeatherNight(report.ForecastHourUtc(hour)),Aqua);
                    Text(board,110,y+44,width-149,59,state.FormatWeatherTemp(observation.Celsius)+"   ·   "+observation.RainChance+"% rain",37,Ink,true,TextAnchor.MiddleLeft,true);
                    Text(board,113,y+99,width-151,31,(fresh?"Forecast for ":"Cached for ")+state.ObservationTime(report.ForecastHourUtc(hour)),21,Muted);
                }
                if(atCircuit)
                {
                    WeatherSurfaceBand(board,11,85,width-22,130,location,report);
                    ForecastRow(236,0,"NEXT HOUR");
                }
                else
                {
                    ForecastRow(83,0,"NEXT HOUR");
                    if(count>1)ForecastRow(239,1,"FOLLOWING HOUR");
                }
            }
            readings.Add(()=>{
                if(report.Fresh!=fresh || report.FreshSurface!=surfaceFresh ||
                    !parked && atCircuit!=(state.NearbyCircuit==location) ||
                    first<report.Hours.Length && report.ForecastHourUtc(first)<=DateTime.UtcNow)RequestLayout();
            });
        }

        void WeatherTimeline(VisualElement board,float w,StationReport report,int first,int count,float h)
        {
            if(count==0)
            {
                Text(board,27,106,w-54,84,"Forecast expired",42,Muted,true,TextAnchor.MiddleLeft,true);
                return;
            }
            float sectionW=(w-48)/count,lowY=h-174,highY=155;
            int min=report.Hours[first].Celsius,max=min;
            for(int i=first+1;i<first+count;i++){min=Math.Min(min,report.Hours[i].Celsius);max=Math.Max(max,report.Hours[i].Celsius);}
            float middle=(min+max)*.5f,span=Mathf.Max(5,max-min);
            var points=new Vector2[count];
            for(int slot=0;slot<count;slot++)
            {
                int hour=first+slot;float left=24+slot*sectionW,centre=left+sectionW*.5f;
                var sample=report.Hours[hour];DateTime at=report.ForecastHourUtc(hour);
                Text(board,left,75,sectionW,34,state.ObservationTime(at),22,Muted,false,TextAnchor.MiddleCenter);
                float trackY=Mathf.Lerp(highY+(lowY-highY)*.25f,lowY,.5f-(sample.Celsius-middle)/span);
                points[slot]=P(centre,trackY);
                Text(board,left,112,sectionW,52,state.FormatWeatherTemp(sample.Celsius),37,Ink,true,TextAnchor.MiddleCenter,true);
                float rainY=h-155;
                WeatherSymbol(board,centre-68,rainY+2,31,sample.Sky,WeatherNight(at),sample.Sky==StationSky.Clear?C("#e8d6a8"):Aqua);
                Text(board,centre-27,rainY-2,99,37,sample.RainChance+"% rain",19,Muted);
                if(slot>0)Panel(board,left,81,1,h-220,C("#334342"));
            }
            Drawing(board,0,0,w,h-158,pen=>{
                if(points.Length>1)Stroke(pen,C("#8bb5b1"),2,points);
                foreach(var point in points){Arc(pen,point.x,point.y,4,0,360,C("#172826"),6);Arc(pen,point.x,point.y,3,0,360,Aqua,3);}
            });
        }

        void WeatherSurfaceBand(VisualElement parent,float x,float y,float w,float h,CircuitDefinition location,StationReport report)
        {
            var strip=Panel(parent,x,y,w,h,report.FreshSurface?C("#392e20"):C("#202b2b"),8);
            Color ink=report.FreshSurface?Track:Muted;
            Glyph(strip,18,22,28,"flag",ink);
            Text(strip,59,9,w-85,32,"TRACK SURFACE",18,ink,true,TextAnchor.MiddleLeft,false,.7f);
            string status=report.FreshSurface?"Wet on "+state.SurfaceArea(location):report.SurfaceUtc.HasValue?"Report expired":"No marshal report";
            Text(strip,56,43,w-72,49,status,34,Ink,true,TextAnchor.MiddleLeft,true).name="Weather surface report";
            if(state.Scene=="weather" && state.CanReviewWeatherCircuit)
                Key(strip,w-301,h-62,287,55,"Review weather circuit","View circuit","flag",Control.Soft,()=>{
                    weatherReturnStation=location;
                    dispatch("Weather circuit "+location.Id);
                    if(state.Scene!="track")weatherReturnStation=null;
                });
            if(report.SurfaceUtc.HasValue)
                Live(strip,w-238,8,213,33,()=>ReportAge(report.SurfaceUtc),19,ink,false,TextAnchor.MiddleRight);
        }
    }
}
