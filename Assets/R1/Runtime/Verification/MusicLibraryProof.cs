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
            MusicQueueProof.Verify(JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text));
            PathThrough("Settings", "System information", "Demo controls", "Reset simulation", "Reset");
            PathThrough("Dock · Open media", "APEX Sessions");
            Check(model.Scene == "collection" && SessionRecording.Library.Length == 6, "All six supplied masters are available locally");
            foreach (var recording in SessionRecording.Library)
            {
                Find(recording.Title);
                Check(recording.Clip && recording.Clip.length > 1 && Resources.Load<Texture2D>("R1/" + recording.CoverPath),
                    "Recording has a playable master and its own sleeve: " + recording.Title);
            }
            Check(Find("Blue Hour").Query<Label>().ToList().Exists(label => label.text.Contains("Lyrics")),
                "The vocal master identifies its timed lyrics in the catalogue");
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
            var queryField=player.Cabin.Root.Q<TextField>("Music query field");
            queryField.value="North Channel";
            Check(model.MusicQuery=="North Channel" && model.MusicResults().Single().Title=="Rain on Glass" &&
                ReferenceEquals(queryField,player.Cabin.Root.Q<TextField>("Music query field")),
                "Physical-text and paste edits filter the same catalogue in place and retain the input control");
            queryField.Focus();
            using(var confirm=KeyDownEvent.GetPooled(new Event { type=EventType.KeyDown, keyCode=KeyCode.Return }))
            { confirm.target=queryField; queryField.SendEvent(confirm); }
            Check(model.Scene=="media" && model.Get("song")=="Rain on Glass","Enter plays the single matching master");
            // The UITK key event finishes before the player builds the new page in its next update.
            yield return null;
            yield return new WaitForEndOfFrame();
            Check(player.Cabin.Root.Q<TextField>("Music query field")==null && Find("APEX Sessions").enabledInHierarchy,
                "The next rendered frame replaces the search keyboard with the usable Now Playing source selector");
            PathThrough("APEX Sessions","Search music");
            prior=model.Get("song");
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
            PathThrough("APEX Sessions", "Rain on Glass");
            Check(model.RepeatLabel == "Repeat off" && !player.Cabin.Root.Q<Button>("Next").enabledInHierarchy &&
                player.Cabin.Root.Q<Button>("Dock · ›")==null && player.Cabin.Root.Q<VisualElement>("Dock volume slider")!=null,
                "Now Playing has one transport and retains the global volume control");
            var output = player.transform.Find("Cabin media").GetComponent<AudioSource>();
            float deadline = Time.realtimeSinceStartup + 4;
            while ((!output.isPlaying || output.timeSamples == 0) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(output.isPlaying && !output.loop && output.clip == SessionRecording.For("Rain on Glass").Clip && output.timeSamples > 0,
                "The final master is advancing on the non-looping cabin AudioSource");
            player.SeekLocalRecording(1 - .65f / output.clip.length);
            deadline = Time.realtimeSinceStartup + 4;
            while ((output.isPlaying || !model.QueueFinished || model.PlaybackPosition != 1) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(!output.isPlaying && model.QueueFinished && !model.Flag("playing") && model.Get("song") == "Rain on Glass" && model.PlaybackPosition == 1,
                "The final real recording stops with the playhead at its end. AudioSource playing=" + output.isPlaying +
                ", queue finished=" + model.QueueFinished + ", transport=" + model.Flag("playing") +
                ", song=" + model.Get("song") + ", timeline=" + model.PlaybackSeconds + "/" + model.ClipSeconds);
            yield return new WaitForEndOfFrame(); Shot(1, "Music 06 Queue finished");
            Tap("Home"); Check(!player.Cabin.Root.Q<Button>("Dock · ›").enabledInHierarchy,"Dock Next is disabled at the end, too");
            PathThrough("Dock · Open media","Repeat recording", "Repeat recording");
            Check(model.RepeatLabel == "Repeat list" && !model.Flag("playing") && Find("Next").enabledInHierarchy,
                "Explicit list repeat supplies the next pass without starting playback");
            PathThrough("Home","Dock · ›","Dock · Open media");
            Check(model.Get("song") == "Night Vector" && !model.Flag("playing"), "An explicit dock skip preserves paused transport");
            Tap("Repeat recording");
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
            model.Press("Open playlists"); model.Press("Open music queue");
            Check(model.Scene=="collection","Driving quick play cannot open deep browsing through a command alias");
        }
    }

    public static class MusicQueueProof
    {
        public static void Verify(CockpitDocument document)
        {
            var model = new CockpitState(document);
            model.Ready();
            void Press(params string[] actions) { foreach (string action in actions) model.Press(action); }
            void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException("Music queue: " + reason); }
            Press("Dock · Open media", "APEX Sessions", "Night Vector");
            foreach (var expected in SessionRecording.Library)
            {
                Require(model.Get("song") == expected.Title && model.Flag("playing"), "catalogue order at " + expected.Title);
                model.AdvanceSession();
            }
            Require(model.QueueFinished && !model.CanSkipRecording && !model.Flag("playing"), "repeat off stops at the end");
            Press("Next", "Dock · ›");
            Require(model.Get("song") == "Rain on Glass" && model.QueueFinished, "neither skip changes a finished queue");
            Press("Dock · Play or pause");
            Require(model.Flag("playing") && !model.QueueFinished && model.Get("song") == "Rain on Glass", "replay restarts the chosen last master");
            Press("Repeat recording");
            model.AdvanceSession();
            Require(model.Flag("repeatOne") && !model.QueuesRecordings && model.Get("song") == "Rain on Glass" && model.Flag("playing"),
                "repeat one leaves the current master looping without consuming the list");
            Press("Repeat recording");
            Require(model.RepeatLabel == "Repeat list" && model.QueuedNext.Title == "Night Vector", "list repeat exposes next pass");
            Press("Repeat recording");
            Require(!model.CanSkipRecording && model.RepeatLabel == "Repeat off", "turning list repeat off removes its pending next pass");
            Press("APEX Sessions", "Open playlists", "Playlist Night drive", "Play playlist", "Repeat recording", "Repeat recording");
            Press("Open music queue", "Queue remove Rain on Glass", "Queue raise Coastline", "Dock · Open media");
            Require(model.MusicQueue.Select(item => item.Title).SequenceEqual(new[] {"Coastline", "Blue Hour"}), "edited list order");
            model.AdvanceSession(); model.AdvanceSession();
            Require(model.Get("song") == "Blue Hour" && model.MusicQueue.Select(item => item.Title).SequenceEqual(
                new[] {"Night Vector", "Coastline", "Blue Hour"}), "repeat list honors the removal and the new order on the next pass");
            Press("Play or pause", "Next");
            Require(model.Get("song") == "Night Vector" && !model.Flag("playing"), "explicit next keeps paused audio paused");
            model.AdvanceSession();
            Require(model.Get("song") == "Night Vector", "an idle transport ignores clip-end notifications");
            Press("APEX Sessions","Search music");
            model.SetMusicQuery("private rehearsal");
            Press("Open driver profile","Use guest");
            Require(model.Flag("guest") && !model.PersonalMusic && model.MusicQuery=="" && model.QueueName==CockpitState.Catalogue,
                "Guest clears the previous driver's query, play history and custom queue");
            Press("Home","Dock · Open media","APEX Sessions","Open playlists","Playlist My mix");
            Require(model.Scene=="musicPlaylists","Guest cannot open the owner's personal mix");
            var driver=new CockpitState(document);
            driver.Ready();
            var defaults=driver.DrivingRecordings();
            Require(defaults.Select(item=>item.Recording.Title).SequenceEqual(new[]{"Night Vector","Coastline","Blue Hour"}),
                "Default quick play exposes the current master, next in queue and the curated Night drive set");
            foreach (var action in new[]{"Dock · Open media","APEX Sessions","Open playlists","Playlist Night drive","Play playlist"}) driver.Press(action);
            driver.Operate("Start"); driver.Advance(1); driver.Operate("Drive");
            driver.Press("Dock · Open media"); driver.Press("APEX Sessions"); driver.Press("Blue Hour");
            Require(driver.Scene=="media" && driver.Get("song")=="Blue Hour" && driver.QueueName==CockpitState.NightDrive,
                "Selecting the next driving suggestion advances the active playlist without replacing its remaining queue");
        }
    }
}
