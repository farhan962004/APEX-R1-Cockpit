using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // Opt-in native desktop test. It picks the scaled UI on the photographed glass just like a finger.
    public sealed partial class CockpitPlayProof : MonoBehaviour
    {
        string output;
        CockpitPlayer player;
        UIDocument document;
        RenderTexture capture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-r1-verify-output");
            if (i < 0 || i + 1 >= args.Length) return;
            Application.runInBackground = true;
            new GameObject("APEX desktop verification").AddComponent<CockpitPlayProof>().output = args[i + 1];
        }

        IEnumerator Start()
        {
            var run = Walk();
            while (true)
            {
                object next = null;
                bool more;
                try { more = run.MoveNext(); if (more) next = run.Current; }
                catch (Exception error)
                {
                    Debug.LogError("APEX DESKTOP PLAYBACK FAILED " + error);
                    Application.Quit(5);
                    yield break;
                }
                if (!more) break;
                yield return next;
            }
            Debug.Log("APEX DESKTOP PLAYBACK VERIFIED");
            Application.Quit();
        }

        static void Require(bool pass, string reason)
        {
            if (!pass) throw new InvalidOperationException(reason);
        }

        static bool DefaultPreviewRequested() => !Array.Exists(Environment.GetCommandLineArgs(),
            arg => arg is "-r1-interior" or "-r1-stacked" or "-r1-instruments" or "-r1-companion");

        static bool Shown(VisualElement control)
        {
            if (control?.panel == null || control.worldBound.width <= 0 || control.worldBound.height <= 0) return false;
            for (var item = control; item != null; item = item.parent)
                if (item.resolvedStyle.display == DisplayStyle.None || item.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }

        static void ClickMonitor(Button button, string action)
        {
            Require(Shown(button) && button.enabledInHierarchy, "A visible, enabled button is available for " + action);
            var point = button.worldBound.center;
            var hit = button.panel.Pick(point);
            Require(hit == button || (hit != null && button.Contains(hit)), "The mouse reaches " + action + " at " + point);
            Pointer(hit, point, true);
            Pointer(hit, point, false);
        }

        IEnumerable SetMonitorOptions(bool open, string category = "Display")
        {
            var root = document.rootVisualElement;
            if (Shown(root.Q("Monitor options")) != open)
            {
                ClickMonitor(root.Q<Button>("Monitor more"), open ? "open More" : "close More");
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            if (open && !Shown(root.Q("Simulator page "+category)))
            {
                ClickMonitor(root.Q<Button>("Simulator tab "+category), "show "+category+" simulator inputs");
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            Require(Shown(root.Q("Monitor options")) == open, "The monitor options are " + (open ? "visible" : "closed"));
        }

        void CheckHorizontalPair(string reason)
        {
            var root = document.rootVisualElement;
            var left = player.Instruments.Root;
            var right = player.Cabin.Root;
            Rect a = left.worldBound, b = right.worldBound, viewport = root.worldBound;
            Rect bar = root.Q("Desktop preview controls").worldBound;
            Require(Shown(left) && Shown(right) && a.xMax <= b.xMin + .5f &&
                Mathf.Abs(a.yMin - b.yMin) <= 1.5f && Mathf.Abs(a.height - b.height) <= 1.5f &&
                Mathf.Abs(a.width / a.height - 8f / 3) < .01f && Mathf.Abs(b.width / b.height - 8f / 3) < .01f &&
                b.xMax - a.xMin >= viewport.width * .965f && a.xMin >= viewport.xMin - 1 && b.xMax <= viewport.xMax + 1 &&
                a.yMin >= viewport.yMin - 1 && b.yMax <= bar.yMin + 1,
                reason + ": " + a + ", " + b + " in " + viewport);
        }

        IEnumerable SelectPreview(int mode)
        {
            var root = document.rootVisualElement;
            foreach (var frame in SetMonitorOptions(mode == 3 || mode == 4)) yield return frame;
            var control = root.Q<Button>("Preview " + mode);
            ClickMonitor(control, "select monitor view " + mode);
            yield return new WaitForEndOfFrame();
            yield return null;
            Require(!Shown(root.Q("Monitor options")), "Selecting a view closes More");
            Require((player.Instruments.Root.resolvedStyle.display != DisplayStyle.None) == (mode != 2) &&
                (player.Cabin.Root.resolvedStyle.display != DisplayStyle.None) == (mode != 1), "Visible native surfaces match mode " + mode);
            var backdrop = document.rootVisualElement.Q("R1 photographed cockpit");
            Require((backdrop.resolvedStyle.display != DisplayStyle.None) == (mode == 3), "Cockpit photograph belongs to the In car view");
            if (mode == 0) CheckHorizontalPair("Both displays fill the monitor width at the native OI proportions");
            if (mode == 4)
            {
                Rect driver = player.Instruments.Root.worldBound;
                Rect companion = player.Cabin.Root.worldBound;
                Rect toolbar = document.rootVisualElement.Q("Desktop preview controls").worldBound;
                Require(driver.yMax < companion.yMin && companion.yMax <= toolbar.yMin + 1 &&
                    Mathf.Abs(driver.xMin - companion.xMin) < 1 && Mathf.Abs(driver.width - companion.width) < 1 &&
                    Mathf.Abs(driver.width / driver.height - 8f / 3) < .01f &&
                    Mathf.Abs(companion.width / companion.height - 8f / 3) < .01f,
                    "The laptop layout fits two aligned 8:3 displays above the controls");
            }
        }

        static void Submit(Button button)
        {
            using var input = NavigationSubmitEvent.GetPooled();
            input.target = button;
            button.SendEvent(input);
        }

        Button Find(string name)
        {
            var button = player.Cabin.Root.Q<Button>(name);
            Require(button != null && button.enabledInHierarchy, "Available button in " + player.State.Scene + ": " + name);
            return button;
        }

        IEnumerable Use(string name)
        {
            Submit(Find(name));
            yield return new WaitForSecondsRealtime(.27f);
            yield return new WaitForEndOfFrame();
        }

        static void Pointer(VisualElement target, Vector2 point, bool down)
        {
            var input = new Event { type = down ? EventType.MouseDown : EventType.MouseUp, button = 0, mousePosition = point };
            if (down)
            {
                using var press = PointerDownEvent.GetPooled(input);
                press.target = target;
                target.SendEvent(press);
            }
            else
            {
                using var release = PointerUpEvent.GetPooled(input);
                release.target = target;
                target.SendEvent(release);
            }
        }

        IEnumerable HoldOnGlass(string name, float seconds)
        {
            foreach (var frame in HoldButton(Find(name),seconds)) yield return frame;
        }

        IEnumerable HoldButton(Button button, float seconds)
        {
            var point = button.worldBound.center;
            var hit = button.panel.Pick(point);
            Require(hit == button || (hit != null && button.Contains(hit)), "Actual contact picks " + button.name);
            Pointer(hit, point, true);
            yield return new WaitForSecondsRealtime(seconds);
            // The starter may already have replaced its pressed button when it catches.
            var released = document.rootVisualElement.panel.Pick(point);
            Pointer(released ?? document.rootVisualElement, point, false);
            yield return new WaitForEndOfFrame();
        }

        void CheckGlass(StudioSurface surface, string name)
        {
            Rect aperture = document.rootVisualElement.Q(name).worldBound;
            Rect actual = surface.Root.worldBound;
            float scale = Mathf.Min(aperture.width / 1920, aperture.height / 720);
            Require(aperture.width > 100 && Mathf.Abs(actual.width - 1920 * scale) < 1.5f &&
                Mathf.Abs(actual.height - 720 * scale) < 1.5f && Vector2.Distance(actual.center, aperture.center) < 1.5f,
                name + " contains a centered 8:3 native HMI: " + actual + " in " + aperture);
        }

        IEnumerator Walk()
        {
            player = FindAnyObjectByType<CockpitPlayer>();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-r1-monitor-proof") >= 0)
            {
                foreach (var frame in VerifyWelcomeTransport()) yield return frame;
            }
            float deadline = Time.realtimeSinceStartup + 15;
            while (player && player.State?.Scene != "home" && Time.realtimeSinceStartup < deadline) yield return null;
            Require(player && player.State?.VerifiedPark == true, "Desktop starts in verified Park");
            document = player.GetComponentInChildren<UIDocument>();
            Require(document && document.rootVisualElement.Q("Desktop preview controls") != null, "Desktop preview exists");
            capture = new RenderTexture(InteriorPreview.Width, InteriorPreview.Height + 54, 24, RenderTextureFormat.ARGB32);
            capture.Create();
            document.panelSettings.targetTexture = capture;
            yield return new WaitForSecondsRealtime(.45f);
            foreach(var frame in ExerciseDriveDesk())yield return frame;
            foreach(var frame in ExerciseSeparatedInputs())yield return frame;
            foreach (int mode in new[] { 1, 2, 0, 4 })
                foreach (var frame in SelectPreview(mode)) yield return frame;
            foreach (var frame in HoldOnGlass("Engine control", .12f)) yield return frame;
            Require(!player.State.Starting && !player.State.Flag("engine"), "The starter receives touch on the stacked companion");
            bool startedInCar = Array.IndexOf(Environment.GetCommandLineArgs(), "-r1-interior") >= 0;
            Require(startedInCar || document.rootVisualElement.Q("R1 interior lighting") == null, "F1–F3 have no cabin emission artwork to load");
            foreach (var frame in SelectPreview(3)) yield return frame;
            var photo = document.rootVisualElement.Q<Image>("R1 interior photograph");
            Require(photo?.image && photo.worldBound.width > 500, "In car has its full cockpit photograph");
            CheckGlass(player.Instruments, "Driver glass");
            CheckGlass(player.Cabin, "Companion glass");
            Require(player.Instruments.Root.worldBound.xMax < player.Cabin.Root.worldBound.xMin, "Separate driver and companion on the same housing");
            foreach(var frame in ExerciseDashFraming(photo)) yield return frame;
            var state = player.State;
            foreach (var frame in CheckInteriorLighting(photo)) yield return frame;
            foreach (var frame in HoldOnGlass("Engine control", .12f)) yield return frame;
            Require(!state.Starting && !state.Flag("engine"), "A short touch on the dashboard preserves parked ignition");
            foreach (var frame in HoldOnGlass("Engine control", .72f)) yield return frame;
            yield return new WaitForSecondsRealtime(.85f);
            Require(state.Flag("engine") && state.Scene == "home", "A deliberate hold on the actual glass starts the V8");

            foreach (var frame in SelectPreview(2)) yield return frame;
            foreach (var frame in Use("Navigation")) yield return frame;
            foreach (var frame in Use("Start route")) yield return frame;
            string routeScene = state.Scene, turn = state.Get("nextTurn");
            Require(state.Flag("guide") && state.ShowRoadGuidance, "Companion hands the next turn to the cluster");
            foreach (var frame in SelectPreview(4)) yield return frame;
            Require(player.State == state && state.Scene == routeScene && state.Get("nextTurn") == turn, "Stacking preserves active guidance");
            foreach (var frame in SelectPreview(3)) yield return frame;
            Require(player.State == state && state.Scene == routeScene && state.Get("nextTurn") == turn, "F2 to F4 keeps the same route and vehicle");
            CheckGlass(player.Instruments, "Driver glass");
            CheckGlass(player.Cabin, "Companion glass");
            foreach (var frame in Use("End route")) yield return frame;
            foreach (var frame in Use("Keep route")) yield return frame;
            Require(state.Flag("guide"), "Return from route-end confirmation retains guidance");
            foreach (var frame in Use("Dock · Open climate")) yield return frame;
            foreach (var frame in Use("Warmer")) yield return frame;
            Require(state.Get("cabin") == "22", "Cabin temperature changes on the scaled display");
            foreach (var frame in Use("Home")) yield return frame;
            foreach (var frame in Use("Engine control")) yield return frame;
            Require(state.Scene == "stop" && state.Flag("engine"), "A running engine opens the shutdown confirmation");
            foreach (var frame in Use("Keep engine running")) yield return frame;
            ClickMonitor(DeskButton(DeskControl.Drive),"select Drive below the glass");
            yield return new WaitForEndOfFrame();
            foreach (var frame in HoldButton(DeskButton(DeskControl.Throttle),1.45f)) yield return frame;
            Require(state.LiveDrive && state.ExactSpeedKph > 15 && !state.ThrottleHeld, "The outside accelerator drives and releases while the cabin remains visible");
            foreach (var frame in Use("Home")) yield return frame;
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            CaptureFrame();

            foreach (var frame in SelectPreview(2)) yield return frame;
            foreach (var frame in Use("Dock · Open media")) yield return frame;
            foreach (var frame in Use("APEX Sessions")) yield return frame;
            Require(player.State.LiveDrive && player.Cabin.Root.Q<Button>("Recording options Coastline")==null,
                "The moving library uses the limited Quick play controls");
            foreach (var frame in Use("Coastline")) yield return frame;
            foreach (var frame in SelectPreview(0)) yield return frame;
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            var pairedShot=ReadFrame();
            string pairPath=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)),"Both displays.png");
            File.WriteAllBytes(pairPath, pairedShot.EncodeToPNG());
            Destroy(pairedShot);

            // Finish the journey with the same controls after the presentation photograph is saved.
            foreach (var frame in HoldButton(DeskButton(DeskControl.Brake),3f)) yield return frame;
            Require(state.CanPark, "The external brake brings the car to rest");
            ClickMonitor(DeskButton(DeskControl.Park),"select Park below the glass");
            yield return new WaitForEndOfFrame();
            foreach (var frame in Use("Home")) yield return frame;
            foreach (var frame in Use("Engine control")) yield return frame;
            foreach (var frame in Use("Stop engine")) yield return frame;
            Require(state.VerifiedPark && !state.Flag("engine") && Find("Engine control") != null, "Parked shutdown restores the native starter");
        }

        IEnumerable CheckInteriorLighting(Image photo)
        {
            foreach (var frame in Use("Open apps")) yield return frame;
            foreach (var frame in Use("Cabin lighting")) yield return frame;
            foreach (var frame in Use("Ambient preset Ember")) yield return frame;
            yield return new WaitForSecondsRealtime(.55f);
            yield return new WaitForEndOfFrame();
            var ember = ReadFrame();
            foreach (var frame in Use("Ambient preset Glacier")) yield return frame;
            yield return new WaitForSecondsRealtime(.55f);
            yield return new WaitForEndOfFrame();
            var glacier = ReadFrame();
            Color Sample(Texture2D image, float x, float y)
            {
                var point = photo.LocalToWorld(new Vector2(x,y));
                Rect panel = document.rootVisualElement.worldBound;
                int px = Mathf.RoundToInt((point.x - panel.xMin) * image.width / panel.width);
                int py = image.height - 1 - Mathf.RoundToInt((point.y - panel.yMin) * image.height / panel.height);
                Color sum = Color.clear;
                for (int row = -2; row <= 2; row++)
                    for (int col = -2; col <= 2; col++) sum += image.GetPixel(px+col,py+row);
                return sum / 25;
            }
            var warm = Sample(ember,1010,454);
            var cool = Sample(glacier,1010,454);
            Require(warm.r - cool.r > .045f && cool.b - warm.b > .045f,
                "Switching Ember to Glacier changes the photographed R1 dash strip");
            foreach (var clean in new[] { new Vector2(650,319), new Vector2(1090,238), new Vector2(1110,158) })
            {
                Color a = Sample(ember, clean.x, clean.y), b = Sample(glacier, clean.x, clean.y);
                Require(Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b)) < .018f,
                    "Ambient light stays off both display surfaces and the windshield at " + clean);
            }
            string directory = Path.GetDirectoryName(Path.GetFullPath(output));
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory,"In car - Ember.png"),ember.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(directory,"In car - Glacier.png"),glacier.EncodeToPNG());
            Destroy(ember); Destroy(glacier);
            foreach (var frame in Use("Ambient preset Apex")) yield return frame;
            foreach (var frame in Use("Home")) yield return frame;
        }

        Texture2D ReadFrame()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = capture;
            var image = new Texture2D(capture.width, capture.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, capture.width, capture.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            return image;
        }

        void CaptureFrame()
        {
            var image = ReadFrame();
            var colors = new HashSet<Color32>();
            var pixels = image.GetPixels32();
            for (int i = 0; i < pixels.Length; i += 97) colors.Add(pixels[i]);
            Require(colors.Count > 1500, "The native cockpit capture includes the lit cabin and both working HMIs");
            string path = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, image.EncodeToPNG());
            Destroy(image);
        }

        void OnDestroy()
        {
            if (document && document.panelSettings) document.panelSettings.targetTexture = null;
            if (capture) { capture.Release(); Destroy(capture); }
        }
    }
}
