using UnityEngine;

namespace Apex.R1
{
    // The two physical displays sample one clock. Ignition is armed only by a real starter cycle.
    internal sealed class ClusterIllumination
    {
        internal const float ModeSeconds = 1.05f;
        const float CatchFade = .56f;
        bool initialized, track, wasStarting;
        float from, inheritedLight, fromHue, modeTime = ModeSeconds, catchTime = CatchFade;
        internal float Mix { get; private set; }
        internal float HighlightMix { get; private set; }
        internal float ModeLight { get; private set; }
        internal float StarterLight { get; private set; }

        internal void Prime(CockpitState state)
        {
            if (initialized) return;
            initialized = true;
            track = state.Flag("trackMode");
            Mix = HighlightMix = track ? 1 : 0;
        }

        internal void Advance(CockpitState state, float dt)
        {
            Prime(state);
            dt = Mathf.Max(0, dt);
            bool selected = state.Flag("trackMode");
            bool quiet = state.Get("motion") == "Reduced" || state.ClusterInterruption.HasValue;
            if (selected != track)
            {
                track = selected;
                from = Mix;
                inheritedLight = ModeLight;
                fromHue = HighlightMix;
                modeTime = 0;
            }
            modeTime = quiet ? ModeSeconds : Mathf.Min(ModeSeconds, modeTime + dt);
            float t = modeTime / ModeSeconds;
            // At the light crest the new mode must already read as orange or green on the actual controls.
            Mix = Mathf.SmoothStep(from, track ? 1 : 0, t / .46f);
            HighlightMix = Mathf.SmoothStep(fromHue, track ? 1 : 0, modeTime / .24f);
            ModeLight = quiet ? 0 : Mathf.SmoothStep(inheritedLight, 1, t / .4f) * (1 - Mathf.SmoothStep(0, 1, (t - .4f) / .6f));

            if (wasStarting && !state.Starting)
                catchTime = state.Flag("engine") && !quiet ? 0 : CatchFade;
            wasStarting = state.Starting;
            catchTime = quiet ? CatchFade : Mathf.Min(CatchFade, catchTime + dt);
            StarterLight = quiet ? 0 : state.Starting ? Mathf.SmoothStep(0, 1, state.IgnitionProgress) :
                state.Flag("engine") ? 1 - Mathf.SmoothStep(0, 1, catchTime / CatchFade) : 0;
        }
    }
}
