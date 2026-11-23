using System;
using UnityEngine;

namespace Apex.R1
{
    internal sealed class SessionRecording
    {
        internal static readonly SessionRecording[] Library = {
            new SessionRecording("Night Vector", "Astra", "Session1"),
            new SessionRecording("Coastline", "Monoform", "Session2"),
            new SessionRecording("Afterglow", "Parallel", "Session3")
        };
        internal readonly string Title, Artist;
        readonly string resource;
        AudioClip clip;
        float[] waveform;

        SessionRecording(string title, string artist, string resource)
        {
            Title = title;
            Artist = artist;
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

        internal static SessionRecording Following(string title)
        {
            int index = Array.FindIndex(Library, item => item.Title == title);
            return Library[(index + 1) % Library.Length];
        }

        // Each bar is the RMS of a real interval in the bundled recording.
        internal float[] Waveform()
        {
            if (waveform != null) return waveform;
            var source = Clip;
            if (!source) return Array.Empty<float>();
            if (source.loadState == AudioDataLoadState.Unloaded) source.LoadAudioData();
            if (source.loadState != AudioDataLoadState.Loaded) return Array.Empty<float>();
            var pcm = new float[source.samples * source.channels];
            if (!source.GetData(pcm, 0)) return Array.Empty<float>();
            waveform = new float[68];
            float peak = .0001f;
            for (int bar = 0; bar < waveform.Length; bar++)
            {
                int start = pcm.Length * bar / waveform.Length;
                int end = pcm.Length * (bar + 1) / waveform.Length;
                double squares = 0;
                for (int i = start; i < end; i++) squares += pcm[i] * pcm[i];
                waveform[bar] = (float)Math.Sqrt(squares / Math.Max(1, end - start));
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
            if (!media || !media.clip || state.Get("source") != "Library" || !state.Flag("park") || state.Flag("callActive")) return;
            int last = Mathf.Max(0, media.clip.samples - 1);
            media.timeSamples = Mathf.RoundToInt(Mathf.Clamp01(fraction) * last);
            state.PlaybackSeconds = media.time;
            state.PlaybackPosition = last == 0 ? 0 : (float)media.timeSamples / last;
        }
    }
}
