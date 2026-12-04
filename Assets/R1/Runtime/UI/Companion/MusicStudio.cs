using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        internal Action<float> SeekRecording { get; set; }
        float previousVolume = .5f;
        string lastAudioSource, lastRecording;
        float recordingReveal = 1;

        void AdvanceAudioFeedback(float dt)
        {
            string source = V("source"), recording = V("song");
            if (lastAudioSource != null && (source != lastAudioSource || recording != lastRecording))
                recordingReveal = 0;
            lastAudioSource = source;
            lastRecording = recording;
            recordingReveal = Reduced ? 1 : Mathf.MoveTowards(recordingReveal,1,dt * 5);
        }

        void RevealRecording(VisualElement element)
        {
            animation.Add(_=>
            {
                element.style.opacity = Mathf.Lerp(.68f,1,recordingReveal);
                element.style.translate = new Translate(0,5 * (1 - recordingReveal));
            });
        }

        void AudioPlaybackProgress(VisualElement host,float x,float y,float width)
        {
            if (V("source") != "Library" || F("callActive")) return;
            Panel(host,x,y,width,2,Line);
            var played = Panel(host,x,y,0,2,Aqua);
            readings.Add(()=>
            {
                played.style.width = width * state.PlaybackPosition;
                played.style.backgroundColor = F("playing") && Reading(V("volume"),0) > 0 ? Aqua : Muted;
            });
        }

        string AudioSummary()
        {
            string source = V("source") switch
            {
                "FM radio" => "FM",
                "Bluetooth" => "Bluetooth",
                _ => "Library"
            };
            string status = !F("playing") ? (source == "FM" ? "Off" : source == "Library" && state.QueueFinished ? "Ended" : "Paused") :
                Reading(V("volume"),0) == 0 ? "Muted" : source == "FM" ? "Tuned" : "Playing";
            return source + " · " + status;
        }

        void AlbumCover(VisualElement host,float x,float y,float size,string title,bool fm=false,bool bluetooth=false)
        {
            if(bluetooth){
                var device=Panel(host,x,y,size,size,C("#1b2c40"),size*.027f);
                Color blue=C("#abcef6");
                Drawing(device,0,0,size,size,pen=>{
                    for(int i=0;i<3;i++) Arc(pen,size*.5f,size*.49f,size*(.21f+.094f*i),0,360,C("#344e68"),size*.005f);
                });
                Glyph(device,size*.35f,size*.33f,size*.30f,"bluetooth",blue);
                Text(device,size*.06f,size*.80f,size*.88f,size*.13f,"R1 DEMO PHONE",size*.065f,blue,true,TextAnchor.MiddleCenter);
            }else if(fm){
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
                Panel(face,size*(.09f+.82f*position),size*.64f,Mathf.Max(2,size*.01f),size*.25f,F("playing") ? Aqua : Muted);
            }else Picture(host,x,y,size,size,CoverResource(title),Color.white,ScaleMode.ScaleAndCrop);
        }

        static string CoverResource(string title) => SessionRecording.For(title)?.CoverPath ?? "Art/a009";

        static string AudioTime(float seconds) =>
            ((int)seconds / 60) + ":" + ((int)seconds % 60).ToString("00");

        static Color ReleaseColour(string title) => title switch {
            "Coastline" => C("#97d9cb"), "Afterglow" => C("#e8b59e"), "Blue Hour" => C("#b7c5fa"),
            "Foundry Line" => C("#ebbb86"), "Rain on Glass" => C("#95c7db"), _ => C("#a3c6ee")
        };

        // One continuous field of colour from the sleeve to the controls.
        static void AudioBackdrop(VisualElement parent, float bottom, Color tint)
        {
            float width = 1774, height = bottom - 69;
            var field = Box(parent, 146, 69, width, height);
            field.generateVisualContent += context =>
            {
                var mesh = context.Allocate(4, 6);
                Color a = Color.Lerp(Base, tint, .18f), b = Color.Lerp(Base, tint, .04f);
                mesh.SetNextVertex(new Vertex { position = new Vector3(0, 0, Vertex.nearZ), tint = a });
                mesh.SetNextVertex(new Vertex { position = new Vector3(width, 0, Vertex.nearZ), tint = b });
                mesh.SetNextVertex(new Vertex { position = new Vector3(width, height, Vertex.nearZ), tint = Base });
                mesh.SetNextVertex(new Vertex { position = new Vector3(0, height, Vertex.nearZ), tint = Color.Lerp(Base, tint, .045f) });
                mesh.SetNextIndex(0); mesh.SetNextIndex(1); mesh.SetNextIndex(2);
                mesh.SetNextIndex(2); mesh.SetNextIndex(3); mesh.SetNextIndex(0);
            };
        }

        void Media(VisualElement p)
        {
            if(F("callActive")){InterruptedMedia(p);return;}
            string source = V("source"), song = V("song");
            bool local = source == "Library", fm = source == "FM radio", playing = F("playing");
            bool parked = state.CanExploreMusic;
            var recording = local ? SessionRecording.For(song) : null;
            Color tint = fm ? C("#95d1bd") : local ? ReleaseColour(song) : C("#98bef3");
            AudioBackdrop(p, F("alerts") ? 552 : 608, tint);
            Text(p, 185, 82, 532, 66, "Audio", 55, Ink, true, TextAnchor.MiddleLeft, true);
            void Source(float x, float width, string action, string label, string glyph, bool selected)
            {
                var button = Touch(p,x,88,width,58,action,()=>dispatch(action),Control.Ghost);
                Glyph(button,12,15,26,glyph,selected?tint:Muted);
                Text(button,52,0,width-60,52,label,24,selected?Ink:Muted,selected);
                if (selected) Panel(button,9,53,width-20,3,tint,2);
            }
            Source(897,315,"APEX Sessions",parked?"Library":"Quick play","list",local);
            Source(1233,290,"FM radio","FM presets","signal",fm);
            string phoneLabel=F("valet")?"Bluetooth · Valet":F("phone")?"Bluetooth":state.VerifiedPark?"Bluetooth · Pair":"Bluetooth · Park";
            Source(1547,321,"Bluetooth audio",phoneLabel,"bluetooth",!local&&!fm);
            Panel(p,189,155,1680,1,Line);

            var sleeve = Panel(p,190,182,297,297,Color.Lerp(Line,tint,.32f),4);
            sleeve.style.overflow=Overflow.Hidden;
            AlbumCover(sleeve,2,2,293,song,fm,!local&&!fm);
            RevealRecording(sleeve);
            if (recording != null)
            {
                bool saved=state.PlaylistItems(CockpitState.Favourites).Contains(recording);
                if(parked || saved)
                {
                    var save=Touch(p,185,484,155,56,"Favourite recording",()=>dispatch("Favourite recording"),
                        saved?Control.Selected:Control.Ghost,state.CanEditMusic);
                    MusicMark(save,8,14,25,"heart",saved?tint:Ink);
                    Text(save,41,0,110,54,saved?"Saved":"Save",22,Ink,true);
                    save.tooltip=state.CanEditMusic?"Save to Favourites":"Save with the driver profile in Park";
                }
                if (recording.HasLyrics)
                {
                    var lyrics=Touch(p,342,484,163,56,"Show lyrics",()=>dispatch("Show lyrics"),Control.Ghost,parked);
                    Glyph(lyrics,12,15,25,"list",Ink);
                    Text(lyrics,49,0,107,54,"Lyrics",22,Ink,true);
                    lyrics.tooltip=parked?"Synced lyrics":"Lyrics available in Park";
                }
            }
            else if(fm) Text(p,190,481,301,53,"Windsor FM",21,Muted);
            else if(parked)Key(p,184,484,315,56,"Current phone device","Manage device","bluetooth",Control.Ghost,()=>dispatch("Audio phone devices"));

            const float x=529, width=714;
            Kicker(p,x,180,width,local ? playing?"NOW PLAYING":state.QueueFinished?"QUEUE FINISHED":"PAUSED" :
                fm ? playing?"ON AIR":"RADIO OFF" : playing?"BLUETOOTH PLAYING":"BLUETOOTH PAUSED");
            var broadcast=fm?SessionRecording.Broadcast(song):null;
            RevealRecording(Text(p,x-3,215,width+4,93,broadcast?.Title??song,75,Ink,true,TextAnchor.MiddleLeft,true));
            var creditItem=recording??broadcast??SessionRecording.For(song);
            string credit=creditItem==null?V("artist"):creditItem.Artist;
            if(fm) credit+="   /   "+song;
            else if(creditItem!=null && creditItem.Album!=credit && creditItem.Album!=song) credit+="   /   "+creditItem.Album;
            Text(p,x,304,width,41,credit,27,Muted);
            if(recording!=null) RecordingProgress(p,x,356,width,recording);
            else
            {
                Panel(p,x,370,width,1,Line);
                Glyph(p,x+3,388,27,fm?"signal":"bluetooth",tint);
                Text(p,x+51,377,width-56,48,fm?"Preset "+StationNumber(song)+" of 3   ·   Windsor FM":"R1 demo phone   ·   Bluetooth audio",22,Muted);
            }
            const float ty=457;
            Round(p,x,ty,66,"Previous","previous").tooltip=fm?"Previous preset":"Previous recording";
            string playText=fm?playing?"Turn off":"Turn on":playing?"Pause":local&&state.QueueFinished?"Replay":"Play";
            Key(p,x+81,ty,200,66,"Play or pause",playText,fm?"power":playing?"pause":"play",Control.Primary);
            Round(p,x+296,ty,66,"Next","next",null,state.CanSkipRecording).tooltip=fm?"Next preset":state.CanSkipRecording?"Next recording":"End of queue";
            if (local && parked)
            {
                var shuffle=Touch(p,x+387,ty,143,66,"Shuffle recordings",()=>dispatch("Shuffle recordings"),
                    F("shuffleMusic")?Control.Selected:Control.Soft);
                MusicMark(shuffle,15,21,23,"shuffle",Ink);
                Text(shuffle,43,0,94,64,"Shuffle",21,Ink,true);
                var repeat=Touch(p,x+542,ty,168,66,"Repeat recording",()=>dispatch("Repeat recording"),
                    F("repeatOne")||F("repeatList")?Control.Selected:Control.Soft);
                Glyph(repeat,11,21,23,"loop",Ink);
                Text(repeat,41,0,122,64,state.RepeatLabel,20,Ink,true);
                repeat.tooltip=F("repeatOne")?"Repeat this recording. Tap for list repeat.":
                    F("repeatList")?"Repeat this list. Tap to turn repeat off.":"Stop at the end of the queue. Tap for repeat one.";
            }
            Panel(p,1285,181,1,350,Line);
            const float sx=1320, sw=549;
            if(local)
            {
                Kicker(p,sx,181,302,F("repeatOne")?"SKIP TO":"UP NEXT");
                if(parked) Key(p,sx+377,174,172,54,"Open music queue","Queue","list",Control.Ghost);
                var next=state.QueuedNext;
                if(next!=null)
                {
                    var preview=Touch(p,sx,231,sw,84,"Play next recording",()=>dispatch("Play next recording"),Control.Ghost);
                    AlbumCover(preview,4,5,70,next.Title);
                    Text(preview,90,2,383,42,next.Title,29,Ink,true);
                    Text(preview,91,43,382,35,next.Artist,21,Muted);
                    Glyph(preview,502,27,25,"play",tint);
                    preview.tooltip="Play "+next.Title+" now";
                }
                else
                {
                    Text(p,sx+3,228,sw-8,53,"End of queue",33,Ink,true);
                    Text(p,sx+4,278,sw-8,36,F("repeatOne")?"Current recording repeats":
                        parked?"Choose another recording in Library":"Open Quick play for another recording",21,Muted);
                }
                int count=state.MusicQueue.Count;
                Text(p,sx+3,320,sw-8,36,state.QueueName+(count==0?"":"   ·   "+count+(count==1?" track queued":" tracks queued")),20,Muted);
            }
            else
            {
                var last=state.LibraryBookmark;
                Kicker(p,sx,181,sw,"FROM YOUR LIBRARY");
                if(last!=null)
                {
                    var resume=Touch(p,sx,232,sw,93,"Resume local session",()=>dispatch("Resume local session"),Control.Soft);
                    AlbumCover(resume,9,10,71,last.Title);
                    Text(resume,96,2,395,43,last.Title,29,Ink,true);
                    Text(resume,97,46,395,37,state.LibraryBookmarkSample>0?"Resume recording":"Play recording",21,Muted);
                    Glyph(resume,502,31,27,"play",tint);
                }
                else Text(p,sx+2,234,sw-8,66,"Choose a recording in Library",28,Muted);
                Text(p,sx+2,325,sw-8,32,last==null?"APEX Sessions":state.QueueName,20,Muted);
            }
            Panel(p,sx,365,sw,1,Line);
            var sync=Touch(p,sx,381,sw,76,"Toggle music sync",()=>dispatch("Toggle music sync"),Control.Ghost,state.CanToggleMusicSync);
            Glyph(sync,5,20,31,"light",tint);
            Text(sync,53,0,374,38,"Music sync",26,Ink,true);
            Live(sync,54,37,388,31,()=>!state.CanToggleMusicSync&&!state.MusicSyncEnabled?
                F("valet")?"Unavailable in Valet":"Park to enable":state.MusicSyncStatus,20,Muted);
            SwitchThumb(sync,sw-82,18,"Music sync",state.MusicSyncEnabled);
            Key(p,sx,469,sw,57,"Listening lights","Cabin lighting","light",Control.Ghost,()=>{
                dispatch("Listening lights");
                openListeningLighting=state.Scene=="cabinLighting" && state.CanTuneLighting;
            });
        }

        void InterruptedMedia(VisualElement p)
        {
            bool fm=V("source")=="FM radio",bluetooth=V("source")=="Bluetooth";
            Color tint=bluetooth?Aqua:fm?C("#95d1bd"):ReleaseColour(V("song"));
            AudioBackdrop(p,F("alerts")?552:608,tint);
            Text(p,185,82,790,67,"Audio",55,Ink,true,TextAnchor.MiddleLeft,true);
            AlbumCover(p,190,186,266,V("song"),fm,bluetooth);
            Kicker(p,507,185,700,"AUDIO PAUSED FOR CALL");
            var broadcast=fm?SessionRecording.Broadcast(V("song")):null;
            Text(p,503,229,756,93,broadcast?.Title??V("song"),66,Ink,true,TextAnchor.MiddleLeft,true);
            Text(p,508,337,729,62,F("wasPlaying")?"Playback resumes when the call ends.":"Playback will stay paused.",27,Muted);
            Panel(p,1260,188,1,259,Line);
            Glyph(p,1304,194,32,"phone",Aqua);
            Live(p,1353,180,464,55,()=>state.CallPhase==CabinCallPhase.Ringing?"Incoming call":
                 state.CallPhase==CabinCallPhase.Dialling?"Dialling":"Call in progress",28,Aqua,true);
            Text(p,1300,244,550,61,state.CurrentContact?.Name??V("call"),38,Ink,true,TextAnchor.MiddleLeft,true);
            Key(p,1304,346,352,70,"Audio view call","View call","phone",Control.Soft,()=>dispatch("Open phone"));
        }

        static int StationNumber(string station) => station == "104.3 FM" ? 3 : station == "98.7 FM" ? 2 : 1;

        static void MusicMark(VisualElement p, float x, float y, float size, string icon, Color tint)
        {
            Drawing(p, x, y, size, size, pen => {
                Vector2 At(float a, float b) => P(a * size / 24, b * size / 24);
                float line = size * .084f;
                if (icon == "heart")
                {
                    pen.strokeColor = tint; pen.lineWidth = line; pen.lineJoin = LineJoin.Round;
                    pen.BeginPath(); pen.MoveTo(At(12, 21));
                    pen.BezierCurveTo(At(10, 19), At(2, 13), At(2, 8));
                    pen.BezierCurveTo(At(2, 2), At(9, 1), At(12, 7));
                    pen.BezierCurveTo(At(15, 1), At(22, 2), At(22, 8));
                    pen.BezierCurveTo(At(22, 13), At(14, 19), At(12, 21)); pen.ClosePath(); pen.Stroke();
                }
                else if (icon == "shuffle")
                {
                    Stroke(pen, tint, line, At(2, 6), At(5, 6), At(8, 9));
                    Stroke(pen, tint, line, At(2, 18), At(5, 18), At(15, 6), At(21, 6));
                    Stroke(pen, tint, line, At(13, 15), At(16, 18), At(21, 18));
                    Stroke(pen, tint, line, At(18, 3), At(21, 6), At(18, 9));
                    Stroke(pen, tint, line, At(18, 15), At(21, 18), At(18, 21));
                }
                else if (icon == "up") Stroke(pen, tint, line, At(4, 15), At(12, 7), At(20, 15));
                else if (icon == "search")
                {
                    Arc(pen, 10 * size / 24, 10 * size / 24, 7 * size / 24, 0, 360, tint, line);
                    Stroke(pen, tint, line, At(15, 15), At(22, 22));
                }
                else
                    for (int i = 0; i < 3; i++) Arc(pen, (4 + i * 8) * size / 24, size / 2, line * .55f, 0, 360, tint, line);
            });
        }

        void RecordingProgress(VisualElement host, float x, float y, float width, SessionRecording recording)
        {
            var target = Box(host, x, y, width, 80);
            target.name = "Audio scrubber";
            bool hasRecording = recording.Clip != null;
            bool editable = state.VerifiedPark && !F("callActive") && SeekRecording != null && hasRecording;
            target.pickingMode = editable ? PickingMode.Position : PickingMode.Ignore;
            target.focusable = editable;
            target.tabIndex = editable ? 0 : -1;
            target.tooltip = editable ? "Seek recording" : "Playback position";
            const float inset = 6;
            float trackWidth = width - 2 * inset;
            int pointer = -1;
            float preview = 0;
            float Position() => pointer == -1 ? state.PlaybackPosition : preview;
            var waveform = recording.Waveform();
            bool focused = false;
            var graphic = Drawing(target, inset, 2, trackWidth, 41, pen => {
                float progress = Mathf.Clamp01(Position());
                Color active = pointer >= 0 ? Road : F("playing") && Reading(V("volume"),0) > 0 ? Aqua : Muted;
                if (waveform.Length == 0) Stroke(pen, Line, 3, P(0, 21), P(trackWidth, 21));
                for (int i = 0; i < waveform.Length; i++)
                {
                    float at = (i + .5f) / waveform.Length;
                    float h = Mathf.Max(2, waveform[i] * 15);
                    Stroke(pen,at <= progress ? active : C("#647779"),3,P(at * trackWidth,21 - h),P(at * trackWidth,21 + h));
                }
                float needle = Mathf.Clamp(trackWidth * progress, 2, trackWidth - 2);
                Stroke(pen,pointer >= 0 ? Road : Ink,3,P(needle,3),P(needle,38));
                if (focused || pointer >= 0)
                    Stroke(pen,active,2,P(0,40),P(trackWidth,40));
            });
            Live(target,inset,43,132,35,()=>AudioTime(Position() * state.ClipSeconds),20,Muted);
            Show(Text(target,134,43,width-270,35,"Seeking",20,Aqua,true,TextAnchor.MiddleCenter),()=>pointer >= 0);
            if (!editable)
            {
                string reason = !hasRecording || SeekRecording == null ? "Seeking unavailable" :
                    F("callActive") ? "Call in progress" : "Park to seek";
                Text(target,134,43,width-270,35,reason,20,Muted,false,TextAnchor.MiddleCenter);
            }
            Text(target,width-134,43,128,35,recording.Clip ? AudioTime(recording.Clip.length) : "—",20,Muted,false,TextAnchor.MiddleRight);
            int lastPixel = -1;
            bool lastAudible = false;
            readings.Add(() => {
                int pixel = Mathf.RoundToInt(trackWidth * Position());
                bool audible = F("playing") && Reading(V("volume"),0) > 0;
                if (lastPixel != pixel || lastAudible != audible)
                {
                    lastPixel = pixel;
                    lastAudible = audible;
                    graphic.MarkDirtyRepaint();
                }
            });
            if (!editable) return;
            float At(Vector3 position) => Mathf.Clamp01((target.WorldToLocal(position).x - inset) / trackWidth);
            target.RegisterCallback<PointerDownEvent>(e => {
                if (pointer >= 0 || e.button != 0) return;
                pointer = e.pointerId; preview = At(e.position); target.CapturePointer(pointer); target.Focus();
                graphic.MarkDirtyRepaint(); e.StopPropagation();
            });
            target.RegisterCallback<PointerMoveEvent>(e => {
                if (e.pointerId != pointer) return;
                preview = At(e.position); graphic.MarkDirtyRepaint();
            });
            target.RegisterCallback<PointerUpEvent>(e => {
                if (e.pointerId != pointer) return;
                preview = At(e.position); pointer = -1;
                SeekRecording(preview);
                if (target.HasPointerCapture(e.pointerId)) target.ReleasePointer(e.pointerId);
                graphic.MarkDirtyRepaint(); e.StopPropagation();
            });
            void Cancel(int id)
            {
                if (id != pointer) return;
                pointer = -1;
                graphic.MarkDirtyRepaint();
            }
            target.RegisterCallback<PointerCancelEvent>(e=>Cancel(e.pointerId));
            target.RegisterCallback<PointerCaptureOutEvent>(e=>Cancel(e.pointerId));
            target.RegisterCallback<FocusInEvent>(_=>{focused=true;graphic.MarkDirtyRepaint();});
            target.RegisterCallback<FocusOutEvent>(_=>{focused=false;graphic.MarkDirtyRepaint();});
            target.RegisterCallback<KeyDownEvent>(e => {
                if (e.keyCode != KeyCode.LeftArrow && e.keyCode != KeyCode.RightArrow) return;
                SeekRecording(Mathf.Clamp01(Position() + (e.keyCode == KeyCode.LeftArrow ? -.1f : .1f)));
                graphic.MarkDirtyRepaint(); e.StopPropagation();
            });
        }

        void ToggleMediaMute()
        {
            float level=Mathf.Clamp01(Reading(V("volume"),0)/100);
            if(level>0)previousVolume=level;
            volumeControl(level>0?0:previousVolume,true);
        }

        void MusicVolume(VisualElement host,float x,float y,float width,bool compact=false)
        {
            var target=new VisualElement{name=compact?"Dock volume slider":"Audio volume slider",focusable=true,tabIndex=0,tooltip="Media volume"};
            Place(target,x,y,width,compact?80:72);target.pickingMode=PickingMode.Position;host.Add(target);
            if(!compact)Glyph(target,0,21,29,"volume",Muted);
            float inset=compact?12:50, length=width-inset-(compact?68:92);
            float centre=compact?37:36;
            Panel(target,inset,centre-3,length,6,Line,3);
            var fill=Panel(target,inset,centre-3,0,6,Aqua,3);
            var knob=Panel(target,inset-11,centre-12,22,24,Ink,9);
            float labelWidth=compact?65:86;
            Live(target,width-labelWidth,4,labelWidth,62,()=>V("volume"),compact?22:25,Ink,true,TextAnchor.MiddleRight);
            void RememberVolume()
            {
                float level = Reading(V("volume"),0) / 100;
                if (level > 0) previousVolume = level;
            }
            void UpdateLevel(float local)
            {
                volumeControl(Mathf.Clamp01((local-inset)/length),false);
                DrawLevel();
            }
            void DrawLevel(){
                float fraction=Mathf.Clamp01(Reading(V("volume"),0)/100);
                fill.style.width = length * fraction;
                knob.style.left = inset - 11 + length * fraction;
                fill.style.backgroundColor = fraction > 0 ? Aqua : Muted;
            }
            int pointer=-1;
            target.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button!=0 || pointer!=-1)return;
                pointer=e.pointerId;target.CapturePointer(pointer);target.Focus();
                RememberVolume();
                UpdateLevel(target.WorldToLocal(e.position).x);e.StopPropagation();
            });
            target.RegisterCallback<PointerMoveEvent>(e=>{if(pointer==e.pointerId)UpdateLevel(target.WorldToLocal(e.position).x);});
            void Finish(int id){
                if(id!=pointer)return;pointer=-1;
                volumeControl(Reading(V("volume"),0)/100,true);
                RememberVolume();
                if(target.HasPointerCapture(id))target.ReleasePointer(id);
            }
            target.RegisterCallback<PointerUpEvent>(e=>{if(pointer==e.pointerId){UpdateLevel(target.WorldToLocal(e.position).x);Finish(e.pointerId);}});
            target.RegisterCallback<PointerCancelEvent>(e=>Finish(e.pointerId));
            target.RegisterCallback<PointerCaptureOutEvent>(e=>Finish(e.pointerId));
            target.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode!=KeyCode.LeftArrow && e.keyCode!=KeyCode.RightArrow)return;
                RememberVolume();
                volumeControl(Mathf.Clamp01((Reading(V("volume"),0)+(e.keyCode==KeyCode.LeftArrow?-5:5))/100),true);
                RememberVolume();
                DrawLevel();e.StopPropagation();
            });
            target.RegisterCallback<FocusInEvent>(_=>knob.style.backgroundColor=Aqua);
            target.RegisterCallback<FocusOutEvent>(_=>knob.style.backgroundColor=Ink);
            RememberVolume();
            readings.Add(DrawLevel);DrawLevel();
        }

    }
}
