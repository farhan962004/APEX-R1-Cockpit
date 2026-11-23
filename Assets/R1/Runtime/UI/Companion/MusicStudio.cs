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
                _ => "APEX Sessions"
            };
            string status = !F("playing") ? (source == "FM" ? "Off" : "Paused") :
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

        static string CoverResource(string title) => title switch
        {
            "Coastline" => "Studio/coastline",
            "Afterglow" => "Studio/afterglow",
            _ => "Art/a009"
        };

        static string AudioTime(float seconds) =>
            ((int)seconds / 60) + ":" + ((int)seconds % 60).ToString("00");

        void AudioLibrary(VisualElement p, string id)
        {
            bool radio = id == "radio";
            Text(p, 181, 80, 1050, 77, radio ? "FM presets" : "APEX Sessions", 61, Ink, true, TextAnchor.MiddleLeft, true);
            Key(p, 1472, 86, 387, 62, "Back to Now Playing", "Now playing", "back", Control.Ghost, () => dispatch("Dock · Open media"));
            var list = SurfaceCard(p, 179, 167, 1680, 369);
            Kicker(list, 30, 20, 650, radio ? "WINDSOR  /  DEMO TUNER" : "LOCAL RECORDINGS");
            if (radio)
            {
                string[] stations = { "93.9 FM", "98.7 FM", "104.3 FM" };
                for (int i = 0; i < stations.Length; i++)
                {
                    string station = stations[i];
                    bool selected = V("source") == "FM radio" && V("song") == station;
                    var row = Touch(list, 21, 69 + i * 94, 1636, 83, station, () => dispatch(station), selected ? Control.Selected : Control.Soft);
                    Glyph(row, 24, 24, 35, selected ? "signal" : "audio", selected ? Aqua : Muted);
                    Text(row, 92, 5, 385, 72, station, 42, Ink, true, TextAnchor.MiddleLeft, true);
                    Text(row, 552, 7, 381, 67, "Preset " + (i + 1).ToString("00"), 25, Muted);
                    Text(row, 1116, 8, 432, 66, selected ? (F("playing") ? "Tuned" : "Selected") : "Tune", 24, selected ? Ink : Muted, false, TextAnchor.MiddleRight);
                    Glyph(row, 1574, 25, 31, selected ? "check" : "right", selected ? Aqua : Muted);
                }
                return;
            }
            for (int i = 0; i < SessionRecording.Library.Length; i++)
            {
                var recording = SessionRecording.Library[i];
                bool selected = V("source") == "Library" && V("song") == recording.Title;
                var row = Touch(list, 19, 68 + 94 * i, 1641, 85, recording.Title, () => dispatch(recording.Title),
                    selected ? Control.Selected : Control.Ghost);
                AlbumCover(row, 14, 9, 67, recording.Title);
                Text(row, 103, 4, 532, 73, recording.Title, 36, Ink, true, TextAnchor.MiddleLeft, true);
                Text(row, 653, 8, 359, 66, recording.Artist, 27, Muted);
                Text(row, 1111, 8, 140, 66, recording.Clip ? AudioTime(recording.Clip.length) : "—", 25, Muted, false, TextAnchor.MiddleRight);
                Text(row, 1282, 8, 252, 66, selected ? (F("playing") ? "Playing" : "Paused") : "Play", 24,
                    selected ? Ink : Muted, false, TextAnchor.MiddleRight);
                Glyph(row, 1575, 25, 31, selected && F("playing") ? "audio" : "play", selected ? Aqua : Muted);
                if (i < SessionRecording.Library.Length - 1) Panel(list, 120, 157 + 94 * i, 1477, 1, Line);
            }
        }

        void Media(VisualElement p)
        {
            string source = V("source"), song = V("song");
            bool fm = source == "FM radio", library = source == "Library";
            var deck = SurfaceCard(p, 178, 88, 1123, 449, true);
            bool playing = F("playing");
            var sleeve = Panel(deck, 24, 28, 313, 313, C("#0c1214"), 7);
            AlbumCover(sleeve, 6, 6, 301, song, fm);
            RevealRecording(sleeve);
            Glyph(deck, 30, 366, 27, fm ? "signal" : library ? "audio" : "bluetooth", Aqua);
            Text(deck, 70, 350, 262, 59, fm ? "Windsor FM" : library ? "APEX Sessions" : "Bluetooth", 26, Muted, true);
            Panel(deck, 367, 35, 4, 22, playing ? Road : Muted, 2);
            Kicker(deck, 385, 28, 685, playing ? "NOW PLAYING" : "PLAYBACK PAUSED");
            RevealRecording(Text(deck, 362, 60, 730, 86, song, 70, Ink, true, TextAnchor.MiddleLeft, true));
            Text(deck, 369, 144, 704, 44, library ? SessionRecording.For(song)?.Artist ?? V("artist") : V("artist"), 28, Muted);
            if (library)
            {
                var recording = SessionRecording.For(song);
                if (recording != null) RecordingProgress(deck, 365, 199, 709, recording);
            }
            else
            {
                Panel(deck, 370, 219, 704, 1, Line);
                Live(deck, 370, 227, 695, 45, () => AudioSummary() + (fm ? " · Demo tuner" : " · Demo phone"), 23, Muted);
            }
            Round(deck, 367, 286, 67, "Previous", "previous").tooltip = fm ? "Previous preset" : "Previous track";
            string action = fm ? (F("playing") ? "Radio off" : "Radio on") : V("playText");
            Key(deck, 449, 284, 241, 71, "Play or pause", action, fm ? "power" : playing ? "pause" : "play", Control.Primary);
            Round(deck, 705, 286, 67, "Next", "next").tooltip = fm ? "Next preset" : "Next track";
            if (library)
            {
                Key(deck, 794, 286, 282, 67, "Repeat recording", "Repeat one", "loop",
                    F("repeatOne") ? Control.Selected : Control.Soft);
                var next = SessionRecording.Following(song);
                var queue = Touch(deck, 364, 369, 713, 62, "Play next recording", () => dispatch("Play next recording"), Control.Overlay);
                Panel(queue, 3, 0, 705, 1, Line);
                Text(queue, 6, 6, 118, 52, F("repeatOne") ? "Skip to" : "Up next", 22, Muted);
                Text(queue, 129, 6, 530, 52, next.Title + "  ·  " + next.Artist, 25, Ink, true);
                Glyph(queue, 672, 20, 23, "next", Aqua);
            }

            var sources = SurfaceCard(p, 1319, 88, 540, 449);
            Kicker(sources, 29, 15, 288, "AUDIO SOURCES");
            Key(sources, 332, 8, 181, 45, "Audio sound settings", "Sound", "settings", Control.Ghost);
            void SourceRow(float y, string id, string title, string subtitle, string icon, bool current)
            {
                var row = Touch(sources, 20, y, 500, 70, id, () => dispatch(id), current ? Control.Selected : Control.Ghost);
                Glyph(row, 17, 20, 31, icon, current ? Aqua : Muted);
                Text(row, 68, 3, 372, 37, title, 27, Ink, true);
                Text(row, 68, 39, 372, 28, subtitle, 20, Muted);
                Glyph(row, 450, 24, 25, "right", current ? Aqua : Muted);
            }
            SourceRow(62, "APEX Sessions", "APEX Sessions", SessionRecording.Library.Length + " recordings", "list", library);
            SourceRow(142, "FM radio", "FM radio", "3 station presets", "signal", fm);
            string phoneStatus = F("valet") ? "Unavailable in Valet" : F("phone") ? "Demo phone connected" :
                !F("core") ? "Vehicle data unavailable" : F("park") ? "Connect a phone" : "Park to connect";
            SourceRow(222, "Bluetooth audio", "Bluetooth", phoneStatus, "bluetooth", source == "Bluetooth");
            Panel(sources, 28, 308, 482, 1, Line);
            Kicker(sources, 29, 333, 200, "VOLUME");
            var mute = Touch(sources, 343, 315, 168, 58, "Mute output", () => {
                float level = Mathf.Clamp01(Reading(V("volume"), 0) / 100);
                if (level > 0) previousVolume = level;
                volumeControl(level > 0 ? 0 : previousVolume, true);
            }, Control.Ghost);
            var muteLabel = Live(mute,9,3,150,49,()=>Reading(V("volume"),0) > 0 ? "Mute" : "Unmute",22,Aqua,true,TextAnchor.MiddleCenter);
            Show(Panel(mute,35,48,98,2,Aqua),()=>muteLabel.text == "Unmute");
            MusicVolume(sources, 29, 367, 478);
        }

        void RecordingProgress(VisualElement host, float x, float y, float width, SessionRecording recording)
        {
            var target = Box(host, x, y, width, 80);
            target.name = "Audio scrubber";
            bool hasRecording = recording.Clip != null;
            bool editable = F("park") && !F("callActive") && SeekRecording != null && hasRecording;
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
            void RememberVolume()
            {
                float level = Reading(V("volume"),0) / 100;
                if (level > 0) previousVolume = level;
            }
            void UpdateLevel(float local)
            {
                volumeControl(Mathf.Clamp01((local-50)/length),false);
                DrawLevel();
            }
            void DrawLevel(){
                float fraction=Mathf.Clamp01(Reading(V("volume"),0)/100);
                fill.style.width = length * fraction;
                knob.style.left = 39 + length * fraction;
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
