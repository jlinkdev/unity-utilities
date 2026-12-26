using System.IO;
using jlinkdev.UnityUtilities.WaterSystem;
using jlinkdev.UnityUtilities.WaterSystem.Editor;
using jlinkdev.UnityUtilities.WaterSystem.EditableSamples;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace jlinkdev.UnityUtilities.WaterSystem.Development
{
    /// <summary>Host-only authoring utility. Never changes Graphics or Quality project settings.</summary>
    public static class WaterSystemDevelopmentBuilder
    {
        public const string Root = "Assets/PackageSamples/com.jlinkdev.water-system/Water Laboratory";

        [MenuItem("Tools/jlinkdev/Water System/Rebuild Water Laboratory (Development)")]
        public static void BuildAll()
        {
            EnsureFolder(Root + "/Materials");
            EnsureFolder(Root + "/Profiles");
            EnsureFolder(Root + "/Settings");
            EnsureFolder(Root + "/Scenes");
            var renderer = LoadOrCreate<UniversalRendererData>(Root + "/Settings/Water Renderer.asset");
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            bool found = false;
            foreach (var item in renderer.rendererFeatures)
                if (item is WaterRendererFeature) found = true;
            if (!found)
            {
                var feature = ScriptableObject.CreateInstance<WaterRendererFeature>();
                feature.name = "Water Renderer Feature";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
                feature.Create();
                EditorUtility.SetDirty(feature);
            }
            ConfigureAmbientOcclusion(renderer);
            WaterSystemSetup.SynchronizeFeatureMap(renderer);
            // Forward rendering and an intermediate color target are the baseline sample configuration.
            var serializedRenderer = new SerializedObject(renderer);
            var intermediate = serializedRenderer.FindProperty("m_IntermediateTextureMode");
            if (intermediate != null) intermediate.intValue = 1;
            serializedRenderer.ApplyModifiedPropertiesWithoutUndo();
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            string pipelinePath = Root + "/Settings/Water Pipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "Water Pipeline";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsCameraOpaqueTexture = true;
            pipeline.msaaSampleCount = 1;
            pipeline.supportsHDR = true;
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            pipeline.renderScale = 1f;
            pipeline.maxAdditionalLightsCount = 8;
            pipeline.shadowDistance = 27f;
            pipeline.shadowCascadeCount = 2;
            pipeline.cascade2Split = .42f;
            var pipelineSettings = new SerializedObject(pipeline);
            pipelineSettings.FindProperty("m_SoftShadowsSupported").boolValue = true;
            pipelineSettings.FindProperty("m_ReflectionProbeBoxProjection").boolValue = true;
            pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            var profiles = new WaterProfile[3];
            for (int i = 0; i < profiles.Length; i++)
            {
                string name = ((WaterSystemSetup.WaterPreset)i).ToString();
                profiles[i] = LoadOrCreate<WaterProfile>(Root + "/Profiles/" + name + " Water.asset");
                WaterSystemSetup.ApplyPreset(profiles[i], (WaterSystemSetup.WaterPreset)i);
                EditorUtility.SetDirty(profiles[i]);
            }
            // Short, crossing ripples break up the reflection of the overhead fins in the sheltered basin.
            var pool = profiles[0];
            pool.Waves = new[] {
                new WaveSettings(34f, .044f, 3.8f, .60f, .2f),
                new WaveSettings(127f, .029f, 1.9f, .43f, 1.6f),
                new WaveSettings(16f, .017f, 1.05f, .32f, .8f),
                new WaveSettings(72f, .009f, .71f, .28f, 2.1f)
            };
            pool.DetailNormalStrength = .16f;
            pool.CausticsScale = 3.05f;
            pool.CausticsStrength = .88f;
            pool.CausticsSpeed = .38f;
            pool.ReflectedCausticsStrength = .16f;
            pool.ReflectedCausticsHeight = 6.5f;
            pool.FogColor = new Color(.18f, .546f, .576f);
            pool.Absorption = new Vector3(.105f, .030f, .025f);
            pool.Density = .14f;
            pool.DepthDependentScattering = true;
            pool.WaterlineWidth = 2.8f;
            pool.WaterlineStrength = .5f;
            pool.FoamWidth = .12f;
            pool.FoamStrength = .42f;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Water Laboratory";
            WaterLaboratoryCourtyard.Build();
            var volumeProfile = LoadOrCreate<VolumeProfile>(Root + "/Settings/Laboratory Grading.asset");
            var toneMapping = VolumeComponent<Tonemapping>(volumeProfile);
            toneMapping.mode.Override(TonemappingMode.ACES);
            var colorAdjustments = VolumeComponent<ColorAdjustments>(volumeProfile);
            colorAdjustments.postExposure.Override(-0.2f);
            var bloom = VolumeComponent<Bloom>(volumeProfile);
            bloom.intensity.Override(.10f);
            bloom.threshold.Override(.92f);
            bloom.scatter.Override(.58f);
            EditorUtility.SetDirty(toneMapping);
            EditorUtility.SetDirty(colorAdjustments);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(volumeProfile);
            var waterObject = new GameObject("Water Body");
            waterObject.transform.position = WaterLaboratoryCourtyard.CourtyardCenter;
            var water = waterObject.AddComponent<WaterBody>();
            water.gameObject.layer = WaterLaboratoryCourtyard.WaterLayer;
            water.Profile = profiles[0];
            water.Size = new Vector2(26f, 26f);
            water.Depth = 5f;
            water.Resolution = 160;
            WaterLaboratoryCourtyard.PlaceWallCaustics(water);
            water.Rebuild();
            var floating = WaterLaboratoryCourtyard.PlaceCases(water);
            var stations = new GameObject("Camera Stations").transform;
            var above = Station(stations, "Above", new Vector3(.15f, 1.65f, -8.85f), 13f);
            var waterline = Station(stations, "Waterline", new Vector3(0f, 0f, -8f), 4f);
            var below = Station(stations, "Below", new Vector3(-.1f, -1.45f, -8.35f), -8f);
            var camera = new GameObject("Laboratory Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetPositionAndRotation(waterline.position, waterline.rotation);
            camera.nearClipPlane = .22f;
            // All three stations fit inside 27 m. URP also uses the far clip to bound this camera's shadow coverage.
            camera.farClipPlane = 27f;
            camera.fieldOfView = 56f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            var cameraRenderer = camera.gameObject.AddComponent<WaterLaboratoryRenderer>();
            cameraRenderer.RendererOverride = renderer;
            WaterLaboratoryRendererSetup.ConfigureCamera(cameraRenderer);
            var grading = new GameObject("Laboratory Color Grading");
            grading.transform.SetParent(stations, false);
            grading.layer = WaterLaboratoryCourtyard.WaterLayer;
            var bounds = grading.AddComponent<SphereCollider>();
            bounds.isTrigger = true;
            bounds.radius = .05f;
            var volume = grading.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.sharedProfile = volumeProfile;
            cameraData.volumeLayerMask = 1 << grading.layer;
            // A fixed trigger keeps the grade at full weight throughout camera moves, even with physics paused.
            cameraData.volumeTrigger = grading.transform;
            cameraData.requiresDepthTexture = true;
            cameraData.requiresColorTexture = true;
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            camera.gameObject.AddComponent<WaterCamera>().BodyOverride = water;
            var particles = new GameObject("Suspended Water Particles").AddComponent<WaterParticles>();
            particles.gameObject.layer = WaterLaboratoryCourtyard.WaterLayer;
            particles.BodyOverride = water;
            particles.FollowTarget = camera.transform;
            var laboratory = new GameObject("Water Laboratory Controls").AddComponent<WaterLaboratoryController>();
            laboratory.Water = water;
            laboratory.ViewCamera = camera;
            camera.gameObject.AddComponent<WaterCameraPass>().feature =
                (WaterRendererFeature)renderer.rendererFeatures.Find(item => item is WaterRendererFeature);
            camera.allowMSAA = false;
            laboratory.Presets = profiles;
            laboratory.FloatingProps = floating;
            laboratory.AboveView = above;
            laboratory.WaterlineView = waterline;
            laboratory.BelowView = below;
            SampleScenePresentation.Apply(scene, Root);
            laboratory.Document = GameObject.Find("Sample Identity").GetComponent<UIDocument>();
            // Renderer indices belong to the active project. Ship the asset reference, then resolve the native slot on open.
            cameraData.SetRenderer(-1);
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/Water Laboratory.unity");
            cameraRenderer.ApplyRenderer(GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            PackageSamplePublisher.Publish(Root);
            Debug.Log("[Water System] Water Laboratory built and published. Project Graphics and Quality settings were not changed.");
        }

        private static void ConfigureAmbientOcclusion(UniversalRendererData renderer)
        {
            var occlusion = renderer.rendererFeatures.Find(item => item is ScreenSpaceAmbientOcclusion) as ScreenSpaceAmbientOcclusion;
            if (!occlusion)
            {
                occlusion = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                occlusion.name = "Courtyard Contact Shadows";
                AssetDatabase.AddObjectToAsset(occlusion, renderer);
                renderer.rendererFeatures.Add(occlusion);
            }
            // URP exposes these settings to its inspector through serialized fields.
            var feature = new SerializedObject(occlusion);
            var settings = feature.FindProperty("m_Settings");
            settings.FindPropertyRelative("AOMethod").enumValueIndex = 1; // Interleaved gradient
            settings.FindPropertyRelative("Source").enumValueIndex = 0; // Reconstruct normals from depth
            settings.FindPropertyRelative("NormalSamples").enumValueIndex = 2; // High
            settings.FindPropertyRelative("Samples").enumValueIndex = 0; // High
            settings.FindPropertyRelative("BlurQuality").enumValueIndex = 0; // Bilateral
            settings.FindPropertyRelative("Downsample").boolValue = false;
            settings.FindPropertyRelative("AfterOpaque").boolValue = true;
            settings.FindPropertyRelative("Intensity").floatValue = .55f;
            settings.FindPropertyRelative("Radius").floatValue = .16f;
            settings.FindPropertyRelative("Falloff").floatValue = 32f;
            feature.ApplyModifiedPropertiesWithoutUndo();
            occlusion.SetActive(true);
            occlusion.Create();
            EditorUtility.SetDirty(occlusion);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T VolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var component)) return component;
            component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Transform Station(Transform parent, string name, Vector3 position, float pitch)
        {
            var station = new GameObject(name).transform;
            station.SetParent(parent, false);
            station.SetLocalPositionAndRotation(position, Quaternion.Euler(pitch, 0f, 0f));
            return station;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

    }
}
