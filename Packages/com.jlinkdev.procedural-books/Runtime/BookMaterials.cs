using UnityEngine;
using UnityEngine.Rendering;

namespace JLink.Books
{
    public static class BookMaterials
    {
        public static Material Create(string name, Color color)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            // URP's defaultMaterial comes from editor-only resources. Keep a lit material
            // and its foil/normal shader variant in the built player.
            bool universal = pipeline && pipeline.GetType().Name == "UniversalRenderPipelineAsset";
            var source = universal ? Resources.Load<Material>("JLinkBooks/Universal Book Surface") :
                pipeline ? pipeline.defaultMaterial : null;
            if (!source) source = Resources.Load<Material>("JLinkBooks/Book Surface");
            var material = new Material(source) { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (!pipeline || universal)
            {
                material.DisableKeyword("_NORMALMAP");
                material.DisableKeyword("_METALLICGLOSSMAP");
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
            }
            material.color = color;
            return material;
        }
    }
}
