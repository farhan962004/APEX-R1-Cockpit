using System;
using System.Collections.Generic;
using System.Linq;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        internal const string Catalogue = "APEX Sessions", NightDrive = "Night drive", MyMix = "My mix", Favourites = "Favourites";
        internal static readonly string[] MusicPreferences = { "musicFavourites", "musicMix" };
        internal static bool EditsMusicPreference(string action) => action == "Favourite recording" || action == "Save to favourites" ||
            action == "Save to my mix" || action.StartsWith("Mix item ", StringComparison.Ordinal);
        internal static bool IsMusicPage(string scene) => scene is "media" or "collection" or "radio" or "musicSearch" or
            "musicPlaylists" or "musicPlaylist" or "musicMixEdit" or "musicOptions" or "musicQueue" or "musicLyrics";
        static bool ParkedMusicPage(string scene) => scene is "musicSearch" or "musicMixEdit" or "musicOptions" or "musicLyrics" or "musicPlaylists" or "musicPlaylist" or "musicQueue";
        internal bool PersonalMusic => !Flag("guest") && !Flag("valet");
        internal bool MusicPriorityWarning => HasStopWarning || !WarningFeedAvailable;
        internal bool CanExploreMusic => VerifiedPark && !MusicPriorityWarning && !Flag("callActive");
        internal bool CanEditMusic => CanExploreMusic && PersonalMusic;
        internal string MusicQuery { get; private set; }
        internal string BrowsedPlaylist { get; private set; }
        internal string QueueName { get; private set; }
        internal int PlaybackRevision { get; private set; }
        internal SessionRecording OptionRecording { get; private set; }
        internal IReadOnlyList<SessionRecording> MusicQueue => upcoming;
        internal SessionRecording QueuedNext => upcoming.Count > 0 ? upcoming[0] : null;
        internal bool QueuesRecordings => Get("source") == "Library" && !Flag("repeatOne");
        internal bool CanSkipRecording => Get("source") != "Library" || QueuedNext != null;
        internal string RepeatLabel => Flag("repeatOne") ? "Repeat one" : Flag("repeatList") ? "Repeat list" : "Repeat off";
        internal bool QueueFinished { get; set; }
        internal SessionRecording LibraryBookmark { get; private set; }
        internal int LibraryBookmarkSample { get; private set; }
        internal string LastTunedStation { get; private set; }
        int restoreLibrarySample = -1;

        readonly List<SessionRecording> cycle = new List<SessionRecording>();
        readonly List<SessionRecording> upcoming = new List<SessionRecording>();
        readonly List<SessionRecording> played = new List<SessionRecording>();
        readonly Random shuffleRandom = new Random();
        bool manuallyEditedQueue, repeatPassPending;
        string listener;
        string CurrentListener => Flag("valet") ? "Valet" : Flag("guest") ? "Guest" : "Owner";

        internal List<SessionRecording> PlaylistItems(string name)
        {
            if (name == Catalogue) return new List<SessionRecording>(SessionRecording.Library);
            IEnumerable<string> titles = name switch {
                NightDrive => new [] { "Night Vector", "Blue Hour", "Rain on Glass", "Coastline" },
                MyMix when PersonalMusic => Get("musicMix").Split('|'),
                Favourites when PersonalMusic => Get("musicFavourites").Split('|'),
                _ => Array.Empty<string>()
            };
            return titles.Select(SessionRecording.For).Where(item => item != null).Distinct().ToList();
        }

        internal IEnumerable<SessionRecording> MusicResults()
        {
            string query = (MusicQuery ?? "").Trim();
            return SessionRecording.Library.Where(item => query.Length == 0 ||
                item.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                item.Artist.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                item.Album.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal void SetMusicQuery(string value)
        {
            if (Scene != "musicSearch" || !CanExploreMusic) return;
            value = value ?? "";
            MusicQuery = value.Length > 32 ? value.Substring(0,32) : value;
        }

        internal void ResetMusicLibrary()
        {
            ClearListeningBookmark();
            MusicQuery = ""; OptionRecording = null; BrowsedPlaylist = Catalogue;
            listener = CurrentListener;
            Flag("shuffleMusic", false); Flag("repeatOne", false); Flag("repeatList", false);
            foreach (var key in MusicPreferences) Set(key, "");
            var initial = SessionRecording.For(Get("song")) ?? SessionRecording.Library[0];
            BeginQueue(Catalogue, initial);
        }

        void ClearListeningBookmark()
        {
            LibraryBookmark = null;
            LastTunedStation = null;
            LibraryBookmarkSample = 0;
            restoreLibrarySample = -1;
        }

        void RememberAudioSource(SessionRecording previous)
        {
            if(Get("source")=="FM radio") LastTunedStation=Get("song");
            if (previous == null || Get("source") == "Library") return;
            LibraryBookmark = previous;
            LibraryBookmarkSample = 0;
        }

        internal void RecordDepartureSample(string title, int sample)
        {
            if (LibraryBookmark?.Title == title && !QueueFinished) LibraryBookmarkSample = Math.Max(0, sample);
        }

        internal int TakeListeningPosition()
        {
            int sample = restoreLibrarySample;
            restoreLibrarySample = -1;
            return sample;
        }

        void ResumeListening()
        {
            if (LibraryBookmark==null) return;
            Cue(LibraryBookmark,true);
            restoreLibrarySample=LibraryBookmarkSample;
            Scene="media";
        }

        void BeginQueue(string listName, SessionRecording current)
        {
            QueueName = listName;
            cycle.Clear(); cycle.AddRange(PlaylistItems(listName));
            if (!cycle.Contains(current)) cycle.Insert(0, current);
            played.Clear(); manuallyEditedQueue = repeatPassPending = QueueFinished = false;
            upcoming.Clear();
            int start = cycle.IndexOf(current);
            for (int i = start + 1; i < cycle.Count; i++) upcoming.Add(cycle[i]);
            if (Flag("shuffleMusic")) Shuffle(upcoming);
        }

        void Shuffle(List<SessionRecording> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = shuffleRandom.Next(i + 1);
                var saved = items[i]; items[i] = items[j]; items[j] = saved;
            }
        }

        void PrepareRepeatPass(SessionRecording current)
        {
            if (!Flag("repeatList") || upcoming.Count != 0 || cycle.Count == 0) return;
            repeatPassPending = true;
            upcoming.AddRange(cycle);
            if (!Flag("shuffleMusic") || upcoming.Count < 2) return;
            Shuffle(upcoming);
            int different = upcoming.FindIndex(item => item != current);
            if (upcoming[0] == current && different > 0)
            {
                upcoming[0] = upcoming[different]; upcoming[different] = current;
            }
        }

        void ChangeRepeat()
        {
            bool one = Flag("repeatOne"), list = Flag("repeatList");
            Flag("repeatOne", !one && !list);
            Flag("repeatList", one);
            if (repeatPassPending) { upcoming.Clear(); repeatPassPending = false; }
            PrepareRepeatPass(SessionRecording.For(Get("song")));
        }

        void SetPlaying(bool playing)
        {
            Flag("playing", playing);
            Set("mediaStatus", playing ? "Playing" : "Paused");
            Set("playText", playing ? "Pause" : "Play");
        }

        void Cue(SessionRecording recording, bool play)
        {
            restoreLibrarySample = -1;
            Set("source", "Library"); Set("song", recording.Title); Set("artist", recording.Artist);
            QueueFinished = false;
            SetPlaying(play);
            unchecked { PlaybackRevision++; }
        }

        void PlayFrom(string name, SessionRecording item)
        {
            BeginQueue(name, item);
            Cue(item, true);
            PrepareRepeatPass(item);
            Scene = "media";
        }

        void PlayUpcoming(SessionRecording item, bool startOutput)
        {
            int index = upcoming.IndexOf(item);
            if (index < 0) return;
            var current = SessionRecording.For(Get("song"));
            if (repeatPassPending) { played.Clear(); repeatPassPending = false; }
            else if (current != null && Get("source") == "Library") played.Add(current);
            if (played.Count > 64) played.RemoveAt(0);
            upcoming.RemoveRange(0, index + 1);
            Cue(item, startOutput);
            PrepareRepeatPass(item);
        }

        internal void AdvanceSession()
        {
            if (QueuesRecordings && Flag("playing") && !Flag("callActive"))
            {
                if (QueuedNext != null) PlayUpcoming(QueuedNext, true);
                else { SetPlaying(false); QueueFinished = true; }
            }
        }

        void StepRecording(bool previous, bool startOutput)
        {
            var current = SessionRecording.For(Get("song"));
            if (current == null) return;
            if (!previous)
            {
                if (QueuedNext != null) PlayUpcoming(QueuedNext, startOutput);
                return;
            }
            if (repeatPassPending) { upcoming.Clear(); repeatPassPending = false; }
            SessionRecording last;
            if (played.Count > 0)
            {
                last = played[played.Count - 1]; played.RemoveAt(played.Count - 1);
            }
            else last = cycle.Count > 0 ? cycle[(Math.Max(0, cycle.IndexOf(current)) + cycle.Count - 1) % cycle.Count] : current;
            upcoming.Remove(last); upcoming.Remove(current); upcoming.Insert(0, current);
            Cue(last, startOutput);
        }

        void ToggleSaved(string listName, SessionRecording item)
        {
            if (!CanEditMusic || item == null) return;
            var items = PlaylistItems(listName);
            if (!items.Remove(item)) items.Add(item);
            Set(listName == MyMix ? "musicMix" : "musicFavourites", string.Join("|", items.Select(recording => recording.Title)));
        }

        void SetQueuePosition(SessionRecording item, bool first)
        {
            if (item == null || !CanExploreMusic) return;
            upcoming.Remove(item);
            if (first) upcoming.Insert(0, item); else upcoming.Add(item);
            RememberQueueEdit();
        }

        void RememberQueueEdit()
        {
            var current = SessionRecording.For(Get("song"));
            cycle.Clear();
            if (!repeatPassPending)
            {
                cycle.AddRange(played.Where(item => item != current && !upcoming.Contains(item)).Distinct());
                if (current != null && !upcoming.Contains(current)) cycle.Add(current);
            }
            cycle.AddRange(upcoming);
            manuallyEditedQueue = true;
            repeatPassPending = false;
            PrepareRepeatPass(current);
        }

        internal void RefreshMusicAccess()
        {
            if (listener != CurrentListener)
            {
                ClearListeningBookmark();
                listener=CurrentListener;
                MusicQuery=""; OptionRecording=null; BrowsedPlaylist=Catalogue;
                Flag("shuffleMusic",false); Flag("repeatOne",false); Flag("repeatList",false);
                BeginQueue(Catalogue,SessionRecording.For(Get("song"))??SessionRecording.Library[0]);
                if (Scene.StartsWith("music",StringComparison.Ordinal)) Scene="media";
            }
            if ((ParkedMusicPage(Scene) && !CanExploreMusic) || (Scene == "musicLyrics" &&
                (Get("source") != "Library" || SessionRecording.For(Get("song"))?.HasLyrics != true)))
                Scene = "media";
            if (!PersonalMusic && (Scene == "musicMixEdit" || Scene == "musicPlaylist" && BrowsedPlaylist is MyMix or Favourites))
                Scene = "musicPlaylists";
            if (!PersonalMusic && QueueName is MyMix or Favourites)
                BeginQueue(Catalogue, SessionRecording.For(Get("song")) ?? SessionRecording.Library[0]);
        }

        internal List<(SessionRecording Recording,string Reason)> DrivingRecordings()
        {
            var picks=new List<(SessionRecording Recording,string Reason)>(3);
            void Offer(SessionRecording item,string reason)
            {
                if (item!=null && picks.Count<3 && !picks.Exists(pick=>pick.Recording==item)) picks.Add((item,reason));
            }
            if (Get("source")=="Library")
            {
                Offer(SessionRecording.For(Get("song")),"Current recording");
                Offer(QueuedNext,"Up next");
            }
            else Offer(LibraryBookmark,"Resume your library");
            foreach (var item in PlaylistItems(Favourites)) Offer(item,"From favourites");
            foreach (var item in PlaylistItems(NightDrive)) Offer(item,"From Night drive");
            return picks;
        }

        bool TryBrowseAudio(string action)
        {
            if (Flag("callActive"))
            {
                if (action is "Phone" or "Home phone" or "Call circuit desk")
                { Scene = "call"; return true; }
                if (action is "Media" or "Dock · Open media" or "Home music library" or "Home FM presets")
                {Scene="media";return true;}
                // Hold the transport. The cockpit rail, climate and warning controls must remain usable.
                return action is "Dock · Play or pause" or "Play or pause" or "APEX Sessions" or "FM radio" or
                    "Bluetooth audio" or "Use for audio" or "Previous" or "Next" or "Dock · ›" or
                    "Repeat recording" or "Shuffle recordings" or "Play next recording" or "Resume local session" ||
                    IsMusicPage(Scene) && (SessionRecording.For(action)!=null || action.EndsWith(" FM",StringComparison.Ordinal));
            }

            bool local = Get("source") == "Library";
            if (local && QueueFinished && action is "Play or pause" or "Dock · Play or pause")
            {
                var current = SessionRecording.For(Get("song"));
                if (current != null) Cue(current, true);
                return true;
            }
            if (local && (action == "Dock · ›" || Scene == "media" && action is "Next" or "Previous" or "Play next recording"))
            {
                StepRecording(action == "Previous", Flag("playing") || action == "Play next recording");
                return true;
            }
            if (!IsMusicPage(Scene)) return false;
            if (action == "Resume local session")
            {
                if (!local) ResumeListening();
                return true;
            }
            if (action == "Listening lights") { Scene = "cabinLighting"; return true; }
            if (action == "APEX Sessions") { Scene = "collection"; return true; }
            if (action == "FM radio") { Scene = "radio"; return true; }
            if (action == "Audio sound settings") { Scene = VerifiedPark ? "audio" : "parkOnly"; return true; }
            if (action == "Audio phone devices") { Scene = !VerifiedPark ? "parkOnly" : Flag("valet") ? "valetBlock" : Flag("paired") ? "managePhone" : "devices"; return true; }
            if (action == "Bluetooth audio" && Get("source") == "Bluetooth" && Flag("phone") && !Flag("valet")) return true;
            if (action == "Search music") { if (CanExploreMusic) { MusicQuery = ""; Scene = "musicSearch"; } return true; }
            if (action == "Open playlists") { if (CanExploreMusic) Scene = "musicPlaylists"; return true; }
            if (action == "Open music queue") { if (local && CanExploreMusic) Scene = "musicQueue"; return true; }
            if (action == "Show lyrics")
            {
                if (CanExploreMusic && local && SessionRecording.For(Get("song"))?.HasLyrics == true) Scene = "musicLyrics";
                return true;
            }
            if (action == "Repeat recording" && local) { ChangeRepeat(); return true; }
            if (action == "Shuffle recordings" && local)
            {
                Flag("shuffleMusic", !Flag("shuffleMusic"));
                if (Flag("shuffleMusic")) Shuffle(upcoming);
                else if (!manuallyEditedQueue && cycle.Count > 0)
                {
                    int current = cycle.IndexOf(SessionRecording.For(Get("song")));
                    int Order(SessionRecording item) => (cycle.IndexOf(item) - current - 1 + cycle.Count) % cycle.Count;
                    upcoming.Sort((a,b) => Order(a).CompareTo(Order(b)));
                }
                return true;
            }
            if (action == "Favourite recording" && local)
            { ToggleSaved(Favourites, SessionRecording.For(Get("song"))); return true; }
            if (Scene == "musicSearch")
            {
                if (!CanExploreMusic) { Scene = "media"; return true; }
                if (action == "Music backspace") { if (MusicQuery.Length > 0) MusicQuery = MusicQuery.Substring(0, MusicQuery.Length - 1); return true; }
                if (action == "Clear music search") { MusicQuery = ""; return true; }
                if (action.StartsWith("Music key ", StringComparison.Ordinal))
                {
                    string key = action.Substring(10);
                    if (key == "Space") key = " ";
                    if (MusicQuery.Length < 32 && key.Length == 1 && (char.IsLetterOrDigit(key[0]) || key == " "))
                        MusicQuery += key;
                    return true;
                }
            }
            if (Scene == "musicPlaylists" && action.StartsWith("Playlist ", StringComparison.Ordinal))
            {
                string selected = action.Substring(9);
                if (selected == NightDrive || PersonalMusic && (selected == MyMix || selected == Favourites))
                { BrowsedPlaylist = selected; Scene = "musicPlaylist"; }
                return true;
            }
            if (Scene == "musicPlaylist" && action == "Play playlist")
            {
                var items = PlaylistItems(BrowsedPlaylist);
                if (items.Count > 0) PlayFrom(BrowsedPlaylist, items[0]);
                return true;
            }
            if (Scene == "musicPlaylist" && action == "Edit my mix" && CanEditMusic && BrowsedPlaylist == MyMix)
            { Scene = "musicMixEdit"; return true; }
            if (Scene == "musicMixEdit" && action.StartsWith("Mix item ", StringComparison.Ordinal))
            { ToggleSaved(MyMix, SessionRecording.For(action.Substring(9))); return true; }
            if (Scene is "collection" or "musicSearch" or "musicPlaylist")
            {
                if (action.StartsWith("Recording options ", StringComparison.Ordinal))
                {
                    var item = SessionRecording.For(action.Substring(18));
                    if (CanExploreMusic && item != null) { OptionRecording = item; Scene = "musicOptions"; }
                    return true;
                }
                var recording = SessionRecording.For(action);
                if (recording != null)
                {
                    if (!local && Scene=="collection" && recording==LibraryBookmark) { ResumeListening(); return true; }
                    if (Scene=="collection" && !CanExploreMusic)
                    {
                        if (!DrivingRecordings().Exists(item=>item.Recording==recording)) return true;
                        if (local && recording==SessionRecording.For(Get("song")))
                        {
                            if (QueueFinished) Cue(recording,true); else SetPlaying(true);
                            Scene="media"; return true;
                        }
                        if (local && recording==QueuedNext) { StepRecording(false,true); Scene="media"; return true; }
                    }
                    PlayFrom(Scene == "musicPlaylist" ? BrowsedPlaylist : Catalogue, recording);
                    return true;
                }
            }
            if (Scene == "musicOptions" && CanExploreMusic && OptionRecording != null)
            {
                switch (action)
                {
                    case "Save to favourites": ToggleSaved(Favourites, OptionRecording); return true;
                    case "Save to my mix": ToggleSaved(MyMix, OptionRecording); return true;
                    case "Queue recording next": case "Queue recording last":
                        if (local) { SetQueuePosition(OptionRecording, action == "Queue recording next"); Scene = "musicQueue"; }
                        return true;
                    case "Play option recording": PlayFrom(Catalogue, OptionRecording); return true;
                }
            }
            if (Scene == "musicQueue" && local)
            {
                foreach (string prefix in new [] { "Queue play ", "Queue raise ", "Queue remove " })
                {
                    if (!action.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    var item = SessionRecording.For(action.Substring(prefix.Length));
                    int i = upcoming.IndexOf(item);
                    if (i < 0) return true;
                    if (prefix == "Queue play ") { PlayUpcoming(item, true); Scene = "media"; }
                    else if (CanExploreMusic)
                    {
                        if (prefix == "Queue remove ") upcoming.RemoveAt(i);
                        else if (i > 0) { upcoming.RemoveAt(i); upcoming.Insert(i - 1, item); }
                        RememberQueueEdit();
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
