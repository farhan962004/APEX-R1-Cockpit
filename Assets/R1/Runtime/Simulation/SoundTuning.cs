using System;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        internal static readonly string[] ToneFields = { "bass", "lowMid", "mid", "highMid", "treble" };
        internal static readonly string[] ToneNames = { "Bass", "Low mids", "Midrange", "Presence", "Treble" };
        internal static readonly string[] ToneFrequencies = { "80 Hz", "320 Hz", "1 kHz", "3.2 kHz", "8 kHz" };
        internal static readonly string[] SoundPresets = { "Reference", "Warm", "Vocal", "Night" };
        static readonly int[,] PresetBands = { {0,0,0,0,0}, {2,1,0,-1,-1}, {-1,0,2,1,0}, {-2,-1,1,0,-1} };
        internal bool CanTuneSound => VerifiedPark && Scene == "audio";
        internal int BandLevel(int band) => Math.Clamp(Number(ToneFields[band]),-3,3);
        internal string SoundPreset
        {
            get {
                for (int preset=0;preset<SoundPresets.Length;preset++)
                {
                    int band=0;
                    while (band<ToneFields.Length && BandLevel(band)==PresetBands[preset,band]) band++;
                    if (band==ToneFields.Length) return SoundPresets[preset];
                }
                return "Custom";
            }
        }

        internal int BalancePercent => int.TryParse(Get("stereoPan"),out int position)
            ? Math.Clamp(position,-100,100) : Get("balance") == "Left" ? -65 : Get("balance") == "Right" ? 65 : 0;

        internal void SetBandLevel(int band, int value)
        {
            if (CanTuneSound && band>=0 && band<ToneFields.Length)
                Set(ToneFields[band],Math.Clamp(value,-3,3).ToString(Invariant));
        }

        internal void SetStereoBalance(int value)
        {
            if (!CanTuneSound) return;
            value=Math.Clamp(value,-100,100);
            Set("stereoPan",value.ToString(Invariant));
            Set("balance",value < 0 ? "Left" : value > 0 ? "Right" : "Centre");
        }

        bool SoundCommand(string action)
        {
            if (Scene!="audio") return false;
            for (int i=0;i<SoundPresets.Length;i++)
            {
                if (action!="Sound preset " + SoundPresets[i]) continue;
                for (int band=0;band<ToneFields.Length;band++) SetBandLevel(band,PresetBands[i,band]);
                return true;
            }
            for (int band=0;band<ToneNames.Length;band++)
            {
                if (action==ToneNames[band]+" +" || action==ToneNames[band]+" −")
                {
                    SetBandLevel(band,BandLevel(band)+(action.EndsWith("+",StringComparison.Ordinal)?1:-1));
                    return true;
                }
            }
            switch (action) {
                case "Balance −": SetStereoBalance(BalancePercent-65); return true;
                case "Balance +": SetStereoBalance(BalancePercent+65); return true;
                case "Centre sound": SetStereoBalance(0); return true;
                default: return false;
            }
        }
    }
}
