using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace jlinkdev.UnityUtilities.WaterSystem.Tests
{
    public sealed class WaterShaderResourceTests
    {
        [TestCase("WaterSurface", "jlinkdev/Water System/Surface")]
        [TestCase("WaterBoundary", "Hidden/jlinkdev/Water System/Boundary")]
        [TestCase("WaterComposite", "Hidden/jlinkdev/Water System/Composite")]
        [TestCase("WaterReflectedCaustics", "Hidden/jlinkdev/Water System/Reflected Caustics")]
        [TestCase("WaterParticles", "jlinkdev/Water System/Particles")]
        public void RequiredShader_IsPackagedAsRuntimeResource(string resource, string shaderName)
        {
            Shader shader = Resources.Load<Shader>(resource);
            Assert.That(shader, Is.Not.Null, resource + " must survive player resource inclusion.");
            Assert.That(shader.name, Is.EqualTo(shaderName));
        }

        [Test]
        public void CausticFocus_HasRefractedDepthSlicesAndAReflectedHeightSlice()
        {
            var texture = Resources.Load<Texture2DArray>("WaterCausticFocus");
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.depth, Is.EqualTo(4));
            Assert.That(texture.width, Is.EqualTo(384));
            Assert.That(texture.height, Is.EqualTo(texture.width));
            Assert.That(texture.mipmapCount, Is.GreaterThan(1));
            Assert.That(texture.isDataSRGB, Is.False);
            Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput),
                "The alpha channel carries the neutral focus used when dispersion is zero.");
        }
    }
}
