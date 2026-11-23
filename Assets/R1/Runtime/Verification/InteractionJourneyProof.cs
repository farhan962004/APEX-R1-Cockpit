using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        IEnumerator InteractionJourney()
        {
            PathThrough("Settings","System information","Demo controls","Reset simulation","Reset");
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
        }
    }
}
