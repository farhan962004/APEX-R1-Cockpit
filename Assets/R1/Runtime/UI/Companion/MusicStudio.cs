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
            string song = V("song"), source = V("source");
            bool local = source == "Library", fm = source == "FM radio", playing = F("playing");
            var recording = local ? SessionRecording.For(song) : null;
            Color tint = fm ? C("#91cdbb") : ReleaseColour(song);
            float bottom = F("alerts") ? 552 : 608;
            AudioBackdrop(p, bottom, tint);
            Kicker(p, 191, 87, 367, local ? "APEX SESSIONS" : fm ? "FM RADIO" : "BLUETOOTH AUDIO");
            var sleeve = Panel(p, 190, 131, 350, 350, Color.Lerp(Line, tint, .15f), 4);
            sleeve.style.overflow = Overflow.Hidden;
            AlbumCover(sleeve, 2, 2, 346, song, fm);
            RevealRecording(sleeve);

            if (recording != null)
            {
                bool saved = state.PlaylistItems(CockpitState.Favourites).Contains(recording);
                var save = Touch(p, 190, 487, 190, 56, "Favourite recording", () => dispatch("Favourite recording"),
                    saved ? Control.Selected : Control.Ghost, state.CanEditMusic);
                MusicMark(save, 14, 14, 26, "heart", saved ? tint : Ink);
                Text(save, 50, 0, 136, 54, saved ? "Favourited" : "Favourite", 21, Ink, true);
                save.tooltip = !state.PersonalMusic ? "Available with the driver profile" : !state.VerifiedPark ? "Park to save favourites" : "Save to Favourites";
                if (recording.HasLyrics)
                    Key(p, 378, 487, 161, 56, "Show lyrics", "Lyrics", "list", Control.Ghost, null, state.CanExploreMusic)
                        .tooltip = state.CanExploreMusic ? "Timed lyrics" : F("redFault") ? "Paused for a critical warning" : "Lyrics available in Park";
            }
            else Text(p, 190, 487, 355, 53, fm ? "Windsor  ·  Demo tuner" : "R1 demo phone", 22, Muted);

            const float x = 582, width = 686;
            Panel(p, x, 96, 4, 23, playing ? tint : Muted, 2);
            Kicker(p, x + 16, 91, width - 16, fm ? (playing ? "ON AIR" : "TUNER OFF") : playing ? "NOW PLAYING" :
                local && state.QueueFinished ? "QUEUE FINISHED" : "PAUSED");
            RevealRecording(Text(p, x - 3, 128, width + 2, 85, song, 76, Ink, true, TextAnchor.MiddleLeft, true));
            string credit = recording != null ? recording.Artist + "   /   " + recording.Album : fm ? "Windsor FM  ·  Stereo preset" : "Audio from R1 demo phone";
            Text(p, x, 207, width, 42, credit, 28, Muted);
            if (recording != null) RecordingProgress(p, x, 265, width, recording);
            else
            {
                Panel(p, x, 274, width, 1, Line);
                Text(p, x, 279, width, 53, fm ? "Preset " + StationNumber(song) + " of 3" : "Wireless playback  ·  Demonstration source", 23, Muted);
            }
            const float transportY = 353;
            Round(p, x, transportY, 67, "Previous", "previous").tooltip = fm ? "Previous preset" : "Previous track";
            string playText = fm ? (playing ? "Radio off" : "Radio on") : playing ? "Pause" : local && state.QueueFinished ? "Replay" : "Play";
            Key(p, x + 81, transportY, 200, 67, "Play or pause", playText, fm ? "power" : playing ? "pause" : "play", Control.Primary);
            Round(p, x + 295, transportY, 67, "Next", "next", null, state.CanSkipRecording).tooltip = fm ? "Next preset" :
                state.CanSkipRecording ? "Next track" : "End of queue";
            if (local)
            {
                var shuffle = Touch(p, x + 390, transportY, 137, 67, "Shuffle recordings", () => dispatch("Shuffle recordings"),
                    F("shuffleMusic") ? Control.Selected : Control.Soft);
                MusicMark(shuffle, 12, 22, 23, "shuffle", Ink);
                Text(shuffle, 40, 0, 92, 65, "Shuffle", 21, Ink, true);
                var repeat = Touch(p, x + 539, transportY, 148, 67, "Repeat recording", () => dispatch("Repeat recording"),
                    F("repeatOne") || F("repeatList") ? Control.Selected : Control.Soft);
                Glyph(repeat, 9, 22, 23, "loop", Ink);
                Text(repeat, 37, 0, 110, 65, state.RepeatLabel, 19, Ink, true);
                repeat.tooltip = F("repeatOne") ? "One recording repeats. Tap to repeat the list." :
                    F("repeatList") ? "The queue repeats. Tap to turn repeat off." : "Playback stops at the end. Tap to repeat one recording.";
                Panel(p, x, 446, width, 1, Line);
                var next = state.QueuedNext;
                var preview = Touch(p, x, 456, width - 218, 77, "Play next recording",
                    () => dispatch("Play next recording"), Control.Ghost, next != null);
                Text(preview, 5, 3, 452, 30, F("repeatOne") ? "Skip to" : "Up next", 20, Muted);
                Text(preview, 5, 30, 452, 43, next?.Title ?? "End of queue", 28, Ink, true);
                Key(p, x + width - 202, 462, 202, 60, "Open music queue", "Queue", "list", Control.Soft);
            }
            else
            {
                Panel(p, x, 447, width, 1, Line);
                Key(p, x, 458, 370, 62, fm ? "Current station presets" : "Current phone device",
                    fm ? "Browse FM presets" : "Manage phone", fm ? "list" : "bluetooth", Control.Ghost,
                    () => dispatch(fm ? "FM radio" : "Audio phone devices"), fm || state.VerifiedPark);
            }

            Panel(p, 1308, 98, 1, 438, Line);
            const float sx = 1343, sw = 529;
            Kicker(p, sx, 89, 270, "SOURCE");
            Key(p, sx + 321, 79, 208, 53, "Audio sound settings", "Sound", "settings", Control.Ghost);
            void Source(float y, string action, string title, string subtitle, string glyph, bool selected)
            {
                var row = Touch(p, sx, y, sw, 67, action, () => dispatch(action), selected ? Control.Selected : Control.Ghost);
                Glyph(row, 17, 17, 32, glyph, selected ? tint : Muted);
                Text(row, 68, 3, 401, 32, title, 25, Ink, true);
                Text(row, 68, 35, 401, 26, subtitle, 18, Muted);
                Glyph(row, sw - 47, 21, 24, "right", selected ? tint : Muted);
            }
            Source(139, "APEX Sessions", "APEX Sessions", SessionRecording.Library.Length + " recordings  ·  Playlists", "list", local);
            Source(211, "FM radio", "FM radio", "3 Windsor presets", "signal", fm);
            string phoneStatus = F("valet") ? "Private in Valet" : F("phone") ? "R1 demo phone connected" :
                !F("core") ? "Vehicle data unavailable" : state.VerifiedPark ? "Pair a phone" : "Park to pair";
            Source(283, "Bluetooth audio", "Bluetooth", phoneStatus, "bluetooth", !local && !fm);
            Panel(p, sx, 362, sw, 1, Line);
            Kicker(p, sx, 369, 200, "VOLUME");
            var mute = Touch(p, sx + sw - 135, 362, 135, 49, "Mute output", ToggleMediaMute, Control.Ghost);
            Live(mute, 0, 0, 132, 47, () => Reading(V("volume"), 0) > 0 ? "Mute" : "Unmute", 21, Aqua, true, TextAnchor.MiddleCenter);
            MusicVolume(p, sx, 407, sw);
            var sync = Touch(p, sx, 481, sw, 59, "Toggle music sync", () => dispatch("Toggle music sync"),
                state.MusicSyncEnabled ? Control.Selected : Control.Ghost, state.CanToggleMusicSync);
            Glyph(sync, 13, 14, 29, "light", tint);
            Text(sync, 56, 2, 446, 29, "Music-reactive light", 21, Ink, true);
            Live(sync, 56, 30, 448, 24, () => !state.CanToggleMusicSync && !state.MusicSyncEnabled ? F("valet") ? "Unavailable in Valet" : "Park to enable" : state.MusicSyncStatus, 17, Muted);
            sync.tooltip = state.MusicSyncStatus;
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
