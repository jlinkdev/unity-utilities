using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace jlinkdev.UnityUtilities.WorldScanning.Development
{
    internal static class WorldScanRangeLook
    {
        private const string Root = "Assets/PackageSamples/com.jlinkdev.world-scanning/World Scan Demo";

        internal static Material GetMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat")
                ?? throw new InvalidOperationException($"World Scan Demo material is missing: {name}");
        }

        internal static void ApplyEnvironment(Scene scene)
        {
            RenderSettings.skybox = GetMaterial("Range Dawn");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.50f, .58f, .77f);
            RenderSettings.ambientEquatorColor = new Color(.40f, .42f, .51f);
            RenderSettings.ambientGroundColor = new Color(.26f, .25f, .29f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(.39f, .38f, .44f);
            RenderSettings.fogDensity = .006f;

            var sunObject = new GameObject("Low morning sun");
            SceneManager.MoveGameObjectToScene(sunObject, scene);
            // The low side light catches the narrow ends of the slabs and throws their shadows across the floor.
            sunObject.transform.rotation = Quaternion.Euler(8f, 128f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            sun.color = new Color(1f, .59f, .40f);
            sun.intensity = 8.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .92f;
            sun.GetUniversalAdditionalLightData().usePipelineSettings = false;
            sun.shadowBias = .025f;
            sun.shadowNormalBias = .13f;
            RenderSettings.sun = sun;

            var grading = new GameObject("Range grading");
            SceneManager.MoveGameObjectToScene(grading, scene);
            var volume = grading.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(
                $"{Root}/Settings/World Scan Demo Volume Profile.asset");
        }
    }
}
