using UnityEngine;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        bool advanceProofOpening;
        int lastWelcomeKeyFrame = -1;
        KeyCode lastWelcomeKey;

        internal bool MonitorWelcomeShowing => state?.Scene == "startup";
        internal bool CanReplayMonitorWelcome => state != null && state.CanShowWelcome &&
            (MonitorWelcomeShowing || !HeadsUpDesktopInputBlocked && !state.Flag("valet"));

        internal void InitializeMonitorWelcome()
        {
            advanceProofOpening = proofRun && !Argument("-r1-monitor-proof");
            state.PrepareWelcome(false);
        }

        internal void BeginMonitorWelcome()
        {
            if (!MonitorWelcomeShowing) return;
            if (state.WelcomeState != WelcomeTransport.Playing) state.ToggleWelcome();
        }

        internal void ReplayMonitorWelcome()
        {
            if (!CanReplayMonitorWelcome) return;
            state.PrepareWelcome(true);
            advanceProofOpening = false;
            Refresh();
        }

        internal void ToggleMonitorWelcomePause()
        {
            if (MonitorWelcomeShowing) state.ToggleWelcome();
        }

        internal void SkipMonitorWelcome()
        {
            if (!MonitorWelcomeShowing) return;
            advanceProofOpening = false;
            state.LeaveWelcome();
            Refresh();
        }

        void TickMonitorWelcome(float dt)
        {
            if (!MonitorWelcomeShowing) return;
            if (advanceProofOpening || !state.CanShowWelcome) { SkipMonitorWelcome(); return; }
            state.AdvanceWelcome(dt);
        }

        internal bool HandleMonitorWelcomeAction(string action)
        {
            if (action == "Replay startup") { ReplayMonitorWelcome(); return true; }
            if (!MonitorWelcomeShowing) return false;
            switch (action)
            {
                case "Welcome transport": ToggleMonitorWelcomePause(); return true;
                case "Welcome restart": ReplayMonitorWelcome(); return true;
                case "Skip": SkipMonitorWelcome(); return true;
                default: return false;
            }
        }

        internal bool HandleMonitorWelcomeKey(KeyCode key)
        {
            if (!MonitorWelcomeShowing) return false;
            if (key is not (KeyCode.Space or KeyCode.Home or KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Escape)) return false;
            if (lastWelcomeKeyFrame == Time.frameCount && lastWelcomeKey == key) return true;
            lastWelcomeKeyFrame = Time.frameCount;
            lastWelcomeKey = key;
            switch (key)
            {
                case KeyCode.Space: ToggleMonitorWelcomePause(); break;
                case KeyCode.Home: ReplayMonitorWelcome(); break;
                case KeyCode.LeftArrow: state.SeekWelcome(state.WelcomePosition - 1); break;
                case KeyCode.RightArrow: state.SeekWelcome(state.WelcomePosition + 1); break;
                default: SkipMonitorWelcome(); break;
            }
            return true;
        }

        static readonly KeyCode[] WelcomeKeys = { KeyCode.Space, KeyCode.Home, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Escape };
        internal bool HandleMonitorWelcomeKeyboard()
        {
            foreach (var key in WelcomeKeys) if (Input.GetKeyDown(key)) return HandleMonitorWelcomeKey(key);
            return false;
        }
    }
}
