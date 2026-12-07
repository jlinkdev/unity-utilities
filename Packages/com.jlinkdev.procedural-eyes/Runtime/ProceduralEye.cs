using UnityEngine;

namespace JLink.Eyes
{
    [ExecuteAlways, DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("JLink/Procedural Eyes/Procedural Eye")]
    public sealed class ProceduralEye : MonoBehaviour
    {
        [Tooltip("Optional shared design. The front of this eye points along the local +Z axis.")]
        public EyeDesign design;
        [Min(0)] public int eyeIndex;
        [SerializeField] private EyeSettings localSettings = new EyeSettings();
        [SerializeField, Range(0f, 1f)] private float dilation = 0.48f;
        private EyeSettings appliedSettings;
        private EyeDesign renderedDesign;
        private int renderedRevision;
        private bool pendingRefresh;
        private MeshRenderer eyeRenderer;
        private MeshFilter eyeFilter;
        private MaterialPropertyBlock properties;
        private bool hasHumanIdentity, attemptedHumanBake;
        private int humanPersonSeed, humanEyeIndex;
        private Vector4 humanPatternSeed, humanPatternTraits, humanPatternMorphology;
        private Texture humanPattern;
        private static Material surface;
        private static Mesh globe;
        private static int enabledEyes;
        private static readonly int DilationProperty = Shader.PropertyToID("_Dilation");
        private static readonly int PatternSeedProperty = Shader.PropertyToID("_HumanPatternSeed");
        private static readonly int PatternTraitsProperty = Shader.PropertyToID("_HumanPatternTraits");
        private static readonly int PatternMorphologyProperty = Shader.PropertyToID("_HumanPatternMorphology");
        private static readonly int PatternMapProperty = Shader.PropertyToID("_HumanPatternMap");
        private static readonly int PatternCachedProperty = Shader.PropertyToID("_HumanPatternCached");

        public float Dilation => dilation;
        public EyeSettings Settings => appliedSettings ?? (design != null ? design.settings : null) ?? localSettings;

        public void Apply(EyeSettings settings, int eyeIndex)
        {
            appliedSettings = settings;
            this.eyeIndex = eyeIndex;
            Refresh();
        }

        public void AssignDesign(EyeDesign design, int eyeIndex)
        {
            this.design = design;
            Apply(null, eyeIndex);
        }

        public void SetDilation(float value)
        {
            value = Mathf.Clamp01(value);
            if (dilation == value) return;
            dilation = value;
            if (eyeRenderer == null || properties == null) return;
            eyeRenderer.GetPropertyBlock(properties);
            properties.SetFloat(DilationProperty, dilation);
            eyeRenderer.SetPropertyBlock(properties);
        }

        private void OnEnable()
        {
            enabledEyes++;
            // AddComponent invokes OnEnable before its caller can assign a design or index.
            // Defer the bake until that assignment or the first update.
            Refresh(false);
        }

        private void OnDisable()
        {
            ReleaseHumanPattern();
            if (eyeFilter && eyeFilter.sharedMesh == globe) eyeFilter.sharedMesh = null;
            if (eyeRenderer && eyeRenderer.sharedMaterial == surface)
            {
                eyeRenderer.sharedMaterial = null;
                eyeRenderer.ResetLocalBounds();
            }
            if (--enabledEyes != 0) return;
            Release(surface);
            Release(globe);
            surface = null;
            globe = null;
        }

        private static void Release(Object resource)
        {
            if (!resource) return;
            if (Application.isPlaying) Destroy(resource);
            else DestroyImmediate(resource);
        }
        private void OnValidate() => pendingRefresh = true;

        private void Update()
        {
            if (pendingRefresh || HumanPatternLost || (appliedSettings == null &&
                (renderedDesign != design || (design != null && renderedRevision != design.Revision))))
                Refresh();
        }

        public void Refresh() => Refresh(true);

        private void Refresh(bool allowBake)
        {
            if (!isActiveAndEnabled) return;
            pendingRefresh = false;
            renderedDesign = design;
            renderedRevision = design != null ? design.Revision : 0;
            if (!eyeFilter) eyeFilter = GetComponent<MeshFilter>();
            if (!eyeRenderer) eyeRenderer = GetComponent<MeshRenderer>();
            if (!globe) globe = EyeGlobeMesh.Build();
            if (!surface)
            {
                Shader shader = Resources.Load<Shader>("JLinkEyes/ProceduralEye");
                if (!shader) return;
                surface = new Material(shader) { name = "Procedural Eye Surface", hideFlags = HideFlags.HideAndDontSave };
                surface.SetTexture("_StromaMap", Resources.Load<Texture2D>("JLinkEyes/IrisStroma"));
            }
            if (eyeFilter.sharedMesh != globe) eyeFilter.sharedMesh = globe;
            if (eyeRenderer.sharedMaterial != surface) eyeRenderer.sharedMaterial = surface;

            EyeSettings eye = Settings;
            if (eye == null) eye = localSettings = new EyeSettings();
            float radius = Mathf.Max(0.01f, eye.size) * 0.5f;
            Vector3 radii = radius * new Vector3(Mathf.Max(0.05f, eye.width),
                Mathf.Max(0.05f, eye.height), Mathf.Max(0.05f, eye.depth));
            float bulge = eye.species == EyeSpecies.Dragonfly ? 0f : Mathf.Clamp01(eye.corneaBulge);
            float extension = radii.z * bulge * 0.16f;
            eyeRenderer.localBounds = new Bounds(Vector3.forward * (extension * 0.5f),
                radii * 2f + Vector3.forward * extension);
            if (properties == null) properties = new MaterialPropertyBlock();
            eyeRenderer.GetPropertyBlock(properties);
            BindHumanPattern(eye, allowBake);
            properties.SetVector("_Radii", radii);
            properties.SetVector("_Form", new Vector4(Mathf.Clamp(eye.irisDiameter, 0.05f, 0.995f),
                bulge, (int)eye.species, (int)eye.pupilShape));
            properties.SetVector("_Markings", new Vector4(eye.fibers, eye.flecks, eye.limbalRing, eye.veins));
            properties.SetVector("_HumanIris", new Vector4(Mathf.Clamp01(eye.cryptRelief), Mathf.Clamp01(eye.contractionFurrows),
                Mathf.Clamp01(eye.collaretteProminence), Mathf.Clamp01(eye.centralPigmentation)));
            properties.SetVector("_Pupil", new Vector4(Mathf.Clamp01(Mathf.Min(eye.minPupil, eye.maxPupil)),
                Mathf.Clamp01(Mathf.Max(eye.minPupil, eye.maxPupil)), eye.emission, (int)eye.dilatedPupilShape));
            properties.SetVector("_Facets", new Vector4(eye.facetSize, eye.facetHighlight, eye.pseudopupil ? 1f : 0f, 0f));
            properties.SetColor("_IrisColor", eye.irisColor);
            properties.SetColor("_AccentColor", eye.accentColor);
            properties.SetColor("_ScleraColor", eye.scleraColor);
            properties.SetColor("_FacetColor", eye.facetColor);
            properties.SetFloat("_EyeSeed", MarkingSeed(eye.seed, eyeIndex));
            properties.SetFloat(DilationProperty, dilation);
            eyeRenderer.SetPropertyBlock(properties);
        }

        private bool HumanPatternLost => !ReferenceEquals(humanPattern, null) &&
            (!humanPattern || humanPattern is RenderTexture target && !target.IsCreated());

        private void BindHumanPattern(EyeSettings eye, bool allowBake)
        {
            if (eye.species == EyeSpecies.Human)
            {
                if (!hasHumanIdentity || humanPersonSeed != eye.seed || humanEyeIndex != eyeIndex)
                {
                    ReleaseHumanPattern();
                    uint person = unchecked((uint)eye.seed);
                    if (!hasHumanIdentity || humanPersonSeed != eye.seed)
                    {
                        humanPatternTraits = PatternVector(person ^ 0x428a2f98d728ae22UL);
                        humanPatternMorphology = PatternVector(person ^ 0xb5c0fbcfec4d3b2fUL);
                    }
                    ulong identity = ((ulong)person << 32) | unchecked((uint)eyeIndex);
                    humanPatternSeed = PatternVector(identity ^ 0x7137449123ef65cdUL);
                    humanPersonSeed = eye.seed;
                    humanEyeIndex = eyeIndex;
                    hasHumanIdentity = true;
                }
                else if (HumanPatternLost) ReleaseHumanPattern();

                if (!attemptedHumanBake)
                {
                    if (allowBake)
                    {
                        attemptedHumanBake = true;
                        humanPattern = HumanIrisPatternCache.Acquire(humanPersonSeed, humanEyeIndex,
                            humanPatternSeed, humanPatternTraits, humanPatternMorphology);
                    }
                    else pendingRefresh = true;
                }
                properties.SetVector(PatternSeedProperty, humanPatternSeed);
                properties.SetVector(PatternTraitsProperty, humanPatternTraits);
                properties.SetVector(PatternMorphologyProperty, humanPatternMorphology);
            }
            else ReleaseHumanPattern();
            properties.SetTexture(PatternMapProperty, humanPattern ? humanPattern : Texture2D.grayTexture);
            properties.SetFloat(PatternCachedProperty, humanPattern ? 1f : 0f);
        }

        private void ReleaseHumanPattern()
        {
            // A destroyed Unity texture can still identify a lease from a previous cache generation.
            if (!ReferenceEquals(humanPattern, null))
                HumanIrisPatternCache.Release(humanPersonSeed, humanEyeIndex, humanPattern);
            humanPattern = null;
            attemptedHumanBake = false;
        }

        private static Vector4 PatternVector(ulong stream) => new Vector4(NextPatternValue(ref stream),
            NextPatternValue(ref stream), NextPatternValue(ref stream), NextPatternValue(ref stream));

        // SplitMix64 gives independent lanes from the full person seed and eye index; the high
        // 24 bits map exactly to a float in [0, 1), including on the GPU.
        private static float NextPatternValue(ref ulong stream)
        {
            unchecked
            {
                ulong value = (stream += 0x9e3779b97f4a7c15UL);
                value = (value ^ (value >> 30)) * 0xbf58476d1ce4e5b9UL;
                value = (value ^ (value >> 27)) * 0x94d049bb133111ebUL;
                return ((value ^ (value >> 31)) >> 40) * (1f / 16777216f);
            }
        }

        private static float MarkingSeed(int seed, int index)
        {
            // Mix both signed inputs into a float-sized integer before passing it to the GPU.
            unchecked
            {
                uint bits = (uint)seed ^ ((uint)index * 0x9e3779b9u);
                bits ^= bits >> 16;
                bits *= 0x7feb352du;
                bits ^= bits >> 15;
                return (bits & 0xffffffu) / 16777216f;
            }
        }
    }
}
