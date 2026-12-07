using System.IO;
using System.Threading.Tasks;
using JLink.ProceduralTextures;
using UnityEditor;
using UnityEngine;

namespace JLink.Development
{
    internal static class EyeStromaBaker
    {
        const int Width = 2048, Height = 512;
        const string AssetPath = "Packages/com.jlinkdev.procedural-eyes/Runtime/Resources/JLinkEyes/IrisStroma.png";

        [MenuItem("Assets/jlinkdev/Bake Eye Stroma")]
        static void Bake()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false, true);
            try
            {
                texture.SetPixels32(BuildPixels());
                texture.Apply(false);
                File.WriteAllBytes(AssetPath, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
            }
            finally { Object.DestroyImmediate(texture); }
        }

        // U wraps around the pupil; V runs from the pupil edge to the limbus.
        // All color and anatomical landmarks are supplied by the eye material.
        internal static Color32[] BuildPixels()
        {
            var flow = Field("fbm", 30, 4, 1751);
            var separation = Field("directional-noise", 13, 9, 91, 7);
            var strands = Field("directional-noise", 23, 7, 5401, 8);
            var companions = Field("directional-noise", 19, 9, 4307, 7);
            var bundles = Field("ridged", 52, 5, 611);
            var crypts = Field("worley", 35, 4, 411);
            var pigment = Field("fbm", 29, 3, 1303);
            var pixels = new Color32[Width * Height];
            Parallel.For(0, Height, y => {
                float v = (y + .5f) / Height;
                for (int x = 0; x < Width; x++)
                {
                    float u = (x + .5f) / Width;
                    float bend = flow.Sample(u, v);
                    float branch = separation.Sample(u + .006f * bend, v);
                    float angle = u + .018f * (bend - .5f);
                    float loose = angle + .009f * (branch - .5f);
                    float band = bundles.Sample(angle, v);
                    float cell = crypts.Sample(loose, v);
                    float solid = Smooth(.12f, .57f, cell + .10f * (bend - .5f));
                    float a = strands.Sample(loose, v);
                    float b = companions.Sample(angle - .005f * (branch - .5f), v);
                    float gate = Smooth(.29f, .68f, branch);
                    // Narrow neighboring isocontours separate and reunite as the noise ridges turn.
                    float cord = Ridge(a - .48f, .055f) * (.5f + .5f * gate);
                    float thread = Ridge(a - .56f, .025f) * (.52f + .33f * gate);
                    float crossing = Ridge(b - .47f, .043f) * (.32f + .58f * (1 - gate));
                    float fibers = Mathf.Max(cord, Mathf.Max(thread, crossing)) * (.29f + .71f * solid);
                    float relief = .09f + .88f * solid * (.25f + .58f * band + .17f * fibers);
                    float mottling = pigment.Sample(angle, v);
                    pixels[x + y * Width] = new Color32(Byte(fibers),
                        Byte(relief), Byte(.5f + 1.8f * (mottling - .5f) + .26f * (bend - .5f)), 255);
                }
            });
            return pixels;
        }

        static TextureField Field(string generator, int x, int y, int seed, int stretch = 1)
        {
            return new TextureField(new TextureRecipe {
                width = Width, height = Height, generator = generator,
                cellsX = x, cellsY = y, seed = seed, seamlessX = true, seamlessY = false,
                alongU = false, stretch = stretch, basis = NoiseBasis.Perlin,
                octaves = 3, persistence = .46f, lacunarity = 2
            });
        }

        static float Smooth(float low, float high, float value)
        {
            float t = Mathf.Clamp01((value - low) / (high - low));
            return t * t * (3 - 2 * t);
        }

        static float Ridge(float distance, float width)
        {
            return 1 - Smooth(.13f, 1f, Mathf.Abs(distance) / width);
        }

        static byte Byte(float value) => (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(value));
    }
}
