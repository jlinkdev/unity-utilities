using NUnit.Framework;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JLink.Eyes.Tests
{
    public class EyeDesignTests
    {
        [System.Serializable]
        sealed class SavedDesign
        {
            public int version = 1;
            public EyeSettings design;
        }

        static Vector4 HumanStructure(EyeSettings eye) => new Vector4(eye.cryptRelief, eye.contractionFurrows,
            eye.collaretteProminence, eye.centralPigmentation);

        [TestCase(HumanIrisColorway.SlateBlue, "626D7D", "84837C")]
        [TestCase(HumanIrisColorway.GrayGreen, "838F7F", "989478")]
        [TestCase(HumanIrisColorway.DeepBrown, "422718", "71472C")]
        [TestCase(HumanIrisColorway.Amber, "88683E", "B17B36")]
        [TestCase(HumanIrisColorway.Hazel, "767769", "9F753D")]
        [TestCase(HumanIrisColorway.Chestnut, "78482E", "A66A37")]
        public void HumanColorwayChangesOnlyIrisAndAccentRgbAndSurvivesSaving(HumanIrisColorway colorway, string iris, string accent)
        {
            var original = EyeSettings.Preset(EyeSpecies.Human);
            original.seed = 2701;
            original.cryptRelief = 0.19f;
            original.irisColor.a = 0.31f;
            original.accentColor.a = 0.68f;
            var copy = original.Clone();
            Assert.IsTrue(copy.ApplyHumanColorway(colorway));
            var saved = JsonUtility.FromJson<EyeSettings>(JsonUtility.ToJson(copy));
            Assert.AreEqual(iris, ColorUtility.ToHtmlStringRGB(saved.irisColor));
            Assert.AreEqual(accent, ColorUtility.ToHtmlStringRGB(saved.accentColor));
            Assert.AreEqual(original.irisColor.a, saved.irisColor.a);
            Assert.AreEqual(original.accentColor.a, saved.accentColor.a);
            Assert.IsTrue(saved.TryGetHumanColorway(out var matched));
            Assert.AreEqual(colorway, matched);
            saved.irisColor = original.irisColor;
            saved.accentColor = original.accentColor;
            Assert.AreEqual(JsonUtility.ToJson(original), JsonUtility.ToJson(saved));
        }

        [Test]
        public void NewHumansUseHazelAndLegacyColorsRemainEditable()
        {
            foreach (var eye in new[] { new EyeSettings(), EyeSettings.Preset(EyeSpecies.Human) })
            {
                Assert.IsTrue(eye.TryGetHumanColorway(out var colorway));
                Assert.AreEqual(HumanIrisColorway.Hazel, colorway);
            }
            var legacy = JsonUtility.FromJson<EyeSettings>("{\"species\":0,\"irisColor\":{\"r\":0.42,\"g\":0.46,\"b\":0.37,\"a\":1}," +
                "\"accentColor\":{\"r\":0.65,\"g\":0.44,\"b\":0.24,\"a\":1}}");
            Assert.AreEqual(new Color(0.42f, 0.46f, 0.37f), legacy.irisColor);
            Assert.AreEqual(new Color(0.65f, 0.44f, 0.24f), legacy.accentColor);
            Assert.IsFalse(legacy.TryGetHumanColorway(out _));
            legacy.ApplyHumanColorway(HumanIrisColorway.Amber);
            legacy.accentColor = Color.magenta;
            Assert.IsFalse(legacy.TryGetHumanColorway(out _));
            Assert.AreEqual(Color.magenta, JsonUtility.FromJson<EyeSettings>(JsonUtility.ToJson(legacy)).accentColor);
            var dragonfly = EyeSettings.Preset(EyeSpecies.Dragonfly);
            string previous = JsonUtility.ToJson(dragonfly);
            Assert.IsFalse(dragonfly.ApplyHumanColorway(HumanIrisColorway.Amber));
            Assert.IsFalse(dragonfly.TryGetHumanColorway(out _));
            Assert.AreEqual(previous, JsonUtility.ToJson(dragonfly));
        }

        [Test]
        public void HumanEyeLandmarksVaryBeyondRotationAndRegenerateAfterRelease()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supportsAsyncGPUReadback ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
                Assert.Ignore("Reading the generated eye landmarks requires GPU readback.");
            var root = new GameObject("Human landmarks");
            try
            {
                var eye = AddEye(root);
                var design = EyeSettings.Preset(EyeSpecies.Human);
                design.seed = 137;
                eye.Apply(design, 0);
                var original = ReadLandmarks(eye, out int width);
                // These indices previously selected the same atlas chart. Compare the quantities of
                // crypts and furrows in each radial ring, independent of any angular rotation.
                eye.Apply(design, 3);
                var other = ReadLandmarks(eye, out _);
                Assert.AreEqual(original.Length, other.Length);
                long difference = 0;
                for (int row = 0; row < original.Length; row += width)
                {
                    int cryptDifference = 0, furrowDifference = 0;
                    for (int x = 0; x < width; x++)
                    {
                        int a = original[row + x].a - 128, b = other[row + x].a - 128;
                        cryptDifference += Mathf.Max(a, 0) - Mathf.Max(b, 0);
                        furrowDifference += Mathf.Max(-a, 0) - Mathf.Max(-b, 0);
                    }
                    difference += Mathf.Abs(cryptDifference) + Mathf.Abs(furrowDifference);
                }
                Assert.Greater(difference / (double)original.Length, 0.25, "The two sets of landmarks differ only by rotation.");
                eye.Apply(JsonUtility.FromJson<EyeSettings>(JsonUtility.ToJson(design)), 0);
                Assert.IsTrue(original.SequenceEqual(ReadLandmarks(eye, out _)), "Rebuilding a saved identity changed its landmarks.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Color32[] ReadLandmarks(ProceduralEye eye, out int width)
        {
            var properties = new MaterialPropertyBlock();
            eye.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
            Assert.AreEqual(1f, properties.GetFloat("_HumanPatternCached"));
            var texture = properties.GetTexture("_HumanPatternMap");
            var read = AsyncGPUReadback.Request(texture, 3, TextureFormat.RGBA32);
            read.WaitForCompletion();
            Assert.IsFalse(read.hasError);
            width = read.width;
            return read.GetData<Color32>().ToArray();
        }

        [Test]
        public void LegacyJsonAndLegacyDesignAssetsReceiveHumanIrisDefaults()
        {
            var defaults = new Vector4(0.55f, 0.46f, 0.5f, 0.45f);
            var saved = JsonUtility.FromJson<SavedDesign>("{\"version\":1,\"design\":{\"species\":0,\"seed\":4792,\"irisDiameter\":0.61,\"minPupil\":0.08,\"maxPupil\":0.44}}");
            Assert.AreEqual(defaults, HumanStructure(saved.design), "Legacy player JSON");
            Assert.AreEqual(4792, saved.design.seed);
            Assert.AreEqual(0.61f, saved.design.irisDiameter);
            Assert.AreEqual(0.08f, saved.design.minPupil);
            Assert.AreEqual(0.44f, saved.design.maxPupil);
            saved.design.cryptRelief = saved.design.contractionFurrows = saved.design.collaretteProminence = saved.design.centralPigmentation = 0f;
            var explicitZero = JsonUtility.FromJson<SavedDesign>(JsonUtility.ToJson(saved));
            Assert.AreEqual(Vector4.zero, HumanStructure(explicitZero.design), "Intentionally disabled features must survive saving.");

            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/Legacy Human Iris Test.asset");
            var dummy = ScriptableObject.CreateInstance<EyeDesign>();
            try
            {
                var script = MonoScript.FromScriptableObject(dummy);
                Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out string guid, out long fileId));
                string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n" +
                    "  m_ObjectHideFlags: 0\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n" +
                    $"  m_Script: {{fileID: {fileId}, guid: {guid}, type: 3}}\n" +
                    "  m_Name: Legacy Human Iris Test\n  settings:\n    species: 0\n    seed: 4792\n    irisDiameter: 0.62\n    minPupil: 0.08\n    maxPupil: 0.44\n";
                File.WriteAllText(Path.Combine(Application.dataPath, Path.GetFileName(path)), yaml);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var legacyAsset = AssetDatabase.LoadAssetAtPath<EyeDesign>(path);
                Assert.IsNotNull(legacyAsset);
                Assert.AreEqual(defaults, HumanStructure(legacyAsset.settings), "Legacy serialized EyeDesign");
                Assert.AreEqual(4792, legacyAsset.settings.seed);
                Assert.AreEqual(0.62f, legacyAsset.settings.irisDiameter);
                Assert.AreEqual(0.08f, legacyAsset.settings.minPupil);
                Assert.AreEqual(0.44f, legacyAsset.settings.maxPupil);
            }
            finally
            {
                Object.DestroyImmediate(dummy);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void HumanIrisControlsSurviveCopyAndReseedingAndBindIndependently()
        {
            var original = EyeSettings.Preset(EyeSpecies.Human);
            Assert.AreEqual(0.5f, original.irisDiameter);
            Assert.AreEqual(0.16f, original.minPupil);
            Assert.AreEqual(0.64f, original.maxPupil);
            var copy = original.Clone();
            copy.cryptRelief = 0.12f;
            copy.contractionFurrows = 0.34f;
            copy.collaretteProminence = 0.68f;
            copy.centralPigmentation = 0.93f;
            copy.NewIndividual(5718);
            var expected = new Vector4(0.12f, 0.34f, 0.68f, 0.93f);
            Assert.AreEqual(expected, HumanStructure(copy));
            Assert.AreEqual(new Vector4(0.55f, 0.46f, 0.5f, 0.45f), HumanStructure(original));
            var root = new GameObject("Human iris binding test");
            try
            {
                var eye = AddEye(root);
                eye.Apply(copy, 1);
                var renderer = eye.GetComponent<MeshRenderer>();
                var props = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(props);
                Assert.AreEqual(expected, props.GetVector("_HumanIris"));
                float pattern = props.GetFloat("_EyeSeed");
                var landmarks = props.GetVector("_HumanPatternSeed");
                var traits = props.GetVector("_HumanPatternTraits");
                var morphology = props.GetVector("_HumanPatternMorphology");
                copy.contractionFurrows = 0f;
                copy.ApplyHumanColorway(HumanIrisColorway.SlateBlue);
                eye.Refresh();
                renderer.GetPropertyBlock(props);
                expected.y = 0f;
                Assert.AreEqual(expected, props.GetVector("_HumanIris"));
                Assert.AreEqual(pattern, props.GetFloat("_EyeSeed"));
                Assert.AreEqual(landmarks, props.GetVector("_HumanPatternSeed"));
                Assert.AreEqual(traits, props.GetVector("_HumanPatternTraits"));
                Assert.AreEqual(morphology, props.GetVector("_HumanPatternMorphology"));
            }
            finally { Object.DestroyImmediate(root); }
        }

#if UNITY_EDITOR_WIN
        [Test]
        public void EyeForwardFragmentCompilesWithMainShadowsAndAdditionalLights()
        {
            // The Windows shader compiler previously overflowed its stack when blending two pupil outlines.
            var shader = Resources.Load<Shader>("JLinkEyes/ProceduralEye");
            Assert.IsNotNull(shader);
            var forward = ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(0);
            var result = forward.CompileVariant(UnityEditor.Rendering.ShaderType.Fragment,
                new[] { "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS" },
                UnityEditor.Rendering.ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
            Assert.IsTrue(result.Success, string.Join("\n", result.Messages.Select(message => message.message)));
        }
#endif
        [Test]
        public void NewIndividualPreservesLockedSpeciesTraitsAndSourceDesign()
        {
            var original = EyeSettings.Preset(EyeSpecies.Cuttlefish);
            int originalSeed = original.seed;
            var individual = original.Clone();
            individual.lockPalette = individual.lockPupil = individual.lockFacets = true;
            individual.NewIndividual(originalSeed + 19);
            Assert.AreEqual(originalSeed + 19, individual.seed);
            Assert.AreEqual(originalSeed, original.seed);
            Assert.AreEqual(original.irisColor, individual.irisColor);
            Assert.AreEqual(original.accentColor, individual.accentColor);
            Assert.AreEqual(original.pupilShape, individual.pupilShape);
            Assert.AreEqual(original.facetSize, individual.facetSize);
        }

        [Test]
        public void MatchedEyesKeepDistinctRepeatableMarkingsAcrossDilationAndDesignReassignment()
        {
            var design = ScriptableObject.CreateInstance<EyeDesign>();
            var root = new GameObject("Eye design test");
            try
            {
                design.settings = EyeSettings.Preset(EyeSpecies.Human);
                design.settings.seed = 137;
                var first = AddEye(root);
                var second = AddEye(root);
                first.AssignDesign(design, 0);
                second.AssignDesign(design, 1);
                var renderer = first.GetComponent<MeshRenderer>();
                var mesh = first.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsTrue(mesh && mesh.vertexCount > 0);
                Assert.IsTrue(renderer.sharedMaterial && renderer.sharedMaterial.shader);
                Assert.AreSame(Resources.Load<Shader>("JLinkEyes/ProceduralEye"), renderer.sharedMaterial.shader);
                var stroma = Resources.Load<Texture2D>("JLinkEyes/IrisStroma");
                Assert.IsNotNull(stroma, "Missing the shared iris tissue texture.");
                Assert.AreSame(stroma, renderer.sharedMaterial.GetTexture("_StromaMap"));
                Assert.Greater(stroma.mipmapCount, 1, "Fine iris fibers need mipmaps at a distance.");
                Assert.AreEqual(TextureWrapMode.Repeat, stroma.wrapModeU);
                Assert.AreEqual(TextureWrapMode.Clamp, stroma.wrapModeV);

                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                float firstSeed = properties.GetFloat("_EyeSeed");
                var firstLandmarks = properties.GetVector("_HumanPatternSeed");
                var personTraits = properties.GetVector("_HumanPatternTraits");
                var personMorphology = properties.GetVector("_HumanPatternMorphology");
                Assert.AreNotEqual(Vector4.zero, firstLandmarks);
                Assert.AreNotEqual(Vector4.zero, personTraits);
                // Existing saved people retain their four normalized, 24-bit morphology values.
                Assert.AreEqual(new Vector4(8346062, 10137246, 16445663, 960977) / 16777216f, personMorphology);
                Assert.AreNotEqual(personTraits, personMorphology);
                second.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
                Assert.AreNotEqual(firstSeed, properties.GetFloat("_EyeSeed"));
                Assert.AreNotEqual(firstLandmarks, properties.GetVector("_HumanPatternSeed"));
                Assert.AreEqual(personTraits, properties.GetVector("_HumanPatternTraits"));
                Assert.AreEqual(personMorphology, properties.GetVector("_HumanPatternMorphology"));

                first.SetDilation(0.91f);
                renderer.GetPropertyBlock(properties);
                Assert.That(properties.GetFloat("_Dilation"), Is.EqualTo(0.91f).Within(0.0001f));
                Assert.AreEqual(firstSeed, properties.GetFloat("_EyeSeed"));
                Assert.AreEqual(firstLandmarks, properties.GetVector("_HumanPatternSeed"));
                Assert.AreSame(mesh, first.GetComponent<MeshFilter>().sharedMesh);

                second.AssignDesign(design, 0);
                second.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
                Assert.AreEqual(firstSeed, properties.GetFloat("_EyeSeed"));
                Assert.AreEqual(firstLandmarks, properties.GetVector("_HumanPatternSeed"));
                Assert.AreEqual(personTraits, properties.GetVector("_HumanPatternTraits"));
                Assert.AreEqual(personMorphology, properties.GetVector("_HumanPatternMorphology"));
                var differentPerson = design.settings.Clone();
                differentPerson.NewIndividual(design.settings.seed ^ int.MinValue);
                second.Apply(differentPerson, 0);
                second.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
                Assert.AreNotEqual(firstLandmarks, properties.GetVector("_HumanPatternSeed"));
                Assert.AreNotEqual(personTraits, properties.GetVector("_HumanPatternTraits"));
                var changedMorphology = properties.GetVector("_HumanPatternMorphology");
                for (int i = 0; i < 4; i++)
                    Assert.AreNotEqual(personMorphology[i], changedMorphology[i]);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(design);
            }
        }

        static ProceduralEye AddEye(GameObject root)
        {
            var eye = new GameObject("Eye");
            eye.transform.SetParent(root.transform, false);
            return eye.AddComponent<ProceduralEye>();
        }
    }
}
