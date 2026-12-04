using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    public sealed partial class CockpitPlayer
    {
        Vector2Int windowedSize;
        Vector2Int fittedSize;
        bool resumeWindowFit;

        bool HasFittedSize => fittedSize.x > 0 && Mathf.Abs(Screen.width - fittedSize.x) <= 3 &&
            Mathf.Abs(Screen.height - fittedSize.y) <= 3;

        static PreviewMode InitialPreview()
        {
            if (Argument("-r1-interior")) return PreviewMode.InCar;
            if (Argument("-r1-stacked")) return PreviewMode.Stacked;
            if (Argument("-r1-instruments")) return PreviewMode.Instruments;
            if (Argument("-r1-companion")) return PreviewMode.Companion;
            return PreviewMode.SideBySide;
        }

        void ConfigureDesktopPreview(VisualElement root, VisualElement wall, VisualElement instruments, VisualElement companion)
        {
            currentPreview = InitialPreview();
            bool inspectDash = false;
            root.style.backgroundColor = (Color)new Color32(8, 11, 12, 255);

            void Arrange(float width, float height)
            {
                if (!(width > 1 && height > 1)) return;
                float usable = Mathf.Max(1, height - driveDesk.Arrange(width, height));
                bool inCar = currentPreview == PreviewMode.InCar;
                bool side = currentPreview == PreviewMode.SideBySide;
                bool stacked = currentPreview == PreviewMode.Stacked;
                desktopInterior.Show(inCar);
                instruments.style.display = currentPreview == PreviewMode.Companion ? DisplayStyle.None : DisplayStyle.Flex;
                companion.style.display = currentPreview == PreviewMode.Instruments ? DisplayStyle.None : DisplayStyle.Flex;

                float designWidth = inCar ? InteriorPreview.Width : side ? 2 * ScreenWidth + PreviewGap : ScreenWidth;
                float designHeight = inCar ? InteriorPreview.Height : stacked ? 2 * ScreenHeight + PreviewGap : ScreenHeight;
                if (inCar)
                {
                    InteriorPreview.FitGlass(instruments, true);
                    InteriorPreview.FitGlass(companion, false);
                }
                else
                {
                    InteriorPreview.PlaceSurface(instruments, 0, 0);
                    InteriorPreview.PlaceSurface(companion, side ? ScreenWidth + PreviewGap : 0, stacked ? ScreenHeight + PreviewGap : 0);
                }

                // Each physical glass is 8:3. Use the entire available width and never stretch the dials or trim a control.
                Rect frame = inCar && inspectDash ? InteriorPreview.DashInspection : new Rect(0, 0, designWidth, designHeight);
                float scale = Mathf.Min(width / frame.width, usable / frame.height);
                wall.style.width = designWidth;
                wall.style.height = designHeight;
                wall.style.scale = new Scale(new Vector3(scale, scale, 1));
                wall.style.left = (width - frame.width * scale) / 2 - frame.x * scale;
                wall.style.top = (usable - frame.height * scale) / 2 - frame.y * scale;
                driveDesk.SetView(currentPreview, inspectDash);
            }

            previewLayout = mode =>
            {
                bool refit = mode != currentPreview && HasFittedSize && !Screen.fullScreen;
                if (mode != currentPreview)
                {
                    driveDesk.ReleasePedals();
                    if (mode == PreviewMode.Instruments && EditingMonitorText)
                        (root.panel?.focusController?.focusedElement as VisualElement)?.Blur();
                }
                currentPreview = mode;
                if (mode != PreviewMode.InCar) inspectDash = false;
                driveDesk.CloseOptions();
                Arrange(root.contentRect.width, root.contentRect.height);
                if (refit) FitMonitorWindow();
            };

            driveDesk = new DesktopDriveDesk(this, root, previewLayout, () =>
            {
                inspectDash = !inspectDash;
                driveDesk.CloseOptions();
                Arrange(root.contentRect.width, root.contentRect.height);
            }, ToggleMonitorFullscreen, () => { driveDesk.CloseOptions(); FitMonitorWindow(); }, () => {
                bool refit = HasFittedSize && !Screen.fullScreen;
                Arrange(root.contentRect.width,root.contentRect.height);
                if(refit)FitMonitorWindow();
            });
            root.RegisterCallback<GeometryChangedEvent>(e => Arrange(e.newRect.width, e.newRect.height));
            Arrange(root.contentRect.width, root.contentRect.height);
        }

        void ConfigureDedicatedCompanion(VisualElement root,VisualElement wall)
        {
            void Arrange()
            {
                float w=root.contentRect.width,h=root.contentRect.height;
                if(!(w>1 && h>1))return;
                float available=Mathf.Max(1,h-driveDesk.Arrange(w,h));
                float scale=Mathf.Min(w/ScreenWidth,available/ScreenHeight);
                wall.style.scale=new Scale(new Vector3(scale,scale,1));
                wall.style.left=(w-ScreenWidth*scale)*.5f; wall.style.top=(available-ScreenHeight*scale)*.5f;
                driveDesk.SetView(PreviewMode.Companion,false);
            }
            driveDesk=new DesktopDriveDesk(this,root,_=>{},()=>{},()=>{},()=>{},Arrange,true);
            root.RegisterCallback<GeometryChangedEvent>(_=>Arrange());
            Arrange();
        }

        // Use the work area of the monitor hosting this window, including space for the OS title bar.
        // A manual resize or maximize naturally breaks the fitted-size match until Fit window is chosen again.
        internal static Vector2Int FittedMonitorSize(PreviewMode view, int availableWidth, int availableHeight, bool expanded=false)
        {
            float aspect = view switch {
                PreviewMode.SideBySide => (2f * ScreenWidth + PreviewGap) / ScreenHeight,
                PreviewMode.Stacked => ScreenWidth / (2f * ScreenHeight + PreviewGap),
                PreviewMode.InCar => (float)InteriorPreview.Width / InteriorPreview.Height,
                _ => (float)ScreenWidth / ScreenHeight
            };
            int width = Mathf.Max(1, availableWidth);
            float HeightAt(int pixels) => pixels / aspect + DesktopDriveDesk.HeightForWidth(pixels,expanded);
            // Run both candidates around the one-row/two-row breakpoint when height constrains the fit.
            if (HeightAt(width) > availableHeight)
            {
                int low = 1, high = Mathf.Min(969, width);
                int FitRange(int first, int last)
                {
                    int fit = 0;
                    while (first <= last)
                    {
                        int middle = first + (last - first) / 2;
                        if (Mathf.CeilToInt(HeightAt(middle)) <= availableHeight) { fit = middle; first = middle + 1; }
                        else last = middle - 1;
                    }
                    return fit;
                }
                int wide = FitRange(970, width);
                width = Mathf.Max(1, wide > 0 ? wide : FitRange(low, high));
            }
            return new Vector2Int(width, Mathf.CeilToInt(HeightAt(width)));
        }

        void FitMonitorWindow()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer) return;
            var display = Screen.mainWindowDisplayInfo;
            int w = display.workArea.width > 0 ? display.workArea.width : Display.main.systemWidth;
            int h = display.workArea.height > 0 ? display.workArea.height : Display.main.systemHeight;
            int margin = Mathf.Clamp(Mathf.RoundToInt(w * .025f), 24, 90);
            fittedSize = FittedMonitorSize(currentPreview, w - margin, h - margin - 42,driveDesk?.Expanded??false);
            Screen.SetResolution(fittedSize.x, fittedSize.y, FullScreenMode.Windowed);
        }

        internal bool MonitorFullscreen
        {
            get
            {
#if UNITY_EDITOR
                var game = GameViewWindow();
                return game != null && game.maximized;
#else
                return Screen.fullScreen;
#endif
            }
        }

#if UNITY_EDITOR
        static UnityEditor.EditorWindow GameViewWindow()
        {
            var type = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (type == null) return null;
            var windows = Resources.FindObjectsOfTypeAll(type);
            return windows.Length > 0 ? windows[0] as UnityEditor.EditorWindow : null;
        }
#endif

        void ToggleMonitorFullscreen()
        {
#if UNITY_EDITOR
            if (GameViewWindow() is { } game) game.maximized = !game.maximized;
#else
            if (!Screen.fullScreen)
            {
                resumeWindowFit = HasFittedSize;
                fittedSize = default;
                windowedSize = new Vector2Int(Screen.width, Screen.height);
                var monitor = Screen.mainWindowDisplayInfo;
                Screen.SetResolution(monitor.width, monitor.height, FullScreenMode.FullScreenWindow);
            }
            else if (resumeWindowFit) FitMonitorWindow();
            else
            {
                if (windowedSize.x == 0) windowedSize = new Vector2Int(1280, 720);
                Screen.SetResolution(windowedSize.x, windowedSize.y, FullScreenMode.Windowed);
            }
#endif
        }
    }
}
