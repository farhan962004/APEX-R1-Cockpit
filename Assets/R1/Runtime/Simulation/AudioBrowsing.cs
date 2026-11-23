namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        internal bool QueuesRecordings => Get("source") == "Library" && !Flag("repeatOne");

        internal void AdvanceSession()
        {
            if (QueuesRecordings && Flag("playing") && !Flag("callActive"))
                ApplySignal("media", "Next");
        }

        // Keep playing the selected source while the passenger browses alternatives.
        bool TryBrowseAudio(string action)
        {
            if (Flag("callActive"))
            {
                switch (action)
                {
                    case "Media": case "Phone": case "Home phone": case "Call circuit desk":
                    case "Home music library": case "Home FM presets": case "Dock · Open media":
                    case "Dock · Play or pause": case "Play or pause":
                    case "APEX Sessions": case "FM radio": case "Bluetooth audio": case "Use for audio":
                        Scene = "call";
                        return true;
                    case "Previous": case "Next": case "Dock · ›":
                    case "Repeat recording": case "Play next recording":
                        return true;
                }
            }
            if (Scene != "media") return false;
            if (action == "APEX Sessions") Scene = "collection";
            else if (action == "FM radio") Scene = "radio";
            else if (action == "Audio sound settings")
                Scene = Flag("park") && Flag("core") ? "audio" : "parkOnly";
            else if (action == "Repeat recording" && Get("source") == "Library")
                Flag("repeatOne", !Flag("repeatOne"));
            else if (action == "Play next recording" && Get("source") == "Library")
            {
                ApplySignal("media", "Next");
                if (!Flag("playing")) ApplySignal("media", "Play or pause");
            }
            else if (action != "Bluetooth audio" || Get("source") != "Bluetooth" || !Flag("phone") || Flag("valet"))
                return false;
            return true;
        }
    }
}
