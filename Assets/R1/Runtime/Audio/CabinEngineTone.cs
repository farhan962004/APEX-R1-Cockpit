using System;
using UnityEngine;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        AudioSource driveSpeaker;
        AudioClip driveClip;
        CabinEngineTone driveTone;
        float driveMix;

        internal static float DriveSoundGain(CockpitState state)
        {
            if ((!state.LiveDrive && !state.VerifiedPark) || !state.DriveSoundEnabled || !state.Flag("core") ||
                !state.Flag("engine") || state.Flag("pause") || state.Flag("callActive") || state.Flag("redFault")) return 0;
            int.TryParse(state.Get("volume").TrimEnd('%'), out int volume);
            float mix = state.Flag("caution") ? .08f : state.Flag("playing") ? .11f : state.LiveDrive ? .30f : .17f;
            return mix * Mathf.Clamp01(volume / 100f);
        }

        internal static double CabinSoundRpm(CockpitState state)
        {
            if (state.LiveDrive) return state.EngineSpeedRpm;
            return int.TryParse(state.Get("rpm"), out var rpm) ? rpm : 0;
        }

        void UpdateDriveSound(float seconds)
        {
            float target = DriveSoundGain(state);
            if (target == 0 && driveMix <= 0 && (!driveSpeaker || !driveSpeaker.isPlaying)) return;
            if (!driveSpeaker)
            {
                // The AudioSource stays separate from the media EQ and the directional parking chime.
                var source = new GameObject("Simulated V8");
                source.transform.SetParent(transform, false);
                driveSpeaker = source.AddComponent<AudioSource>();
                driveSpeaker.playOnAwake = false;
                driveSpeaker.loop = true;
                driveSpeaker.spatialBlend = 0;
                driveSpeaker.priority = 190;
                driveTone = source.AddComponent<CabinEngineTone>();
                // A small silent loop gives the DSP filter normal Play/Stop lifecycle and audio focus.
                driveClip = AudioClip.Create("R1 drivetrain", 512, 1, 48000, false);
                driveSpeaker.clip = driveClip;
            }
            driveMix = Mathf.MoveTowards(driveMix, target, seconds * 2);
            driveTone.Set(CabinSoundRpm(state), state.EngineLoad, driveMix);
            if (target > 0 && !driveSpeaker.isPlaying) driveSpeaker.Play();
            if (driveMix == 0 && driveSpeaker.isPlaying) driveSpeaker.Stop();
        }
    }

    // Generate at DSP-output time so the audible shift follows the cluster within an audio buffer.
    public sealed class CabinEngineTone : MonoBehaviour
    {
        readonly V8Oscillator engine = new V8Oscillator();
        volatile int sampleRate = 48000;

        void OnEnable()
        {
            AudioConfigurationChanged(false);
            AudioSettings.OnAudioConfigurationChanged += AudioConfigurationChanged;
        }
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= AudioConfigurationChanged;
        void AudioConfigurationChanged(bool deviceChanged) => sampleRate = Math.Max(8000, AudioSettings.outputSampleRate);
        internal void Set(double rpm, double load, float gain) => engine.Set(rpm, load, gain);

        void OnAudioFilterRead(float[] samples, int channels) => engine.Fill(samples, channels, sampleRate);
    }

}
