using System.Collections.Generic;
using UnityEngine;

namespace JLink.Eyes
{
    internal static class EyeGlobeMesh
    {
        internal static Mesh Build()
        {
            const int rings = 64, segments = 96;
            var vertices = new Vector3[(rings + 1) * segments];
            var triangles = new List<int>((rings - 1) * segments * 6);
            for (int ring = 0; ring <= rings; ring++)
            {
                float theta = ring * Mathf.PI / rings;
                float ringRadius = Mathf.Sin(theta);
                for (int segment = 0; segment < segments; segment++)
                {
                    float phi = segment * (2f * Mathf.PI / segments);
                    int a = ring * segments + segment;
                    vertices[a] = new Vector3(ringRadius * Mathf.Cos(phi), ringRadius * Mathf.Sin(phi), Mathf.Cos(theta));
                    if (ring == rings) continue;
                    int b = ring * segments + (segment + 1) % segments;
                    if (ring < rings - 1)
                    {
                        triangles.Add(a); triangles.Add(a + segments); triangles.Add(b + segments);
                    }
                    if (ring > 0)
                    {
                        triangles.Add(a); triangles.Add(b + segments); triangles.Add(b);
                    }
                }
            }
            var mesh = new Mesh { name = "Procedural Eye Globe", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.normals = vertices;
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
