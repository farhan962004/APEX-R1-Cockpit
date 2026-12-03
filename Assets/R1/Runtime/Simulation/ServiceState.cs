using System;
using System.Diagnostics;

namespace Apex.R1
{
    public sealed partial class CockpitState
    {
        string pairingOrigin;
        readonly Stopwatch callClock = new Stopwatch();

        internal TimeSpan CallDuration => callClock.Elapsed;
        internal GroundsStop LastFinishedStop => lastCompletedStop;
        public string HomeStartupPage
        {
            get
            {
                if(Flag("guest") || Flag("valet"))return "Overview";
                string saved=Get("homeStartup");
                return saved=="Journey" || saved=="Cabin" ? saved : "Overview";
            }
        }

        public void SelectHomeStartupPage(string page)
        {
            if(Scene!="profile" || !Flag("park") || !Flag("core") || Flag("guest") || Flag("valet"))return;
            if(page=="Overview" || page=="Journey" || page=="Cabin")Set("homeStartup",page);
        }

        internal void ResetServiceIntent()
        {
            pairingOrigin=null;
            callClock.Reset();
            ownerDisplayAndSound=null;
        }

        // HVAC and motion already have a guest handoff; lighting has separate profiles.
        static readonly string[] GuestDisplayAndSound = { "distanceUnit","clockMode","bright","volume","balance","stereoPan","bass","lowMid","mid","highMid","treble","homeStartup","paired","phone","phoneState","wifi" };
        string[] ownerDisplayAndSound, guestDisplayDefaults;
        string[] CurrentDisplayAndSound() => System.Array.ConvertAll(GuestDisplayAndSound,Get);
        void SaveOwnerDisplayAndSound() => ownerDisplayAndSound=CurrentDisplayAndSound();
        void FinishProfileSwitch(bool wasGuest)
        {
            if(wasGuest==Flag("guest") || ownerDisplayAndSound==null) return;
            var values=wasGuest?ownerDisplayAndSound:guestDisplayDefaults;
            for(int i=0;i<GuestDisplayAndSound.Length;i++)Set(GuestDisplayAndSound[i],values[i]);
            if(Flag("callActive")) { Flag("callActive",false); Flag("wasPlaying",false); Set("call","Idle"); callClock.Reset(); }
            if(Get("source")=="Bluetooth") { Flag("playing",false); Set("source","Library"); Set("song","Night Vector"); Set("artist","Astra  /  Vol. 01"); Set("mediaStatus","Paused"); Set("playText","Play"); }
            if(wasGuest) ownerDisplayAndSound=null;
            Refresh();
        }

        // Pairing initiated in Phone or Audio returns to the original task once the device connects.
        internal void CompleteServiceAction(string previousScene,string name)
        {
            if(Scene=="devices" && !Flag("phone"))
            {
                if(previousScene=="media" && name=="Bluetooth audio")pairingOrigin="media";
                else if(previousScene=="phone" && (name=="Manage devices" || name=="Call circuit desk"))pairingOrigin="phone";
                else if(previousScene=="settings")pairingOrigin=null;
            }
            if(pairingOrigin!=null && Scene=="devices" && Flag("phone") &&
                (name=="Codes match" || name=="Connect / disconnect"))
            {
                Scene=pairingOrigin;
                if(pairingOrigin=="media")UseConnectedPhone();
                pairingOrigin=null;
            }
            if(pairingOrigin!=null && Scene!="devices" && Scene!="discover" && Scene!="pairCode" &&
                Scene!="managePhone" && Scene!="forget" && Scene!="pairFail" && Scene!="noDevices")pairingOrigin=null;

            if(name=="Call circuit desk" && Scene=="call")callClock.Restart();
            if(name=="End call")callClock.Reset();
            bool disconnectedCall=Flag("callActive") && !Flag("phone");
            if(disconnectedCall || (name=="Enable valet" && Flag("valet")))
            {
                if(Flag("callActive") || Get("source")=="Bluetooth")
                {
                    Flag("playing",false);Set("mediaStatus","Paused");Set("playText","Play");
                }
                Flag("callActive",false);Set("call","Idle");Flag("wasPlaying",false);callClock.Reset();
                if(Get("source")=="Bluetooth")
                {
                    Set("source","Library");Set("song","Night Vector");Set("artist","Astra  /  Vol. 01");
                }
            }
        }

        void UseConnectedPhone()
        {
            if(!Flag("phone") || Flag("valet"))return;
            Set("source","Bluetooth");Set("song","Night Vector");Set("artist","R1 demo phone");
        }

        internal string PinnedReading => !Flag("core") ? "—" : Get("pinMetric") switch
        {
            "Fuel level" => Get("fuel"),
            "Coolant temperature" => Get("coolant"),
            _ => Get("oilTemp")
        };
    }
}
