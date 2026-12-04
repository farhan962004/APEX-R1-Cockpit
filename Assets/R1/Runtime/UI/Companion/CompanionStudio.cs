using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DestinationSearch(VisualElement parent)
        {
            bool touchKeys=detail=="typing";
            float height=F("alerts")?483:539;
            const float left=146,paneWidth=759,mapX=left+paneWidth,rightWidth=1920-mapX;
            var places=Panel(parent,left,69,paneWidth,height,C("#172323"));
            Text(places,31,13,488,65,"Find a place",52,Ink,true,TextAnchor.MiddleLeft,true);
            Key(places,paneWidth-173,15,144,51,"Close search","Map","back",Control.Ghost,()=>OpenDetail(""));
            const float fieldX=31,fieldY=96;
            float fieldWidth=touchKeys?paneWidth-62:554;
            var field=new TextField {name="Destination text input",maxLength=32,multiline=false,isDelayed=false,
                tooltip="Type a place, circuit or area"};
            Place(field,fieldX,fieldY,fieldWidth,69);
            field.style.marginLeft=field.style.marginRight=field.style.marginTop=field.style.marginBottom=0;
            var input=field.Q<VisualElement>(className:TextField.inputUssClassName);
            if(input!=null)
            {
                input.style.backgroundColor=C("#243334");input.style.color=Ink;input.style.fontSize=28;
                input.style.unityFontDefinition=FontDefinition.FromFont(ui);
                input.style.paddingLeft=56;input.style.paddingRight=16;Border(input,C("#5c7470"));Corners(input,9);
                field.RegisterCallback<FocusInEvent>(_=>Border(input,Aqua,2));
                field.RegisterCallback<FocusOutEvent>(_=>Border(input,C("#5c7470")));
            }
            places.Add(field);field.SetValueWithoutNotify(placeQuery);
            MusicMark(places,fieldX+15,fieldY+19,27,"search",Aqua);
            var hint=Text(places,fieldX+56,fieldY+1,fieldWidth-70,65,"Name, circuit or area",25,Muted);
            if(!touchKeys)
            {
                var keys=Key(places,599,fieldY,131,69,"Destination query","Keys",null,Control.Soft,()=>OpenDetail("typing"));
                keys.tooltip="Open the on-screen keyboard";
            }
            if(state.Flag("valet"))placeScope="All places";
            var tabs=Box(places,31,177,paneWidth-62,48);
            string[] scopes={"All places","Saved","Recents"};
            var scopeRules=new VisualElement[scopes.Length];
            for(int i=0;i<scopes.Length;i++)
            {
                string value=scopes[i];
                var scope=Touch(tabs,i*159,0,148,49,"Road places "+value,()=>{
                    placeScope=value;OpenDetail(touchKeys?"typing":"search");
                },Control.Overlay,!state.Flag("valet") || i==0);
                Text(scope,6,0,136,43,value,23,value==placeScope?Ink:Muted,true);
                scopeRules[i]=Panel(scope,6,43,105,3,Aqua,1);
            }
            var count=Text(places,35,183,paneWidth-70,37,"",23,Muted,true);
            var results=Box(places,23,232,paneWidth-46,height-237);
            GroundsStop firstMatch=null;
            int matchCount=0;
            Button clear=null,space=null,backspace=null;
            void Preview(GroundsStop stop)
            {
                if(stop==null || !state.SelectDestination(stop))return;
                returnToResults=true;zoom=1;mapPan=Vector2.zero;OpenDetail("");
            }
            void Filter(string query)
            {
                if(!state.VerifiedPark)return;
                placeQuery=query??"";results.Clear();firstMatch=null;matchCount=0;
                hint.style.display=placeQuery.Length==0?DisplayStyle.Flex:DisplayStyle.None;
                bool searching=!string.IsNullOrWhiteSpace(placeQuery);
                tabs.style.display=searching?DisplayStyle.None:DisplayStyle.Flex;
                count.style.display=searching?DisplayStyle.Flex:DisplayStyle.None;
                for(int i=0;i<scopes.Length;i++)scopeRules[i].style.display=scopes[i]==placeScope?DisplayStyle.Flex:DisplayStyle.None;
                int index=0;
                foreach(var stop in state.RoadPlaces(searching?"All places":placeScope))
                {
                    if(!stop.Matches(placeQuery))continue;
                    firstMatch??=stop;
                    matchCount++;
                    var choice=stop;float rowY=index++*75;
                    var row=Touch(results,0,rowY,paneWidth-46,73,"Place "+choice.Name,()=>Preview(choice),Control.Overlay);
                    Glyph(row,11,22,28,choice==GroundsStop.Places[0]?"flag":"pin",Aqua);
                    Text(row,61,2,412,40,choice.Name,28,Ink,true);
                    Text(row,62,41,419,28,choice.Area,20,Muted);
                    Text(row,467,9,173,54,state.PlaceDistance(choice),22,Muted,false,TextAnchor.MiddleRight);
                    Glyph(row,paneWidth-102,27,17,"chevron",Muted);
                    Panel(results,61,rowY+73,paneWidth-137,1,Line);
                }
                count.text=index==1?"1 match":index+" matches";
                if(index==0)
                {
                    string title=searching?"No places found":placeScope=="Recents"?"No recent routes":"No saved places";
                    string message=searching?"Try a circuit, an area or part of its name.":
                        placeScope=="Recents"?"Start guidance to add a destination here.":"Open a place on the map and choose Save.";
                    Text(results,10,9,650,58,title,39,Ink,true,TextAnchor.MiddleLeft,true);
                    Text(results,12,71,652,42,message,23,Muted);
                    if(searching)Key(results,7,131,258,56,"Clear no matches","Clear search","reset",Control.Overlay,()=>Edit(""));
                    else Key(results,7,131,286,56,"Show all road places","See all places","map",Control.Overlay,()=>{placeScope="All places";OpenDetail("search");});
                }
                bool hasText=placeQuery.Length>0;
                if(clear!=null)Available(clear,hasText);
                if(space!=null)Available(space,hasText);
                if(backspace!=null)Available(backspace,hasText);
            }
            void Edit(string next)
            {
                if(!state.VerifiedPark || next.Length>field.maxLength)return;
                field.SetValueWithoutNotify(next);field.cursorIndex=field.selectIndex=next.Length;Filter(next);
            }
            field.RegisterValueChangedCallback(e=>Filter(e.newValue));
            field.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
                {
                    if(matchCount==1)Preview(firstMatch);
                    else if(firstMatch!=null)results.Q<Button>("Place "+firstMatch.Name)?.Focus();
                    e.StopImmediatePropagation();
                }
                else if(e.keyCode==KeyCode.Escape){OpenDetail(touchKeys?"search":"");e.StopImmediatePropagation();}
                else if(e.keyCode==KeyCode.DownArrow && firstMatch!=null)
                {results.Q<Button>("Place "+firstMatch.Name)?.Focus();e.StopImmediatePropagation();}
            },TrickleDown.TrickleDown);
            if(!touchKeys)
            {
                GroundMap(parent,mapX,69,rightWidth,height,false,false);
                var stamp=Panel(parent,mapX+82,84,285,45,A(Base,.9f),6);
                Glyph(stamp,11,11,22,"layers",Aqua);
                Text(stamp,47,0,223,43,"APEX Test Grounds",20,Ink,true);
            }
            else
            {
                var keyboard=Panel(parent,mapX,69,rightWidth,height,C("#121d1f"));
                Panel(keyboard,0,0,1,height,Line);
                Text(keyboard,37,18,536,48,"On-screen keyboard",29,Ink,true);
                Key(keyboard,rightWidth-231,15,195,56,"Hide keyboard","Hide keys",null,Control.Ghost,()=>OpenDetail("search"));
                const float pitch=94,keyWidth=86;
                string[] rows={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
                for(int r=0;r<rows.Length;r++)
                {
                    string letters=rows[r];float start=(rightWidth-pitch*letters.Length+pitch-keyWidth)/2;
                    for(int c=0;c<letters.Length;c++)
                    {
                        string key=letters[c].ToString();
                        Key(keyboard,start+c*pitch,96+r*81,keyWidth,70,"Find "+key,key,null,Control.Soft,()=>Edit(placeQuery+key));
                    }
                }
                clear=Key(keyboard,74,354,183,65,"Clear query","Clear",null,Control.Ghost,()=>Edit(""));
                space=Key(keyboard,272,354,408,65,"Space query","Space",null,Control.Soft,()=>Edit(placeQuery+" "));
                backspace=Key(keyboard,695,354,244,65,"Delete letter","Backspace",null,Control.Soft,
                    ()=>{if(placeQuery.Length>0)Edit(placeQuery.Substring(0,placeQuery.Length-1));});
            }
            Filter(placeQuery);
            field.schedule.Execute(()=>{
                if(state.Scene!="nav" || !state.VerifiedPark || field.panel==null)return;
                field.Focus();field.cursorIndex=field.selectIndex=field.value.Length;
            });
        }
    }
}
