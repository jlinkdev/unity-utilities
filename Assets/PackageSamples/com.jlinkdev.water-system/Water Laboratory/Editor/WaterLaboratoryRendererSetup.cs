using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace jlinkdev.UnityUtilities.WaterSystem.EditableSamples
{
    public sealed class WaterLaboratoryRendererSetup : BuildPlayerProcessor
    {
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            ScheduleRefresh();
            RenderPipelineManager.activeRenderPipelineAssetChanged += (previous, current) => ScheduleRefresh();
            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var camera in root.GetComponentsInChildren<WaterLaboratoryRenderer>(true))
                        ConfigureCamera(camera);
            };
        }

        private static void ScheduleRefresh()
        {
            EditorApplication.delayCall -= ConfigureOpenCameras;
            EditorApplication.delayCall += ConfigureOpenCameras;
        }

        private static void ConfigureOpenCameras()
        {
            foreach (var camera in UnityEngine.Object.FindObjectsByType<WaterLaboratoryRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                ConfigureCamera(camera);
        }

        public static void ConfigureCamera(WaterLaboratoryRenderer camera)
        {
            if (!camera.RendererOverride) return;
            RegisterForQualityLevels(camera.RendererOverride);
            camera.ApplyRenderer(GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset);
        }

        public override void PrepareForBuild(BuildPlayerContext context)
        {
            // The sample publisher remaps this asset GUID when projecting the editable sample into the package.
            string path = AssetDatabase.GUIDToAssetPath("47740536491c6ef02bb58e395d3b847d");
            var scenes = context.BuildPlayerOptions.scenes;
            if (string.IsNullOrEmpty(path) || scenes == null || Array.IndexOf(AssetDatabase.GetDependencies(scenes), path) < 0)
                return;
            RegisterForQualityLevels(AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path));
        }

        private static void RegisterForQualityLevels(UniversalRendererData renderer)
        {
            Register(GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset, renderer);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                Register(QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset, renderer);
        }

        private static void Register(UniversalRenderPipelineAsset pipeline, UniversalRendererData renderer)
        {
            if (!pipeline || !renderer || WaterLaboratoryRenderer.FindRendererIndex(pipeline, renderer) >= 0) return;
            if (!AssetDatabase.IsOpenForEdit(pipeline))
            {
                Debug.LogWarning($"Water Laboratory needs an additional renderer slot in the read-only asset {pipeline.name}.", pipeline);
                return;
            }
            using var settings = new SerializedObject(pipeline);
            var list = settings.FindProperty("m_RendererDataList");
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            list.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(pipeline);
        }
    }
}
