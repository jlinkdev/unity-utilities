using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace jlinkdev.UnityUtilities.WaterSystem.EditableSamples
{
    /// <summary>Keeps this camera's native URP renderer override bound to the same asset across quality levels.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera), typeof(UniversalAdditionalCameraData))]
    public sealed class WaterLaboratoryRenderer : MonoBehaviour
    {
        public UniversalRendererData RendererOverride;

        private void OnEnable()
        {
            RenderPipelineManager.activeRenderPipelineAssetChanged += OnPipelineChanged;
            ApplyRenderer(GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset);
        }

        private void OnDisable() => RenderPipelineManager.activeRenderPipelineAssetChanged -= OnPipelineChanged;

        private void OnPipelineChanged(RenderPipelineAsset previous, RenderPipelineAsset current) =>
            ApplyRenderer(current as UniversalRenderPipelineAsset);

        public void ApplyRenderer(UniversalRenderPipelineAsset pipeline)
        {
            if (TryGetComponent<UniversalAdditionalCameraData>(out var cameraData))
                cameraData.SetRenderer(FindRendererIndex(pipeline, RendererOverride));
        }

        public static int FindRendererIndex(UniversalRenderPipelineAsset pipeline, UniversalRendererData renderer)
        {
            if (!pipeline || !renderer) return -1;
            var choices = pipeline.rendererDataList;
            for (int i = 0; i < choices.Length; i++)
                if (choices[i] == renderer) return i;
            return -1;
        }
    }
}
