using System;
using UnityEngine;

namespace Apex.R1
{
    internal sealed class SessionRecording
    {
        internal static readonly SessionRecording[] Library = {
            new SessionRecording("Night Vector", "Astra", "After Hours", "Session1", "Art/a009"),
            new SessionRecording("Coastline", "Monoform", "Shorelines", "Session2", "Studio/coastline"),
            new SessionRecording("Afterglow", "Parallel", "Soft Focus", "Session3", "Studio/afterglow"),
            new SessionRecording("Blue Hour", "R1 Sound Lab", "Blue Hour", "BlueHour", "Studio/cover-blue-hour",
                new[] { 8.75f, 13.75f, 23.75f, 28.75f, 43.75f, 48.75f, 58.75f, 63.75f },
                new[] { 10.92f, 16.36f, 25.85f, 30.62f, 46.76f, 50.77f, 60.92f, 66.36f },
                new[] { "Streetlights fold into the glass.", "Stay with me, just past the blue.",
                    "The river holds the last of the light.", "One more turn before the morning.",
                    "Windows down. The city breathes.", "Leave the last light in the rear view.",
                    "Streetlights fold into the glass.", "Stay with me, just past the blue." }),
            new SessionRecording("Foundry Line", "Relay Works", "Pressings", "FoundryLine", "Studio/cover-foundry-line"),
            new SessionRecording("Rain on Glass", "North Channel", "North Channel", "RainOnGlass", "Studio/cover-rain-on-glass")
        };
        internal readonly string Title, Artist, Album, CoverPath;
        internal readonly string[] LyricLines;
        internal readonly float[] LyricTimes, LyricEnds;
        internal bool HasLyrics => LyricLines.Length != 0;
        readonly string resource;
        AudioClip clip;
        float[] waveform;

        SessionRecording(string title, string artist, string album, string resource, string cover,
            float[] lyricTimes = null, float[] lyricEnds = null, string[] lyrics = null)
        {
            Title = title;
            Artist = artist;
            Album = album;
            CoverPath = cover;
            LyricTimes = lyricTimes ?? Array.Empty<float>();
            LyricEnds = lyricEnds ?? Array.Empty<float>();
            LyricLines = lyrics ?? Array.Empty<string>();
            this.resource = "R1/Audio/" + resource;
        }

        internal AudioClip Clip
        {
            get
            {
                if (!clip) clip = Resources.Load<AudioClip>(resource);
                return clip;
            }
        }
        internal static SessionRecording For(string title) =>
            Array.Find(Library, item => item.Title == title);

        internal static SessionRecording Broadcast(string frequency) =>
            frequency == "98.7 FM" ? Library[1] : frequency == "104.3 FM" ? Library[2] : Library[0];

        internal static SessionRecording Following(string title)
        {
            int index = Array.FindIndex(Library, item => item.Title == title);
            return Library[(index + 1) % Library.Length];
        }

        // A real 8 ms RMS window per bar keeps long stereo sessions inexpensive to browse.
        internal float[] Waveform()
        {
            if (waveform != null) return waveform;
            var source = Clip;
            if (!source) return Array.Empty<float>();
            if (source.loadState == AudioDataLoadState.Unloaded) source.LoadAudioData();
            if (source.loadState != AudioDataLoadState.Loaded) return Array.Empty<float>();
            int frames = Math.Min(source.samples, Math.Max(32, source.frequency / 125));
            var pcm = new float[frames * source.channels];
            waveform = new float[68];
            float peak = .0001f;
            for (int bar = 0; bar < waveform.Length; bar++)
            {
                int centre = (int)((bar + .5) * source.samples / waveform.Length);
                int start = Mathf.Clamp(centre - frames / 2, 0, source.samples - frames);
                if (!source.GetData(pcm, start)) { waveform = null; return Array.Empty<float>(); }
                double squares = 0;
                for (int i = 0; i < pcm.Length; i++) squares += pcm[i] * pcm[i];
                waveform[bar] = (float)Math.Sqrt(squares / pcm.Length);
                peak = Mathf.Max(peak, waveform[bar]);
            }
            for (int i = 0; i < waveform.Length; i++) waveform[i] /= peak;
            return waveform;
        }
    }

    public sealed partial class CockpitPlayer
    {
        internal void SeekLocalRecording(float fraction)
        {
            if (!media || !media.clip || state.Get("source") != "Library" || !state.VerifiedPark || state.Flag("callActive")) return;
            int last = Mathf.Max(0, media.clip.samples - 1);
            media.timeSamples = Mathf.RoundToInt(Mathf.Clamp01(fraction) * last);
            if (state.QueueFinished) { state.QueueFinished = false; Cabin?.RequestLayout(); }
            state.PlaybackSeconds = media.time;
            state.PlaybackPosition = last == 0 ? 0 : (float)media.timeSamples / last;
        }
    }
}
