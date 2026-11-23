using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator MusicLibraryJourney()
        {
            var model = player.State;
            PathThrough("Settings", "System information", "Demo controls", "Reset simulation", "Reset");
            PathThrough("Dock · Open media", "APEX Sessions");
            Check(model.Scene == "collection" && SessionRecording.Library.Length == 6, "All six supplied masters are available locally");
            foreach (var recording in SessionRecording.Library)
            {
                Find(recording.Title);
                Check(recording.Clip && recording.Clip.length > 1 && Resources.Load<Texture2D>("R1/" + recording.CoverPath),
                    "Recording has a playable master and its own sleeve: " + recording.Title);
            }
            string prior = model.Get("song");
            PathThrough("Search music", "Simulation strip", "Sim Signals", "Sim Oil temp 132°C", "Sim Close");
            Check(model.Flag("caution") && model.Scene == "musicSearch", "An advisory leaves the parked search and warning action available");
            yield return new WaitForSecondsRealtime(.27f);
            yield return new WaitForEndOfFrame();
            float warningTop = Find("Read warning details").worldBound.yMin;
            Check(Find("Music key Space").worldBound.yMax <= warningTop && Find("Rain on Glass").worldBound.yMax <= warningTop,
                "The full keyboard and sixth result clear the reserved warning banner");
            Shot(1, "Music 05 Search with advisory");
            PathThrough("Simulation strip", "Sim Signals", "Sim Oil pressure low", "Sim Close");
            Check(model.Scene == "media" && model.Flag("redFault") && model.Get("song") == prior &&
                player.Cabin.Root.Q<Button>("Music key A") == null, "A critical warning dismisses deep browsing and keeps the source");
            PathThrough("Simulation strip", "Sim Signals", "Sim Restore oil signals", "Sim Close", "APEX Sessions", "Search music");
            PathThrough("Music key M", "Music key O", "Music key X", "Music backspace");
            Check(model.MusicQuery == "MO" && model.MusicResults().Any(item => item.Title == "Coastline"), "Search matches an artist and delete corrects a typo");
            PathThrough("Clear music search", "Music key B", "Music key L", "Music key U");
            Check(model.MusicResults().Single().Title == "Blue Hour" && model.Get("song") == prior, "Typing filters without changing playback");
            yield return new WaitForSecondsRealtime(.3f);
            yield return new WaitForEndOfFrame(); Shot(1, "Music 01 Touch search");
            ActivateAtCentre("Blue Hour");
            Check(model.Scene == "media" && model.Get("song") == "Blue Hour" && model.Flag("playing"), "Touching the result plays its actual master");
            Tap("Show lyrics");
            var vocal = SessionRecording.For("Blue Hour");
            Check(model.Scene == "musicLyrics" && vocal.HasLyrics, "Only the vocal master exposes timed lyrics");
            player.SeekLocalRecording((vocal.LyricTimes[0] + .4f) / vocal.Clip.length);
            yield return new WaitForSecondsRealtime(.25f);
            player.Cabin.Refresh();
            Check(player.Cabin.Root.Q<Label>("Current timed lyric").text == vocal.LyricLines[0], "Visible line follows the audible master");
            yield return new WaitForEndOfFrame(); Shot(1, "Music 02 Timed lyrics");
            player.SeekLocalRecording((vocal.LyricEnds[0] + .7f) / vocal.Clip.length);
            yield return new WaitForSecondsRealtime(.18f);
            Check(player.Cabin.Root.Q<Label>("Current timed lyric").text == "Instrumental passage", "The lyric releases between real vocal cues");
            PathThrough("Back to Now Playing", "APEX Sessions", "Open playlists", "Playlist My mix", "Edit my mix");
            PathThrough("Mix item Coastline", "Mix item Blue Hour", "Finish mix editing");
            Check(model.PlaylistItems(CockpitState.MyMix).Select(item => item.Title).SequenceEqual(new[] { "Coastline", "Blue Hour" }),
                "One edit session saves multiple tracks in selection order");
            Tap("Play playlist");
            Check(model.Get("song") == "Coastline" && model.QueueName == CockpitState.MyMix && model.QueuedNext.Title == "Blue Hour",
                "Playing the saved mix starts its own queue");
            PathThrough("APEX Sessions", "Recording options Foundry Line", "Queue recording next");
            Check(model.Scene == "musicQueue" && model.Get("song") == "Coastline" && model.QueuedNext.Title == "Foundry Line", "Play next inserts without interrupting");
            PathThrough("Back to Now Playing", "APEX Sessions", "Recording options Rain on Glass", "Queue recording last");
            PathThrough("Queue raise Rain on Glass", "Queue remove Blue Hour");
            Check(model.MusicQueue.Select(item => item.Title).SequenceEqual(new[] { "Foundry Line", "Rain on Glass" }),
                "A parked driver can reorder and remove independent queue entries");
            yield return new WaitForSecondsRealtime(.26f);
            yield return new WaitForEndOfFrame(); Shot(1, "Music 03 Edited queue");
            Tap("Queue play Foundry Line");
            Tap("Favourite recording");
            Check(model.Get("song") == "Foundry Line" && model.PlaylistItems(CockpitState.Favourites).Single().Title == "Foundry Line",
                "A queued recording becomes a persistent profile favourite");
            PathThrough("APEX Sessions", "Open playlists", "Playlist Favourites");
            Find("Foundry Line");
            PathThrough("Cockpit back", "Playlist Night drive", "Play playlist", "Shuffle recordings");
            var shuffled = model.MusicQueue.Select(item => item.Title).ToArray();
            Check(model.Flag("shuffleMusic") && shuffled.Length == 3 && shuffled.Distinct().Count() == 3 && !shuffled.Contains(model.Get("song")), "Shuffle retains every unplayed playlist track exactly once");
            Tap("Shuffle recordings");
            Check(!model.Flag("shuffleMusic") && model.QueuedNext.Title == "Blue Hour", "Turning shuffle off restores the remaining programme order");
            PathThrough("APEX Sessions", "Rain on Glass", "Next");
            Check(model.Get("song") == "Night Vector", "The complete catalogue wraps from its last release");
            PathThrough("APEX Sessions", "Blue Hour");
            yield return new WaitForSecondsRealtime(.30f);
            yield return new WaitForEndOfFrame();
            Check(!Find("Open music queue").Q<Label>().isElided, "The Queue action displays its complete label");
            Shot(1, "Music 04 Studio player");
            Tap("Toggle music sync");
            Check(model.MusicSyncEnabled, "Now Playing can enable music-reactive cabin light in Park");
            Tap("Toggle music sync");
            PathThrough("FM radio", "98.7 FM", "Next");
            Check(model.Get("song") == "104.3 FM" && model.Get("source") == "FM radio", "Tuner transport continues to change station presets");
            PathThrough("Home", "Engine control");
            while (model.Starting) yield return null;
            PathThrough("Dock · Open media", "APEX Sessions", "Blue Hour", "Show lyrics", "Simulation strip", "Sim Drive", "Sim Close");
            Check(!model.VerifiedPark && model.Scene == "media" && !player.Cabin.Root.Q<Button>("Show lyrics").enabledInHierarchy,
                "Selecting Drive closes timed lyrics and retains normal playback controls");
            Tap("APEX Sessions");
            Check(!player.Cabin.Root.Q<Button>("Search music").enabledInHierarchy && player.Cabin.Root.Q<Button>("Recording options Blue Hour") == null,
                "Driving keeps tap-to-play and closes the search keyboard and editor");
        }
    }
}
