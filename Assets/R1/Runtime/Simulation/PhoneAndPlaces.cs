using System;
using System.Collections.Generic;
using System.Linq;

namespace Apex.R1
{
    internal sealed class CabinContact
    {
        internal readonly string Key, Name, Area, Initials;
        CabinContact(string key,string name,string area,string initials)
        { Key=key;Name=name;Area=area;Initials=initials; }
        internal static readonly CabinContact[] Book = {
            new("desk","Circuit desk","APEX Test Grounds","CD"),
            new("paddock","Paddock office","North paddock","PO"),
            new("ridge","Ridge operations","Ridge Overlook","RO")
        };
        internal static CabinContact Find(string key)=>Array.Find(Book,item=>item.Key==key);
        internal string CallAction=>Key=="desk"?"Call circuit desk":"Call contact "+Key;
    }

    internal enum CabinCallPhase { Idle, Dialling, Ringing, Connected }

    internal readonly struct CabinCallRecord
    {
        internal readonly CabinContact Contact;
        internal readonly string Outcome;
        internal readonly int Seconds;
        internal readonly long Utc;
        internal CabinCallRecord(CabinContact contact,string outcome,int seconds,long utc)
        {Contact=contact;Outcome=outcome;Seconds=seconds;Utc=utc;}
        internal static string DurationText(TimeSpan elapsed)=>elapsed.ToString(elapsed.TotalHours>=1?@"h\:mm\:ss":@"mm\:ss");
        internal string Summary => Outcome+(Seconds>0?"   ·   "+DurationText(TimeSpan.FromSeconds(Seconds)):"");
        internal string When(bool twelve)
        {
            var time=DateTimeOffset.FromUnixTimeSeconds(Utc).LocalDateTime;
            return (time.Date==DateTime.Today?"Today":time.ToString("MMM d"))+"  "+time.ToString(twelve?"h:mm tt":"HH:mm");
        }
    }

    public sealed partial class CockpitState
    {
        internal static readonly string[] DirectoryFields={"roadSaved","roadRecents","phoneStars","phoneRecents"};
        internal Action DirectoryChanged;
        internal int DirectoryRevision {get;private set;}
        internal CabinCallPhase CallPhase {get;private set;}
        internal bool CallMicMuted {get;private set;}
        bool inbound;
        string interruptedTask;
        double callElapsed;
        internal CabinContact CurrentContact {get;private set;}
        internal string PhoneSection {get;private set;}="Favourites";
        internal TimeSpan CallDuration=>TimeSpan.FromSeconds(CallPhase==CabinCallPhase.Connected?callElapsed:0);
        internal string CallStatusText=>CallPhase switch {
            CabinCallPhase.Dialling=>"Dialling…", CabinCallPhase.Ringing=>"Incoming call",
            CabinCallPhase.Connected=>CabinCallRecord.DurationText(CallDuration), _=>"Call ended"
        };
        public bool CanSimulateIncomingCall=>Flag("phone") && !Flag("valet") && !Flag("callActive") &&
            Scene is not ("startup" or "startupFailed") && !ParkingActive;
        internal bool CanUseDirectory=>Flag("phone") && !Flag("valet");

        void ResetDirectory()
        {
            Set("roadSaved",GroundsStop.Places[0].Name);Set("roadRecents","");
            Set("phoneStars","desk|paddock");Set("phoneRecents","");ResetPhoneSession();
        }
        void ResetPhoneSession()
        {CallPhase=CabinCallPhase.Idle;CurrentContact=null;callElapsed=0;CallMicMuted=false;inbound=false;interruptedTask=null;PhoneSection="Favourites";}
        void SaveDirectory()
        {
            DirectoryRevision++;
            if(!Flag("guest") && !Flag("valet"))DirectoryChanged?.Invoke();
        }
        List<string> DirectoryItems(string key)=>Get(key).Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries).ToList();
        void ToggleDirectoryItem(string field,string entry)
        {
            var items=DirectoryItems(field);
            if(!items.Remove(entry))items.Add(entry);
            Set(field,string.Join("|",items));SaveDirectory();
        }
        internal bool SavedDestination(GroundsStop stop)=>!Flag("valet") && DirectoryItems("roadSaved").Contains(stop.Name);
        internal bool CanSaveDestination=>VerifiedPark && !Flag("valet") && !Flag("guide");
        int RoadStep(double at)=>Math.Min(Destination.Legs-1,at<GroundsStop.Places[1].Metres?0:at<GroundsStop.Places[2].Metres?1:2);
        double RoadStepMetres(int index)=>index==0?GroundsStop.Places[1].Metres:index==1?GroundsStop.Places[2].Metres:GroundsStop.Places[0].Metres;
        internal string RoadStepName(int index)=>index==Destination.Legs-1?"Arrive at "+Destination.Name:
            index==0?"Right onto Ridge Road":"Left onto Circuit Approach";
        internal string PreviewFirstStep
        {
            get {int step=RoadStep(RouteOrigin);return RoadStepName(step)+"  ·  "+NavigationDistance(RoadStepMetres(step)-RouteOrigin);}
        }
        internal string NextRoadCue=>RoadStep(RouteMetres)==Destination.Legs-1?Destination.Area:
            RoadStep(RouteMetres)==0?"Onto Ridge Road":"Onto Circuit Approach";
        internal string RouteStepCaption=>"Step "+(1+RoadStep(RouteMetres)-RoadStep(RouteOrigin))+" of "+(Destination.Legs-RoadStep(RouteOrigin));
        internal IEnumerable<GroundsStop> RoadPlaces(string scope)
        {
            if(scope=="All places")return GroundsStop.Places;
            if(Flag("valet"))return Array.Empty<GroundsStop>();
            return DirectoryItems(scope=="Recents"?"roadRecents":"roadSaved")
                .Select(name=>Array.Find(GroundsStop.Places,p=>p.Name==name)).Where(p=>p!=null);
        }
        void RememberRoadDestination()
        {
            if(Flag("valet"))return;
            var list=DirectoryItems("roadRecents");list.Remove(Destination.Name);list.Insert(0,Destination.Name);
            Set("roadRecents",string.Join("|",list.Take(GroundsStop.Places.Length)));SaveDirectory();
        }

        internal bool FavouriteContact(CabinContact contact)=>CanUseDirectory && DirectoryItems("phoneStars").Contains(contact.Key);
        internal List<CabinCallRecord> RecentCalls()
        {
            var calls=new List<CabinCallRecord>();
            if(!CanUseDirectory)return calls;
            foreach(string row in DirectoryItems("phoneRecents"))
            {
                string[] parts=row.Split(',');
                if(parts.Length!=4 || CabinContact.Find(parts[0]) is not CabinContact contact ||
                   !(parts[1] is "Outgoing" or "Incoming" or "Declined" or "Missed" or "Cancelled" or "Disconnected") ||
                   !int.TryParse(parts[2],out int length) || length<0 || !long.TryParse(parts[3],out long utc) ||
                   utc<0 || utc>253402300799L)continue;
                calls.Add(new CabinCallRecord(contact,parts[1],length,utc));
                if(calls.Count==3)break;
            }
            return calls;
        }
        void StartPhoneSession(CabinContact contact,bool incoming)
        {
            CurrentContact=contact;inbound=incoming;interruptedTask=incoming?Scene:null;callElapsed=0;CallMicMuted=false;
            CallPhase=incoming?CabinCallPhase.Ringing:CabinCallPhase.Dialling;
            Flag("wasPlaying",Flag("playing"));Flag("playing",false);Set("mediaStatus","Call audio");Set("playText","Play");
            Set("call",contact.Name);Flag("callActive",true);
        }
        public bool SimulateIncomingCall()
        {
            if(!CanSimulateIncomingCall)return false;
            StartPhoneSession(CabinContact.Book[1],true);Refresh();return true;
        }
        void EndPhoneSession(string outcome,bool resumeMedia)
        {
            if(CurrentContact!=null && !Flag("valet"))
            {
                var history=DirectoryItems("phoneRecents");
                history.Insert(0,CurrentContact.Key+","+outcome+","+(int)CallDuration.TotalSeconds+","+DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                Set("phoneRecents",string.Join("|",history.Take(3)));SaveDirectory();
            }
            bool resume=resumeMedia && Flag("wasPlaying");
            string previousTask=interruptedTask;
            bool restore=Scene=="call" || Scene=="media" && IsMusicPage(previousTask);
            ResetPhoneSession();PhoneSection=VerifiedPark?"Recents":"Favourites";
            Flag("callActive",false);Set("call","Idle");Flag("wasPlaying",false);Flag("playing",resume);
            Set("playText",resume?"Pause":"Play");Set("mediaStatus",resume?"Playing":"Paused");
            if(restore)Scene=resumeMedia?TaskAfterCall(previousTask):"phone";
        }
        string TaskAfterCall(string previous)
        {
            if(previous is "nav" or "navActive" or "follow" or "gps" or "arrived")
                return !PositionAvailable?"gps":Flag("arrived")?"arrived":Flag("guide")?Flag("mapFollow")?"follow":"navActive":"nav";
            if(IsMusicPage(previous) || previous is "home" or "apps" or "settings" or "climate" or "cabinLighting" or "weather" or
                "vehicle" or "alerts" or "lamps" or "view" or "track" or "trackArmed" or "trackLive" or "results" or "tripReport")
                return CurrentVersionOf(previous);
            return "phone";
        }
        void AdvancePhoneSession(double seconds)
        {
            if(CallPhase==CabinCallPhase.Idle)return;
            callElapsed+=seconds;
            if(CallPhase==CabinCallPhase.Dialling && callElapsed>=2.2)
            {callElapsed-=2.2;CallPhase=CabinCallPhase.Connected;}
            else if(CallPhase==CabinCallPhase.Ringing && callElapsed>=24)EndPhoneSession("Missed",true);
        }
        bool DirectoryAction(string action)
        {
            if(action=="Open phone"){
                if(!ParkingActive && Scene is not ("startup" or "startupFailed"))Scene=Flag("valet")?"valetBlock":Flag("callActive")?"call":"phone";
                return true;
            }
            if(action=="Save road destination")
            {
                if(Scene=="nav" && CanSaveDestination)ToggleDirectoryItem("roadSaved",Destination.Name);
                return true;
            }
            if(action is "Answer incoming call" or "Dock · Answer call")
            {
                if(CallPhase==CabinCallPhase.Ringing && CanUseDirectory && !ParkingActive)
                {CallPhase=CabinCallPhase.Connected;callElapsed=0;}
                return true;
            }
            if(action=="Decline incoming call" || action=="End call" && Flag("callActive"))
            {
                if(CallPhase==CabinCallPhase.Idle || (action=="Decline incoming call" && CallPhase!=CabinCallPhase.Ringing))return true;
                EndPhoneSession(CallPhase==CabinCallPhase.Ringing?"Declined":CallPhase==CabinCallPhase.Dialling?"Cancelled":inbound?"Incoming":"Outgoing",true);
                return true;
            }
            if(action=="Mute call microphone")
            {
                if(CallPhase==CabinCallPhase.Connected)CallMicMuted=!CallMicMuted;
                return true;
            }
            if(Scene!="phone")return false;
            if(action is "Phone favourites" or "Phone contacts" or "Phone recents")
            {
                if(CanUseDirectory && (VerifiedPark || action=="Phone favourites"))
                    PhoneSection=action=="Phone contacts"?"Contacts":action=="Phone recents"?"Recents":"Favourites";
                return true;
            }
            if(action.StartsWith("Favourite contact ",StringComparison.Ordinal))
            {
                var contact=CabinContact.Find(action.Substring(18));
                if(contact!=null && CanUseDirectory && VerifiedPark)ToggleDirectoryItem("phoneStars",contact.Key);
                return true;
            }
            string key=action=="Call circuit desk"?"desk":action.StartsWith("Call contact ",StringComparison.Ordinal)?action.Substring(13):null;
            if(action.StartsWith("Call history ",StringComparison.Ordinal))
            {
                var rows=RecentCalls();
                if(!VerifiedPark || !int.TryParse(action.Substring(13),out var index) || index<0 || index>=rows.Count)return true;
                key=rows[index].Contact.Key;
            }
            if(key==null)return false;
            if(Flag("callActive")){Scene="call";return true;}
            var person=CabinContact.Find(key);
            if(person==null || Flag("valet"))return true;
            if(!CanUseDirectory)
            {if(VerifiedPark){pairingOrigin="phone";Scene="devices";}else Scene="parkOnly";return true;}
            if(!VerifiedPark && !FavouriteContact(person))return true;
            StartPhoneSession(person,false);Scene="call";return true;
        }
    }
}
