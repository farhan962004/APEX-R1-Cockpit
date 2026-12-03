using UnityEngine;

namespace Apex.R1
{
    // Both physical instruments sample this clock after the vehicle has advanced.
    internal sealed class ClusterIllumination
    {
        internal const float ModeSeconds = 1.05f;
        internal const float BreathSeconds = 5.2f;
        internal const float WarmFlowSeconds = 4.2f;
        internal const float ReadySeconds = 1.25f;
        const float CatchFade = .56f;

        bool initialized, wasStarting, observedCold;
        float breathTime, from, inheritedLight, fromHue;
        float modeTime = ModeSeconds, catchTime = CatchFade, readyTime = ReadySeconds;

        internal bool TrackSelected { get; private set; }
        internal float ModeTravel => modeTime / ModeSeconds;
        internal float ModeAperture { get; private set; }
        internal float Mix { get; private set; }
        internal float HighlightMix { get; private set; }
        internal float ModeLight { get; private set; }
        internal float CrankTravel { get; private set; }
        internal float CatchLight { get; private set; }
        internal float StarterLight { get; private set; }
        internal float EngineBreath { get; private set; }
        internal bool WarmActive { get; private set; }
        internal float WarmFlow { get; private set; }
        internal bool ReadyIndication => readyTime < ReadySeconds;
        internal float ReadyLight { get; private set; }
        internal bool ClearInstrumentLane { get; private set; }
        internal bool ParkedMotion { get; private set; }

        internal void Prime(CockpitState state)
        {
            if (initialized) return;
            initialized = true;
            TrackSelected = state.Flag("trackMode");
            Mix = HighlightMix = TrackSelected ? 1 : 0;
        }

        internal void Advance(CockpitState state, float dt)
        {
            Prime(state);
            dt = Mathf.Max(0, dt);
            ClearInstrumentLane = state.Scene != "startup" && !state.ClusterInterruption.HasValue &&
                state.InstrumentFeedAvailable && !state.ParkingActive && state.Get("gear") != "R" &&
                !state.Flag("lampTest");
            // Pause freezes the simulated crank and the reference light at rest; it never starts a second event.
            bool quiet = !ClearInstrumentLane || state.Get("motion") == "Reduced" || state.Flag("pause");
            ParkedMotion = !quiet && state.VerifiedPark;
            bool running = state.Flag("engine") && !state.Starting;

            bool selected = state.Flag("trackMode");
            if (selected != TrackSelected)
            {
                TrackSelected = selected;
                from = Mix;
                inheritedLight = ModeLight;
                fromHue = HighlightMix;
                // The occupant selects a mode in Park. An incoming moving-state update simply changes the displayed mode.
                modeTime = state.VerifiedPark ? 0 : ModeSeconds;
            }
            modeTime = quiet ? ModeSeconds : Mathf.Min(ModeSeconds, modeTime + dt);
            float t = ModeTravel;
            Mix = Mathf.SmoothStep(from, selected ? 1 : 0, t / .46f);
            HighlightMix = Mathf.SmoothStep(fromHue, selected ? 1 : 0, modeTime / .24f);
            ModeLight = quiet ? 0 : Mathf.SmoothStep(inheritedLight, 1, t / .4f) *
                (1 - Mathf.SmoothStep(0, 1, (t - .4f) / .6f));
            ModeAperture = quiet ? 0 : Mathf.SmoothStep(0, 1, t / .23f) *
                (1 - Mathf.SmoothStep(0, 1, (t - .58f) / .42f));

            // The catch can only follow an observed starter edge and a successful engine-on signal.
            if (wasStarting && !state.Starting)
                catchTime = running && !quiet ? 0 : CatchFade;
            wasStarting = state.Starting;
            catchTime = quiet || !running ? CatchFade : Mathf.Min(CatchFade, catchTime + dt);
            CrankTravel = quiet || !state.Starting ? 0 : Mathf.Clamp01(state.IgnitionProgress);
            CatchLight = running && !quiet ? 1 - Mathf.SmoothStep(0, 1, catchTime / CatchFade) : 0;
            StarterLight = state.Starting ? Mathf.SmoothStep(0, 1, CrankTravel) : CatchLight;

            // A warm restart goes directly to ready. Only a continuous healthy cold run can earn the cue.
            WarmActive = running && state.OilWarming;
            bool thermalContext = ClearInstrumentLane && running;
            bool crossed = thermalContext && observedCold && state.PerformanceThermallyReady;
            readyTime = !thermalContext || state.Flag("pause") ? ReadySeconds :
                crossed ? 0 : Mathf.Min(ReadySeconds, readyTime + dt);
            observedCold = thermalContext && WarmActive;
            ReadyLight = quiet || !state.VerifiedPark || !ReadyIndication ? 0 :
                Mathf.SmoothStep(0, 1, (readyTime + .05f) / .24f) *
                (1 - Mathf.SmoothStep(0, 1, (readyTime - .37f) / (ReadySeconds - .37f)));
            WarmFlow = ParkedMotion && WarmActive ? Mathf.Repeat(WarmFlow + dt / WarmFlowSeconds, 1) : 0;

            if (running && !quiet)
            {
                breathTime = Mathf.Repeat(breathTime + dt, BreathSeconds);
                float cycle = .5f - .5f * Mathf.Cos(2f * Mathf.PI * breathTime / BreathSeconds);
                EngineBreath = cycle * (state.VerifiedPark ? 1f : .22f);
            }
            else
            {
                breathTime = 0;
                EngineBreath = 0;
            }
        }
    }
}
