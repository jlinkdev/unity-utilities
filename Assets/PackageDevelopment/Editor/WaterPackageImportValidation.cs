using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using jlinkdev.UnityUtilities.WaterSystem;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace jlinkdev.UnityUtilities.WaterSystem.Development
{
    /// <summary>Copy only this script into a clean consumer project's Editor folder to verify UPM sample import.</summary>
    public static class WaterPackageImportValidation
    {
        private const string PackageName = "com.jlinkdev.water-system";
        private const string PackageVersion = "0.1.0";
        private const string PathRecord = "WaterImportedSamplePath.txt";
        private const string ReportFile = "WaterPackageImportValidation.txt";

        /// <summary>First batch invocation. Imported scripts compile before the separate verification invocation.</summary>
        public static void ImportSample()
        {
            var samples = Sample.FindByPackage(PackageName, PackageVersion)
                .Where(item => item.displayName == "Water Laboratory").ToArray();
            if (samples.Length != 1)
                throw new InvalidOperationException($"Expected one Water Laboratory sample in {PackageName}@{PackageVersion}, found {samples.Length}.");
            var sample = samples[0];
            if (!sample.Import(Sample.ImportOptions.OverridePreviousImports | Sample.ImportOptions.HideImportWindow))
                throw new InvalidOperationException("Package Manager did not import Water Laboratory.");
            string path = ProjectRelative(sample.importPath);
            if (!path.StartsWith("Assets/Samples/", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected Package Manager sample destination: " + path);
            File.WriteAllText(PathRecord, path + Environment.NewLine);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Water System] Package Manager imported Water Laboratory into " + path);
        }

        /// <summary>Second batch invocation, after Unity has compiled the imported sample controller.</summary>
        public static void VerifyImportedSample()
        {
            var report = new StringBuilder();
            var errors = new List<string>();
            report.AppendLine("Water System clean consumer sample verification");
            report.AppendLine("Unity: " + Application.unityVersion);
            try
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(WaterBody).Assembly);
                Check(package != null && package.name == PackageName && package.version == PackageVersion,
                    "Installed package identity and version", errors, report);
                if (package != null)
                {
                    report.AppendLine("Package source: " + package.source);
                    report.AppendLine("Package resolved path: " + package.resolvedPath);
                }
                string samplePath = ProjectRelative(File.ReadAllText(PathRecord).Trim());
                Check(samplePath.StartsWith("Assets/Samples/", StringComparison.Ordinal), "UPM sample destination", errors, report);
                string scenePath = samplePath + "/Scenes/Water Laboratory.unity";
                if (!File.Exists(scenePath))
                    throw new FileNotFoundException("Imported sample scene is missing.", scenePath);
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                report.AppendLine("Scene: " + scenePath);
                var components = new List<Component>();
                int missingScripts = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                        missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                    components.AddRange(root.GetComponentsInChildren<Component>(true).Where(item => item != null));
                }
                Check(missingScripts == 0, "No missing MonoBehaviour scripts", errors, report);
                foreach (var component in components)
                    CheckObjectReferences(component, errors);

                var waterBodies = components.OfType<WaterBody>().ToArray();
                Check(waterBodies.Length == 1, "One WaterBody in laboratory", errors, report);
                WaterBody body = waterBodies.FirstOrDefault();
                if (body != null)
                {
                    var serialized = new SerializedObject(body);
                    Check(serialized.FindProperty("profile").objectReferenceValue != null,
                        "WaterBody has a persistent assigned profile", errors, report);
                    body.Rebuild();
                    Check(body.SurfaceMesh != null && body.SurfaceMesh.vertexCount > 0,
                        "WaterBody generates its surface mesh", errors, report);
                    Check(body.SurfaceMaterial != null && body.SurfaceMaterial.shader != null,
                        "WaterBody generates its surface material and shader", errors, report);
                    Check(body.HasSupportedTransform, "WaterBody uses supported transform", errors, report);
                    var patches = body.WallCausticPatches ?? Array.Empty<WaterCausticPatch>();
                    var assigned = new HashSet<WaterCausticPatch>(patches);
                    Check(body.WallCausticsMode == WallCausticsMode.ArtDirected &&
                        patches.Length > 0 && patches.Length <= WaterBody.MaximumWallCausticPatches &&
                        assigned.Count == patches.Length && assigned.SetEquals(components.OfType<WaterCausticPatch>()) &&
                        patches.All(patch => patch != null && patch.isActiveAndEnabled),
                        "Art Directed wall patches are assigned, active and distinct", errors, report);
                    report.AppendLine("Art Directed scene patches: " + patches.Length);
                }
                foreach (string resource in new[] { "WaterSurface", "WaterBoundary", "WaterComposite", "WaterParticles", "WaterReflectedCaustics" })
                {
                    Shader shader = Resources.Load<Shader>(resource);
                    Check(shader != null, "Retained Resources shader: " + resource, errors, report);
                    if (shader != null)
                        report.AppendLine("  " + shader.name + " at " + AssetDatabase.GetAssetPath(shader));
                }

                var controller = components.FirstOrDefault(item => item.GetType().FullName ==
                    "jlinkdev.UnityUtilities.WaterSystem.Samples.WaterLaboratoryController");
                Check(controller != null, "Imported controller resolves without host authoring assembly", errors, report);
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(samplePath + "/Settings/Water Renderer.asset");
                if (controller != null)
                {
                    var serialized = new SerializedObject(controller);
                    Check(serialized.FindProperty("Water").objectReferenceValue == body,
                        "Controller Water reference", errors, report);
                    var camera = serialized.FindProperty("ViewCamera").objectReferenceValue as Camera;
                    Check(camera != null && camera.GetComponent<WaterCamera>() != null,
                        "Controller camera and WaterCamera reference", errors, report);
                    var stations = new[] { "AboveView", "WaterlineView", "BelowView" }
                        .Select(name => serialized.FindProperty(name)?.objectReferenceValue as Transform).ToArray();
                    Check(stations.All(anchor => anchor && anchor.gameObject.scene == scene)
                        && stations.Distinct().Count() == stations.Length
                        && stations[0].position.y > stations[1].position.y && stations[1].position.y > stations[2].position.y,
                        "Three distinct camera stations in descending height order", errors, report);
                    var document = serialized.FindProperty("Document")?.objectReferenceValue as UIDocument;
                    Check(document && document.visualTreeAsset && document.panelSettings,
                        "Station UI document, visual tree, and framework panel", errors, report);
                    if (document && document.visualTreeAsset)
                    {
                        var tree = document.visualTreeAsset.CloneTree();
                        foreach (string id in new[] { "above-station", "waterline-station", "below-station" })
                        {
                            var button = tree.Q<Button>(id);
                            Check(button != null && button.ClassListContains("selected") == (id == "waterline-station"),
                                "Station button and initial selection: " + id, errors, report);
                        }
                    }
                    var presets = serialized.FindProperty("Presets");
                    Check(presets != null && presets.arraySize == 3, "Three profile presets", errors, report);
                    if (presets != null)
                    {
                        for (int i = 0; i < presets.arraySize; i++)
                        {
                            var profile = presets.GetArrayElementAtIndex(i).objectReferenceValue as WaterProfile;
                            Check(profile != null && profile.Waves != null && profile.Waves.Length > 0,
                                "Assigned wave profile " + i, errors, report);
                        }
                    }
                    var props = serialized.FindProperty("FloatingProps");
                    Check(props != null && props.arraySize == 3, "Three floating props", errors, report);
                    if (props != null)
                    {
                        for (int i = 0; i < props.arraySize; i++)
                        {
                            var rigidbody = props.GetArrayElementAtIndex(i).objectReferenceValue as Rigidbody;
                            Check(rigidbody != null && rigidbody.GetComponent<WaterBuoyancy>() != null,
                                "Floating rigidbody and buoyancy " + i, errors, report);
                            if (!rigidbody) continue;
                            var caseMeshes = rigidbody.GetComponentsInChildren<MeshFilter>();
                            Check(caseMeshes.Any(filter => AssetDatabase.GetAssetPath(filter.sharedMesh)
                                == samplePath + "/Models/Buoyancy Case.fbx"), "Imported case mesh " + i, errors, report);
                            var caseMaterials = rigidbody.GetComponentsInChildren<MeshRenderer>()
                                .SelectMany(item => item.sharedMaterials).ToArray();
                            Check(caseMaterials.Length > 0 && caseMaterials.All(material => material && material.shader
                                && material.shader.name != "Hidden/InternalErrorShader"), "Case materials " + i, errors, report);
                        }
                    }
                    if (camera != null)
                    {
                        var local = camera.GetComponent<WaterCameraPass>();
                        Check(local && local.feature && local.feature.isActive, "Camera-local water feature", errors, report);
                        var data = camera.GetComponent<UniversalAdditionalCameraData>();
                        Check(data && data.requiresDepthTexture && data.requiresColorTexture, "Camera requests depth and color", errors, report);
                        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                        if (pipeline && data)
                        {
                            int index = new SerializedObject(data).FindProperty("m_RendererIndex").intValue;
                            Check(index >= 0 && index < pipeline.rendererDataList.Length && pipeline.rendererDataList[index] == rendererData
                                && data.scriptableRenderer == pipeline.GetRenderer(index), "Active camera explicitly selects the imported Water Renderer", errors, report);
                            var other = new GameObject("Default camera verification");
                            try
                            {
                                var otherData = other.AddComponent<Camera>().GetUniversalAdditionalCameraData();
                                Check(otherData.scriptableRenderer == pipeline.GetRenderer(-1), "A second camera inherits the project default renderer", errors, report);
                                var grading = data.volumeTrigger ? data.volumeTrigger.GetComponent<Volume>() : null;
                                Check(grading && data.renderPostProcessing && !grading.transform.IsChildOf(camera.transform)
                                    && (data.volumeLayerMask & (1 << grading.gameObject.layer)) != 0
                                    && (otherData.volumeLayerMask & (1 << grading.gameObject.layer)) == 0,
                                    "Only the Laboratory Camera selects its grading volume", errors, report);
                            }
                            finally { UnityEngine.Object.DestroyImmediate(other); }
                        }
                    }
                }
                var volume = components.OfType<Volume>().FirstOrDefault(item => !item.isGlobal);
                Check(volume && !volume.isGlobal && volume.sharedProfile && volume.TryGetComponent<SphereCollider>(out var bounds)
                    && bounds.isTrigger, "Camera-local grading volume and profile", errors, report);
                if (volume != null && volume.sharedProfile != null)
                {
                    Check(volume.sharedProfile.TryGet<Tonemapping>(out var tonemapping) && tonemapping.mode.value == TonemappingMode.ACES,
                        "ACES tonemapping component", errors, report);
                    Check(volume.sharedProfile.TryGet<Bloom>(out var bloom) && bloom.IsActive(),
                        "Courtyard bloom survives sample import", errors, report);
                }
                Check(rendererData && rendererData.rendererFeatures.Any(feature => feature is ScreenSpaceAmbientOcclusion && feature.isActive),
                    "Courtyard renderer includes ambient occlusion", errors, report);

                var dependencies = AssetDatabase.GetDependencies(scenePath, true);
                const string sharedEnvironment = "Packages/com.jlinkdev.sample-framework/Runtime/Presentation/Environment/";
                Check(dependencies.Contains(sharedEnvironment + "Courtyard Stone/Courtyard Stone.shader"),
                    "Uses the shared courtyard surface shader", errors, report);
                Check(dependencies.Contains(sharedEnvironment + "Amber Sconce.prefab"),
                    "Uses the shared amber sconce", errors, report);
                var markers = components.OfType<Transform>().FirstOrDefault(item => item.name == "Depth markers");
                Check(markers && markers.childCount == 5, "Five underwater depth markers", errors, report);
                if (markers)
                    foreach (Transform marker in markers)
                        Check(HasRecessedEmitter(marker), marker.name + " has a recessed HDR amber strip", errors, report);
                Check(components.OfType<ReflectionProbe>().Any(probe => probe.mode == ReflectionProbeMode.Realtime)
                    && components.OfType<Light>().All(light => light.lightmapBakeType == LightmapBakeType.Realtime),
                    "Realtime courtyard reflections and lights", errors, report);
                var hostDependencies = dependencies.Where(path => path.StartsWith("Assets/PackageDevelopment/", StringComparison.Ordinal)).ToArray();
                Check(hostDependencies.Length == 0, "No host PackageDevelopment asset dependencies", errors, report);
                foreach (string path in hostDependencies) errors.Add("Unexpected host dependency: " + path);
                var outsideSample = dependencies.Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)
                    && !path.StartsWith(samplePath + "/", StringComparison.Ordinal)).ToArray();
                Check(outsideSample.Length == 0, "All Assets dependencies contained in imported sample", errors, report);
                foreach (string path in outsideSample) errors.Add("Asset outside sample: " + path);
                report.AppendLine("Scene component count: " + components.Count);
                report.AppendLine("Scene dependency count: " + dependencies.Length);
            }
            catch (Exception exception)
            {
                errors.Add(exception.ToString());
            }
            report.AppendLine();
            report.AppendLine(errors.Count == 0 ? "PASS" : "FAIL: " + errors.Count + " issue(s)");
            foreach (string error in errors) report.AppendLine("ERROR: " + error);
            report.AppendLine("This verifies import, references, and setup; it does not establish rendering quality or performance.");
            File.WriteAllText(ReportFile, report.ToString());
            if (errors.Count != 0)
                throw new InvalidOperationException("Water Laboratory consumer verification failed. See " + ReportFile + Environment.NewLine + string.Join(Environment.NewLine, errors));
            Debug.Log("[Water System] Clean consumer sample verification passed. " + ReportFile);
        }

        private static bool HasRecessedEmitter(Transform marker)
        {
            var shaft = marker.Find("Dark tile shaft")?.GetComponent<MeshFilter>();
            var diffuser = marker.Find("Recessed amber diffuser")?.GetComponent<MeshFilter>();
            var cap = marker.Find("Cap")?.GetComponent<MeshFilter>();
            if (!shaft || !shaft.sharedMesh || !diffuser || !diffuser.sharedMesh || !cap || !cap.sharedMesh) return false;
            var renderer = diffuser.GetComponent<MeshRenderer>();
            var material = renderer ? renderer.sharedMaterial : null;
            if (!renderer || !renderer.enabled || !material || !EditorUtility.IsPersistent(material)
                || !material.HasProperty("_EmissionColor") || !material.IsKeywordEnabled("_EMISSION")
                || (material.globalIlluminationFlags & MaterialGlobalIlluminationFlags.AnyEmissive) == 0) return false;
            var emission = material.GetColor("_EmissionColor");
            if (emission.r <= 1f || emission.r <= emission.g || emission.g <= emission.b) return false;

            Bounds MarkerBounds(MeshFilter part) => GeometryUtility.CalculateBounds(part.sharedMesh.vertices,
                marker.worldToLocalMatrix * part.transform.localToWorldMatrix);
            var strip = MarkerBounds(diffuser);
            var lower = MarkerBounds(shaft);
            var upper = MarkerBounds(cap);
            bool HasLip(Bounds stone) => stone.min.x < strip.min.x && stone.max.x > strip.max.x
                && stone.min.z < strip.min.z && stone.max.z > strip.max.z;
            return lower.max.y < strip.center.y && upper.min.y > strip.center.y && HasLip(lower) && HasLip(upper);
        }

        private static void CheckObjectReferences(Component component, List<string> errors)
        {
            var serialized = new SerializedObject(component);
            var property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference &&
                    property.objectReferenceValue == null && property.objectReferenceInstanceIDValue != 0)
                    errors.Add($"Unresolved reference: {component.gameObject.name}/{component.GetType().Name}.{property.propertyPath}");
            }
        }

        private static void Check(bool condition, string label, List<string> errors, StringBuilder report)
        {
            report.AppendLine((condition ? "PASS: " : "FAIL: ") + label);
            if (!condition) errors.Add(label);
        }

        private static string ProjectRelative(string path)
        {
            string normalized = path.Replace('\\', '/');
            if (!Path.IsPathRooted(normalized)) return normalized.TrimEnd('/');
            string project = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/').TrimEnd('/') + "/";
            if (!normalized.StartsWith(project, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sample import path is outside the consumer project: " + path);
            return normalized.Substring(project.Length).TrimEnd('/');
        }
    }
}
