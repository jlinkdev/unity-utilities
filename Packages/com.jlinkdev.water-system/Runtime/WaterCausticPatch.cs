using UnityEngine;

namespace jlinkdev.UnityUtilities.WaterSystem
{
    public enum WallCausticsMode { WaveDriven = 0, ArtDirected = 1 }

    /// <summary>An oriented patch of moving reflected light referenced by a water body.</summary>
    [DisallowMultipleComponent, AddComponentMenu("jlinkdev/Water System/Water Caustic Patch")]
    public sealed class WaterCausticPatch : MonoBehaviour
    {
        [Tooltip("Full width, height and depth in metres at unit transform scale. Place the center on the wall with local +Z facing the water.")]
        public Vector3 Size = new Vector3(5f, 2f, .5f);
        [Range(0f, 3f), Tooltip("Brightness relative to the water profile's Reflected Caustics Strength.")]
        public float Strength = 1f;
        [Min(.01f), Tooltip("Width in metres of one repeat of the pattern. Larger values produce wider folds.")]
        public float PatternSize = 3f;
        [Tooltip("Playback speed multiplier. Zero holds the pattern still and negative values reverse it.")]
        public float Speed = 1f;
        [Tooltip("Phase offset for this patch's pattern and motion, in radians.")]
        public float Phase;
        [Range(0f, 1f), Tooltip("Feathering at the edge of the patch.")]
        public float Softness = .65f;

        internal Vector3 WorldSize
        {
            get
            {
                Vector3 scale = transform.lossyScale;
                return new Vector3(Extent(Size.x, scale.x), Extent(Size.y, scale.y), Extent(Size.z, scale.z));
            }
        }

        static float Extent(float size, float scale) => Mathf.Max(0f, WaterWaves.Finite(size * Mathf.Abs(scale)));

        void OnDrawGizmosSelected()
        {
            var originalMatrix = Gizmos.matrix;
            var originalColor = Gizmos.color;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(.52f, .90f, .98f);
            Vector3 size = WorldSize;
            Gizmos.DrawWireCube(Vector3.zero, size);
            float aim = Mathf.Max(.35f, size.z * .8f);
            Gizmos.DrawRay(Vector3.zero, Vector3.forward * aim);
            Gizmos.DrawLine(Vector3.forward * aim, new Vector3(-.12f * aim, 0, .8f * aim));
            Gizmos.DrawLine(Vector3.forward * aim, new Vector3(.12f * aim, 0, .8f * aim));
            Gizmos.matrix = originalMatrix;
            Gizmos.color = originalColor;
        }
    }

    // Owned by each water body using art direction. Fixed array lengths also allow
    // Unity materials first rendered with one patch to accept more patches later.
    internal sealed class WaterCausticPatchBuffer
    {
        readonly Vector4[] centers = new Vector4[WaterBody.MaximumWallCausticPatches];
        readonly Vector4[] rights = new Vector4[WaterBody.MaximumWallCausticPatches];
        readonly Vector4[] ups = new Vector4[WaterBody.MaximumWallCausticPatches];
        readonly Vector4[] normals = new Vector4[WaterBody.MaximumWallCausticPatches];
        readonly Vector4[] styles = new Vector4[WaterBody.MaximumWallCausticPatches];

        public int Collect(WaterCausticPatch[] patches)
        {
            int count = 0;
            for (int i = 0; i < patches.Length && count < centers.Length; i++)
            {
                var patch = patches[i];
                if (patch == null || !patch.isActiveAndEnabled) continue;
                float strength = Mathf.Clamp(WaterWaves.Finite(patch.Strength), 0f, 3f);
                Vector3 half = .5f * patch.WorldSize;
                if (strength <= 0f || half.x <= 0f || half.y <= 0f || half.z <= 0f) continue;
                Transform pose = patch.transform;
                centers[count] = Pack(pose.position, strength);
                rights[count] = Pack(pose.right, half.x);
                ups[count] = Pack(pose.up, half.y);
                normals[count] = Pack(pose.forward, half.z);
                styles[count] = new Vector4(Mathf.Max(.01f, WaterWaves.Finite(patch.PatternSize, 3f)),
                    WaterWaves.Finite(patch.Speed), WaterWaves.Finite(patch.Phase), Mathf.Clamp01(WaterWaves.Finite(patch.Softness)));
                count++;
            }
            return count;
        }

        static Vector4 Pack(Vector3 xyz, float w) => new Vector4(xyz.x, xyz.y, xyz.z, w);

        public void Apply(Material material)
        {
            material.SetVectorArray("_WaterWallPatchCenter", centers);
            material.SetVectorArray("_WaterWallPatchRight", rights);
            material.SetVectorArray("_WaterWallPatchUp", ups);
            material.SetVectorArray("_WaterWallPatchNormal", normals);
            material.SetVectorArray("_WaterWallPatchStyle", styles);
        }
    }
}
