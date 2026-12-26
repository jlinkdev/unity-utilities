using UnityEngine;

namespace jlinkdev.UnityUtilities.Beams.EditableSamples
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class BeamLaboratoryFloorShadows : MonoBehaviour
    {
        private static readonly int EmitterShadow = Shader.PropertyToID("_EmitterShadow");
        private static readonly int AbsorberShadow = Shader.PropertyToID("_AbsorberShadow");
        private static readonly int ShadowDensity = Shader.PropertyToID("_ShadowDensity");

        [SerializeField] private Transform emitter;
        [SerializeField] private Transform absorber;
        [SerializeField] private Vector3 emitterAtRest;
        [SerializeField] private Vector3 absorberAtRest;

        private MeshRenderer floor;
        private MaterialPropertyBlock properties;
        private Vector4 emitterEllipse;
        private Vector4 absorberEllipse;

        public void SetFixtures(Transform emitterBody, Transform absorberBody)
        {
            emitter = emitterBody;
            absorber = absorberBody;
            Vector3 planeHeight = Vector3.up * transform.position.y;
            emitterAtRest = emitter.position - planeHeight;
            absorberAtRest = absorber.position - planeHeight;
        }

        private void OnEnable()
        {
            floor = GetComponent<MeshRenderer>();
            properties ??= new MaterialPropertyBlock();
            emitterEllipse = floor.sharedMaterial.GetVector(EmitterShadow);
            absorberEllipse = floor.sharedMaterial.GetVector(AbsorberShadow);
        }

        private void LateUpdate()
        {
            if (!emitter || !absorber) return;
            float floorY = transform.position.y;
            Vector4 source = Project(emitter.position, emitterAtRest, emitterEllipse, floorY, out float sourceDensity);
            Vector4 target = Project(absorber.position, absorberAtRest, absorberEllipse, floorY, out float targetDensity);
            SetShadows(source, target, new Vector4(sourceDensity, targetDensity, 0f, 0f));
        }

        private static Vector4 Project(Vector3 position, Vector3 rest, Vector4 ellipse, float floorY, out float density)
        {
            // Preserve each softbox's authored projection angle as its fixture rises away from the floor.
            float heightRatio = Mathf.Max(0f, position.y - floorY) / Mathf.Max(.01f, rest.y);
            float spread = .8f + .2f * heightRatio;
            density = Mathf.Min(1.2f, 1f / (spread * spread));
            return new Vector4(position.x + (ellipse.x - rest.x) * heightRatio,
                position.z + (ellipse.y - rest.z) * heightRatio, ellipse.z * spread, ellipse.w * spread);
        }

        private void SetShadows(Vector4 source, Vector4 target, Vector4 density)
        {
            floor.GetPropertyBlock(properties);
            properties.SetVector(EmitterShadow, source);
            properties.SetVector(AbsorberShadow, target);
            properties.SetVector(ShadowDensity, density);
            floor.SetPropertyBlock(properties);
        }

        private void OnDisable()
        {
            if (floor) SetShadows(emitterEllipse, absorberEllipse, Vector4.one);
        }
    }
}
