namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        // Keep playing the selected source while the passenger browses alternatives.
        bool TryBrowseAudio(string action)
        {
            if (Scene != "media") return false;
            if (action == "APEX Sessions") Scene = "collection";
            else if (action == "FM radio") Scene = "radio";
            else return false;
            return true;
        }
    }
}
