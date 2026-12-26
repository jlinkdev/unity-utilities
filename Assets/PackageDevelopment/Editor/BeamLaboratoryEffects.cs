using System;
using System.IO;
using jlinkdev.UnityUtilities.Beams.EditableSamples;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace jlinkdev.UnityUtilities.Beams.Development
{
    internal static class BeamLaboratoryEffects
    {
        private enum Style { TripLaser, MiningPlasma, GoldenTether, BranchingLightning, TractorStream }

        private readonly struct Study
        {
            public readonly Style style;
            public readonly string name;
            public readonly Color light;
            public readonly float width;
            public readonly float spill;

            public Study(Style style, string name, Color light, float width, float spill)
            {
                this.style = style;
                this.name = name;
                this.light = light;
                this.width = width;
                this.spill = spill;
            }
        }

        private static readonly Study[] Studies =
        {
            new Study(Style.TripLaser, "Trip Laser", new Color(1f, .012f, .024f), .0038f, .047f),
            new Study(Style.MiningPlasma, "Mining Plasma", new Color(1.5f, .66f, .065f), .064f, .115f),
            new Study(Style.GoldenTether, "Golden Tether", new Color(1.4f, .79f, .28f), .046f, .078f),
            new Study(Style.BranchingLightning, "Branching Lightning", new Color(.28f, .40f, 1.4f), .023f, .082f),
            new Study(Style.TractorStream, "Tractor Stream", new Color(.014f, .95f, .83f), .042f, .155f)
        };

        public static GameObject[] Create(string sampleRoot, Transform emitter, Transform target)
        {
            foreach (string folder in new[] { "Materials", "Prefabs" })
                if (!AssetDatabase.IsValidFolder(sampleRoot + "/" + folder))
                    AssetDatabase.CreateFolder(sampleRoot, folder);

            string materials = sampleRoot + "/Materials";
            var aperture = RequiredAsset<Shader>(sampleRoot + "/Shaders/Laboratory Aperture.shader");
            var lens = MaterialAt(materials, "Aperture glass", aperture);
            var spill = MaterialAt(materials, "Absorber spill", aperture);
            lens.SetFloat("_Lens", 1f);
            spill.SetFloat("_Lens", 0f);
            var pointGlow = RequiredAsset<Material>("Packages/com.jlinkdev.beams/Runtime/Materials/Endpoint Light.mat");
            float length = Vector3.Distance(emitter.position, target.position);
            var instances = new GameObject[Studies.Length];

            for (int i = 0; i < Studies.Length; i++)
            {
                Study study = Studies[i];
                var root = new GameObject(study.name);
                var localTarget = Child(root.transform, "Beam Target");
                localTarget.localPosition = Vector3.forward * length;
                localTarget.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var sourceProvider = root.AddComponent<TransformBeamEndpoint>();
                var targetProvider = localTarget.gameObject.AddComponent<TransformBeamEndpoint>();
                var path = root.AddComponent<StraightBeamPath>();
                var renderer = root.AddComponent<BeamRibbonRenderer>();
                renderer.VolumeTube = study.style == Style.TractorStream;
                renderer.Width = length * study.width;
                renderer.Color = Color.white;
                renderer.Intensity = study.style == Style.TripLaser ? 2.4f : 1f;
                ConfigureRenderer(root.GetComponent<MeshRenderer>(), BeamMaterial(sampleRoot, study));
                var modifiers = Modifiers(root, study.style, length);
                var beam = root.AddComponent<Beam>();
                beam.Seed = study.style == Style.BranchingLightning ? 181 : 7;
                beam.PathRenderer = study.style == Style.TripLaser ? AddLaserAir(sampleRoot, renderer, length) : renderer;
                beam.PathProvider = path;
                beam.Modifiers = modifiers;
                beam.Source = sourceProvider;
                beam.Target = targetProvider;
                AddEndpoints(beam, study, length, lens, spill, pointGlow);
                beam.Refresh();

                // The asset uses an editable local endpoint. Only the scene instance follows the chamber fixtures.
                string pathToPrefab = sampleRoot + "/Prefabs/" + study.name + ".prefab";
                PrefabUtility.SaveAsPrefabAssetAndConnect(root, pathToPrefab, InteractionMode.AutomatedAction, out bool saved);
                if (!saved) throw new IOException("Could not write beam preset " + pathToPrefab);
                root.transform.SetPositionAndRotation(emitter.position, Quaternion.LookRotation(target.position - emitter.position));
                sourceProvider.Target = emitter;
                targetProvider.Target = target;
                PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sourceProvider);
                PrefabUtility.RecordPrefabInstancePropertyModifications(targetProvider);
                beam.Refresh();
                root.SetActive(study.style == Style.TractorStream);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                instances[i] = root;
            }
            return instances;
        }

        private static BeamRendererGroup AddLaserAir(string sampleRoot, BeamRibbonRenderer core, float length)
        {
            var air = Child(core.transform, "Air scatter").gameObject.AddComponent<BeamRibbonRenderer>();
            air.Width = length * .049f;
            air.Color = Color.white;
            air.Intensity = 1f;
            var shader = RequiredAsset<Shader>(sampleRoot + "/Shaders/Laser Air.shader");
            var material = MaterialAt(sampleRoot + "/Materials", "Trip Laser Air", shader);
            ConfigureRenderer(air.GetComponent<MeshRenderer>(), material);
            var layers = core.gameObject.AddComponent<BeamRendererGroup>();
            layers.Renderers = new BeamPathRenderer[] { core, air };
            return layers;
        }

        private static BeamPathModifier[] Modifiers(GameObject root, Style style, float length)
        {
            if (style == Style.GoldenTether)
            {
                var segments = root.AddComponent<BeamResampleModifier>();
                segments.MaximumSegmentLength = length / 120f;
                var sag = root.AddComponent<BeamSagModifier>();
                var settings = new SerializedObject(sag);
                settings.FindProperty("amount").floatValue = length * .038f;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var followThrough = root.AddComponent<TetherFollowThrough>();
                return new BeamPathModifier[] { segments, sag, followThrough };
            }
            if (style == Style.BranchingLightning)
            {
                // A conducting channel survives several faster restrikes. Its forks have independent lifetimes.
                var segments = root.AddComponent<BeamResampleModifier>();
                segments.MaximumSegmentLength = length / 21f;
                var channel = root.AddComponent<BeamNoiseModifier>();
                var drift = new SerializedObject(channel);
                drift.FindProperty("amplitude").floatValue = length * .065f;
                drift.FindProperty("frequencyPerMeter").floatValue = 4.7f / length;
                drift.FindProperty("octaves").intValue = 2;
                drift.FindProperty("animationSpeed").floatValue = 1.8f;
                drift.ApplyModifiedPropertiesWithoutUndo();
                var forks = root.AddComponent<RestrikingArcForks>();
                var discharge = root.AddComponent<BeamElectricalModifier>();
                var motion = new SerializedObject(discharge);
                motion.FindProperty("subdivisions").intValue = 6;
                motion.FindProperty("detailLayers").intValue = 5;
                motion.FindProperty("amplitude").floatValue = length * .073f;
                motion.FindProperty("roughness").floatValue = .82f;
                motion.FindProperty("restrikeRate").floatValue = 29f;
                motion.FindProperty("transitionFraction").floatValue = .34f;
                motion.ApplyModifiedPropertiesWithoutUndo();
                return new BeamPathModifier[] { segments, channel, forks, discharge };
            }
            return Array.Empty<BeamPathModifier>();
        }

        private static Material BeamMaterial(string sampleRoot, Study study)
        {
            if (study.style == Style.TripLaser)
                return RequiredAsset<Material>("Packages/com.jlinkdev.beams/Runtime/Materials/Trip Laser.mat");
            string materials = sampleRoot + "/Materials";
            if (study.style == Style.BranchingLightning)
            {
                var bolt = MaterialAt(materials, study.name, RequiredAsset<Shader>("Packages/com.jlinkdev.beams/Runtime/Shaders/EnergyBeam.shader"));
                bolt.SetColor("_BaseColor", new Color(.45f, .30f, 2.9f, 1f));
                bolt.SetFloat("_VertexAmplitude", 0f);
                bolt.SetFloat("_CoreWidth", .24f);
                bolt.SetFloat("_CoreIntensity", 6.5f);
                bolt.SetFloat("_HaloIntensity", 1.25f);
                bolt.SetFloat("_EdgePower", 1.0f);
                bolt.SetFloat("_Opacity", .98f);
                bolt.SetFloat("_FlowStrength", .19f);
                bolt.SetFloat("_FlowSpeed", 8.4f);
                bolt.SetFloat("_FlickerStrength", .12f);
                bolt.SetFloat("_FlickerRate", 34f);
                bolt.SetFloat("_EndpointOpacityFalloff", .001f);
                return bolt;
            }
            var field = MaterialAt(materials, study.name, RequiredAsset<Shader>(sampleRoot + "/Shaders/Laboratory Field.shader"));
            int mode = study.style == Style.TractorStream ? 0 : study.style == Style.MiningPlasma ? 1 : 2;
            string[] modes = { "_FIELD_TRACTOR", "_FIELD_PLASMA", "_FIELD_TETHER" };
            field.SetFloat("_Field", mode);
            foreach (string keyword in modes) field.DisableKeyword(keyword);
            field.EnableKeyword(modes[mode]);
            if (study.style == Style.MiningPlasma)
                field.SetTexture("_FlowTex", RequiredAsset<Texture2D>(sampleRoot + "/Textures/Plasma Flow.png"));
            return field;
        }

        private static void AddEndpoints(Beam beam, Study study, float length, Material lens, Material spill, Material pointGlow)
        {
            Transform emitter = Child(beam.transform, "Emitter");
            // The laboratory emitter's machined aperture has a radius of 0.112 m.
            Card(emitter, "Aperture", .224f, .003f, lens, study.light, true);
            PointLight(emitter, "Socket light", .07f, 5f, .065f, study.light);
            Transform target = Child(beam.transform, "Contact light");
            var scatterTint = study.light;
            scatterTint.a = study.style == Style.TractorStream ? .11f : .17f;
            Card(target, "Surface scatter", length * study.spill, .008f, spill, scatterTint, true);
            PointLight(target, "Reflected light", .12f, length * study.spill * .72f, .018f, study.light);
            if (study.style != Style.TractorStream)
            {
                var contactTint = study.light;
                contactTint.a = .55f;
                Card(target, "Contact glow", length * study.spill * .54f, .012f, pointGlow, contactTint, false);
            }
            var visuals = beam.gameObject.AddComponent<BeamEndpointVisuals>();
            var fields = new SerializedObject(visuals);
            fields.FindProperty("beam").objectReferenceValue = beam;
            fields.FindProperty("sourceVisual").objectReferenceValue = emitter;
            fields.FindProperty("targetVisual").objectReferenceValue = target;
            fields.FindProperty("sourceOrientation").enumValueIndex = (int)BeamEndpointOrientation.EndpointForward;
            fields.FindProperty("targetOrientation").enumValueIndex = (int)BeamEndpointOrientation.EndpointForward;
            fields.ApplyModifiedPropertiesWithoutUndo();
            visuals.Refresh();
        }

        private static void PointLight(Transform parent, string name, float offset, float range, float intensity, Color color)
        {
            Transform anchor = Child(parent, name);
            anchor.localPosition = Vector3.forward * offset;
            var light = anchor.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.color = color / Mathf.Max(1f, color.maxColorComponent);
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private static void Card(Transform parent, string name, float diameter, float offset, Material material, Color tint, bool surface)
        {
            var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(card.GetComponent<Collider>());
            card.name = name;
            card.transform.SetParent(parent, false);
            card.transform.localPosition = Vector3.forward * offset;
            card.transform.localScale = Vector3.one * diameter;
            ConfigureRenderer(card.GetComponent<MeshRenderer>(), material);
            var accent = card.AddComponent<BeamAccentTint>();
            accent.surface = surface;
            accent.tint = tint;
            accent.Apply();
        }

        private static void ConfigureRenderer(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static T RequiredAsset<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("Beam Laboratory needs " + path);
            return asset;
        }

        private static Material MaterialAt(string folder, string name, Shader shader)
        {
            string path = folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
