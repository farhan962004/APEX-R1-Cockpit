using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        static readonly string[] HomePageTitles = { "Overview", "Journey", "Cabin" };
        const float HomeWidth = 1710;
        const float HomeColumnGap = 20;
        const float HomeLeadWidth = 984;
        int homePageIndex;
        float homeEntryOffset;
        int departingHomePage = -1;

        internal void ResetHomePages()
        {
            homePageIndex = 0;
            homeEntryOffset = 0;
            departingHomePage = -1;
        }

        void Home(VisualElement parent)
        {
            bool confirming = state.Scene == "stop";
            Text(parent, 181, 80, 233, 74, "Home", 58, Ink, true, TextAnchor.MiddleLeft, true);
            var tabs = Panel(parent, 412, 87, 604, 61, C("#101719"), 10);
            Border(tabs, Line);
            for (int i = 0; i < HomePageTitles.Length; i++)
            {
                int index = i;
                bool current = index == homePageIndex;
                var tab = Touch(tabs, 4 + 199 * index, 4, 198, 53, "Home page " + HomePageTitles[index],
                    () => SelectHomePage(index, Math.Sign(index - homePageIndex) * 88),
                    current ? Control.Selected : Control.Ghost, !confirming, 7);
                Text(tab, 0, 0, 198, 52, HomePageTitles[index], 25, current ? Ink : Muted,
                    current, TextAnchor.MiddleCenter);
            }

            HomePower(parent, confirming);
            DrawHomeDeck(parent, F("alerts") ? 366 : 420, confirming);
        }

        void HomePower(VisualElement parent, bool confirming)
        {
            const float x = 1540, y = 85, w = 331, h = 66;
            if (confirming)
            {
                Text(parent, 1030, y, 218, h, "Switch off engine?", 23, Ink, true, TextAnchor.MiddleRight);
                Key(parent, 1264, y, 258, h, "Keep engine running", "Keep running", null, Control.Soft);
                Key(parent, x, y, w, h, "Stop engine", "Confirm stop", "power", Control.Primary);
                return;
            }
            bool running = F("engine"), parked = F("park");
            bool available = !state.Starting && F("core") && parked && (running || !F("redFault"));
            string label = state.Starting ? "Starting…" : !F("core") ? "Data unavailable" :
                running ? (parked ? "Stop engine" : "Park to stop") : F("redFault") ? "Start inhibited" : "Start engine";
            Key(parent, x, y, w, h, "Engine control", label, "power",
                available && !running ? Control.Primary : Control.Soft, null, available);
        }

        void SelectHomePage(int index, float offset)
        {
            departingHomePage = index == homePageIndex || Reduced ? -1 : homePageIndex;
            homePageIndex = Mathf.Clamp(index, 0, HomePageTitles.Length - 1);
            homeEntryOffset = Reduced ? 0 : offset;
            RequestLayout();
        }

        VisualElement ComposeHomePage(VisualElement viewport, int index, float h)
        {
            var body = Box(viewport, 0, 0, HomeWidth, h);
            body.name = "Home content " + HomePageTitles[index];
            const float sideX = HomeLeadWidth + HomeColumnGap;
            const float sideWidth = HomeWidth - sideX;
            float topHeight = Mathf.Round(h * .55f);
            float lowerY = topHeight + HomeColumnGap;
            float lowerHeight = h - lowerY;
            bool route = F("guide") || F("gpsLost") || F("arrived");

            switch (index)
            {
                case 0:
                    if (F("redFault") || !F("core"))
                    {
                        HomeAttentionCard(body, 0, 0, HomeLeadWidth, h);
                        HomeWeatherCard(body, sideX, 0, sideWidth, topHeight);
                        HomeCompactAudio(body, sideX, lowerY, sideWidth, lowerHeight);
                    }
                    else if (route)
                    {
                        HomeMapCard(body, 0, 0, HomeLeadWidth, h, false);
                        HomeCompactAudio(body, sideX, 0, sideWidth, topHeight);
                        HomeComfortCard(body, sideX, lowerY, sideWidth, lowerHeight);
                    }
                    else if (F("trackMode") && V("session") is "Armed" or "Timing" or "Finished")
                    {
                        HomeTrackCard(body, 0, 0, HomeLeadWidth, h);
                        HomeWeatherCard(body, sideX, 0, sideWidth, topHeight);
                        HomeVehicleReadings(body, sideX, lowerY, sideWidth, lowerHeight);
                    }
                    else if (F("playing") && F("engine"))
                    {
                        HomeAudioCard(body, 0, 0, HomeLeadWidth, h);
                        HomeMapCard(body, sideX, 0, sideWidth, topHeight, true);
                        HomeWeatherCard(body, sideX, lowerY, sideWidth, lowerHeight);
                    }
                    else
                    {
                        HomeDepartureCard(body, 0, 0, HomeLeadWidth, h);
                        HomeMapCard(body, sideX, 0, sideWidth, topHeight, true);
                        HomeCompactAudio(body, sideX, lowerY, sideWidth, lowerHeight);
                    }
                    break;
                case 1:
                    HomeMapCard(body, 0, 0, HomeLeadWidth, h, false);
                    HomeWeatherCard(body, sideX, 0, sideWidth, topHeight);
                    HomeVehicleReadings(body, sideX, lowerY, sideWidth, lowerHeight);
                    break;
                case 2:
                    HomeAudioCard(body, 0, 0, HomeLeadWidth, h);
                    HomeComfortCard(body, sideX, 0, sideWidth, topHeight);
                    if (route) HomeRouteGlance(body, sideX, lowerY, sideWidth, lowerHeight);
                    else HomePhoneCard(body, sideX, lowerY, sideWidth, lowerHeight);
                    break;
            }
            return body;
        }

        void DrawHomeDeck(VisualElement parent, float height, bool confirming)
        {
            var viewport = Box(parent, 177, 165, HomeWidth, height);
            viewport.name = "Home pages";
            viewport.style.overflow = Overflow.Hidden;
            viewport.pickingMode = PickingMode.Position;
            int current = homePageIndex;
            var active = ComposeHomePage(viewport, current, height);
            if (confirming)
            {
                viewport.SetEnabled(false);
                viewport.style.opacity = .52f;
                return;
            }

            float offset = homeEntryOffset;
            homeEntryOffset = 0;
            active.style.left = offset;
            int from = departingHomePage;
            departingHomePage = -1;
            VisualElement outgoing = null;
            if (from >= 0 && offset != 0)
            {
                outgoing = ComposeHomePage(viewport, from, height);
                outgoing.name = "Departing Home page";
                outgoing.style.left = offset + Math.Sign(from - current) * HomeWidth;
                // Only the incoming page accepts a touch or keyboard focus during the settle.
                outgoing.Query<Button>().ForEach(button =>
                {
                    button.pickingMode = PickingMode.Ignore;
                    button.focusable = false;
                });
            }
            var neighbours = new VisualElement[HomePageTitles.Length];
            int captured = -1;
            bool dragging = false;
            Vector2 start = Vector2.zero;

            void Move(float delta)
            {
                int adjacent = current + (delta < 0 ? 1 : -1);
                bool hasNeighbour = adjacent >= 0 && adjacent < neighbours.Length;
                offset = Reduced ? 0 : hasNeighbour ? Mathf.Clamp(delta, -HomeWidth, HomeWidth) : delta * .12f;
                active.style.left = offset;
                if (!Reduced && hasNeighbour && neighbours[adjacent] == null)
                    neighbours[adjacent] = ComposeHomePage(viewport, adjacent, height);
                for (int i = 0; i < neighbours.Length; i++)
                {
                    if (neighbours[i] == null) continue;
                    neighbours[i].style.display = i == adjacent ? DisplayStyle.Flex : DisplayStyle.None;
                    if (i == adjacent) neighbours[i].style.left = offset + (i - current) * HomeWidth;
                }
            }

            void Finish(int pointerId, float delta, bool cancelled)
            {
                if (pointerId != captured) return;
                bool didDrag = dragging;
                captured = -1;
                dragging = false;
                if (viewport.HasPointerCapture(pointerId)) viewport.ReleasePointer(pointerId);
                if (!didDrag) return;
                int next = current;
                if (!cancelled && Mathf.Abs(delta) >= 92)
                    next = Mathf.Clamp(current + (delta < 0 ? 1 : -1), 0, neighbours.Length - 1);
                SelectHomePage(next, offset + (next - current) * HomeWidth);
            }

            // Only a deliberate, predominantly horizontal drag takes ownership from the widget under the finger.
            viewport.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || captured != -1) return;
                if (outgoing != null)
                {
                    outgoing.style.display = DisplayStyle.None;
                    active.style.left = offset = 0;
                }
                start = viewport.WorldToLocal(e.position);
                captured = e.pointerId;
            }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != captured) return;
                Vector2 movement = viewport.WorldToLocal(e.position) - start;
                if (!dragging)
                {
                    if (Mathf.Abs(movement.y) > 22 && Mathf.Abs(movement.y) > Mathf.Abs(movement.x))
                    {
                        captured = -1;
                        return;
                    }
                    if (Mathf.Abs(movement.x) < 18 || Mathf.Abs(movement.x) < Mathf.Abs(movement.y) * 1.3f) return;
                    dragging = true;
                    viewport.CapturePointer(captured);
                }
                Move(movement.x);
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != captured) return;
                bool consumed = dragging;
                Finish(e.pointerId, viewport.WorldToLocal(e.position).x - start.x, false);
                if (consumed) e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerCancelEvent>(e => Finish(e.pointerId, 0, true));
            viewport.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (e.target == viewport) Finish(e.pointerId, 0, true);
            });
            viewport.RegisterCallback<PointerLeaveEvent>(e =>
            {
                if (e.target == viewport && !dragging && captured == e.pointerId) captured = -1;
            });

            if (offset != 0)
            {
                animation.Add(dt =>
                {
                    if (dragging || offset == 0) return;
                    offset = Mathf.Abs(offset) < 1 ? 0 : Mathf.Lerp(offset, 0, 1 - Mathf.Exp(-dt * 22));
                    active.style.left = offset;
                    if (outgoing != null)
                    {
                        outgoing.style.left = offset + Math.Sign(from - current) * HomeWidth;
                        if (offset == 0) RequestLayout();
                    }
                });
            }
        }
    }
}
