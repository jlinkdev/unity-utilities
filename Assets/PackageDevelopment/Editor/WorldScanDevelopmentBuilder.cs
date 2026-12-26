using jlinkdev.UnityUtilities.WorldScanning;
using jlinkdev.UnityUtilities.WorldScanning.EditableSamples;
using jlinkdev.UnityUtilities.WorldScanning.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace jlinkdev.UnityUtilities.WorldScanning.Development
{
    public static class WorldScanDevelopmentBuilder
    {
        private const string AuthoringRoot = "Assets/PackageSamples/com.jlinkdev.world-scanning/World Scan Demo";

        [MenuItem("Tools/jlinkdev/World Scanning/Rebuild Development Content")]
        public static void BuildAll()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorldScanRangeLook.ApplyEnvironment(scene);

            var ground = Primitive("Survey grid", PrimitiveType.Plane, null, Vector3.zero,
                new Vector3(200f, 1f, 200f), WorldScanRangeLook.GetMaterial("Range Ground"));
            ground.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Material lens = WorldScanRangeLook.GetMaterial("Scan Accent");
            lens.SetColor("_BaseColor", new Color(.8f, .94f, .97f));
            lens.SetColor("_EmissionColor", new Color(3.4f, 5.5f, 6f));
            lens.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            lens.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(lens);

            CreateWallRow();
            var post = CreateSurveyPost(lens);
            CreateDemo(post);
            CreateCamera();
            SampleScenePresentation.Apply(scene, AuthoringRoot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, AuthoringRoot + "/Scenes/World Scan Demo.unity");
            PackageSamplePublisher.Publish(AuthoringRoot);
            Debug.Log("[jlinkdev World Scanning] World Scan Demo rebuilt.");
        }

        private static void CreateWallRow()
        {
            var row = new GameObject("Survey walls").transform;
            var stone = WorldScanRangeLook.GetMaterial("Range Slab");
            var reveal = WorldScanRangeLook.GetMaterial("Reveal Markers");
            var pilot = WorldScanRangeLook.GetMaterial("Scan Accent");

            // Each origin is the near lower-left corner. The increasing intervals open up the distant silhouettes.
            Vector3 corner = new Vector3(-7.15f, 0f, 17.5f);
            float spacing = 6.1f;
            float firstBearing = Mathf.Atan2(corner.x, corner.z) * Mathf.Rad2Deg;
            for (int i = 0; i < 8; i++)
            {
                var wall = new GameObject($"Survey slab {i + 1:00}").transform;
                wall.SetParent(row, false);
                // Keep a narrow sunlit return visible as the slabs recede towards the left of the frame.
                float bearing = Mathf.Atan2(corner.x, corner.z) * Mathf.Rad2Deg;
                wall.SetPositionAndRotation(corner, Quaternion.Euler(0f, -30f + (bearing - firstBearing), 0f));
                Primitive("Graphite panels", PrimitiveType.Cube, wall, new Vector3(3.4f, 4.25f, 1.15f),
                    new Vector3(6.8f, 8.5f, 2.3f), stone);

                if (i < 2)
                {
                    // The flush strip samples the reveal shader. Its adjacent pilot demonstrates a CPU receiver hit.
                    Primitive("Material reveal strip", PrimitiveType.Cube, wall, new Vector3(.16f, .4f, -.005f),
                        new Vector3(.023f, .2f, .012f), reveal);
                    var indicator = Primitive("Receiver pilot", PrimitiveType.Cube, wall, new Vector3(.16f, .69f, -.006f),
                        new Vector3(.044f, .044f, .015f), pilot);
                    indicator.AddComponent<ScanReceiver>();
                    var receiver = new SerializedObject(indicator.AddComponent<WorldScanDemoBeacon>());
                    receiver.FindProperty("beaconRenderer").objectReferenceValue = indicator.GetComponent<Renderer>();
                    receiver.FindProperty("activeColor").colorValue = new Color(.28f, .86f, 1f);
                    receiver.FindProperty("flashDuration").floatValue = 1.5f;
                    receiver.ApplyModifiedPropertiesWithoutUndo();
                }

                corner += new Vector3(-.985f, 0f, 1f) * spacing;
                spacing *= 1.18f;
            }
        }

        private static Transform CreateSurveyPost(Material lens)
        {
            var post = new GameObject("Survey transmitter").transform;
            post.position = new Vector3(2.2f, 0f, 14.2f);
            post.rotation = Quaternion.Euler(0f, -20f, 0f);
            var metal = WorldScanRangeLook.GetMaterial("Range Metal");
            var recess = WorldScanRangeLook.GetMaterial("Range Recess");
            var ceramic = WorldScanRangeLook.GetMaterial("Range Ceramic");
            var brass = WorldScanRangeLook.GetMaterial("Range Amber");

            Primitive("Isolation pad", PrimitiveType.Cube, post, new Vector3(0f, .021f, 0f),
                new Vector3(.59f, .042f, .44f), recess);
            Primitive("Anchor plate", PrimitiveType.Cube, post, new Vector3(0f, .062f, 0f),
                new Vector3(.64f, .052f, .48f), metal);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -.24f : .24f);
                float z = (i < 2 ? -.16f : .16f);
                Primitive("Mount fastener", PrimitiveType.Cylinder, post, new Vector3(x, .10f, z),
                    new Vector3(.046f, .014f, .046f), metal);
            }

            Cylinder("Foot socket", post, .088f, .18f, .2f, recess);
            Cylinder("Brass seat", post, .18f, .20f, .18f, brass);
            Cylinder("Brushed mast", post, .2f, 1.88f, .117f, metal);
            Cylinder("Insulating sleeve", post, 1.83f, 1.91f, .135f, ceramic);
            Cylinder("Lens bezel", post, 1.90f, 1.97f, .157f, metal);
            Primitive("Transmitter lens", PrimitiveType.Sphere, post, new Vector3(0f, 2.015f, 0f),
                new Vector3(.18f, .19f, .18f), lens);
            return post;
        }

        private static void Cylinder(string name, Transform parent, float bottom, float top, float diameter, Material material)
        {
            Primitive(name, PrimitiveType.Cylinder, parent, Vector3.up * ((top + bottom) * .5f),
                new Vector3(diameter, (top - bottom) * .5f, diameter), material);
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 2.2f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            // A shifted, level lens keeps the slab edges upright and places the horizon below the frame centre.
            camera.usePhysicalProperties = true;
            camera.sensorSize = new Vector2(36f, 24f);
            camera.gateFit = Camera.GateFitMode.Vertical;
            camera.focalLength = Camera.FieldOfViewToFocalLength(54f, camera.sensorSize.y);
            camera.lensShift = new Vector2(0f, .098f);
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 800f;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            camera.clearFlags = CameraClearFlags.Skybox;
            var data = camera.GetUniversalAdditionalCameraData();
            data.requiresDepthTexture = true;
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cameraObject.AddComponent<ScanCameraPass>().feature =
                AssetDatabase.LoadAssetAtPath<ScanRendererFeature>(AuthoringRoot + "/Settings/Scan Feature.asset");
            cameraObject.AddComponent<AudioListener>();

            var focus = new GameObject("Orbit pivot").transform;
            focus.position = new Vector3(-.8f, 2.2f, 18f);
            var orbit = new SerializedObject(cameraObject.AddComponent<WorldScanDemoCamera>());
            orbit.FindProperty("focus").objectReferenceValue = focus;
            orbit.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateDemo(Transform post)
        {
            var survey = Profile("Survey Cyan", ScanShape.Sphere, new Color(.62f, .95f, 1f),
                42f, 7f, .008f, 1.35f, .75f);
            var tactical = Profile("Tactical Amber", ScanShape.Sphere, new Color(1f, .48f, .12f),
                35f, 4.5f, .04f, 1.5f, .6f);
            var sweep = Profile("Vertical Systems Sweep", ScanShape.Cylinder, new Color(.66f, .48f, 1f),
                42f, 6.4f, .033f, 2.8f, 1f);

            var origin = new GameObject("Transmitter foot - pulse origin").transform;
            origin.SetParent(post, false);
            origin.localPosition = Vector3.up * .2f;
            var emitter = origin.gameObject.AddComponent<ScanEmitter>();
            emitter.Profile = survey;
            var controller = new SerializedObject(post.gameObject.AddComponent<WorldScanDemoController>());
            controller.FindProperty("emitter").objectReferenceValue = emitter;
            var profiles = controller.FindProperty("profiles");
            profiles.arraySize = 3;
            profiles.GetArrayElementAtIndex(0).objectReferenceValue = survey;
            profiles.GetArrayElementAtIndex(1).objectReferenceValue = tactical;
            profiles.GetArrayElementAtIndex(2).objectReferenceValue = sweep;
            controller.FindProperty("automaticInterval").floatValue = 7.6f;
            controller.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ScanProfile Profile(string name, ScanShape shape, Color color, float range, float duration,
            float bandWidth, float trailLength, float gridSize)
        {
            string path = $"{AuthoringRoot}/Profiles/{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<ScanProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<ScanProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            var serialized = new SerializedObject(profile);
            serialized.FindProperty("shape").enumValueIndex = (int)shape;
            serialized.FindProperty("range").floatValue = range;
            serialized.FindProperty("duration").floatValue = duration;
            serialized.FindProperty("bandWidth").floatValue = bandWidth;
            serialized.FindProperty("bandSoftness").floatValue = bandWidth * .8f;
            serialized.FindProperty("trailLength").floatValue = trailLength;
            serialized.FindProperty("fadeTrailBehindFront").boolValue = true;
            serialized.FindProperty("trailIntensity").floatValue = .002f;
            serialized.FindProperty("emissionIntensity").floatValue = 2.7f;
            serialized.FindProperty("gridCellSize").floatValue = gridSize;
            serialized.FindProperty("gridLineWidth").floatValue = .006f;
            serialized.FindProperty("gridIntensity").floatValue = .028f;
            serialized.FindProperty("gridMajorIntensity").floatValue = .25f;
            serialized.FindProperty("edgeIntensity").floatValue = .25f;
            serialized.FindProperty("noiseStrength").floatValue = .015f;
            serialized.FindProperty("radiusOverLifetime").animationCurveValue = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            serialized.FindProperty("intensityOverLifetime").animationCurveValue = new AnimationCurve(
                new Keyframe(0f, .15f), new Keyframe(.035f, 1f), new Keyframe(.82f, 1f), new Keyframe(1f, 0f));
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            serialized.FindProperty("colorOverLifetime").gradientValue = gradient;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return profile;
        }
    }
}
