using System;
using UnityEngine;

namespace JLink.Eyes
{
    public enum EyeSpecies { Human, Cat, Cuttlefish, Dragonfly, Alien }
    public enum PupilShape { Round, VerticalSlit, W, Star }
    public enum HumanIrisColorway { SlateBlue, GrayGreen, DeepBrown, Amber, Hazel, Chestnut }

    /// <summary>Displays a normalized iris control when its enclosing EyeSettings uses the Human preset.</summary>
    public sealed class HumanIrisRangeAttribute : PropertyAttribute { }

    [Serializable]
    public sealed class EyeSettings
    {
        // Iris and accent colors are stored in the same sRGB space as the workshop hex fields.
        private static readonly (Color iris, Color accent)[] HumanColorways =
        {
            (Rgb(0x626D7D), Rgb(0x84837C)), // Slate Blue
            (Rgb(0x838F7F), Rgb(0x989478)), // Gray-Green
            (Rgb(0x422718), Rgb(0x71472C)), // Deep Brown
            (Rgb(0x88683E), Rgb(0xB17B36)), // Amber
            (Rgb(0x767769), Rgb(0x9F753D)), // Hazel
            (Rgb(0x78482E), Rgb(0xA66A37))  // Chestnut
        };

        private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public EyeSpecies species = EyeSpecies.Human;
        [Min(0.01f)] public float size = 1f;
        [Min(0.05f)] public float width = 1f, height = 1f, depth = 1f;
        [Range(0.05f, 0.995f)] public float irisDiameter = 0.50f;
        [Range(0f, 1f)] public float corneaBulge = 0.36f;
        public Color irisColor = HumanColorways[(int)HumanIrisColorway.Hazel].iris;
        public Color accentColor = HumanColorways[(int)HumanIrisColorway.Hazel].accent;
        public Color scleraColor = new Color(0.94f, 0.89f, 0.84f);
        [Range(0f, 1f)] public float fibers = 0.85f, flecks = 0.32f, limbalRing = 0.72f, veins = 0.45f;
        [HumanIrisRange, Tooltip("Depth and shading of openings in the iris tissue.")]
        public float cryptRelief = 0.55f;
        [HumanIrisRange, Tooltip("Visibility of the curved folds around the outer iris.")]
        public float contractionFurrows = 0.46f;
        [HumanIrisRange, Tooltip("Relief of the irregular ridge around the pupillary zone.")]
        public float collaretteProminence = 0.50f;
        [HumanIrisRange, Tooltip("Amount of accent pigment around the pupil.")]
        public float centralPigmentation = 0.45f;
        [Tooltip("Aperture outline at minimum dilation.")]
        public PupilShape pupilShape = PupilShape.Round;
        [Tooltip("Aperture outline at maximum dilation.")]
        public PupilShape dilatedPupilShape = PupilShape.Round;
        [Range(0f, 1f)] public float minPupil = 0.16f, maxPupil = 0.64f;
        [Range(0f, 1f)] public float emission;
        public Color facetColor = new Color(0.05f, 0.63f, 0.59f);
        [Range(0f, 1f)] public float facetSize = 0.43f, facetHighlight = 0.72f;
        public bool pseudopupil = true;
        public int seed = 137;
        public bool lockPalette = true, lockPupil = true, lockFacets = true;

        public EyeSettings Clone() => (EyeSettings)MemberwiseClone();

        /// <summary>Sets a Human eye's iris and accent RGB. Returns false for another species or an unknown colorway.</summary>
        public bool ApplyHumanColorway(HumanIrisColorway colorway)
        {
            int index = (int)colorway;
            if (species != EyeSpecies.Human || index < 0 || index >= HumanColorways.Length) return false;
            var colors = HumanColorways[index];
            colors.iris.a = irisColor.a;
            colors.accent.a = accentColor.a;
            irisColor = colors.iris;
            accentColor = colors.accent;
            return true;
        }

        /// <summary>Finds the named pair matching the current Human iris and accent RGB, including colors loaded from a save.</summary>
        public bool TryGetHumanColorway(out HumanIrisColorway colorway)
        {
            colorway = default;
            if (species != EyeSpecies.Human) return false;
            Color iris = irisColor, accent = accentColor;
            iris.a = accent.a = 1f;
            for (int i = 0; i < HumanColorways.Length; i++)
            {
                if (iris != HumanColorways[i].iris || accent != HumanColorways[i].accent) continue;
                colorway = (HumanIrisColorway)i;
                return true;
            }
            return false;
        }

        public static EyeSettings Preset(EyeSpecies species)
        {
            var settings = new EyeSettings { species = species };
            switch (species)
            {
                case EyeSpecies.Cat:
                    settings.irisDiameter = 0.88f;
                    settings.irisColor = new Color(0.55f, 0.60f, 0.16f);
                    settings.accentColor = new Color(0.98f, 0.77f, 0.20f);
                    settings.scleraColor = new Color(0.50f, 0.47f, 0.35f);
                    settings.pupilShape = PupilShape.VerticalSlit;
                    settings.minPupil = 0.035f;
                    settings.maxPupil = 0.77f;
                    settings.veins = 0.16f;
                    break;
                case EyeSpecies.Cuttlefish:
                    settings.width = 1.12f;
                    settings.height = 0.91f;
                    settings.depth = 0.88f;
                    settings.irisDiameter = 0.93f;
                    settings.irisColor = new Color(0.54f, 0.31f, 0.12f);
                    settings.accentColor = new Color(0.96f, 0.72f, 0.37f);
                    settings.scleraColor = new Color(0.38f, 0.23f, 0.14f);
                    settings.pupilShape = PupilShape.W;
                    settings.minPupil = 0.065f;
                    settings.maxPupil = 0.65f;
                    settings.flecks = 0.76f;
                    settings.veins = 0.18f;
                    break;
                case EyeSpecies.Dragonfly:
                    settings.irisColor = new Color(0.42f, 0.46f, 0.37f);
                    settings.irisDiameter = 0.61f;
                    settings.minPupil = 0.08f;
                    settings.maxPupil = 0.44f;
                    settings.width = 1.06f;
                    settings.height = 1.12f;
                    settings.depth = 0.87f;
                    settings.accentColor = new Color(0.34f, 0.90f, 0.65f);
                    settings.corneaBulge = 0f;
                    break;
                case EyeSpecies.Alien:
                    settings.irisDiameter = 0.88f;
                    settings.irisColor = new Color(0.24f, 0.09f, 0.53f);
                    settings.accentColor = new Color(0.92f, 0.33f, 0.95f);
                    settings.scleraColor = new Color(0.13f, 0.09f, 0.23f);
                    settings.pupilShape = PupilShape.Star;
                    settings.minPupil = 0.14f;
                    settings.maxPupil = 0.60f;
                    settings.emission = 0.77f;
                    settings.veins = 0.21f;
                    break;
            }
            return settings;
        }

        // Replaying a seed from the same starting design reproduces an individual.
        public void NewIndividual(int newSeed)
        {
            seed = newSeed;
            var random = new System.Random(newSeed);
            if (!lockPalette)
            {
                float shift = (float)random.NextDouble() * 0.5f - 0.25f;
                irisColor = ShiftHue(irisColor, shift);
                accentColor = ShiftHue(accentColor, shift);
                facetColor = ShiftHue(facetColor, shift);
            }
            if (!lockPupil && species != EyeSpecies.Dragonfly)
            {
                pupilShape = (PupilShape)random.Next(4);
                dilatedPupilShape = (PupilShape)random.Next(4);
                minPupil = Mathf.Lerp(0.04f, 0.22f, (float)random.NextDouble());
                maxPupil = Mathf.Lerp(0.52f, 0.82f, (float)random.NextDouble());
            }
            if (!lockFacets && species == EyeSpecies.Dragonfly)
            {
                facetSize = Mathf.Lerp(0.15f, 0.85f, (float)random.NextDouble());
                facetHighlight = Mathf.Lerp(0.32f, 0.93f, (float)random.NextDouble());
            }
        }

        private static Color ShiftHue(Color color, float shift)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            Color result = Color.HSVToRGB(Mathf.Repeat(h + shift, 1f), s, v);
            result.a = color.a;
            return result;
        }
    }
}
