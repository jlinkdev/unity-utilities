using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JLink.Books
{
    public static class BookMeshBake
    {
        /// <summary>Bake the visible pose in book-local space. The caller owns the mesh. Material references belong to the book.</summary>
        public static Mesh Capture(ProceduralBook book,out Material[] materials)
        {
            if (!book) throw new ArgumentNullException(nameof(book));
            var slots = new List<Material>();
            var indices = new List<List<int>>();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var tangents = new List<Vector4>();
            foreach (var filter in book.GeneratedParts)
            {
                if (!filter || !filter.gameObject.activeSelf || !filter.sharedMesh ||
                    !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;
                var mesh = filter.sharedMesh;
                Matrix4x4 transform = book.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Matrix4x4 normal = transform.inverse.transpose;
                bool mirror = transform.determinant < 0;
                var positions = mesh.vertices;
                var n = mesh.normals;
                var t = mesh.tangents;
                var u = mesh.uv;
                int offset = vertices.Count;
                for (int i=0;i<positions.Length;i++)
                {
                    vertices.Add(transform.MultiplyPoint3x4(positions[i]));
                    normals.Add(n.Length == positions.Length ? normal.MultiplyVector(n[i]).normalized : Vector3.up);
                    uv.Add(u.Length == positions.Length ? u[i] : Vector2.zero);
                    Vector3 direction = t.Length == positions.Length ? transform.MultiplyVector(t[i]).normalized : Vector3.right;
                    tangents.Add(new Vector4(direction.x,direction.y,direction.z,t.Length == positions.Length ? t[i].w*(mirror?-1:1) : 1));
                }
                var shared = renderer.sharedMaterials;
                for (int s=0;s<mesh.subMeshCount;s++)
                {
                    var faces = mesh.GetTriangles(s);
                    if (faces.Length == 0) continue;
                    var material = s < shared.Length ? shared[s] : null;
                    int slot = slots.IndexOf(material);
                    if (slot < 0) { slot = slots.Count; slots.Add(material); indices.Add(new List<int>()); }
                    for (int j=0;j<faces.Length;j+=3)
                    {
                        indices[slot].Add(faces[j]+offset);
                        indices[slot].Add(faces[j+(mirror?2:1)]+offset);
                        indices[slot].Add(faces[j+(mirror?1:2)]+offset);
                    }
                }
            }
            if (vertices.Count == 0) throw new InvalidOperationException("The book has no visible geometry to bake.");
            var result = new Mesh { name = book.name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            result.SetVertices(vertices); result.SetNormals(normals); result.SetUVs(0,uv); result.SetTangents(tangents);
            result.subMeshCount = slots.Count;
            for (int i=0;i<slots.Count;i++) result.SetTriangles(indices[i],i,false);
            result.RecalculateBounds();
            materials = slots.ToArray();
            return result;
        }
    }
}
