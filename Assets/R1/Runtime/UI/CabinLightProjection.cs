using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Apex.R1
{
    // The app preview and the optional desktop interior use different registered masks,
    // but their electrical inputs, colours and response time come from the same model.
    internal sealed class CabinLightProjection
    {
        static readonly string[] Channels = { "dash", "doors", "feet", "driver", "passenger", "courtesy" };
        static readonly Dictionary<string, Texture2D> masks = new Dictionary<string, Texture2D>();
        static readonly Color Warm = new Color32(255, 224, 161, 255);
        readonly CockpitState state;
        readonly float[] levels = new float[6];
        readonly Image[] films = new Image[6];
        Image unlitDriver, unlitPassenger;
        Color hue;
        bool initialized;

        internal CabinLightProjection(CockpitState state) => this.state = state;

        internal static Color Hue(string preset) => preset switch {
            "Glacier" => new Color32(118,210,246,255), "Ember" => new Color32(255,155,99,255),
            "Ultraviolet" => new Color32(178,152,255,255), _ => new Color32(218,244,136,255)
        };

        internal void Bind(VisualElement host, string prefix, bool reflectiveLenses)
        {
            Image Create(string channel, bool shade = false)
            {
                string resource = "R1/Studio/" + prefix + channel;
                if (!masks.TryGetValue(resource, out var texture))
                {
                    texture = Resources.Load<Texture2D>(resource);
                    masks.Add(resource, texture);
                }
                var image = new Image {
                    image = texture, scaleMode = ScaleMode.StretchToFill, tintColor = Color.clear,
                    name = (shade ? "Unlit cabin reflector " : "Cabin emission ") + channel, pickingMode = PickingMode.Ignore
                };
                image.style.position = Position.Absolute;
                image.style.left = image.style.top = 0;
                image.style.width = image.style.height = Length.Percent(100);
                host.Add(image);
                return image;
            }
            if (reflectiveLenses)
            {
                unlitDriver = Create("driver", true);
                unlitPassenger = Create("passenger", true);
            }
            for (int i = 0; i < films.Length; i++) films[i] = Create(Channels[i]);
            Animate(0);
        }

        internal void Animate(float dt)
        {
            float follow = state.Get("motion") == "Reduced" || !initialized ? 1 : 1 - Mathf.Exp(-dt * 10);
            hue = Color.Lerp(hue, Hue(state.Get("ambientPreset")), follow);
            float level = state.AmbientLevel / 100f;
            for (int i = 0; i < films.Length; i++)
            {
                float target = i switch {
                    0 => state.AmbientZoneLit("ambientDash") ? level : 0,
                    1 => state.AmbientZoneLit("ambientDoors") ? level : 0,
                    2 => state.AmbientZoneLit("ambientFeet") ? level : 0,
                    3 => state.Flag("driverReading") ? 1 : 0, 4 => state.Flag("passengerReading") ? 1 : 0,
                    _ => state.CourtesyLit ? 1 : 0
                };
                if (i < 3) target *= state.MusicZoneGain(i);
                levels[i] = Mathf.Lerp(levels[i], target, follow);
                if (Mathf.Abs(levels[i] - target) < .002f) levels[i] = target;
                Color colour = i < 3 ? hue : Warm;
                colour.a = levels[i];
                if (films[i].tintColor != colour) films[i].tintColor = colour;
            }
            if (unlitDriver != null)
            {
                unlitDriver.tintColor = new Color(0,0,0,.86f * (1 - levels[3]));
                unlitPassenger.tintColor = new Color(0,0,0,.86f * (1 - levels[4]));
            }
            initialized = true;
        }
    }
}
