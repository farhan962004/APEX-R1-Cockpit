using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator SoundstageJourney()
        {
            var model=player.State;
            model.Present(CockpitState.PresentationStep.Reset);
            player.Dispatch("Home"); player.Cabin.Refresh();
            VerifyFilterResponse();
            PathThrough("Dock · Open media","APEX Sessions","Blue Hour","Audio sound settings");
            PathThrough("Sound preset Warm","Presence +","Balance +");
            var source=player.transform.Find("Cabin media").GetComponent<AudioSource>();
            Check(source.clip==SessionRecording.For("Blue Hour").Clip && model.SoundPreset=="Custom" &&
                model.BandLevel(0)==2 && model.BandLevel(3)==0 && Mathf.Abs(source.panStereo-.65f)<.001f,"Five-band EQ and stereo seat balance reach the playing bus");
            Tap("Sound preset Vocal");
            Check(model.BandLevel(2)==2 && model.BandLevel(0)==-1 && model.BalancePercent==65,"Sound preset changes the tone and retains the seat balance");
            yield return new WaitForEndOfFrame();
            var balance=player.Cabin.Root.Q<VisualElement>("Stereo balance slider");
            Vector2 pos=balance.LocalToWorld(new Vector2(102,66));
            ClickSoundPad(balance,pos);
            var band=player.Cabin.Root.Q<VisualElement>("EQ slider Low mids");
            ClickSoundPad(band,band.LocalToWorld(new Vector2(70,15)));
            Check(model.BandLevel(1)==3 && source.panStereo<-.65f,"Direct touches set measured band gain and stereo position");
            yield return new WaitForSecondsRealtime(.28f);
            yield return new WaitForEndOfFrame(); Shot(1,"Sound 01 Five band and focus");

            PathThrough("Dock · Open media","Toggle music sync","Open apps","Cabin lighting","Cabin music tab");
            Check(model.MusicSyncActive && model.MusicSyncStatus=="Following music","Music and lighting share a single parked switch");
            player.SeekLocalRecording(.30f);
            float low=1,high=0;
            double until=Time.realtimeSinceStartupAsDouble+2.1;
            while(Time.realtimeSinceStartupAsDouble<until)
            {
                yield return null;
                float level=model.MusicZoneGain(2);
                low=Mathf.Min(low,level);high=Mathf.Max(high,level);
                Check(model.MusicZoneGain(3)==1 && model.MusicZoneGain(4)==1 && model.MusicZoneGain(5)==1,
                    "Reading and courtesy lamps stay independent of music");
            }
            Check(low>=.549f && high<=1 && high-low>.025f,"A real playing recording produced bounded changing footwell output: "+low+" to "+high);
            yield return new WaitForEndOfFrame(); Shot(1,"Sound 02 Live cabin mix");
            PathThrough("Dock · Play or pause");
            Check(!model.MusicSyncActive && model.MusicZoneGain(2)==1,"Pause restores steady lighting");
            PathThrough("Dock · Play or pause","Dock · Open media","Dock · Mute media");
            Check(!model.MusicSyncActive && model.MusicSyncStatus=="Media is muted","Mute holds the trim steady");
            Tap("Dock · Mute media"); Check(model.MusicSyncActive,"Unmute restores the selected sync");
            PathThrough("Settings","Display & units","Motion Reduced");
            Check(!model.MusicSyncActive && model.MusicZoneGain(0)==1,"Reduced motion preserves the fixed lighting");
            PathThrough("Motion Standard","Home","Engine control");
            while (model.Starting) yield return null;
            PathThrough("Simulation strip","Sim Drive","Sim Close");
            Check(!model.MusicSyncActive && model.MusicZoneGain(1)==1 && model.MusicSyncEnabled,"Drive suppresses music-reactive lighting while retaining the preference");
            Debug.Log("R1 MEDIA DSP VERIFIED | Footwell gain "+low.ToString("0.000")+" to "+high.ToString("0.000"));
        }

        static void VerifyFilterResponse()
        {
            var layout=JsonUtility.FromJson<CockpitDocument>(Resources.Load<TextAsset>("R1/layout").text);
            var bench=new CockpitState(layout);
            bench.Ready(); bench.Press("Settings"); bench.Press("Sound");
            float Response(string preset,float frequency)
            {
                bench.Press("Sound preset "+preset);
                var obj=new GameObject("Isolated tone response");
                try
                {
                    var filter=obj.AddComponent<CabinEqualizer>();
                    filter.Apply(bench);
                    int rate=Math.Max(8000,AudioSettings.outputSampleRate);
                    float[] signal=new float[rate/2];
                    double before=0,after=0;
                    for(int i=0;i<signal.Length;i++)
                    {
                        signal[i]=.125f*(float)Math.Sin(2*Math.PI*frequency*i/rate);
                        if(i>signal.Length/2)before+=signal[i]*signal[i];
                    }
                    filter.FilterBlock(signal,1);
                    for(int i=signal.Length/2+1;i<signal.Length;i++)after+=signal[i]*signal[i];
                    return (float)(10*Math.Log10(after/before));
                }
                finally { Destroy(obj); }
            }
            float flat=Response("Reference",1000),warm=Response("Warm",65),night=Response("Night",65),voice=Response("Vocal",1000);
            Check(Mathf.Abs(flat)<.02f && warm>2 && night< -2 && voice>1,
                "Recorded filter response in dB. Reference "+flat+", Warm bass "+warm+", Night bass "+night+", Vocal mids "+voice);
            Debug.Log("R1 EQ RESPONSE VERIFIED | Reference 1 kHz "+flat.ToString("0.00")+" dB, Warm 65 Hz "+
                warm.ToString("0.00")+" dB, Vocal 1 kHz "+voice.ToString("0.00")+" dB, Night 65 Hz "+night.ToString("0.00")+" dB");
        }

        static void ClickSoundPad(VisualElement target,Vector2 position)
        {
            var input=new Event { type=EventType.MouseDown,button=0,mousePosition=position };
            using(var down=PointerDownEvent.GetPooled(input)){down.target=target;target.SendEvent(down);}
            input.type=EventType.MouseUp;
            using(var up=PointerUpEvent.GetPooled(input)){up.target=target;target.SendEvent(up);}
        }
    }
}
