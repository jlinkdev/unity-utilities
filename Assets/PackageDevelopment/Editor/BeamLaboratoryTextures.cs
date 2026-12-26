using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace jlinkdev.UnityUtilities.Beams.Development
{
    internal static class BeamLaboratoryTextures
    {
        private const string RecipeRoot = "Assets/PackageDevelopment/Beams";

        public static void Export(string sampleRoot)
        {
            string folder = sampleRoot + "/Textures";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(sampleRoot, "Textures");

            ExportRecipe("Brushed Metal Grain", folder);
            ExportRecipe("Plasma Flow", folder);
        }

        private static void ExportRecipe(string name, string folder)
        {
            string recipePath = $"{RecipeRoot}/{name}.proctex";
            // The Procedural Textures importer evaluates the editable recipe in linear space.
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(recipePath);
            if (source == null)
                throw new InvalidDataException($"Could not load the procedural texture at {recipePath}.");

            string destination = $"{folder}/{name}.png";
            byte[] png = source.EncodeToPNG();
            if (!File.Exists(destination) || !File.ReadAllBytes(destination).SequenceEqual(png))
            {
                File.WriteAllBytes(destination, png);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.SingleChannel;
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            settings.sRGBTexture = false;
            settings.mipmapEnabled = true;
            settings.wrapMode = TextureWrapMode.Repeat;
            settings.filterMode = FilterMode.Trilinear;
            settings.aniso = 4;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            if (AssetDatabase.WriteImportSettingsIfDirty(destination))
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
