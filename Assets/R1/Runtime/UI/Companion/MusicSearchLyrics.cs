using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void MusicSearch(VisualElement p)
        {
            Text(p,183,87,474,70,"Search library",52,Ink,true,TextAnchor.MiddleLeft,true);
            var keysToggle=Key(p,1327,94,233,65,"Music touch keys",musicTouchKeys?"Hide keys":"Show keys",null,
                musicTouchKeys?Control.Selected:Control.Soft,()=>{musicTouchKeys=!musicTouchKeys;RequestLayout();});
            keysToggle.tooltip=musicTouchKeys?"Close the on-screen keyboard":"Open the on-screen keyboard";
            Key(p,1582,94,283,65,"Back to Now Playing","Now playing","audio",Control.Ghost,()=>dispatch("Dock · Open media"));
            Panel(p,180,171,1690,1,Line);
            var count = Text(p,191,176,712,32,"",21,Muted);
            if(musicTouchKeys)Panel(p,935,185,1,357,Line);
            var recordings = SessionRecording.Library;
            var rows = new VisualElement[recordings.Length];
            float rowWidth=musicTouchKeys?725:1685;
            for(int i=0;i<recordings.Length;i++)
            {
                rows[i]=Box(p,181,209,rowWidth,54);
                MusicTrackRow(rows[i],0,0,rowWidth,54,recordings[i],true);
            }
            var empty=Box(p,182,243,720,153);
            Text(empty,8,7,704,66,"No matches",45,Ink,true,TextAnchor.MiddleLeft,true);
            Text(empty,11,83,704,47,"Try a title, artist or album.",25,Muted);

            var field=new TextField { name="Music query field", maxLength=32, multiline=false,
                isDelayed=false, tooltip="Type a title, artist or album" };
            field.textSelection.selectAllOnFocus=false;
            field.textSelection.selectAllOnMouseUp=false;
            Place(field,665,94,641,65);
            field.style.marginLeft=field.style.marginRight=field.style.marginTop=field.style.marginBottom=0;
            var input=field.Q<VisualElement>(className:TextField.inputUssClassName);
            if(input!=null)
            {
                input.style.backgroundColor=Surface;
                input.style.color=Ink; input.style.fontSize=27;
                input.style.unityFontDefinition=FontDefinition.FromFont(ui);
                input.style.paddingLeft=58; input.style.paddingRight=musicTouchKeys?16:133;
                Border(input,Line); Corners(input,7);
                field.RegisterCallback<FocusInEvent>(_=>Border(input,Aqua));
                field.RegisterCallback<FocusOutEvent>(_=>Border(input,Line));
            }
            p.Add(field);
            field.SetValueWithoutNotify(state.MusicQuery);
            MusicMark(p,681,112,27,"search",Aqua);
            var placeholder=Text(p,727,96,552,59,"Title, artist or album",25,Muted);
            placeholder.pickingMode=PickingMode.Ignore;
            Button clear=null, backspace=null;
            void Filter()
            {
                var matches=state.MusicResults().ToList();
                for(int i=0;i<rows.Length;i++)
                {
                    int index=matches.IndexOf(recordings[i]);
                    rows[i].style.display=index<0?DisplayStyle.None:DisplayStyle.Flex;
                    if(index>=0) rows[i].style.top=209+index*55;
                }
                count.text=matches.Count+(matches.Count==1?" result":" results");
                empty.style.display=matches.Count==0?DisplayStyle.Flex:DisplayStyle.None;
                bool typed=state.MusicQuery.Length>0;
                placeholder.style.display=typed?DisplayStyle.None:DisplayStyle.Flex;
                if(clear!=null)
                {
                    Available(clear,typed);
                    if(!musicTouchKeys)clear.style.display=typed?DisplayStyle.Flex:DisplayStyle.None;
                }
                if(backspace!=null) Available(backspace,typed);
            }
            field.RegisterValueChangedCallback(e=>{state.SetMusicQuery(e.newValue);Filter();});
            field.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode==KeyCode.Escape)
                {
                    if(musicTouchKeys){musicTouchKeys=false;RequestLayout();}
                    else dispatch("Cockpit back");
                    e.StopPropagation();
                }
                else if(e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter)
                {
                    var matches=state.MusicResults().Take(2).ToArray();
                    if(matches.Length==1)dispatch(matches[0].Title);
                    else if(matches.Length>1)p.Q<Button>(matches[0].Title)?.Focus();
                    e.StopPropagation();
                }
            });
            void Edit(string action)
            {
                state.Press(action);
                field.SetValueWithoutNotify(state.MusicQuery);
                field.cursorIndex=field.selectIndex=state.MusicQuery.Length;
                Filter();
            }
            if(musicTouchKeys)
            {
                Text(p,977,178,700,45,"On-screen keyboard",26,Muted,true);
                string[] keys = musicNumberKeys ? new[] {"1234567890"} : new[]{"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
                for(int row=0;row<keys.Length;row++)
                {
                    string rowKeys=keys[row];
                    float left=974+(10-rowKeys.Length)*45;
                    for(int col=0;col<rowKeys.Length;col++)
                    {
                        string key=rowKeys[col].ToString(), command="Music key "+key;
                        Key(p,left+col*90,255+row*68,80,60,command,key,null,Control.Soft,()=>Edit(command));
                    }
                }
                float lastY=musicNumberKeys?331:464;
                Key(p,974,lastY,151,62,"Music keyboard layout",musicNumberKeys?"ABC":"123",null,Control.Soft,()=>{
                    musicNumberKeys=!musicNumberKeys; RequestLayout();
                });
                Key(p,1138,lastY,278,62,"Music key Space","Space",null,Control.Soft,()=>Edit("Music key Space"));
                backspace=Key(p,1429,lastY,224,62,"Music backspace","Delete","back",Control.Soft,()=>Edit("Music backspace"));
                clear=Key(p,1666,lastY,202,62,"Clear music search","Clear",null,Control.Ghost,()=>Edit("Clear music search"));
            }
            else clear=Key(p,1174,97,125,58,"Clear music search","Clear",null,Control.Ghost,()=>Edit("Clear music search"));
            Filter();
            field.schedule.Execute(()=>{if(field.panel!=null && state.Scene=="musicSearch")field.Focus();});
        }

        void MusicLyrics(VisualElement p)
        {
            var item = SessionRecording.For(V("song"));
            if (item == null || !item.HasLyrics || !state.CanExploreMusic) { Media(p); return; }
            Color tint = ReleaseColour(item.Title);
            AudioBackdrop(p, F("alerts") ? 552 : 608, tint);
            MusicPageHeader(p, "APEX SESSIONS", "Timed lyrics");
            AlbumCover(p, 190, 187, 202, item.Title);
            Text(p, 189, 401, 357, 50, item.Title, 39, Ink, true, TextAnchor.MiddleLeft, true);
            Text(p, 191, 448, 349, 35, item.Artist, 22, Muted);
            Live(p, 191, 496, 321, 35, () => AudioTime(state.PlaybackSeconds) + "  /  " + AudioTime(state.ClipSeconds), 22, tint);
            Panel(p, 506, 191, 1, 335, Line);
            var prior = Text(p, 564, 205, 1260, 57, "", 30, Muted);
            var current = Text(p, 561, 267, 1290, 95, "", 55, Ink, true, TextAnchor.MiddleLeft, true);
            current.name = "Current timed lyric";
            var next = Text(p, 565, 365, 1250, 60, "", 30, Muted);
            Panel(p, 565, 442, 1262, 1, Line);
            Key(p, 560, 464, 236, 63, "Lyrics play or pause", F("playing") ? "Pause" : "Play", F("playing") ? "pause" : "play",
                Control.Soft, () => dispatch("Dock · Play or pause"));
            Live(p, 826, 468, 877, 52, () => {
                if (!F("playing")) return "";
                int upcoming = Array.FindIndex(item.LyricTimes, time => time > state.PlaybackSeconds);
                if (upcoming < 0) return "";
                int remaining = Mathf.CeilToInt(item.LyricTimes[upcoming] - state.PlaybackSeconds);
                return "Next line in " + remaining + (remaining == 1 ? " second" : " seconds");
            }, 21, Muted);
            int lastLine = -2;
            bool wasSinging = false;
            float reveal = 1;
            void UpdateLine()
            {
                int line = -1;
                for (int i = 0; i < item.LyricTimes.Length && state.PlaybackSeconds >= item.LyricTimes[i]; i++) line = i;
                bool singing = line >= 0 && state.PlaybackSeconds < item.LyricEnds[line];
                if (line == lastLine && singing == wasSinging) return;
                lastLine = line; wasSinging = singing; reveal = Reduced ? 1 : 0;
                int earlier = singing ? line - 1 : line;
                prior.text = earlier >= 0 ? item.LyricLines[earlier] : "";
                current.text = singing ? item.LyricLines[line] : line < 0 ? "Instrumental intro" : line == item.LyricLines.Length - 1 ? "Instrumental outro" : "Instrumental passage";
                current.style.color = singing ? Ink : tint;
                next.text = line + 1 < item.LyricLines.Length ? item.LyricLines[line + 1] : "";
            }
            UpdateLine();
            readings.Add(UpdateLine);
            animation.Add(dt => {
                if (reveal >= 1) return;
                reveal = Reduced ? 1 : Mathf.MoveTowards(reveal, 1, dt * 6);
                current.style.opacity = Mathf.Lerp(.7f, 1, reveal);
                current.style.translate = new Translate(0, 4 * (1 - reveal));
            });
        }
    }
}
