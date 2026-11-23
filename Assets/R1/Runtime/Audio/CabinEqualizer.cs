using UnityEngine;

namespace Apex.R1
{
    // The five complementary bands sum to the original sample at the Reference setting.
    // Only the music bus uses this filter. The engine, warnings and parking audio have their own outputs.
    public sealed class CabinEqualizer : MonoBehaviour
    {
        const int MaxChannels = 8;
        readonly float[] low = new float[MaxChannels], lowerMid = new float[MaxChannels];
        readonly float[] mid = new float[MaxChannels], upperMid = new float[MaxChannels];
        volatile float bassTarget=1, lowerTarget=1, midTarget=1, upperTarget=1, airTarget=1;
        volatile float c0, c1, c2, c3, smoothing;
        float g0=1, g1=1, g2=1, g3=1, g4=1;
        volatile float bassPulse, bodyPulse;
        volatile int outputRate=48000;
        float bassFloor, bodyFloor;
        internal float BassPulse => bassPulse;
        internal float BodyPulse => bodyPulse;

        void OnEnable()
        {
            ConfigureSampleRate();
            AudioSettings.OnAudioConfigurationChanged+=OnAudioConfigurationChanged;
        }
        void OnDisable()=>AudioSettings.OnAudioConfigurationChanged-=OnAudioConfigurationChanged;
        void OnAudioConfigurationChanged(bool changed)=>ConfigureSampleRate();
        void ConfigureSampleRate()
        {
            outputRate=Mathf.Max(8000,AudioSettings.outputSampleRate);
            float Coefficient(float frequency)=>1-Mathf.Exp(-2*Mathf.PI*frequency/outputRate);
            c0=Coefficient(160); c1=Coefficient(650); c2=Coefficient(1800); c3=Coefficient(5600);
            smoothing=1-Mathf.Exp(-1f/(.014f*outputRate));
        }
        public void Apply(CockpitState source)
        {
            float Gain(int band)=>Mathf.Pow(10,source.BandLevel(band)*2f/20);
            bassTarget=Gain(0); lowerTarget=Gain(1); midTarget=Gain(2); upperTarget=Gain(3); airTarget=Gain(4);
        }

        void OnAudioFilterRead(float[] data,int channels) => FilterBlock(data,channels);

        internal void FilterBlock(float[] data,int channels)
        {
            if(channels<=0 || channels>MaxChannels || data.Length==0) return;
            float t0=bassTarget,t1=lowerTarget,t2=midTarget,t3=upperTarget,t4=airTarget;
            float a=c0,b=c1,c=c2,d=c3,s=smoothing;
            float bassSquares=0,bodySquares=0;
            for(int i=0;i+channels<=data.Length;i+=channels)
            {
                g0+=s*(t0-g0); g1+=s*(t1-g1); g2+=s*(t2-g2); g3+=s*(t3-g3); g4+=s*(t4-g4);
                for(int ch=0;ch<channels;ch++)
                {
                    float x=data[i+ch];
                    low[ch]+=a*(x-low[ch]); lowerMid[ch]+=b*(x-lowerMid[ch]);
                    mid[ch]+=c*(x-mid[ch]); upperMid[ch]+=d*(x-upperMid[ch]);
                    float filtered=x*g4 + low[ch]*(g0-g1) + lowerMid[ch]*(g1-g2) + mid[ch]*(g2-g3) + upperMid[ch]*(g3-g4);
                    data[i+ch]=Mathf.Clamp(filtered,-1,1);
                    float bass=low[ch]*g0;
                    bassSquares+=bass*bass; bodySquares+=filtered*filtered;
                }
            }
            // Positive transients relative to a slow noise floor keep quiet tracks expressive.
            float follow=1-Mathf.Exp(-data.Length/(float)(channels*outputRate)*1.4f);
            float bassRms=Mathf.Sqrt(bassSquares/data.Length), bodyRms=Mathf.Sqrt(bodySquares/data.Length);
            bassFloor+=follow*(bassRms-bassFloor); bodyFloor+=follow*(bodyRms-bodyFloor);
            bassPulse=Mathf.Clamp01((bassRms-.70f*bassFloor)/(bassFloor+.047f));
            bodyPulse=Mathf.Clamp01((bodyRms-.66f*bodyFloor)/(bodyFloor+.052f));
        }
    }
}
