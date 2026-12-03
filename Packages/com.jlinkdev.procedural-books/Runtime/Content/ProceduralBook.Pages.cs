using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    public partial class ProceduralBook
    {
        // A five-sheet turn and its resting stacks fit well inside this window.
        const int PageCacheCapacity = 32;
        // About 64 MiB including readable CPU copies and GPU mip chains.
        const int PageCacheTexels = 6 * 1024 * 1024;
        int cachedTexels;
        BookTypesetting typesetter = new BookTypesetting();
        readonly Dictionary<int, Material> pageMaterials = new Dictionary<int, Material>();
        readonly LinkedList<int> recentPages = new LinkedList<int>();
        readonly Dictionary<int,Texture2D> suppliedImages = new Dictionary<int,Texture2D>();
        readonly HashSet<Material> visiblePageSlots = new HashSet<Material>();
        readonly List<Material> rendererSlots = new List<Material>();

        public Material PageMaterial(int number)
        {
            number = Mathf.Clamp(number,0,recipe.leafCount*2+1);
            var content = recipe.content;
            suppliedImages.TryGetValue(number,out var supplied);
            // Unprinted leaves and identical stationery share one material per layout.
            int key = number;
            bool endpaper = number == 0 || number == recipe.leafCount*2+1;
            bool uniquePrint = !endpaper && content != null &&
                (content.textMode == BookTextMode.Decorative && content.printDensity > 0 ||
                 BookTypesetting.HasManuscript(content) && number >= Mathf.Max(1,content.readingStartPage));
            if (!supplied && (content == null || (!content.showPageNumbers && content.FindPage(number) == null &&
                content.FindRange(number) == null && content.FindSpread(number) == null &&
                !uniquePrint && string.IsNullOrEmpty(content.title) && string.IsNullOrEmpty(content.body))))
            {
                key = -1 - (int)(endpaper || content == null ? BookPageLayout.Blank : content.layout);
            }
            if (pageMaterials.TryGetValue(key,out var cached))
            {
                var node = recentPages.Find(key);
                if (node != recentPages.First) { recentPages.Remove(node); recentPages.AddFirst(node); }
                return cached;
            }
            var texture = BookPagePrinter.Print(recipe,number,supplied,typesetter);
            var material = recipe.paperMaterial ? new Material(recipe.paperMaterial) {
                name=texture.name, hideFlags=HideFlags.HideAndDontSave, color=Color.white
            } : BookMaterials.Create(texture.name,Color.white);
            material.mainTexture = texture;
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
            pageMaterials.Add(key,material);
            recentPages.AddFirst(key);
            cachedTexels += texture.width*texture.height;
            if (recentPages.Count > PageCacheCapacity || cachedTexels > PageCacheTexels)
            {
                // A previewer can request arbitrary pages while the physical book stays idle.
                // Retain every material still assigned to a visible mesh.
                visiblePageSlots.Clear();
                foreach (var part in GeneratedParts)
                {
                    if (!part || !part.gameObject.activeSelf || !part.TryGetComponent<Renderer>(out var renderer)) continue;
                    renderer.GetSharedMaterials(rendererSlots);
                    foreach (var slot in rendererSlots) visiblePageSlots.Add(slot);
                }
                var node = recentPages.Last;
                // A turning sheet or spread requests its two faces before binding either.
                while (node != null && node != recentPages.First && node != recentPages.First.Next &&
                    (recentPages.Count > PageCacheCapacity || cachedTexels > PageCacheTexels))
                {
                    int oldest = node.Value;
                    var previous = node.Previous;
                    var entry = pageMaterials[oldest];
                    if (!visiblePageSlots.Contains(entry))
                    {
                        cachedTexels -= entry.mainTexture.width*entry.mainTexture.height;
                        recentPages.Remove(node);
                        ReleasePage(entry);
                        pageMaterials.Remove(oldest);
                    }
                    node = previous;
                }
            }
            return material;
        }

        public bool TurnToBookmark(string name)
        {
            int number = recipe.content?.FindBookmark(name) ?? -1;
            return number >= 0 && TurnToPage(number);
        }

        /// <summary>Supply an image for a numbered face, or clear it with null. The caller owns the source image.</summary>
        public void SetPageImage(int number,Texture2D image)
        {
            if (number < 0 || number > recipe.leafCount*2+1) throw new ArgumentOutOfRangeException(nameof(number));
            if (image) suppliedImages[number] = image;
            else suppliedImages.Remove(number);
            RefreshPageContent();
        }

        void ReleasePageMaterials()
        {
            foreach (var material in pageMaterials.Values) ReleasePage(material);
            pageMaterials.Clear();
            recentPages.Clear();
            visiblePageSlots.Clear();
            rendererSlots.Clear();
            cachedTexels = 0;
            typesetter = new BookTypesetting();
        }

        static void ReleasePage(Material material)
        {
            if (!material) return;
            if (Application.isPlaying) { Destroy(material.mainTexture); Destroy(material); }
            else { DestroyImmediate(material.mainTexture); DestroyImmediate(material); }
        }
    }
}
