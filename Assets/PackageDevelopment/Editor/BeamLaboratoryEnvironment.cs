using System.Collections.Generic;
using System.IO;
using jlinkdev.UnityUtilities.Beams.EditableSamples;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace jlinkdev.UnityUtilities.Beams.Development
{
    internal static class BeamLaboratoryEnvironment
    {
        const float WallDepth = 4.90f;
        const float SphereRadius = .665f;

        public static Camera Build(string sampleRoot, out Transform emitter, out Transform target)
        {
            var chamber = new GameObject("Calibration chamber").transform;
            var camera = new GameObject("Laboratory camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 2f, -8f);
            camera.fieldOfView = 45f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 70f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.15f, .155f, .16f);
            camera.allowHDR = true;

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.42f, .44f, .47f);
            RenderSettings.ambientEquatorColor = new Color(.17f, .17f, .18f);
            RenderSettings.ambientGroundColor = new Color(.12f, .115f, .11f);
            var key = new GameObject("Overhead softbox", typeof(Light)).GetComponent<Light>();
            key.transform.SetParent(chamber, false);
            key.transform.rotation = Quaternion.LookRotation(new Vector3(-.28f, -.92f, .27f));
            key.type = LightType.Directional;
            key.intensity = .75f;
            key.color = new Color(1f, .965f, .935f);
            RenderSettings.sun = key;

            foreach (var folder in new[] { "Materials", "Meshes" })
                if (!AssetDatabase.IsValidFolder(sampleRoot + "/" + folder))
                    AssetDatabase.CreateFolder(sampleRoot, folder);

            var sphereCenter = new Vector3(-4.19f, 1.79f, .18f);
            var contactPoint = new Vector3(2.57f, 1.945f, -1f);
            var panels = CreateMaterial(sampleRoot, "Graphite calibration tiles", "Laboratory Tiles");
            panels.SetFloat("_WallZ", WallDepth);
            // The two broad sources cast the absorber's shadow farther back than the emitter's.
            panels.SetVector("_EmitterShadow", new Vector4(sphereCenter.x - .06f, sphereCenter.z + .07f, .81f, .47f));
            panels.SetVector("_AbsorberShadow", new Vector4(contactPoint.x + 1.05f, contactPoint.z + 2.43f, 1.08f, .58f));
            Panel("Gridded back wall", chamber, new Vector3(0f, 8f, WallDepth), Quaternion.identity, 60f, 16f, panels);
            var floor = Panel("Gridded chamber floor", chamber, new Vector3(0f, 0f, WallDepth - 15f),
                Quaternion.Euler(90f, 0f, 0f), 60f, 30f, panels);

            var titanium = Metal(sampleRoot, "Brushed titanium", .87f, .63f, .96f);
            var gunmetal = Metal(sampleRoot, "Brushed gunmetal", .29f, .70f, .06f);
            var rim = Metal(sampleRoot, "Absorber rim", .38f, .79f, .09f);
            var socket = Metal(sampleRoot, "Black ceramic socket", .115f, .76f, .25f);

            var sphere = Child(chamber, "Suspended titanium emitter");
            sphere.position = sphereCenter;
            sphere.rotation = Quaternion.LookRotation(contactPoint - sphereCenter, Vector3.up);
            var globe = new List<Vector2>();
            float endAngle = Mathf.PI - Mathf.Asin(.302f / SphereRadius);
            for (int i = 0; i <= 56; ++i)
            {
                float a = endAngle * i / 56f;
                globe.Add(new Vector2(SphereRadius * Mathf.Sin(a), -SphereRadius * Mathf.Cos(a)));
            }
            Surface(sampleRoot, sphere, "Titanium shell", Revolve(globe), titanium);
            Surface(sampleRoot, sphere, "Aperture surround", Revolve(new[]
            {
                new Vector2(.302f, globe[globe.Count - 1].y), new Vector2(.299f, .600f),
                new Vector2(.291f, .601f), new Vector2(.281f, .596f), new Vector2(.269f, .585f),
                new Vector2(.250f, .561f), new Vector2(.197f, .536f), new Vector2(.143f, .543f),
                new Vector2(.126f, .555f), new Vector2(.113f, .558f), new Vector2(.109f, .550f),
                new Vector2(.106f, .527f), new Vector2(0f, .527f)
            }), socket);
            // A short focusing sleeve gives the sphere a visible optical axis in profile.
            // Its beveled mouth surrounds the shared, animated aperture on every preset.
            Surface(sampleRoot, sphere, "Focusing sleeve", Revolve(new[]
            {
                new Vector2(.185f, .533f), new Vector2(.186f, .550f),
                new Vector2(.174f, .565f), new Vector2(.151f, .694f),
                new Vector2(.151f, .720f), new Vector2(.155f, .725f),
                new Vector2(.155f, .754f), new Vector2(.146f, .765f),
                new Vector2(.121f, .765f), new Vector2(.113f, .756f),
                new Vector2(.112f, .740f), new Vector2(0f, .740f)
            }), titanium);
            emitter = Child(sphere, "Emission aperture");
            emitter.localPosition = Vector3.forward * .750f;

            var absorber = Child(chamber, "Suspended gunmetal absorber");
            absorber.rotation = Quaternion.Euler(0f, 54f, 0f);
            absorber.position = contactPoint + Vector3.up * .098f + absorber.right * .070f;
            var housing = Surface(sampleRoot, absorber, "Radiused absorber housing",
                RoundedBox(new Vector3(1.51f, 1.79f, .249f), .059f), rim);
            housing.localPosition = Vector3.forward * .149f;
            var face = Surface(sampleRoot, absorber, "Brushed absorption face",
                RoundedBox(new Vector3(1.49f, 1.775f, .065f), .031f), gunmetal);
            face.localPosition = Vector3.forward * .0325f;
            target = Child(absorber, "Absorption point");
            target.position = contactPoint - absorber.forward * .003f;
            target.localRotation = Quaternion.Euler(0f, 180f, 0f);
            chamber.gameObject.AddComponent<BeamLaboratoryMotion>().SetFixtures(sphere, absorber, target);
            floor.AddComponent<BeamLaboratoryFloorShadows>().SetFixtures(sphere, absorber);
            return camera;
        }

        static Material CreateMaterial(string root, string name, string shaderName)
        {
            string shaderPath = root + "/Shaders/" + shaderName + ".shader";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (!shader) throw new FileNotFoundException("Beam Laboratory shader missing", shaderPath);
            string path = root + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Metal(string root, string name, float reflectance, float smoothness, float warmth)
        {
            var mat = CreateMaterial(root, name, "Laboratory Metal");
            var grain = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/Brushed Metal Grain.png");
            if (grain) mat.SetTexture("_Grain", grain);
            mat.SetFloat("_Reflectance", reflectance);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Warmth", warmth);
            return mat;
        }

        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static GameObject Panel(string name, Transform parent, Vector3 position, Quaternion rotation,
            float width, float height, Material material)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = name;
            panel.transform.SetParent(parent, false);
            panel.transform.SetPositionAndRotation(position, rotation);
            panel.transform.localScale = new Vector3(width, height, 1f);
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.GetComponent<MeshRenderer>().sharedMaterial = material;
            return panel;
        }

        static Transform Surface(string root, Transform parent, string name, Mesh mesh, Material material)
        {
            mesh.name = name;
            string path = root + "/Meshes/" + name + ".asset";
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored)
            {
                EditorUtility.CopySerialized(mesh, stored);
                EditorUtility.SetDirty(stored);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
                stored = mesh;
            }
            var surface = Child(parent, name);
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh = stored;
            surface.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return surface;
        }

        // Radius and axial distance trace the outer shell, then the beveled lip and recessed bore.
        static Mesh Revolve(IList<Vector2> profile)
        {
            const int segments = 96;
            const int stride = segments + 1;
            var vertices = new List<Vector3>(profile.Count * stride);
            var normals = new List<Vector3>(profile.Count * stride);
            var uv = new List<Vector2>(profile.Count * stride);
            var indices = new List<int>();
            for (int row = 0; row < profile.Count; ++row)
            {
                var p = profile[row];
                var tangent = (p - profile[Mathf.Max(0, row - 1)]).normalized +
                              (profile[Mathf.Min(row + 1, profile.Count - 1)] - p).normalized;
                var normal = new Vector2(tangent.y, -tangent.x).normalized;
                for (int j = 0; j <= segments; ++j)
                {
                    float u = (float)j / segments;
                    float a = u * Mathf.PI * 2f;
                    var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    vertices.Add(radial * p.x + Vector3.forward * p.y);
                    normals.Add(radial * normal.x + Vector3.forward * normal.y);
                    uv.Add(new Vector2(2f * u, (float)row / (profile.Count - 1)));
                    if (row + 1 < profile.Count && j < segments)
                        AppendQuad(indices, row * stride + j, stride);
                }
            }
            return MeshFrom(vertices, normals, uv, indices);
        }

        // Each bevel is part of the silhouette. The flat center keeps a constant normal all the way to its edge.
        static Mesh RoundedBox(Vector3 dimensions, float radius)
        {
            Vector3 half = dimensions * .5f, inner = half - Vector3.one * radius;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            void Face(Vector3 normal, Vector3 horizontal, Vector3 vertical)
            {
                float width = Mathf.Abs(Vector3.Dot(half, horizontal));
                float height = Mathf.Abs(Vector3.Dot(half, vertical));
                var xs = EdgeCoordinates(width, radius);
                var ys = EdgeCoordinates(height, radius);
                int start = vertices.Count;
                foreach (float y in ys)
                foreach (float x in xs)
                {
                    Vector3 point = Vector3.Scale(normal, half) + horizontal * x + vertical * y;
                    var core = new Vector3(Mathf.Clamp(point.x, -inner.x, inner.x),
                        Mathf.Clamp(point.y, -inner.y, inner.y), Mathf.Clamp(point.z, -inner.z, inner.z));
                    Vector3 n = (point - core).normalized;
                    vertices.Add(core + n * radius);
                    normals.Add(n);
                    uv.Add(new Vector2(x / (2f * width) + .5f, y / (2f * height) + .5f));
                }
                for (int y = 0; y + 1 < ys.Length; ++y)
                for (int x = 0; x + 1 < xs.Length; ++x)
                    AppendQuad(indices, start + y * xs.Length + x, xs.Length);
            }
            Face(Vector3.back, Vector3.left, Vector3.up);
            Face(Vector3.forward, Vector3.right, Vector3.up);
            Face(Vector3.right, Vector3.back, Vector3.up);
            Face(Vector3.left, Vector3.forward, Vector3.up);
            Face(Vector3.up, Vector3.right, Vector3.back);
            Face(Vector3.down, Vector3.right, Vector3.forward);
            return MeshFrom(vertices, normals, uv, indices);
        }

        static float[] EdgeCoordinates(float half, float r) => new[]
        {
            -half, -half + .35f * r, -half + .67f * r, -half + r,
            half - r, half - .67f * r, half - .35f * r, half
        };

        static void AppendQuad(List<int> indices, int index, int stride)
        {
            indices.Add(index); indices.Add(index + 1); indices.Add(index + stride);
            indices.Add(index + 1); indices.Add(index + stride + 1); indices.Add(index + stride);
        }

        static Mesh MeshFrom(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv, List<int> indices)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }
    }
}
