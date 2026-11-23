using System;

namespace Apex.R1
{
    // One cycle is two crank revolutions with eight firings. Unequal bank levels and a filtered
    // exhaust pulse keep the two banks audible even as the DCT hands torque to the next gear.
    internal sealed class V8Oscillator
    {
        const int TableLength = 2048;
        readonly float[] light = new float[TableLength], loaded = new float[TableLength];
        volatile float rpmTarget = 900, loadTarget, gainTarget;
        double phase;
        float rpm = 900, load, gain, cabin, air;
        uint noise = 56137;

        internal V8Oscillator()
        {
            float[] impulses = { 1, .77f, .86f, 1.04f, .76f, .96f, 1.08f, .81f };
            for (int i = 0; i < TableLength; i++)
            {
                double firing = 8.0 * i / TableLength;
                int cylinder = (int)firing;
                for (int previous = 0; previous < 3; previous++)
                {
                    double t = firing - cylinder + previous;
                    double level = impulses[(cylinder - previous + 8) % 8];
                    light[i] += (float)(level * Math.Exp(-3.55 * t) * Math.Sin(2 * Math.PI * t * 1.14));
                    loaded[i] += (float)(level * (1 - Math.Exp(-22 * t)) * Math.Exp(-4.6 * t) *
                        (1.75 * Math.Sin(2 * Math.PI * t * 1.25) + .72 * Math.Sin(2 * Math.PI * t * 2.7)));
                }
            }
            Normalise(light);
            Normalise(loaded);
        }

        static void Normalise(float[] samples)
        {
            double sum = 0, peak = .01;
            foreach (float value in samples) sum += value;
            float mean = (float)(sum / samples.Length);
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] -= mean;
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            for (int i = 0; i < samples.Length; i++) samples[i] /= (float)peak;
        }

        internal void Set(double crankRpm, double engineLoad, float mix)
        {
            rpmTarget = (float)Math.Clamp(crankRpm, 900, CockpitState.LimiterRpm);
            loadTarget = (float)Math.Clamp(engineLoad, 0, 1);
            gainTarget = Math.Clamp(mix, 0, 1);
        }

        // Unity's audio thread reads only oscillator state and two scalar targets. No allocations in the callback.
        internal void Fill(float[] samples, int channels, int rate)
        {
            float wantedRpm = rpmTarget, wantedLoad = loadTarget, wantedGain = gainTarget;
            float sampleTime = 1f / rate;
            double phasePerRpm = TableLength / (120.0 * rate);
            for (int i = 0; i < samples.Length; i += channels)
            {
                rpm += (wantedRpm - rpm) * (80 * sampleTime);
                load += (wantedLoad - load) * (64 * sampleTime);
                gain += (wantedGain - gain) * (140 * sampleTime);
                int start = (int)phase, next = (start + 1) % TableLength;
                float blend = (float)(phase - start);
                float quiet = light[start] + (light[next] - light[start]) * blend;
                float exhaust = loaded[start] + (loaded[next] - loaded[start]) * blend;
                noise = unchecked(noise * 1664525u + 1013904223u);
                float turbulence = (noise >> 8) / 8388608f - 1;
                air += .16f * (turbulence - air);
                float pulse = quiet + (exhaust - quiet) * load;
                cabin += (.12f + .20f * load) * (pulse - cabin);
                float output = gain * ((.13f + .45f * load + .075f * rpm / CockpitState.LimiterRpm) * cabin + air * .085f * load);
                for (int channel = 0; channel < channels; channel++) samples[i + channel] = output;
                phase += rpm * phasePerRpm;
                if (phase >= TableLength) phase -= TableLength;
            }
        }
    }
}
