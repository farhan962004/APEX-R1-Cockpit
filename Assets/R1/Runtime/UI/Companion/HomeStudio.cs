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
            string title=homePageIndex==1?"Roadbook":homePageIndex==2?"Cabin":
                HomePriorityWarning().HasValue?"Vehicle alert":F("guide")?"Guidance":
                F("arrived") && state.VerifiedPark?"Arrival":F("trackMode")?"Paddock":
                state.VerifiedPark?"Garage":"On the road";
            Panel(parent,178,97,4,43,Accent,2);
            Text(parent,199,78,365,79,confirming?"Stop engine?":title,confirming?51:61,Ink,true,TextAnchor.MiddleLeft,true);
            var tabs = Box(parent, 1230, 83, 646, 69);
            Panel(tabs, 9, 65, 627, 1, Line);
            for (int i = 0; i < HomePageTitles.Length; i++)
            {
                int index = i;
                bool current = index == homePageIndex;
                var tab = Touch(tabs, 3 + 213 * index, 1, 210, 63, "Home page " + HomePageTitles[index],
                    () => SelectHomePage(index, Math.Sign(index - homePageIndex) * HomeWidth),
                    Control.Overlay, !confirming, 8);
                Text(tab, 0, 0, 207, 61, HomePageTitles[index], 25, current ? Ink : Muted, current, TextAnchor.MiddleCenter);
                if (current)
                {
                    var line = Panel(tabs, 60 + 213 * i, 63, 95, 3, Accent, 2);
                    animation.Add(_ => line.style.backgroundColor = Accent);
                }
            }

            tabs.RegisterCallback<KeyDownEvent>(e =>
            {
                if (confirming || (e.keyCode != KeyCode.LeftArrow && e.keyCode != KeyCode.RightArrow)) return;
                int direction = e.keyCode == KeyCode.RightArrow ? 1 : -1;
                int next = Mathf.Clamp(homePageIndex + direction, 0, HomePageTitles.Length - 1);
                if (next != homePageIndex)
                {
                    SelectHomePage(next, direction * HomeWidth);
                    Root.schedule.Execute(() => Root.Q<Button>("Home page " + HomePageTitles[next])?.Focus());
                }
                e.StopPropagation();
            });
            HomePower(parent, confirming);
            DrawHomeDeck(parent, F("alerts") ? 366 : 420, confirming);
        }

        void HomePower(VisualElement parent, bool confirming) =>
            IgnitionSwitch(parent, confirming, 570, 83, 322, 74);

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
                const float cabinWidth=911, soundX=cabinWidth+HomeColumnGap;
                HomeInterior(body,0,0,cabinWidth,h);
                float soundWidth=HomeWidth-soundX;
                if(F("callActive"))HomeCallCard(body,soundX,0,soundWidth,h);
                else
                {
                    HomeAudioCard(body,soundX,0,soundWidth,h-78);
                    HomePhoneCard(body,soundX,h-72,soundWidth,72);
                }
            }
            else if (index == 1)
            {
                const float mapWidth = 1080, infoX = mapWidth + HomeColumnGap;
                const float infoWidth = HomeWidth - infoX;
                HomeMapCard(body,0,0,mapWidth,h,false,true);
                HomeJourneyRoadbook(body,infoX,0,infoWidth,h);
            }
            else if (HomePriorityWarning() is VehicleWarning priority)
            {
                HomeAttentionCard(body, 0, 0, HomeLeadWidth, h, priority);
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
                HomeActiveGuidance(body, HomeWidth, h);
            }
            else if (F("trackMode") && V("session") is "Armed" or "Timing" or "Finished")
            {
                HomeTrackCard(body, 0, 0, HomeLeadWidth, h);
                HomeVehicleReadings(body, sideX, 0, sideWidth, state.ShowJourneyConditions ? topHeight : h);
                if (state.ShowJourneyConditions) HomeWeatherCard(body, sideX, lowerY, sideWidth, lowerHeight);
            }
            else
            {
                const float vehicleWidth = 1122, nextX = vehicleWidth + HomeColumnGap;
                if (F("engine") && (!state.VerifiedPark || state.TripMetres > 0))
                    HomeTripCard(body, 0, 0, vehicleWidth, h, false);
                else HomeDepartureCard(body, 0, 0, vehicleWidth, h);
                HomeMapCard(body, nextX, 0, HomeWidth - nextX, h, false);
            }
            return body;
        }

        VehicleWarning? HomePriorityWarning()
        {
            var warning=state.ClusterInterruption;
            return warning.HasValue && (warning.Value.Level==WarningLevel.Stop || warning.Value.Key=="coreLost") ? warning : null;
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
                    if (next != current) SelectHomePage(next, direction * HomeWidth);
                }
                e.StopPropagation();
            });

            if (offset != 0)
            {
                float travel = offset, elapsed = 0;
                float duration = Mathf.Lerp(.18f, .32f, Mathf.Abs(travel) / HomeWidth);
                animation.Add(dt =>
                {
                    if (dragging) return;
                    if (offset == 0)
                    {
                        if (outgoing != null && captured < 0) RequestLayout();
                        return;
                    }
                    elapsed += dt;
                    float remaining = 1 - Mathf.Clamp01(elapsed / duration);
                    offset = travel * remaining * remaining * remaining;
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
