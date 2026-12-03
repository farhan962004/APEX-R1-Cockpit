using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        Color32[] CompanionBodySamples()
        {
            var image=Read(displayTargets[1]);
            var points=new[]{new Vector2Int(920,124),new Vector2Int(1280,178),new Vector2Int(1480,215),new Vector2Int(1020,306)};
            var colours=new Color32[points.Length];
            for(int i=0;i<points.Length;i++)colours[i]=image.GetPixel(points[i].x,image.height-1-points[i].y);
            Destroy(image);
            return colours;
        }
        static bool SameBodySamples(Color32[] before,Color32[] after)
        {
            for(int i=0;i<before.Length;i++)
                if(Mathf.Abs(before[i].r-after[i].r)>2 || Mathf.Abs(before[i].g-after[i].g)>2 ||
                    Mathf.Abs(before[i].b-after[i].b)>2)return false;
            return true;
        }
        IEnumerator InteractionJourney()
        {
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
            PathThrough("Settings","Display & units","Motion Standard","Replay startup");
            for(int i=0;i<32;i++)yield return null;
            yield return new WaitForEndOfFrame();
            Check(player.State.Scene=="startup" && player.Instruments.Root.Q<Label>("Cluster road speed")!=null,
                "The cluster remains readable during the companion welcome");
            Shot(1,"Welcome Robert");Shot(0,"Welcome live instruments");
            Check(player.Cabin.Root.Q<Button>("Skip")==null && player.HandleMonitorWelcomeKey(KeyCode.Return),
                "Enter leaves the opening from the presenter controls while its artwork stays unobstructed");
            Check(player.State.Scene=="screen","Parked replay returns to Display & units");
            Tap("Home");
            PathThrough("Simulation strip","Sim Signals","Sim Stage cold start","Sim Close");
            yield return new WaitForSecondsRealtime(.28f);
            var ignition=Find("Engine control");
            Vector2 centre=ignition.worldBound.center;
            Pointer(ignition,EventType.MouseDown,centre);
            yield return null;
            Pointer(ignition,EventType.MouseUp,centre);
            Check(!player.State.Starting && !player.State.Flag("engine"),"A short touch leaves the starter disengaged");
            Pointer(ignition,EventType.MouseDown,centre);
            Pointer(ignition,EventType.MouseDrag,centre+new Vector2(475,0));
            for(int i=0;i<18;i++)yield return null;
            Check(!player.State.Starting && !player.State.Flag("engine"),"Leaving the ignition cancels the hold");
            Pointer(ignition,EventType.MouseDown,centre);
            for(int i=0;i<24 && !player.State.Starting;i++)yield return null;
            Check(player.State.Starting || player.State.Flag("engine"),"Holding the physical switch engages the starter");
            while(player.State.Starting)yield return null;
            Check(player.State.Flag("engine"),"Starter settles to an idling V8");
            yield return new WaitForEndOfFrame();
            Check(player.State.OilWarming,"Starting from the cold fixture leaves the sampled oil in warm-up");
            Shot(0,"Cold engine warm-up");
            Tap("Dock · Open climate");
            yield return new WaitForSecondsRealtime(.3f);
            var rail=player.Cabin.Root.Q<VisualElement>("Cabin setpoint wheel");
            Check(rail!=null && player.Cabin.Root.Q<Button>("Warmer")!=null,"Comfort offers a dial and discrete increments");
            Vector2 a=rail.LocalToWorld(new Vector2(171,27)),b=rail.LocalToWorld(new Vector2(357,27));
            Pointer(rail,EventType.MouseDown,a); Pointer(rail,EventType.MouseDrag,b); Pointer(rail,EventType.MouseUp,b);
            player.Cabin.Refresh(); yield return new WaitForEndOfFrame();
            Check(player.State.Get("cabin")=="27","Sliding the temperature scale sets 27 Celsius without a page change");
            var pager=player.Cabin.Root.Q<VisualElement>("Climate pages");
            Vector2 left=pager.LocalToWorld(new Vector2(1250,106)),right=pager.LocalToWorld(new Vector2(922,112));
            Pointer(pager,EventType.MouseDown,left);Pointer(pager,EventType.MouseDrag,right);Pointer(pager,EventType.MouseUp,right);
            yield return new WaitForSecondsRealtime(.34f); yield return new WaitForEndOfFrame();
            Check(player.Cabin.Root.Q<Button>("Fan level 4")!=null,"A horizontal swipe opens Airflow");
            Tap("Fan level 4");
            Check(player.State.Get("fan")=="4","The reached page accepts normal taps");
            Tap("Climate overview");
            yield return new WaitForSecondsRealtime(.3f);
            Check(player.Cabin.Root.Q<Button>("Warmer")!=null,"Tabs and swipes share the same two pages");
            PathThrough("Settings","Display & units","Motion Reduced");
            Tap("Dock · Open climate");
            yield return new WaitForSecondsRealtime(.18f);
            Check(player.State.Get("motion")=="Reduced" && player.Cabin.Root.Q<Button>("Warmer")!=null,
                "Reduced motion opens Climate immediately with the same controls");
            yield return new WaitForEndOfFrame();
            var body=CompanionBodySamples();
            Tap("Simulation strip");yield return new WaitForEndOfFrame();
            Check(SameBodySamples(body,CompanionBodySamples()),"The compact simulator leaves the app body at its original brightness");
            Shot(1,"Touch strip closed tests");
            Tap("Sim Signals");yield return new WaitForEndOfFrame();
            Check(!SameBodySamples(body,CompanionBodySamples()),"The open simulator drawer is visible over the app");
            Shot(1,"Touch strip test drawer");
            Tap("Sim Signals");yield return new WaitForEndOfFrame();
            Check(SameBodySamples(body,CompanionBodySamples()),"Closing the tests removes both drawer shadows");
            Shot(1,"Touch strip restored app");
            Tap("Sim Close");
        }
    }
}
