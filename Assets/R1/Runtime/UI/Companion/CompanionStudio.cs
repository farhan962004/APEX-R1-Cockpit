using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    internal sealed partial class StudioSurface
    {
        void DestinationSearch(VisualElement p)
        {
            Text(p, 183, 81, 982, 73, "Find a destination", 57, Ink, true, TextAnchor.MiddleLeft, true);
            Key(p, 1540, 88, 318, 60, "Close search", "Back to map", "back", Control.Ghost, () => OpenDetail(""));

            var places = SurfaceCard(p, 180, 160, 754, 374);
            var field = Touch(places, 19, 16, 714, 62, "Destination query", () => {}, Control.Soft);
            Glyph(field, 18, 15, 31, "map", Aqua);
            Text(field, 69, 1, 619, 59, placeQuery.Length == 0 ? "Search name or area" : placeQuery,
                29, placeQuery.Length == 0 ? Muted : Ink);
            field.RegisterCallback<KeyDownEvent>(OnDestinationKey);
            int matches = 0;
            foreach (var stop in GroundsStop.Places) if (stop.Matches(placeQuery)) matches++;
            string heading = placeQuery.Length == 0 ? "SAVED PLACES" : matches == 1 ? "1 MATCH" : matches + " MATCHES";
            Kicker(places, 27, 88, 510, heading);
            int row = 0;
            foreach (var stop in GroundsStop.Places)
            {
                if (!stop.Matches(placeQuery)) continue;
                float y = 123 + 80 * row++;
                var result = Touch(places, 13, y, 725, 77, "Place " + stop.Name, () => {
                    if (state.SelectDestination(stop))
                    {
                        returnToResults = true; zoom = 1; mapPan = Vector2.zero; OpenDetail("");
                    }
                }, Control.Ghost);
                Glyph(result, 17, 22, 29, stop == GroundsStop.Places[0] ? "track" : "pin", Aqua);
                Text(result, 68, 1, 475, 42, stop.Name, 29, Ink, true);
                Text(result, 69, 42, 495, 30, stop.Area, 21, Muted);
                Text(result, 548, 8, 112, 59, state.RouteDistance(stop.Metres), 22, Muted, false, TextAnchor.MiddleRight);
                Glyph(result, 681, 25, 23, "chevron", Muted);
                if (row < matches) Panel(places, 84, y + 76, 617, 1, Line);
            }
            if (matches == 0)
            {
                Text(places, 27, 143, 691, 66, "No places found", 41, Ink, true, TextAnchor.MiddleLeft, true);
                Text(places, 29, 218, 690, 44, "Try a shorter name or a different area.", 25, Muted);
                Key(places, 25, 286, 275, 60, "Clear no matches", "Clear search", "reset", Control.Soft, () => SetQuery(""));
            }

            var keys = SurfaceCard(p, 951, 160, 907, 374, true);
            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int i = 0; i < rows.Length; i++)
            {
                string letters = rows[i];
                float start = 20 + (10 - letters.Length) * 43.5f;
                for (int j = 0; j < letters.Length; j++)
                {
                    string key = letters[j].ToString();
                    Key(keys, start + j * 87, 22 + i * 77, 78, 64, "Find " + key, key, null, Control.Soft,
                        () => SetQuery(placeQuery + key));
                }
            }
            Key(keys, 93, 270, 178, 64, "Clear query", "Clear", null, Control.Ghost, () => SetQuery(""), placeQuery.Length > 0);
            Key(keys, 285, 270, 299, 64, "Space query", "Space", null, Control.Soft, () => SetQuery(placeQuery + " "), placeQuery.Length > 0);
            Key(keys, 598, 270, 215, 64, "Delete letter", "Backspace", null, Control.Soft, DeleteLastCharacter, placeQuery.Length > 0);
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
