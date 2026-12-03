using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        bool musicNumberKeys, musicTouchKeys;

        void AudioLibrary(VisualElement p, string scene)
        {
            switch (scene)
            {
                case "radio": RadioPresets(p); break;
                case "musicSearch": MusicSearch(p); break;
                case "musicPlaylists": MusicPlaylists(p); break;
                case "musicPlaylist": MusicPlaylist(p); break;
                case "musicMixEdit": EditMusicMix(p); break;
                case "musicOptions": MusicRecordingOptions(p); break;
                case "musicQueue": MusicQueuePage(p); break;
                case "musicLyrics": MusicLyrics(p); break;
                default: CataloguePage(p); break;
            }
        }

        void MusicPageHeader(VisualElement p, string section, string title)
        {
            Kicker(p, 188, 83, 900, section);
            Text(p, 184, 113, 1120, 69, title, 59, Ink, true, TextAnchor.MiddleLeft, true);
            Key(p, 1576, 95, 293, 65, "Back to Now Playing", "Now playing", "audio", Control.Ghost, () => dispatch("Dock · Open media"));
        }

        void MusicShelf(VisualElement p, string selected)
        {
            Panel(p, 509, 191, 1, 339, Line);
            void Link(float y, string id, string title, string icon, bool enabled = true)
            {
                var row = Touch(p, 178, y, 308, 65, id, () => {
                    if (id == "Search music") {musicNumberKeys=false;musicTouchKeys=false;}
                    dispatch(id);
                }, selected == id ? Control.Selected : Control.Ghost, enabled);
                if (icon == "search") MusicMark(row, 19, 19, 27, icon, Ink);
                else Glyph(row, 18, 18, 29, icon, Ink);
                Text(row, 66, 0, 229, 63, title, 25, Ink, true);
                if (!enabled) row.tooltip = state.MusicPriorityWarning ? "Paused for the vehicle warning" :
                    !state.CanExploreMusic ? "Available in Park" : "Select a local recording to start a queue";
            }
            Link(200, "APEX Sessions", "Recordings", "audio");
            Link(272, "Open playlists", "Playlists", "layers", state.CanExploreMusic);
            Link(344, "Search music", state.VerifiedPark ? "Search" : "Search in Park", "search", state.CanExploreMusic);
            Link(416, "Open music queue", "Queue", "list", V("source") == "Library" && state.CanExploreMusic);
            if(V("source")!="Library" && state.LibraryBookmark!=null)
                Link(480,"Resume local session","Resume library","play");
        }

        void CataloguePage(VisualElement p)
        {
            if (!state.CanExploreMusic)
            {
                MusicPageHeader(p,"APEX SESSIONS","Quick play");
                Kicker(p,189,206,328,state.MusicPriorityWarning?"VEHICLE WARNING":"WHILE DRIVING");
                Key(p,181,257,322,71,"FM radio","FM presets","signal",Control.Soft);
                Key(p,181,346,322,71,"Search music",state.MusicPriorityWarning?"Search paused":"Search in Park","search",Control.Ghost,null,false);
                var available=state.DrivingRecordings();
                Panel(p,524,195,1,331,Line);
                for(int row=0;row<available.Count;row++) MusicTrackRow(p,549,207+row*98,1308,84,available[row].Recording,false,context:available[row].Reason);
                return;
            }
            MusicPageHeader(p, "APEX SESSIONS", "Library");
            MusicShelf(p, "APEX Sessions");
            Text(p, 546, 141, 695, 38, SessionRecording.Library.Length + " recordings", 22, Muted);
            int i = 0;
            foreach (var item in SessionRecording.Library) MusicTrackRow(p, 535, 182 + i++ * 61, 1335, 60, item, true);
        }

        void MusicTrackRow(VisualElement p, float x, float y, float w, float h, SessionRecording item, bool options, string action = null, string context = null)
        {
            bool playingItem = V("source") == "Library" && V("song") == item.Title;
            float controls = options && state.CanExploreMusic ? 77 : 0;
            string id = action ?? item.Title;
            var row = Touch(p, x, y, w - controls, h, id, () => dispatch(id), playingItem ? Control.Selected : Control.Ghost);
            AlbumCover(row, 9, 4, h - 8, item.Title);
            float left = h + 19;
            bool compact = w < 910;
            string credit = item.HasLyrics ? item.Artist + "  ·  Lyrics" : item.Artist;
            if (compact)
            {
                Text(row, left, 2, w - controls - left - 83, 30, item.Title, 24, Ink, true);
                Text(row, left, 29, w - controls - left - 83, h - 29, credit, 17, Muted);
            }
            else
            {
                Text(row, left, 0, w * .32f, h - 2, item.Title, 28, Ink, true, TextAnchor.MiddleLeft, true);
                Text(row, w * .38f, 0, w * .19f, h - 2, credit, 22, Muted);
                Text(row, w * .59f, 0, w * .21f, h - 2, context??item.Album, 21, Muted);
            }
            string runtime = item.Clip ? AudioTime(item.Clip.length) : "—";
            Text(row, w - controls - 120, 1, 64, h - 2, runtime, 20, Muted, false, TextAnchor.MiddleRight);
            Glyph(row, w - controls - 39, (h - 22) / 2, 22, playingItem && F("playing") ? "audio" : "play", playingItem ? Aqua : Muted);
            if (controls > 0)
            {
                var more = Touch(p, x + w - controls + 4, y, controls - 4, h, "Recording options " + item.Title,
                    () => dispatch("Recording options " + item.Title), Control.Ghost);
                MusicMark(more, 22, (h - 26) / 2, 27, "more", Muted);
                more.tooltip = "Options for " + item.Title;
            }
        }

        void RadioPresets(VisualElement p)
        {
            MusicPageHeader(p, "WINDSOR FM", "FM presets");
            string[] stations = { "93.9 FM", "98.7 FM", "104.3 FM" };
            Panel(p, 181, 210, 1684, 1, Line);
            for (int i = 0; i < stations.Length; i++)
            {
                string frequency = stations[i];
                var programme = SessionRecording.Broadcast(frequency);
                bool selected = V("source") == "FM radio" && V("song") == frequency;
                bool remembered = !selected && frequency==state.LastTunedStation;
                float x = 185 + i * 565;
                var station = Touch(p, x, 226, 535, 262, frequency, () => dispatch(frequency), selected ? Control.Selected : Control.Ghost);
                Kicker(station, 22, 18, 420, "PRESET  " + (i + 1).ToString("00"));
                Text(station, 19, 55, 376, 92, frequency.Split(' ')[0], 81, Ink, true, TextAnchor.MiddleLeft, true);
                Text(station, 340, 92, 152, 45, "MHz", 25, Muted);
                float position = Reading(frequency.Replace(" FM", ""));
                for (int tick = 0; tick <= 36; tick++)
                    Panel(station, 24 + tick * 13.05f, tick % 4 == 0 ? 161 : 169, 2, tick % 4 == 0 ? 18 : 10, Quiet);
                Panel(station, 23 + 470 * Mathf.InverseLerp(88, 108, position), 150, 3, 37, Aqua);
                Text(station,22,199,425,38,programme.Title+"  /  "+programme.Artist,23,Ink,true);
                Text(station,23,232,385,27,selected ? F("playing") ? "Tuned" : "Tuner off" : remembered?"Last tuned":"Tune to station",17,selected||remembered?Aqua:Muted);
                Glyph(station, 473, 210, 26, selected ? "check" : "right", selected ? Aqua : Muted);
            }
        }

        void MusicPlaylists(VisualElement p)
        {
            MusicPageHeader(p, "APEX SESSIONS", "Playlists");
            MusicShelf(p, "Open playlists");
            string[] names = { CockpitState.NightDrive, CockpitState.MyMix, CockpitState.Favourites };
            string[] descriptions = { "An after-dark selection from the studio", "A mix you can edit in Park", "Recordings saved with the heart" };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                var items = state.PlaylistItems(name);
                bool personal = name != CockpitState.NightDrive;
                bool enabled = !personal || state.PersonalMusic;
                var row = Touch(p, 535, 191 + i * 111, 1330, 107, "Playlist " + name, () => dispatch("Playlist " + name), Control.Ghost, enabled);
                var fan = Box(row, 12, 9, 104, 87);
                if (items.Count > 0)
                {
                    AlbumCover(fan, 0, 0, 84, items[0].Title);
                    if (items.Count > 1) { Panel(fan, 48, 27, 59, 60, Base); AlbumCover(fan, 51, 30, 54, items[1].Title); }
                }
                else
                {
                    Panel(fan, 0, 0, 83, 83, C("#243339"), 4);
                    if (name == CockpitState.Favourites) MusicMark(fan, 25, 25, 33, "heart", Aqua);
                    else Glyph(fan, 23, 23, 37, "list", Aqua);
                }
                Text(row, 133, 3, 679, 56, name, 37, Ink, true, TextAnchor.MiddleLeft, true);
                Text(row, 134, 57, 814, 38, enabled ? descriptions[i] : "Available with the driver profile", 22, Muted);
                if (enabled) Text(row, 982, 21, 260, 61, items.Count + (items.Count == 1 ? " recording" : " recordings"), 23, Muted, false, TextAnchor.MiddleRight);
                Glyph(row, 1278, 36, 29, enabled ? "right" : "lock", Aqua);
            }
        }

        void MusicPlaylist(VisualElement p)
        {
            string name = state.BrowsedPlaylist;
            var items = state.PlaylistItems(name);
            MusicPageHeader(p, "APEX SESSIONS  /  PLAYLIST", name);
            Panel(p, 510, 185, 1, 347, Line);
            Text(p, 189, 210, 288, 42, items.Count + (items.Count == 1 ? " recording" : " recordings"), 26, Muted);
            Key(p, 182, 268, 301, 68, "Play playlist", "Play playlist", "play", Control.Primary, null, items.Count > 0);
            if (name == CockpitState.MyMix)
                Key(p, 182, 351, 301, 66, "Edit my mix", state.CanEditMusic ? "Edit recordings" : "Edit in Park", "list", Control.Soft, null, state.CanEditMusic);
            else Key(p, 182, 351, 301, 66, "APEX Sessions", "Recordings", "list", Control.Soft);
            for (int i = 0; i < items.Count; i++)
                MusicTrackRow(p, 537, 182 + i * 61, 1332, 60, items[i], true);
            if (items.Count != 0) return;
            string hint = name == CockpitState.Favourites ? "Tap the heart on a recording to save it here." : "Choose recordings to build your mix.";
            Text(p, 579, 266, 1220, 70, "No recordings yet", 49, Ink, true, TextAnchor.MiddleLeft, true);
            Text(p, 583, 336, 1184, 51, hint, 27, Muted);
        }

        void EditMusicMix(VisualElement p)
        {
            MusicPageHeader(p, "DRIVER LIBRARY", "Edit my mix");
            var selected = state.PlaylistItems(CockpitState.MyMix);
            Text(p, 192, 208, 312, 62, selected.Count + " selected", 38, Ink, true, TextAnchor.MiddleLeft, true);
            Text(p, 192, 272, 332, 39, "Saved as you choose.", 22, Muted);
            Key(p, 186, 351, 303, 66, "Finish mix editing", "Done", "check", Control.Primary, () => dispatch("Cockpit back"));
            Panel(p, 515, 190, 1, 344, Line);
            for (int i = 0; i < SessionRecording.Library.Length; i++)
            {
                var item = SessionRecording.Library[i]; bool included = selected.Contains(item);
                var row = Touch(p, 538, 187 + i * 59, 1331, 57, "Mix item " + item.Title,
                    () => dispatch("Mix item " + item.Title), included ? Control.Selected : Control.Ghost);
                AlbumCover(row, 10, 3, 50, item.Title);
                Text(row, 85, 0, 537, 55, item.Title, 28, Ink, true, TextAnchor.MiddleLeft, true);
                Text(row, 655, 0, 407, 55, item.Artist, 22, Muted);
                Glyph(row, 1278, 14, 28, included ? "check" : "plus", included ? Aqua : Muted);
            }
        }

        void MusicRecordingOptions(VisualElement p)
        {
            var recording = state.OptionRecording;
            if (recording == null) { CataloguePage(p); return; }
            MusicPageHeader(p, "RECORDING", recording.Title);
            AlbumCover(p, 188, 195, 282, recording.Title);
            Text(p, 494, 198, 593, 54, recording.Artist, 36, Ink, true, TextAnchor.MiddleLeft, true);
            Text(p, 496, 256, 584, 47, recording.Album, 25, Muted);
            Text(p, 496, 311, 584, 48, recording.Clip ? AudioTime(recording.Clip.length) : "—", 23, Muted);
            Key(p, 493, 399, 424, 68, "Play option recording", "Play now", "play", Control.Primary);
            Panel(p, 993, 194, 1, 337, Line);
            bool local = V("source") == "Library";
            bool favourite = state.PlaylistItems(CockpitState.Favourites).Contains(recording);
            bool inMix = state.PlaylistItems(CockpitState.MyMix).Contains(recording);
            Key(p, 1045, 211, 397, 72, "Queue recording next", "Play next", "next", Control.Soft, null, local);
            Key(p, 1460, 211, 401, 72, "Queue recording last", "Add to queue", "list", Control.Soft, null, local);
            if (!local) Text(p, 1049, 286, 802, 37, "Play a local recording to start a queue.", 21, Muted);
            Key(p, 1045, 335, 816, 72, "Save to favourites", favourite ? "Remove from Favourites" : "Add to Favourites",
                favourite ? "check" : "plus", favourite ? Control.Selected : Control.Soft, null, state.CanEditMusic);
            Key(p, 1045, 419, 816, 72, "Save to my mix", inMix ? "Remove from My mix" : "Add to My mix", inMix ? "check" : "plus",
                inMix ? Control.Selected : Control.Soft, null, state.CanEditMusic);
        }

        void MusicQueuePage(VisualElement p)
        {
            MusicPageHeader(p, "PLAYBACK QUEUE", "Up next");
            const float x = 534;
            Panel(p, 508, 190, 1, 342, Line);
            var current = SessionRecording.For(V("song"));
            if (current != null)
            {
                AlbumCover(p, 189, 197, 194, current.Title);
                Kicker(p, 189, 403, 307, F("playing") ? "PLAYING" : state.QueueFinished ? "QUEUE FINISHED" : "PAUSED");
                Text(p, 187, 437, 308, 46, current.Title, 33, Ink, true, TextAnchor.MiddleLeft, true);
                Text(p, 190, 482, 307, 37, state.QueueName, 21, Muted);
            }
            var queue = state.MusicQueue;
            if (queue.Count == 0)
            {
                Text(p, x + 23, 250, 1223, 77, "Nothing queued", 53, Ink, true, TextAnchor.MiddleLeft, true);
                Text(p, x + 27, 327, 1200, 54, "Choose a recording to play next from its options.", 26, Muted);
                Key(p, x + 23, 414, 386, 65, "APEX Sessions", "Browse recordings", "list", Control.Soft);
            }
            for (int i = 0; i < queue.Count; i++)
            {
                var item = queue[i];
                float y = 187 + i * 59;
                var row = Touch(p, x, y, 1132, 56, "Queue play " + item.Title, () => dispatch("Queue play " + item.Title), Control.Ghost);
                Text(row, 10, 0, 65, 55, (i + 1).ToString("00"), 24, i == 0 ? Aqua : Muted, false, TextAnchor.MiddleCenter, true);
                AlbumCover(row, 82, 3, 49, item.Title);
                Text(row, 158, 0, 481, 55, item.Title, 28, Ink, true, TextAnchor.MiddleLeft, true);
                Text(row, 660, 0, 363, 55, item.Artist, 22, Muted);
                Glyph(row, 1072, 16, 24, "play", Muted);
                if (!state.CanExploreMusic) continue;
                var up = Touch(p, 1685, y, 82, 56, "Queue raise " + item.Title, () => dispatch("Queue raise " + item.Title), Control.Soft, i > 0);
                MusicMark(up, 26, 14, 26, "up", Ink); up.tooltip = "Move " + item.Title + " up";
                var remove = Touch(p, 1784, y, 82, 56, "Queue remove " + item.Title, () => dispatch("Queue remove " + item.Title), Control.Ghost);
                Glyph(remove, 27, 14, 26, "close", Muted); remove.tooltip = "Remove " + item.Title;
            }
        }
    }
}
