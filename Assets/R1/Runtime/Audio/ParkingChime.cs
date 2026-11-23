using UnityEngine;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        AudioSource parkingChime;
        AudioClip parkingClip;
        float chimeCountdown;
        bool previousCritical;

        void UpdateParkingChime(float deltaTime)
        {
            float distance = state.ClosestParkingObstacle();
            bool critical = state.Flag("redFault");
            bool criticalOnset = critical && !previousCritical;
            previousCritical = critical;
            bool warning = state.ParkingActive && distance <= CockpitState.ParkingChimeRange &&
                !state.Flag("pause") && !state.ParkingChimesMuted;
            if (!warning)
            {
                if (parkingChime && parkingChime.isPlaying) parkingChime.Stop();
                chimeCountdown = 0;
                return;
            }
            // Leave room for the new critical alert, then keep reporting nearby obstacles while still in R.
            if (criticalOnset)
            {
                if (parkingChime && parkingChime.isPlaying) parkingChime.Stop();
                chimeCountdown = .65f;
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
            var sides = state.NearestParkingDirections;
            bool left = (sides & ParkingDirections.Left) != 0, right = (sides & ParkingDirections.Right) != 0;
            parkingChime.panStereo = left == right ? 0 : left ? -.65f : .65f;
            parkingChime.volume = .42f;
            parkingChime.pitch = distance < CockpitState.ParkingStopRange ? 1.18f : 1;
            parkingChime.Play();
            chimeCountdown = Mathf.Lerp(.14f,.78f,Mathf.InverseLerp(.25f,CockpitState.ParkingChimeRange,distance));
        }
    }
}
