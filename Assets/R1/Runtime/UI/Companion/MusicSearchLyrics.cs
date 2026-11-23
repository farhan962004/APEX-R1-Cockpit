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
            MusicPageHeader(p, "APEX SESSIONS", "Search recordings");
            var results = state.MusicResults().ToList();
            Text(p, 191, 174, 712, 33, results.Count + (results.Count == 1 ? " result" : " results"), 21, Muted);
            Panel(p, 935, 183, 1, 359, Line);
            for (int i = 0; i < results.Count; i++)
                MusicTrackRow(p, 181, 207 + i * 55, 725, 54, results[i], true);
            if (results.Count == 0)
            {
                Text(p, 190, 258, 704, 63, "No matches", 45, Ink, true, TextAnchor.MiddleLeft, true);
                Text(p, 193, 326, 704, 47, "Try a title, artist or album.", 25, Muted);
            }
            var field = Touch(p, 975, 183, 892, 61, "Music query field", () => {}, Control.Soft);
            field.RegisterCallback<PointerDownEvent>(_ => field.Focus());
            field.RegisterCallback<KeyDownEvent>(ev => {
                if (ev.keyCode == KeyCode.Backspace) dispatch("Music backspace");
                else if (ev.character == ' ') dispatch("Music key Space");
                else if (char.IsLetterOrDigit(ev.character)) dispatch("Music key " + char.ToUpperInvariant(ev.character));
                else return;
                ev.StopPropagation();
            });
            MusicMark(field, 16, 16, 27, "search", Aqua);
            Text(field, 62, 0, 805, 59, state.MusicQuery.Length == 0 ? "Title, artist or album" : state.MusicQuery,
                26, state.MusicQuery.Length == 0 ? Muted : Ink, state.MusicQuery.Length != 0);
            string[] rows = musicNumberKeys ? new[] { "1234567890" } : new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int row = 0; row < rows.Length; row++)
            {
                string keys = rows[row];
                float left = 974 + (10 - keys.Length) * 45;
                for (int col = 0; col < keys.Length; col++)
                {
                    string key = keys[col].ToString();
                    var k = Touch(p, left + col * 90, 255 + row * 68, 80, 60, "Music key " + key, () => dispatch("Music key " + key), Control.Soft);
                    Text(k, 0, 0, 79, 59, key, 26, Ink, true, TextAnchor.MiddleCenter);
                }
            }
            float lastY = musicNumberKeys ? 331 : 464;
            Key(p, 974, lastY, 151, 62, "Music keyboard layout", musicNumberKeys ? "ABC" : "123", null, Control.Soft,
                () => { musicNumberKeys = !musicNumberKeys; RequestLayout(); });
            Key(p, 1138, lastY, 278, 62, "Music key Space", "Space", null, Control.Soft);
            Key(p, 1429, lastY, 224, 62, "Music backspace", "Delete", "back", Control.Soft, null, state.MusicQuery.Length > 0);
            Key(p, 1666, lastY, 202, 62, "Clear music search", "Clear", "close", Control.Ghost, null, state.MusicQuery.Length > 0);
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
