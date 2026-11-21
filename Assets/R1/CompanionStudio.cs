using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        string placeQuery="";
        bool IsRain => V("weather").IndexOf("rain",StringComparison.OrdinalIgnoreCase)>=0;
        void DestinationSearch(VisualElement p)
        {
            Text(p,205,88,945,77,"Find a destination",58,Ink,true,TextAnchor.MiddleLeft,true);
            Key(p,1600,96,238,57,"Close search","Back to map","back",Control.Ghost,()=>OpenDetail(""));
            Panel(p,211,175,720,66,Surface,8);Glyph(p,229,192,31,"map",Aqua);
            Text(p,276,178,626,60,placeQuery.Length==0?"Search the test grounds":placeQuery,31,placeQuery.Length==0?Muted:Ink);
            int row=0;
            foreach(var item in GroundsStop.Places){
                if(!item.Matches(placeQuery))continue;
                var stop=item;float y=255+row++*85;
                var result=Touch(p,211,y,720,77,"Place "+stop.Name,()=>{
                    if(state.SelectDestination(stop)){placeQuery="";OpenDetail("");}
                },Control.Soft);
                Text(result,20,3,568,39,stop.Name,29,Ink,true);
                Text(result,20,42,588,31,stop.Area+"   ·   "+state.RouteDistance(stop.Metres),22,Muted);
                Glyph(result,657,20,29,"chevron",Aqua);
            }
            if(row==0)Text(p,217,272,700,100,"No matching places",35,Muted);
            const float left=975;
            string[] rows={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
            for(int i=0;i<rows.Length;i++){
                var letters=rows[i];float offset=(10-letters.Length)*42;
                for(int j=0;j<letters.Length;j++){
                    string key=letters[j].ToString();Key(p,left+offset+j*86,177+i*81,77,69,"Find "+key,key,null,Control.Soft,
                        ()=>{if(placeQuery.Length<26){placeQuery+=key;RequestLayout();}});
                }
            }
            Key(p,1100,429,152,68,"Clear query","Clear",null,Control.Ghost,()=>{placeQuery="";RequestLayout();});
            Key(p,1264,429,295,68,"Space query","Space",null,Control.Soft,()=>{if(placeQuery.Length>0&&placeQuery.Length<26){placeQuery+=" ";RequestLayout();}});
            Key(p,1572,429,217,68,"Delete letter","Backspace",null,Control.Soft,()=>{if(placeQuery.Length>0){placeQuery=placeQuery.Substring(0,placeQuery.Length-1);RequestLayout();}});
        }
        void WeatherSky(VisualElement host,float x,float y,float width,float height,bool rain)
        {
            var horizon=Drawing(host,x,y,width,height,pen=>{
                Color sky=rain?C("#445c6e"):C("#51665e"),low=rain?C("#202e3c"):C("#222e2e");
                for(int i=0;i<32;i++){
                    float a=height*i/32,b=height*(i+1)/32+1;
                    Shape(pen,Color.Lerp(sky,low,i/31f),P(0,a),P(width,a),P(width,b),P(0,b));
                }
                if(rain){
                    for(int i=0;i<32;i++){float dx=(i*79f)%width,dy=(i*41f)%(height*.68f);Stroke(pen,A(Aqua,.27f),1.4f,P(dx,dy),P(dx-6,dy+13));}
                }else{
                    Vector2 sun=P(width*.73f,height*.35f);
                    for(int i=4;i>=1;i--){pen.fillColor=i==1?C("#ece8b4"):A(Road,.04f*i);pen.BeginPath();pen.Arc(sun,height*(.11f+.035f*i),0,360);pen.Fill();}
                }
                Shape(pen,C("#253735"),P(0,height*.84f),P(width*.19f,height*.53f),P(width*.34f,height*.7f),P(width*.55f,height*.46f),P(width*.73f,height*.72f),P(width*.9f,height*.58f),P(width,height*.76f),P(width,height),P(0,height));
                Shape(pen,C("#172824"),P(0,height*.79f),P(width*.22f,height*.84f),P(width*.43f,height*.7f),P(width*.68f,height*.9f),P(width,height*.74f),P(width,height),P(0,height));
                Stroke(pen,A(Ink,.46f),2,P(0,height*.93f),P(width*.2f,height*.9f),P(width*.51f,height*.97f),P(width*.75f,height*.86f),P(width,height*.89f));
            });
            horizon.style.overflow=Overflow.Hidden;
        }
        void Weather(VisualElement p)
        {
            bool rain=IsRain;
            Text(p,209,85,1525,80,"Weather",59,Ink,true,TextAnchor.MiddleLeft,true);
            WeatherSky(p,211,180,900,349,rain);
            var tile=Panel(p,1125,180,713,349,Surface,10);
            Kicker(tile,35,22,630,"APEX TEST GROUNDS");
            Text(tile,29,65,648,111,rain?"12°C":"18°C",98,Ink,true,TextAnchor.MiddleLeft,true);
            Text(tile,36,178,620,53,rain?"Rain":"Clear skies",38,Ink,true);
            Text(tile,38,238,635,36,rain?"Wet surface   ·   Rain at the circuit":"Dry surface   ·   Clear at the circuit",24,Muted);
            Text(tile,38,286,620,36,"Simulated local conditions",21,Muted);
        }
        void MusicVolume(VisualElement host,float x,float y,float width)
        {
            var target=new VisualElement{name="Audio volume slider",focusable=true,tabIndex=0};
            Place(target,x,y,width,72);target.pickingMode=PickingMode.Position;host.Add(target);
            Glyph(target,0,21,29,"volume",Muted);
            float length=width-142;
            Panel(target,50,33,length,6,Line,3);
            var fill=Panel(target,50,33,0,6,Aqua,3);
            var knob=Panel(target,42,24,22,24,Ink,9);
            Live(target,width-86,4,86,62,()=>V("volume"),25,Ink,true,TextAnchor.MiddleRight);
            void UpdateLevel(float local,bool commit){volumeControl(Mathf.Clamp01((local-50)/length),commit);DrawLevel();}
            void DrawLevel(){
                float fraction=Mathf.Clamp01(Reading(V("volume"),0)/100);
                fill.style.width=length*fraction;knob.style.left=39+length*fraction;
            }
            int pointer=-1;
            target.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0 || pointer!=-1)return;
                pointer=e.pointerId;target.CapturePointer(pointer);target.Focus();
                UpdateLevel(target.WorldToLocal(e.position).x,false);e.StopPropagation();
            });
            target.RegisterCallback<PointerMoveEvent>(e=>{if(pointer==e.pointerId)UpdateLevel(target.WorldToLocal(e.position).x,false);});
            void Finish(int id){
                if(id!=pointer)return;pointer=-1;
                volumeControl(Reading(V("volume"),0)/100,true);
                if(target.HasPointerCapture(id))target.ReleasePointer(id);
            }
            target.RegisterCallback<PointerUpEvent>(e=>{if(pointer==e.pointerId){UpdateLevel(target.WorldToLocal(e.position).x,false);Finish(e.pointerId);}});
            target.RegisterCallback<PointerCancelEvent>(e=>Finish(e.pointerId));
            target.RegisterCallback<PointerCaptureOutEvent>(e=>Finish(e.pointerId));
            target.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode!=KeyCode.LeftArrow && e.keyCode!=KeyCode.RightArrow)return;
                volumeControl(Mathf.Clamp01((Reading(V("volume"),0)+(e.keyCode==KeyCode.LeftArrow?-5:5))/100),true);DrawLevel();e.StopPropagation();
            });
            target.RegisterCallback<FocusInEvent>(_=>knob.style.backgroundColor=Aqua);
            target.RegisterCallback<FocusOutEvent>(_=>knob.style.backgroundColor=Ink);
            readings.Add(DrawLevel);DrawLevel();
        }
    }
}

