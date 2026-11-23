using UnityEngine;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        AudioSource parkingChime;
        AudioClip parkingClip;
        float chimeCountdown;

        void UpdateParkingChime(float deltaTime)
        {
            float distance = state.ParkingActive ? state.ClosestParkingObstacle() : float.PositiveInfinity;
            bool warning = distance <= 1.65f && state.ParkingActive && state.Flag("core") &&
                !state.Flag("pause") && !state.Flag("redFault") && !state.ParkingChimesMuted;
            if (!warning)
            {
                if (parkingChime && parkingChime.isPlaying) parkingChime.Stop();
                chimeCountdown = 0;
                return;
            }

            if (!parkingChime)
            {
                var source = new GameObject("Parking sensors");
                source.transform.SetParent(transform,false);
                parkingChime = source.AddComponent<AudioSource>();
                parkingChime.playOnAwake = false;
                parkingChime.spatialBlend = 0;
                const int rate = 24000;
                var samples = new float[2160];
                for (int i=0;i<samples.Length;i++)
                {
                    float time = (float)i / rate;
                    float envelope = Mathf.Min(1,i / 135f) * Mathf.Min(1,(samples.Length - i) / 520f);
                    samples[i] = Mathf.Sin(time * 980 * Mathf.PI * 2) * envelope * .22f;
                }
                parkingClip = AudioClip.Create("Parking sensor pulse",samples.Length,1,rate,false);
                parkingClip.SetData(samples,0);
                parkingChime.clip = parkingClip;
            }

            chimeCountdown -= deltaTime;
            if (chimeCountdown > 0) return;
            parkingChime.volume = .42f;
            parkingChime.pitch = distance < .42f ? 1.18f : 1;
            parkingChime.Play();
            chimeCountdown = Mathf.Lerp(.14f,.78f,Mathf.InverseLerp(.25f,1.65f,distance));
        }
    }
}
