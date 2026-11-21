using UnityEngine;

namespace Apex.R1
{
    // Three complementary bands preserve the source exactly at the flat setting.
    // Attach to the isolated media source so vehicle cues bypass the tone controls.
    public sealed class CabinEqualizer : MonoBehaviour
    {
        const int MaxChannels=8;
        readonly float[] lowPass=new float[MaxChannels];
        readonly float[] highCrossover=new float[MaxChannels];
        volatile float lowTarget=1,midTarget=1,highTarget=1;
        volatile float lowCoefficient,highCoefficient,smoothing;
        float lowGain=1,midGain=1,highGain=1;

        void OnEnable()
        {
            ConfigureSampleRate();
            AudioSettings.OnAudioConfigurationChanged+=OnAudioConfigurationChanged;
        }
        void OnDisable()=>AudioSettings.OnAudioConfigurationChanged-=OnAudioConfigurationChanged;
        void OnAudioConfigurationChanged(bool changed)=>ConfigureSampleRate();
        void ConfigureSampleRate()
        {
            int rate=Mathf.Max(8000,AudioSettings.outputSampleRate);
            lowCoefficient=1-Mathf.Exp(-2*Mathf.PI*220/rate);
            highCoefficient=1-Mathf.Exp(-2*Mathf.PI*3200/rate);
            smoothing=1-Mathf.Exp(-1f/(.014f*rate));
        }
        public void Apply(CockpitState source)
        {
            lowTarget=Gain(source.Get("bass"));
            midTarget=Gain(source.Get("mid"));
            highTarget=Gain(source.Get("treble"));
        }
        static float Gain(string saved)
        {
            int.TryParse(saved,out int step);
            return Mathf.Pow(10,Mathf.Clamp(step,-3,3)*2f/20);
        }
        // The audio thread touches only private filter state and primitive, atomically published gains.
        void OnAudioFilterRead(float[] data,int channels)
        {
            if(channels<=0 || channels>MaxChannels)return;
            float l=lowTarget,m=midTarget,h=highTarget,a=lowCoefficient,b=highCoefficient,s=smoothing;
            for(int i=0;i+channels<=data.Length;i+=channels)
            {
                lowGain+=s*(l-lowGain);midGain+=s*(m-midGain);highGain+=s*(h-highGain);
                for(int channel=0;channel<channels;channel++)
                {
                    float input=data[i+channel];
                    lowPass[channel]+=a*(input-lowPass[channel]);
                    highCrossover[channel]+=b*(input-highCrossover[channel]);
                    float result=input*midGain+lowPass[channel]*(lowGain-midGain)
                        +(input-highCrossover[channel])*(highGain-midGain);
                    data[i+channel]=Mathf.Clamp(result,-1,1);
                }
            }
        }
    }
}
