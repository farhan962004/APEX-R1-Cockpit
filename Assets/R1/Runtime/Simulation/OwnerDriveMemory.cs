using System;
using UnityEngine;

namespace Apex.R1
{
    [Serializable]
    internal sealed class SavedDrive
    {
        public int version;
        public long stoppedUtc;
        public double distance, sampled, staged, odometer, moving, stopped, missing, peak;
        public string destination;
    }

    public sealed partial class CockpitState
    {
        internal Action OwnerDriveClosed;
        internal Action OwnerHistoryReset;
        internal string ExportOwnerDrive()
        {
            if(!previousTrip.HasValue || previousTrip.Value.Private)return null;
            var r=previousTrip.Value;
            return JsonUtility.ToJson(new SavedDrive {
                version=1, stoppedUtc=r.EndedUtc, distance=r.Distance, sampled=r.SampledDistance, staged=r.StagedDistance,
                odometer=r.OdometerKm,moving=r.MovingSeconds,stopped=r.StoppedSeconds,missing=r.UnknownSeconds,
                peak=r.PeakKph,destination=r.LastArrival?.Name
            });
        }

        internal bool ImportOwnerDrive(string json)
        {
            if(string.IsNullOrEmpty(json))return false;
            SavedDrive s;
            try{s=JsonUtility.FromJson<SavedDrive>(json);}catch(ArgumentException){return false;}
            bool Usable(double v)=>v>=0 && !double.IsInfinity(v);
            if(s==null || s.version!=1 || s.distance<=0 || !Usable(s.distance) || !Usable(s.sampled) ||
                !Usable(s.staged) || !Usable(s.moving) || !Usable(s.stopped) || !Usable(s.missing) || !Usable(s.peak) ||
                s.peak>V8Longitudinal.TopSpeedKph+1 || !Usable(s.odometer) || s.stoppedUtc<0 || s.stoppedUtc>253402300799L) return false;
            previousTrip=new DriveReadings {Distance=s.distance,SampledDistance=s.sampled,StagedDistance=s.staged,
                MovingSeconds=s.moving,StoppedSeconds=s.stopped,UnknownSeconds=s.missing,PeakKph=s.peak,
                OdometerKm=s.odometer,EndedUtc=s.stoppedUtc,LastArrival=Array.Find(GroundsStop.Places,p=>p.Name==s.destination)};
            odometer=Math.Max(odometer,s.odometer);
            return true;
        }
        internal string ParkedAt(long utc)
        {
            if(utc<=0)return "Saved at engine shutdown";
            var local=DateTimeOffset.FromUnixTimeSeconds(utc).LocalDateTime;
            string date=local.Date==DateTime.Today?"Today":local.ToString("MMM d",Invariant);
            return "Parked   ·   "+date+"   "+local.ToString(Get("clockMode")=="12 hour"?"h:mm tt":"HH:mm",Invariant);
        }
    }

    public sealed partial class CockpitPlayer
    {
        void InitializeOwnerMemory()
        {
            if(preferencePrefix==null)return;
            string driveKey=preferencePrefix+"lastDrive.v1";
            state.ImportOwnerDrive(PlayerPrefs.GetString(driveKey,""));
            foreach(var key in CockpitState.DirectoryFields)
                if(PlayerPrefs.HasKey(preferencePrefix+key))state.Set(key,PlayerPrefs.GetString(preferencePrefix+key));
            state.DirectoryChanged=()=>{
                if(preferencePrefix==null)return;
                foreach(var key in CockpitState.DirectoryFields)PlayerPrefs.SetString(preferencePrefix+key,state.Get(key));
                PlayerPrefs.Save();
            };
            if(PlayerPrefs.GetInt(preferencePrefix+"pairedPhone",0)==1){
                state.Set("paired","true");state.Set("phone","false");state.Set("phoneState","R1 demo phone · Saved");
            }
            state.OwnerDriveClosed=()=>{
                if(preferencePrefix==null)return;
                var json=state.ExportOwnerDrive();
                if(json!=null){PlayerPrefs.SetString(driveKey,json);PlayerPrefs.Save();}
            };
            state.OwnerHistoryReset=()=>{
                if(preferencePrefix==null)return;
                PlayerPrefs.DeleteKey(driveKey);PlayerPrefs.DeleteKey(preferencePrefix+"pairedPhone");
                foreach(var key in CockpitState.DirectoryFields)PlayerPrefs.DeleteKey(preferencePrefix+key);
                PlayerPrefs.Save();
            };
        }

        void RememberPairing(string action)
        {
            if(preferencePrefix==null || state.Flag("guest") || state.Flag("valet"))return;
            if(action is "Codes match" or "Forget")
            {
                PlayerPrefs.SetInt(preferencePrefix+"pairedPhone",state.Flag("paired")?1:0);PlayerPrefs.Save();
            }
        }
    }
}
