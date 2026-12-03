using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // The presentation has one picture car. All photographic views retain its wheel,
    // pit-lane glass, upholstery and emission registration. Functional schematics use their own symbols.
    internal static class R1CabinArtwork
    {
        internal const string Exterior = "Studio/departure-hero";
        internal const string Interior = "R1/Studio/r1-interior";
        internal const string LightPrefix = "interior-light-";

        internal static CabinLightProjection Mount(VisualElement host, CockpitState state)
        {
            host.style.overflow = Overflow.Hidden;
            host.style.backgroundColor = (Color)new Color32(12,18,20,255);
            var canvas = StudioSurface.Box(host, 0, 0, InteriorPreview.Width, InteriorPreview.Height);
            var photo = new Image {
                image = Resources.Load<Texture2D>(Interior), scaleMode = ScaleMode.ScaleToFit,
                name = "APEX cabin trim study", pickingMode = PickingMode.Ignore
            };
            photo.style.position = Position.Absolute;
            photo.style.width = photo.style.height = Length.Percent(100);
            canvas.Add(photo);
            var projection = new CabinLightProjection(state);
            projection.Bind(canvas, LightPrefix, false);
            void Fit(float width, float height)
            {
                if (width <= 0 || height <= 0 || float.IsNaN(width) || float.IsNaN(height)) return;
                float scale = Mathf.Min(width / InteriorPreview.Width, height / InteriorPreview.Height);
                InteriorPreview.PlaceSurface(canvas,(width - InteriorPreview.Width * scale)/2,(height - InteriorPreview.Height * scale)/2,scale);
            }
            Fit(host.contentRect.width,host.contentRect.height);
            host.RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect.width,e.newRect.height));
            return projection;
        }
    }
}
