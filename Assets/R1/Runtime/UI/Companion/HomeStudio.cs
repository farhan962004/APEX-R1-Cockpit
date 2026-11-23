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
        float lastHomeWheel = -1, homeWheelDistance;
        bool homeWheelLatched;

        internal void ResetHomePages()
        {
            homePageIndex = 0;
            homeEntryOffset = 0;
            departingHomePage = -1;
            lastHomeWheel = -1;
            homeWheelDistance = 0;
            homeWheelLatched = false;
        }

        internal void UseStartupHomePage(string choice)
        {
            ResetHomePages();
            int selected = Array.IndexOf(HomePageTitles, choice);
            if (selected >= 0) homePageIndex = selected;
            RequestLayout();
        }

        void Home(VisualElement parent)
        {
            bool confirming = state.Scene == "stop";
            Text(parent, 181, 80, 223, 74, confirming ? "Stop engine?" : "Home", confirming ? 45 : 58,
                Ink, true, TextAnchor.MiddleLeft, true);
            var tabs = Panel(parent, 1268, 87, 604, 61, C("#101719"), 10);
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

            tabs.RegisterCallback<KeyDownEvent>(e =>
            {
                if (confirming || (e.keyCode != KeyCode.LeftArrow && e.keyCode != KeyCode.RightArrow)) return;
                int direction = e.keyCode == KeyCode.RightArrow ? 1 : -1;
                int next = Mathf.Clamp(homePageIndex + direction, 0, HomePageTitles.Length - 1);
                if (next != homePageIndex)
                {
                    SelectHomePage(next, direction * 88);
                    Root.schedule.Execute(() => Root.Q<Button>("Home page " + HomePageTitles[next])?.Focus());
                }
                e.StopPropagation();
            });
            HomePower(parent, confirming);
            DrawHomeDeck(parent, F("alerts") ? 366 : 420, confirming);
        }

        void HomePower(VisualElement parent, bool confirming)
        {
            // Keep ignition on the driver-facing side as the passenger changes Home pages.
            const float x = 412, y = 85, w = 322, h = 66;
            if (confirming)
            {
                Key(parent, 753, y, 258, h, "Keep engine running", "Keep running", null, Control.Soft);
                Key(parent, x, y, w, h, "Stop engine", "Confirm stop", "power", Control.Primary);
                return;
            }
            bool running = F("engine"), parked = F("park");
            bool available = !state.Starting && state.VerifiedPark && (running || !F("redFault"));
            string label = state.Starting ? "Starting…" : !F("core") ? "Data unavailable" :
                running ? (parked ? "Stop engine" : "Park to stop") : F("redFault") ? "Start inhibited" : "Start engine";
            var ignition = Key(parent, x, y, w, h, "Engine control", label, "power",
                available && !running ? Control.Primary : Control.Soft, null, available);
            if (!available) ignition.style.opacity = .68f;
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
            bool arrived = F("arrived");

            if (index == 2)
            {
                HomeAudioCard(body, 0, 0, HomeLeadWidth, h);
                HomeComfortCard(body, sideX, 0, sideWidth, F("callActive") ? h : topHeight);
                if (!F("callActive")) HomePhoneCard(body, sideX, lowerY, sideWidth, lowerHeight);
            }
            else if (index == 1)
            {
                const float mapWidth = 1084, infoX = mapWidth + HomeColumnGap;
                const float infoWidth = HomeWidth - infoX;
                HomeMapCard(body, 0, 0, mapWidth, h, false, true);
                if (state.ShowJourneyConditions)
                {
                    HomeRouteDetails(body, infoX, 0, infoWidth, topHeight);
                    HomeWeatherCard(body, infoX, lowerY, infoWidth, lowerHeight);
                }
                else HomeRouteDetails(body, infoX, 0, infoWidth, h);
            }
            else if (F("redFault") || !F("core"))
            {
                HomeAttentionCard(body, 0, 0, HomeLeadWidth, h);
                HomeMapCard(body, sideX, 0, sideWidth, h, false);
            }
            else if (F("callActive"))
            {
                if (arrived && state.VerifiedPark) HomeTripCard(body, 0, 0, HomeLeadWidth, h, true);
                else if (F("guide") || arrived) HomeMapCard(body, 0, 0, HomeLeadWidth, h, false);
                else if (F("engine") && !state.VerifiedPark) HomeTripCard(body, 0, 0, HomeLeadWidth, h, false);
                else HomeDepartureCard(body, 0, 0, HomeLeadWidth, h);
                HomeCallCard(body, sideX, 0, sideWidth, h);
            }
            else if (arrived && state.VerifiedPark)
            {
                HomeTripCard(body, 0, 0, HomeLeadWidth, h, true);
                HomeRouteDetails(body, sideX, 0, sideWidth, h);
            }
            else if (F("guide") || arrived)
            {
                HomeMapCard(body, 0, 0, HomeLeadWidth, h, false);
                HomeRouteDetails(body, sideX, 0, sideWidth, h, false);
            }
            else if (F("trackMode") && V("session") is "Armed" or "Timing" or "Finished")
            {
                HomeTrackCard(body, 0, 0, HomeLeadWidth, h);
                HomeVehicleReadings(body, sideX, 0, sideWidth, state.ShowJourneyConditions ? topHeight : h);
                if (state.ShowJourneyConditions) HomeWeatherCard(body, sideX, lowerY, sideWidth, lowerHeight);
            }
            else
            {
                if (F("engine") && (!state.VerifiedPark || state.TripMetres > 0))
                    HomeTripCard(body, 0, 0, HomeLeadWidth, h, false);
                else HomeDepartureCard(body, 0, 0, HomeLeadWidth, h);
                HomeMapCard(body, sideX, 0, sideWidth, topHeight, true);
                HomeVehicleReadings(body, sideX, lowerY, sideWidth, lowerHeight);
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
            bool dragging = false, cancelTap = false;
            Button touchedButton = null;
            VisualElement feedback = null;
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

            void RemoveFeedback()
            {
                if (feedback == null) return;
                feedback.RemoveFromHierarchy();
                feedback = null;
            }

            void Finish(int pointerId, Vector2 world, bool cancelled)
            {
                if (pointerId != captured) return;
                float delta = viewport.WorldToLocal(world).x - start.x;
                bool didDrag = dragging;
                var tapped = touchedButton;
                bool activate = !didDrag && !cancelTap && !cancelled && tapped != null &&
                    tapped.enabledInHierarchy && tapped.worldBound.Contains(world) && viewport.worldBound.Contains(world);
                captured = -1;
                dragging = false;
                touchedButton = null;
                RemoveFeedback();
                if (viewport.HasPointerCapture(pointerId)) viewport.ReleasePointer(pointerId);
                if (didDrag)
                {
                    int next = current;
                    if (!cancelled && Mathf.Abs(delta) >= 92)
                        next = Mathf.Clamp(current + (delta < 0 ? 1 : -1), 0, neighbours.Length - 1);
                    SelectHomePage(next, offset + (next - current) * HomeWidth);
                }
                else if (activate)
                {
                    using var submit = NavigationSubmitEvent.GetPooled();
                    submit.target = tapped;
                    tapped.SendEvent(submit);
                }
            }

            // Resolve each contact once. A nested Button taking pointer capture on down would
            // otherwise steal the move and release needed to distinguish a tap from a swipe.
            viewport.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                if (captured != -1) { e.StopImmediatePropagation(); return; }
                if (outgoing != null)
                {
                    outgoing.style.display = DisplayStyle.None;
                    active.style.left = offset = 0;
                }
                start = viewport.WorldToLocal(e.position);
                cancelTap = false;
                captured = e.pointerId;
                var hit = e.target as VisualElement;
                while (hit != null && hit != viewport && !(hit is Button)) hit = hit.parent;
                touchedButton = hit as Button;
                if (touchedButton != null && touchedButton.enabledInHierarchy)
                {
                    var rect = viewport.WorldToLocal(touchedButton.worldBound);
                    feedback = Panel(viewport, rect.x, rect.y, rect.width, rect.height, A(Accent, .08f), 9);
                    Border(feedback, A(Accent, .62f));
                }
                viewport.CapturePointer(captured);
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != captured) return;
                Vector2 movement = viewport.WorldToLocal(e.position) - start;
                if (!dragging && !cancelTap)
                {
                    if (Mathf.Abs(movement.y) > 22 && Mathf.Abs(movement.y) > Mathf.Abs(movement.x))
                    {
                        cancelTap = true;
                        RemoveFeedback();
                    }
                    else if (Mathf.Abs(movement.x) >= 18 && Mathf.Abs(movement.x) >= Mathf.Abs(movement.y) * 1.3f)
                    {
                        dragging = true;
                        RemoveFeedback();
                    }
                }
                if (dragging) Move(movement.x);
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != captured) return;
                Finish(e.pointerId, e.position, false);
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerCancelEvent>(e => Finish(e.pointerId, Vector2.zero, true));
            viewport.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (e.target == viewport) Finish(e.pointerId, Vector2.zero, true);
            });

            viewport.RegisterCallback<WheelEvent>(e =>
            {
                float axis = Mathf.Abs(e.delta.x) >= Mathf.Abs(e.delta.y) ? e.delta.x : e.delta.y;
                if (Mathf.Abs(axis) < .01f) return;
                float now = Time.unscaledTime;
                if (now - lastHomeWheel > .24f || Mathf.Sign(axis) != Mathf.Sign(homeWheelDistance))
                {
                    homeWheelDistance = 0;
                    homeWheelLatched = false;
                }
                lastHomeWheel = now;
                homeWheelDistance += axis;
                if (!homeWheelLatched && Mathf.Abs(homeWheelDistance) >= 2.5f)
                {
                    homeWheelLatched = true;
                    int direction = homeWheelDistance > 0 ? 1 : -1;
                    int next = Mathf.Clamp(current + direction, 0, HomePageTitles.Length - 1);
                    if (next != current) SelectHomePage(next, direction * 88);
                }
                e.StopPropagation();
            });

            if (offset != 0)
            {
                animation.Add(dt =>
                {
                    if (dragging) return;
                    if (offset == 0)
                    {
                        if (outgoing != null && captured < 0) RequestLayout();
                        return;
                    }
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
