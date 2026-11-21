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
            Key(p,1538,96,320,57,"Close search","Back to map","back",Control.Ghost,()=>OpenDetail(""));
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
            string artwork=rain ? "Studio/grounds-rain" : "Studio/grounds-clear";
            Picture(host,x,y,width,height,artwork,Color.white,ScaleMode.ScaleAndCrop);
        }
        void AlbumCover(VisualElement host,float x,float y,float size,string title,bool fm=false)
        {
            if(fm){
                var face=Panel(host,x,y,size,size,C("#172827"),size*.025f);
                face.style.overflow=Overflow.Hidden;
                Text(face,size*.095f,size*.10f,size*.82f,size*.13f,"FM   /   STEREO",size*.065f,Aqua,true);
                Text(face,size*.075f,size*.27f,size*.86f,size*.29f,title.Replace(" FM",""),size*.23f,Ink,true,TextAnchor.MiddleLeft,true);
                Text(face,size*.1f,size*.54f,size*.72f,size*.1f,"MHz",size*.065f,Muted);
                float frequency=Reading(title.Replace(" FM",""),93.9f);
                float position=Mathf.InverseLerp(88,108,frequency);
                for(int i=0;i<=40;i++){
                    float height=(i%5==0?.13f:.058f)*size;
                    Panel(face,size*(.09f+.82f*i/40),size*.86f-height,Mathf.Max(1,size*.003f),height,Muted);
                }
                Panel(face,size*(.09f+.82f*position),size*.64f,Mathf.Max(2,size*.01f),size*.25f,Aqua);
            }else if(title=="Coastline"||title=="Afterglow"){
                Picture(host,x,y,size,size,"Studio/"+title.ToLowerInvariant(),Color.white,ScaleMode.ScaleAndCrop);
            }else Original(host,x,y,size,size,"a009");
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

