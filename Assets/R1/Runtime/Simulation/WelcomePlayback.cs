using UnityEngine;

namespace Apex.R1
{
    internal enum WelcomeTransport { Ready, Playing, Paused, Finished }

    public sealed partial class CockpitState
    {
        internal const float WelcomeLength = 6.4f;
        internal WelcomeTransport WelcomeState { get; private set; }
        internal float WelcomePosition { get; private set; }
        string beforeWelcome;

        internal bool CanShowWelcome => VerifiedPark && !Starting && !Flag("redFault") && !Flag("caution") &&
            !Flag("callActive") && !DisplayFitOpen && Get("session") is not ("Armed" or "Timing");

        internal void PrepareWelcome(bool replay)
        {
            if (Scene != "startup") beforeWelcome = Scene;
            Scene = "startup";
            WelcomePosition = 0;
            WelcomeState = replay ? WelcomeTransport.Playing : WelcomeTransport.Ready;
        }

        internal void ToggleWelcome()
        {
            if (WelcomeState == WelcomeTransport.Playing) { WelcomeState = WelcomeTransport.Paused; return; }
            if (WelcomeState == WelcomeTransport.Finished) WelcomePosition = 0;
            WelcomeState = WelcomeTransport.Playing;
        }

        internal void SeekWelcome(float seconds)
        {
            WelcomePosition = Mathf.Clamp(seconds, 0, WelcomeLength);
            if (WelcomePosition >= WelcomeLength) WelcomeState = WelcomeTransport.Finished;
            else if (WelcomeState != WelcomeTransport.Playing)
                WelcomeState = WelcomePosition > 0 ? WelcomeTransport.Paused : WelcomeTransport.Ready;
        }

        internal void AdvanceWelcome(float seconds)
        {
            if (WelcomeState == WelcomeTransport.Playing) SeekWelcome(WelcomePosition + Mathf.Max(0,seconds));
        }

        internal void LeaveWelcome()
        {
            if (Scene != "startup") return;
            Scene = CanShowWelcome ? CurrentVersionOf(beforeWelcome ?? "home") : ParkingActive ? "reverse" :
                Flag("redFault") || Flag("caution") ? "alerts" : "home";
            beforeWelcome = null;
            Refresh();
        }
    }
}
