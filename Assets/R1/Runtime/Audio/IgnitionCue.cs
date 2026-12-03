using System;
using UnityEngine;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        AudioSource starterSpeaker;
        AudioClip starterClip;
        void PlayIgnitionCue()
        {
            if(!state.DriveSoundEnabled)return;
            if(!starterSpeaker) {
                starterSpeaker=gameObject.AddComponent<AudioSource>();
                starterSpeaker.playOnAwake=false;starterSpeaker.spatialBlend=0;
                starterClip=MakeStarterCue();
            }
            int.TryParse(state.Get("volume").TrimEnd('%'),out int volume);
            starterSpeaker.Stop();starterSpeaker.PlayOneShot(starterClip,.22f*Mathf.Clamp01(volume/100f));
        }
        // Original, short synthesized cranking and firing cue. Four firings per revolution on a four-stroke V8.
        static AudioClip MakeStarterCue()
        {
            const int sampleRate=24000;
            var samples=StarterSamples(sampleRate);
            var clip=AudioClip.Create("APEX V8 ignition",samples.Length,1,sampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        internal static float[] StarterSamples(int sampleRate)
        {
            var samples=new float[(int)(sampleRate*1.75f)];
            var random=new System.Random(821);
            double phase=0, noise=0;
            for(int i=0;i<samples.Length;i++) {
                double t=(double)i/sampleRate;
                bool cranking=t<.6;
                double catchTime=Math.Max(0,t-.6);
                double rpm=cranking?180+70*t/.6:900+1900*Math.Pow(Math.Max(0,1-catchTime/1.15),2);
                phase+=rpm*4/60/sampleRate;
                double angle=2*Math.PI*phase;
                noise=.92*noise+.08*(2*random.NextDouble()-1);
                double motor=cranking ? Math.Sin(angle*5)*(.3+.22*Math.Sin(angle))+.8*noise
                    : .62*Math.Sin(angle)+.21*Math.Sin(angle*2)+.12*Math.Sin(angle*.5)+.2*noise;
                double envelope=Math.Min(1,t/.06)*Math.Min(1,(1.75-t)/.34);
                double cross=Math.Min(1,Math.Abs(t-.6)/.018);
                samples[i]=(float)(motor*envelope*cross);
            }
            return samples;
        }
    }
}

