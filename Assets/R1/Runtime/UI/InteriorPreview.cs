using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // Native design coordinates of the photographed display openings. The HMI keeps its own
    // aspect ratio inside these mattes and its original controls receive the panel's input.
    internal sealed class InteriorPreview
    {
        internal const int Width = 1672, Height = 941;
        // Coordinates in the same photograph as both calibrated glass openings. The framing includes the upper steering wheel.
        internal static readonly Rect DashInspection = new Rect(340,140,970,520);
        static readonly Rect ClusterGlass = new Rect(457, 234, 363, 114);
        static readonly Rect CompanionGlass = new Rect(864, 234, 360, 114);

        readonly VisualElement backdrop;
        readonly Image photograph;
        readonly CockpitState state;
        CabinLightProjection lights;
        bool visible;

        internal InteriorPreview(VisualElement wall, CockpitState state)
        {
            this.state = state;
            backdrop = StudioSurface.Box(wall, 0, 0, Width, Height);
            backdrop.name = "R1 photographed cockpit";
            backdrop.style.display = DisplayStyle.None;
            photograph = new Image { name = "R1 interior photograph", scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            photograph.style.position = Position.Absolute;
            photograph.style.left = photograph.style.top = 0;
            photograph.style.width = Width;
            photograph.style.height = Height;
            backdrop.Add(photograph);
            AddGlass(ClusterGlass, "Driver glass");
            AddGlass(CompanionGlass, "Companion glass");
        }

        void AddGlass(Rect rect, string name)
        {
            var matte = StudioSurface.Box(backdrop, rect.x, rect.y, rect.width, rect.height);
            matte.name = name;
            matte.style.backgroundColor = Color.black;
        }

        internal void Show(bool show)
        {
            if (show && lights == null)
            {
                photograph.image = Resources.Load<Texture2D>(R1CabinArtwork.Interior);
                var overlay = StudioSurface.Box(backdrop, 0, 0, Width, Height);
                overlay.name = "R1 interior lighting";
                overlay.PlaceInFront(photograph);
                lights = new CabinLightProjection(state);
                lights.Bind(overlay, R1CabinArtwork.LightPrefix, false);
            }
            visible = show;
            backdrop.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void Animate(float dt)
        {
            if (visible) lights.Animate(dt);
        }

        internal static void PlaceSurface(VisualElement surface, float left, float top, float scale = 1)
        {
            surface.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
            surface.style.left = left;
            surface.style.top = top;
            surface.style.scale = new Scale(new Vector3(scale, scale, 1));
        }

        internal static void FitGlass(VisualElement surface, bool cluster)
        {
            Rect glass = cluster ? ClusterGlass : CompanionGlass;
            float scale = Mathf.Min(glass.width / 1920, glass.height / 720);
            PlaceSurface(surface, glass.center.x - 960 * scale, glass.center.y - 360 * scale, scale);
        }
    }
}
