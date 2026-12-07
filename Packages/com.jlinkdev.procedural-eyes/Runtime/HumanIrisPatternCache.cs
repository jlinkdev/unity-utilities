using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JLink.Eyes
{
    // Only live Human eyes own maps. Multiple renderers of the same saved eye share one bake.
    internal static class HumanIrisPatternCache
    {
        private sealed class Entry
        {
            public RenderTexture map;
            public int owners;
        }

        private static readonly Dictionary<(int personSeed, int eyeIndex), Entry> maps = new();
        private static readonly int seedProperty = Shader.PropertyToID("_HumanPatternSeed");
        private static readonly int traitsProperty = Shader.PropertyToID("_HumanPatternTraits");
        private static readonly int morphologyProperty = Shader.PropertyToID("_HumanPatternMorphology");
        private static Material baker;

        internal static Texture Acquire(int personSeed, int eyeIndex, Vector4 eyeSeed, Vector4 personTraits,
            Vector4 personMorphology)
        {
            var key = (personSeed, eyeIndex);
            if (maps.TryGetValue(key, out var entry))
            {
                if (entry.map && entry.map.IsCreated())
                {
                    entry.owners++;
                    return entry.map;
                }
                maps.Remove(key);
                DestroyResource(entry.map);
            }

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32)) return null;
            if (!baker)
            {
                var shader = Resources.Load<Shader>("JLinkEyes/BakeHumanIrisPattern");
                if (!shader || !shader.isSupported) return null;
                baker = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            int width = Mathf.Min(2048, SystemInfo.maxTextureSize);
            var map = new RenderTexture(width, width / 4, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                name = $"Human iris {personSeed}/{eyeIndex}",
                hideFlags = HideFlags.HideAndDontSave,
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp
            };

            var previousTarget = RenderTexture.active;
            bool previousSrgb = GL.sRGBWrite;
            bool baked = false;
            try
            {
                if (!map.Create()) return null;
                GL.sRGBWrite = false; // The four channels are anatomical data, including a signed relief mask.
                baker.SetVector(seedProperty, eyeSeed);
                baker.SetVector(traitsProperty, personTraits);
                baker.SetVector(morphologyProperty, personMorphology);
                Graphics.Blit(Texture2D.blackTexture, map, baker, 0);
                map.GenerateMips();
                maps.Add(key, new Entry { map = map, owners = 1 });
                baked = true;
                return map;
            }
            catch (UnityException)
            {
                // A lost or unavailable render target can still use the same surface generator directly.
                return null;
            }
            finally
            {
                RenderTexture.active = previousTarget;
                GL.sRGBWrite = previousSrgb;
                if (!baked)
                {
                    DestroyResource(map);
                    if (maps.Count == 0)
                    {
                        DestroyResource(baker);
                        baker = null;
                    }
                }
            }
        }

        internal static void Release(int personSeed, int eyeIndex, Texture acquired)
        {
            var key = (personSeed, eyeIndex);
            if (!maps.TryGetValue(key, out var entry) || !ReferenceEquals(entry.map, acquired)) return;
            if (--entry.owners > 0) return;
            maps.Remove(key);
            DestroyResource(entry.map);
            if (maps.Count == 0)
            {
                DestroyResource(baker);
                baker = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            foreach (var entry in maps.Values) DestroyResource(entry.map);
            maps.Clear();
            DestroyResource(baker);
            baker = null;
        }

        private static void DestroyResource(Object resource)
        {
            if (!resource) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }
    }
}
