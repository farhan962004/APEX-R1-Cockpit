using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Apex.R1
{
    // Render the cockpit's own audio at the film clock, independent of wall time or speaker hardware.
    internal sealed class CockpitFilmSoundtrack : IDisposable
    {
        const int SampleRate = 24000;
        readonly BinaryWriter wav;
        readonly V8Oscillator engine = new V8Oscillator();
        readonly float[] starter = CockpitPlayer.StarterSamples(SampleRate);
        readonly float[] block;
        readonly int fps;
        int starterPosition;
        bool starting;
        float driveGain, starterGain;

        internal CockpitFilmSoundtrack(string directory, int fps, int frames)
        {
            if (fps <= 0 || SampleRate % fps != 0 || frames <= 0) throw new ArgumentOutOfRangeException();
            this.fps = fps;
            block = new float[SampleRate / fps];
            starterPosition = starter.Length;
            wav = new BinaryWriter(File.Create(Path.Combine(directory, "cockpit-v8.wav")), Encoding.ASCII);
            wav.Write(Encoding.ASCII.GetBytes("RIFF"));
            wav.Write(0);
            wav.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            wav.Write(16);
            wav.Write((short)1); // Integer PCM.
            wav.Write((short)1); // Mono, as in the car.
            wav.Write(SampleRate);
            wav.Write(SampleRate * 2);
            wav.Write((short)2);
            wav.Write((short)16);
            wav.Write(Encoding.ASCII.GetBytes("data"));
            wav.Write(0);
        }

        internal void WriteFrame(CockpitState state)
        {
            if (state.Starting && !starting && state.DriveSoundEnabled)
            {
                starterPosition = 0;
                int.TryParse(state.Get("volume").TrimEnd('%'), out var volume);
                starterGain = .22f * Mathf.Clamp01(volume / 100f);
            }
            starting = state.Starting;
            driveGain = Mathf.MoveTowards(driveGain, CockpitPlayer.DriveSoundGain(state), 2f / fps);
            engine.Set(CockpitPlayer.CabinSoundRpm(state), state.EngineLoad, driveGain);
            engine.Fill(block, 1, SampleRate);
            foreach (float drive in block)
            {
                float cue = starterPosition < starter.Length ? starter[starterPosition++] * starterGain : 0;
                wav.Write((short)Mathf.RoundToInt(Mathf.Clamp(drive + cue, -1, 1) * short.MaxValue));
            }
        }

        public void Dispose()
        {
            int dataBytes = checked((int)wav.BaseStream.Length - 44);
            wav.Seek(4, SeekOrigin.Begin);
            wav.Write(dataBytes + 36);
            wav.Seek(40, SeekOrigin.Begin);
            wav.Write(dataBytes);
            wav.Dispose();
        }
    }
}
