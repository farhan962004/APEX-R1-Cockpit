using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class StudioPlaybackProof
    {
        static void CheckReferenceRect(VisualElement root, string name, Rect expected, bool rendered = true)
        {
            var mark = root.Q<VisualElement>(name);
            Check(mark != null, name + " is present");
            Rect actual = rendered ? root.WorldToLocal(mark.worldBound) :
                new Rect(mark.style.left.value.value, mark.style.top.value.value, mark.style.width.value.value, mark.style.height.value.value);
            Check(Vector2.Distance(actual.position, expected.position) <= 1.5f &&
                Vector2.Distance(actual.size, expected.size) <= 1.5f, name + " bounds " + actual + " expected " + expected);
        }

        void CheckFixedInstruments()
        {
            var root = player.Instruments.Root;
            CheckReferenceRect(root, "Driver classic speed dial", new Rect(676, 272, 320, 320));
            CheckReferenceRect(root, "Cluster road speed", new Rect(648, 322, 376, 174));
            CheckReferenceRect(root, "Cluster selected gear", new Rect(1095, 328, 163, 146));
            CheckReferenceRect(root, "Cluster telltale left", new Rect(581, 32, 52, 52), false);
            CheckReferenceRect(root, "Cluster telltale right", new Rect(1291, 32, 52, 52), false);
            CheckReferenceRect(root, "Cluster telltale high", new Rect(1217, 33, 48, 48), false);
            CheckReferenceRect(root, "Cluster telltale oil", new Rect(1445, 541, 42, 42), false);
        }

        IEnumerator DisplayFitJourney()
        {
            var model = player.State;
            void Menu() => PathThrough("Settings", "System information", "Demo controls");
            void RefreshDisplays() { model.Refresh(); player.Instruments.Refresh(); player.Cabin.Refresh(); }
            bool Showing() => player.Instruments.Root.Q("Display fit native frame") != null ||
                player.Cabin.Root.Q("Display fit native frame") != null;

            Menu(); PathThrough("Reset simulation", "Reset", "Engine control");
            while (model.Starting) yield return null;
            yield return new WaitForEndOfFrame(); CheckFixedInstruments();
            PathThrough("Drive modes", "Apply Track");
            yield return new WaitForEndOfFrame(); CheckFixedInstruments();
            Menu(); Tap("Display fit");
            yield return null; yield return new WaitForEndOfFrame();
            foreach (var root in new[] { player.Instruments.Root, player.Cabin.Root })
            {
                CheckReferenceRect(root, "Display fit native frame", new Rect(0, 0, 1920, 720));
                CheckReferenceRect(root, "Display fit center", new Rect(960, 360, 1, 1));
                CheckReferenceRect(root, "Display fit ruler", new Rect(720, 490, 480, 2));
            }
            var close = Find("Close display fit");
            Check(close.focusable && close.enabledInHierarchy, "The companion supports focus and touch to dismiss the fit pattern");
            Shot(0, "Display fit driver"); Shot(1, "Display fit companion");
            var point = close.worldBound.center; var hit = close.panel.Pick(point);
            Check(hit == close || hit != null && close.Contains(hit), "The physical touch target covers the companion center");
            Pointer(hit, EventType.MouseDown, point); yield return null; Pointer(close, EventType.MouseUp, point);
            yield return null;
            Check(!model.DisplayFitOpen && !Showing() && model.Scene == "demo", "A finger tap restores both cockpit displays");
            Tap("Display fit");
            model.Operate("Oil pressure low"); RefreshDisplays();
            Check(!Showing() && !model.DisplayFitOpen && model.IsTelltaleLit("oil") &&
                player.Instruments.Root.Q<VisualElement>("Driver warning").style.display.value == DisplayStyle.Flex,
                "A critical warning cancels both patterns and returns the cluster warning immediately");
            yield return new WaitForEndOfFrame();
            CheckReferenceRect(player.Instruments.Root, "Cluster telltale oil", new Rect(1445, 541, 42, 42));
            model.Operate("Restore oil signals"); RefreshDisplays();
            Check(!Showing(), "Recovery cannot reopen a cancelled fit test");
            Tap("Display fit");
            model.Set("core", "false"); RefreshDisplays();
            Check(!Showing() && !model.DisplayFitOpen, "Loss of verified vehicle data cancels both patterns");
            model.Set("core", "true"); RefreshDisplays();
            Tap("Display fit");
            model.Operate("Drive"); RefreshDisplays();
            Check(!Showing() && !model.VerifiedPark && !model.DisplayFitOpen, "Leaving Park cancels both patterns at zero speed");
            model.SetDisplayFit(true); RefreshDisplays();
            Check(!Showing(), "The operator cannot force a pattern in Drive");
            yield return new WaitForEndOfFrame(); CheckFixedInstruments();
        }
    }
}
