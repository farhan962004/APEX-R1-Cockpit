using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DestinationSearch(VisualElement p)
        {
            bool typing = detail == "typing";
            float h = F("alerts") ? 483 : 539;
            const float paneX = 146, paneWidth = 727, mapX = paneX + paneWidth, rightWidth = 1920 - mapX;
            var places = Panel(p, paneX, 69, paneWidth, h, C("#162228"));
            Text(places, 32, 11, 448, 66, "Find a place", 50, Ink, true, TextAnchor.MiddleLeft, true);
            Key(places, 499, 15, 199, 56, "Close search", "Map", "back", Control.Ghost, () => OpenDetail(""));
            var field = Touch(places, 30, 92, paneWidth - 60, 69, "Destination query", () => OpenDetail("typing"), Control.Soft);
            Glyph(field, 15, 19, 30, "map", Aqua);
            Text(field, 64, 2, 558, 60, placeQuery.Length == 0 ? "Search name or area" : placeQuery,
                28, placeQuery.Length == 0 ? Muted : Ink);
            field.RegisterCallback<KeyDownEvent>(OnDestinationKey);
            int matches = 0;
            foreach (var stop in GroundsStop.Places) if (stop.Matches(placeQuery)) matches++;
            Kicker(places, 34, 180, 660, placeQuery.Length == 0 ? "SAVED PLACES" : matches == 1 ? "1 MATCH" : matches + " MATCHES");
            int row = 0;
            foreach (var stop in GroundsStop.Places)
            {
                if (!stop.Matches(placeQuery)) continue;
                float y = 224 + 82 * row++;
                var result = Touch(places, 23, y, paneWidth - 46, 77, "Place " + stop.Name, () => {
                    if (state.SelectDestination(stop))
                    {
                        returnToResults = true; zoom = 1; mapPan = Vector2.zero; OpenDetail("");
                    }
                }, Control.Overlay);
                var stamp = Panel(result, 7, 13, 50, 50, C("#22363d"), 10);
                Glyph(stamp, 12, 12, 26, stop == GroundsStop.Places[0] ? "flag" : "pin", Aqua);
                Text(result, 74, 0, 372, 42, stop.Name, 28, Ink, true, TextAnchor.MiddleLeft, true);
                Text(result, 75, 41, 383, 31, stop.Area, 20, Muted);
                Text(result, 469, 8, 155, 56, state.RouteDistance(stop.Metres), 22, Muted, false, TextAnchor.MiddleRight);
                Glyph(result, 648, 26, 21, "chevron", Muted);
                if (row < matches) Panel(places, 96, y + 79, paneWidth - 132, 1, Line);
            }
            if (matches == 0)
            {
                Text(places, 32, 234, 660, 62, "No places found", 42, Ink, true, TextAnchor.MiddleLeft, true);
                Text(places, 34, 307, 650, 47, "Try a shorter name or another area.", 24, Muted);
                Key(places, 30, 376, 270, 61, "Clear no matches", "Clear search", "reset", Control.Soft, () => SetQuery(""));
            }
            if (!typing)
            {
                GroundMap(p, mapX, 69, rightWidth, h, true, false);
                return;
            }

            var keys = Panel(p, mapX, 69, rightWidth, h, C("#111c21"));
            Panel(keys, 0, 0, 1, h, Line);
            Kicker(keys, 39, 28, 619, "ON-SCREEN KEYBOARD");
            Key(keys, rightWidth - 231, 15, 195, 56, "Hide keyboard", "Hide keys", null, Control.Ghost, () => OpenDetail("search"));
            const float pitch = 96, keyWidth = 87;
            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int i = 0; i < rows.Length; i++)
            {
                string letters = rows[i];
                float start = (rightWidth - pitch * letters.Length + pitch - keyWidth) / 2;
                for (int j = 0; j < letters.Length; j++)
                {
                    string key = letters[j].ToString();
                    Key(keys, start + j * pitch, 96 + i * 81, keyWidth, 70, "Find " + key, key, null, Control.Soft,
                        () => SetQuery(placeQuery + key));
                }
            }
            Key(keys, 88, 354, 185, 65, "Clear query", "Clear", null, Control.Ghost, () => SetQuery(""), placeQuery.Length > 0);
            Key(keys, 286, 354, 410, 65, "Space query", "Space", null, Control.Soft, () => SetQuery(placeQuery + " "), placeQuery.Length > 0);
            Key(keys, 711, 354, 245, 65, "Delete letter", "Backspace", null, Control.Soft, DeleteLastCharacter, placeQuery.Length > 0);
        }

        void SetQuery(string text)
        {
            if (!state.VerifiedPark || text.Length > 26 || text == placeQuery) return;
            placeQuery = text;
            RequestLayout();
        }

        void DeleteLastCharacter()
        {
            if (placeQuery.Length > 0) SetQuery(placeQuery.Substring(0, placeQuery.Length - 1));
        }

        void OnDestinationKey(KeyDownEvent e)
        {
            if (e.keyCode == KeyCode.Backspace) DeleteLastCharacter();
            else if (e.keyCode == KeyCode.Escape) OpenDetail("");
            else if (char.IsLetter(e.character) || e.character == ' ') SetQuery(placeQuery + char.ToUpperInvariant(e.character));
            else return;
            e.StopPropagation();
        }
    }
}
