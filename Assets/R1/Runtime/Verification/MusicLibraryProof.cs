using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator ListeningDriveJourney()
        {
            var model=player.State;
            model.Reset(); model.Ready();
            player.Dispatch("Home");
            player.Cabin.Refresh();
            var output=player.transform.Find("Cabin media").GetComponent<AudioSource>();
            PathThrough("Dock · Open media","APEX Sessions","Open playlists","Playlist Night drive","Play playlist");
            Check(model.QueueName==CockpitState.NightDrive && model.QueuedNext.Title=="Blue Hour","The curated playlist chooses its own running order");
            PathThrough("APEX Sessions","Search music");
            var input=player.Cabin.Root.Q<TextField>("Music query field");
            input.value="Blue Hour";
            Check(model.Get("song")=="Night Vector" && model.MusicResults().Single().Title=="Blue Hour","Search previews matches while the playlist keeps playing");
            Tap("Blue Hour");
            PathThrough("Favourite recording","APEX Sessions","Recording options Rain on Glass","Queue recording next","Back to Now Playing");
            Check(model.QueuedNext.Title=="Rain on Glass" && model.PlaylistItems(CockpitState.Favourites).Single().Title=="Blue Hour","Save and Play next affect different lists");
            player.SeekLocalRecording(.3f);
            yield return new WaitForSecondsRealtime(.32f);
            Check(!Find("Show lyrics").Q<Label>().isElided,"The parked Lyrics label fits beneath the sleeve");
            yield return new WaitForEndOfFrame(); Shot(1,"Listening 01 Now playing");
            PathThrough("Audio sound settings","Cockpit back","Toggle music sync","Listening lights");
            Check(model.Scene=="cabinLighting" && model.MusicSyncEnabled &&
                new[]{"Dashboard","Doors","Footwells"}.All(zone=>player.Cabin.Root.Q("Music response "+zone)!=null),
                "The player opens the active music-light mixer");
            PathThrough("Cabin reading tab","Cabin reading marker Driver");
            Check(model.Flag("driverReading") && !model.Flag("passengerReading"),"The photographed driver lamp switches independently");
            yield return new WaitForSecondsRealtime(.30f);
            Check(!Find("Cabin reading marker Passenger").Q<Label>().isElided,"The passenger label fits the photographed lamp marker");
            yield return new WaitForEndOfFrame(); Shot(1,"Listening 02 Physical reading lamps");
            PathThrough("Cabin reading marker Passenger","Cabin reading marker Driver","Cockpit back");
            Check(model.Scene=="media" && !model.Flag("driverReading") && model.Flag("passengerReading"),"Cabin Back returns to the same player");
            var expectedQueue=model.MusicQueue.Select(item=>item.Title).ToArray();
            Tap("FM radio"); Check(model.Get("source")=="Library" && output.isPlaying,"Browsing FM keeps the library audible");
            Tap("98.7 FM");
            int departure=model.LibraryBookmarkSample;
            Check(output.clip==SessionRecording.Broadcast("98.7 FM").Clip && model.LibraryBookmark?.Title=="Blue Hour" && departure>1000,
                "Tuning a preset retains the real library sample before switching the audio source");
            yield return new WaitForSecondsRealtime(.28f);
            yield return new WaitForEndOfFrame(); Shot(1,"Listening 03 FM and resume");
            PathThrough("Bluetooth audio","Pair new device","R1 demo phone","Codes match");
            Check(model.Scene=="media" && model.Get("source")=="Bluetooth" && model.Flag("phone"),"Pairing from Audio selects the connected demonstration phone");
            yield return new WaitForSecondsRealtime(.28f);
            yield return new WaitForEndOfFrame(); Shot(1,"Listening 04 Bluetooth");
            Tap("Resume local session");
            Check(output.clip==SessionRecording.For("Blue Hour").Clip && Math.Abs(output.timeSamples-departure)<output.clip.frequency &&
                expectedQueue.SequenceEqual(model.MusicQueue.Select(item=>item.Title)),"Library resumes the same master, second and edited queue after FM and Bluetooth");
            Tap("FM radio");
            Check(Find("98.7 FM").Query<Label>().ToList().Any(label=>label.text=="Last tuned") && model.Get("source")=="Library",
                "The tuner remembers the last preset while the recording keeps playing");
            Tap("Back to Now Playing");
            Check(model.SimulateIncomingCall(),"An incoming fixture can ring the paired phone");
            player.Dispatch("Media"); player.Cabin.Refresh();
            float hold=output.time;
            yield return new WaitForSecondsRealtime(.3f);
            Check(model.Flag("callActive") && !output.isPlaying && Math.Abs(output.time-hold)<.1f &&
                player.Cabin.Root.Q<Button>("Audio view call")!=null,"Ringing holds the actual AudioSource and offers the call from the player");
            PathThrough("Audio view call","Answer incoming call","End call");
            yield return new WaitForSecondsRealtime(.34f);
            Check(model.Scene=="media" && output.isPlaying && output.time>hold && model.Get("song")=="Blue Hour",
                "Hanging up restores the original Audio page and resumes the same audible recording");
            Tap("Play next recording");
            Check(model.Get("song")=="Rain on Glass","Playing the advertised next recording consumes the displayed queue item");

            PathThrough("Dock · Open climate","Air settings","Fan level 4","Airflow automatic fan");
            Check(model.Get("automatic")=="Auto" && model.Get("fan")=="2","AUTO uses the local outside temperature and cabin target");
            Check(model.Operate("Rain · 12°C"),"A wet weather fixture updates the local station");
            player.Dispatch("Home"); player.Cabin.Refresh();
            PathThrough("Dock · Open climate","Air settings");
            Check(model.Get("fan")=="4","A larger cabin-to-outside delta increases automatic fan demand");
            PathThrough("Start max defrost","Release max defrost","Airflow automatic fan");
            Check(model.Get("automatic")=="Manual" && model.Get("fan")=="4","Leaving AUTO restores the pre-AUTO manual fan across MAX");
            PathThrough("Open apps","Weather app","Weather location quarry");
            Check(player.Cabin.Root.Q<Label>("Station rain outlook").text.Contains("65%"),"The saved circuit leads with its first likely rain period");
            yield return new WaitForSecondsRealtime(.3f);
            Check(!Find("Review weather circuit").Q<Label>().isElided,"The station-to-circuit action displays its full label");
            yield return new WaitForEndOfFrame(); Shot(1,"Listening 05 Circuit forecast");
            Tap("Review weather circuit");
            Check(model.Scene=="track" && model.SelectedCircuit==CircuitDirectory.Quarry && model.NearbyCircuit!=CircuitDirectory.Quarry &&
                !model.Flag("trackMode") && model.Get("session")=="Idle","Opening a forecast's circuit does not move the car or arm timing");
            Tap("Cockpit back");
            Check(player.Cabin.Root.Q<Label>("Weather location name").text==CircuitDirectory.Quarry.Name,"Back returns to the same saved forecast");
            PathThrough("Home","Engine control");
            while(model.Starting)yield return null;
            player.Dispatch("Sim/Drive"); player.Cabin.Refresh();
            Tap("Dock · Open media");
            Check(!model.VerifiedPark && player.Cabin.Root.Q<Button>("Repeat recording")==null && player.Cabin.Root.Q<Button>("Open music queue")==null &&
                Find("Play or pause").enabledSelf && player.Cabin.Root.Q<VisualElement>("Dock volume slider")!=null,
                "The moving player keeps primary transport and volume, with deep queue controls left in Park");
            yield return new WaitForSecondsRealtime(.3f);
            yield return new WaitForEndOfFrame(); Shot(1,"Listening 06 Driving player");
            Debug.Log("APEX LISTENING DRIVE VERIFIED");
        }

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
            PathThrough("Search music","Music touch keys","Simulation strip","Sim Signals","Sim Oil temp 132°C","Sim Close");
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
            Check(player.Cabin.Root.Q<Button>("Music key M")==null && player.Cabin.Root.Q<TextField>("Music query field")!=null,
                "The desktop search opens ready for physical text input with optional on-screen keys");
            PathThrough("Music touch keys","Music key M", "Music key O", "Music key X", "Music backspace");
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

            var listener=new CockpitState(document);
            listener.Ready();
            void Listen(params string[] actions) { foreach(string action in actions)listener.Press(action); }
            Listen("Dock · Open media","APEX Sessions","Open playlists","Playlist Night drive","Play playlist","Next","FM radio","104.3 FM");
            Require(listener.LibraryBookmark?.Title=="Blue Hour" && listener.LastTunedStation=="104.3 FM",
                "Tuning leaves an identifiable local session and remembers the actual station");
            listener.RecordDepartureSample("Blue Hour",12345);
            var queued=listener.MusicQueue.Select(item=>item.Title).ToArray();
            Listen("APEX Sessions","Resume local session");
            Require(listener.Scene=="media" && listener.Get("song")=="Blue Hour" && listener.Flag("playing") &&
                listener.TakeListeningPosition()==12345 && listener.TakeListeningPosition()==-1 && listener.QueueName==CockpitState.NightDrive &&
                queued.SequenceEqual(listener.MusicQueue.Select(item=>item.Title)),"Resuming restores the source and exposes its sample once without replacing the queue");
            Listen("FM radio","93.9 FM","Open driver profile","Use guest");
            Require(listener.Flag("guest") && listener.LibraryBookmark==null && listener.LastTunedStation==null,
                "Guest cannot retrieve another driver's source bookmark");
            Listen("Dock · Open climate","Fan level 5","Auto");
            Require(listener.Get("automatic")=="Auto" && listener.Get("fan")=="2","Automatic fan follows the local temperature gap");
            listener.Operate("Rain · 12°C");
            Require(listener.Get("fan")=="4","The fan responds to the new outside temperature");
            Listen("Dock · Toggle front max defrost","Dock · Toggle front max defrost","Auto");
            Require(listener.Get("automatic")=="Manual" && listener.Get("fan")=="5","AUTO and MAX preserve the driver's manual detent");
            Listen("Open apps","Outside conditions","Weather circuit quarry");
            Require(listener.Scene=="track" && listener.SelectedCircuit==CircuitDirectory.Quarry && listener.NearbyCircuit!=CircuitDirectory.Quarry &&
                !listener.Flag("trackMode") && listener.Get("session")=="Idle","Opening the station's survey preserves position and drive mode");
        }
    }
}
