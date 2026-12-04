using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        const float PageDuration = .22f, SectionDuration = .16f;
        float ActivePageDuration => pageDirection==0 ? SectionDuration : PageDuration;
        VisualElement departingSurface;
        float pageTime = PageDuration;
        int pageDirection = 1, nextDirection = 1, pageBornFrame;
        bool detailTransition;

        internal void SetPageDirection(int direction, bool insidePage = false)
        {
            nextDirection = System.Math.Sign(direction);
            detailTransition = insidePage;
        }

        static void RetireControls(VisualElement element)
        {
            element.pickingMode = PickingMode.Ignore;
            element.focusable = false;
            element.name = string.Empty;
            for (int i = 0; i < element.hierarchy.childCount; i++)
                RetireControls(element.hierarchy[i]);
        }

        void BeginPageChange(string next, bool sceneChanged, bool structureChanged)
        {
            if (Instrument) return;
            bool urgent = state.ClusterInterruption.HasValue || In(next, "startup", "reverse", "gps", "arrived", "alerts", "oilWarn", "oilData");
            bool transition = sceneChanged || detailTransition;
            if (transition || urgent || Reduced || structureChanged)
            {
                departingSurface?.RemoveFromHierarchy();
                departingSurface = null;
                pageTime = PageDuration;
            }
            if (transition && page != null && pageBornFrame < Time.frameCount && !urgent && !Reduced &&
                previous != "reverse" && previous != "startup")
            {
                departingSurface = page;
                departingSurface.RemoveFromHierarchy();
                RetireControls(departingSurface);
                departingSurface.SetEnabled(false);
                departingSurface.style.opacity = 1;
                pageTime = 0;
                pageDirection = nextDirection;
            }
            if (transition) pageBornFrame = Time.frameCount;
            detailTransition = false;
            nextDirection = 1;
        }

        void PaintPageChange(float dt)
        {
            if (departingSurface == null || page == null) return;
            float duration = ActivePageDuration;
            pageTime = Reduced ? duration : Mathf.Min(duration, pageTime + dt);
            float t = pageTime / duration;
            float ease = 1 - Mathf.Pow(1 - t, 3);
            page.style.translate = new Translate(pageDirection * 35 * (1 - ease), 0);
            page.style.opacity = Mathf.Lerp(pageDirection==0 ? .78f : .64f, 1, ease);
            departingSurface.style.translate = new Translate(-pageDirection * 18 * ease, 0);
            departingSurface.style.opacity = Mathf.Max(0, 1 - t * 2);
            if (pageTime >= duration)
            {
                departingSurface.RemoveFromHierarchy();
                departingSurface = null;
                page.style.translate = new Translate(0, 0);
                page.style.opacity = 1;
            }
        }
    }
}
