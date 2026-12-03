using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    internal static class BookBox
    {
        // Twenty-four vertices keep the normals and UVs independent at all six edges.
        public static Mesh Build(BookRecipe r)
        {
            float w=r.PageWidth+r.Overhang,h=r.PageHeight+r.Overhang,y0=-r.Overhang;
            float z0=-r.CoverThickness,z1=r.PaperThickness+r.CoverThickness;
            var vertices=new List<Vector3>(24);var uv=new List<Vector2>(24);
            bool printed=r.edge==BookEdge.Printed && r.foreEdgeArt;
            var faces=new List<int>[printed?5:4];
            for(int i=0;i<faces.Length;i++) faces[i]=new List<int>();
            void Face(int material,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
            {
                int start=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                var orientation=material==2 && r.hinge==BookHinge.Top ? BookHinge.Left : r.hinge;
                uv.Add(BookSurface.OrientedUV(0,0,orientation));uv.Add(BookSurface.OrientedUV(1,0,orientation));
                uv.Add(BookSurface.OrientedUV(1,1,orientation));uv.Add(BookSurface.OrientedUV(0,1,orientation));
                var f=faces[material];
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>0) f.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
                else f.AddRange(new[]{start,start+2,start+1,start,start+3,start+2});
            }
            Face(0,new Vector3(0,y0,z1),new Vector3(-w,y0,z1),new Vector3(-w,h,z1),new Vector3(0,h,z1),Vector3.forward);
            Face(1,new Vector3(-w,y0,z0),new Vector3(0,y0,z0),new Vector3(0,h,z0),new Vector3(-w,h,z0),Vector3.back);
            Face(2,new Vector3(0,y0,z0),new Vector3(0,y0,z1),new Vector3(0,h,z1),new Vector3(0,h,z0),Vector3.right);
            Face(printed?4:3,new Vector3(-w,y0,z0),new Vector3(-w,h,z0),new Vector3(-w,h,z1),new Vector3(-w,y0,z1),Vector3.left);
            Face(3,new Vector3(-w,h,z1),new Vector3(0,h,z1),new Vector3(0,h,z0),new Vector3(-w,h,z0),Vector3.up);
            Face(3,new Vector3(0,y0,z1),new Vector3(-w,y0,z1),new Vector3(-w,y0,z0),new Vector3(0,y0,z0),Vector3.down);
            var mesh=new Mesh{name="Shelf book",hideFlags=HideFlags.DontSave};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=faces.Length;
            for(int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
    }
}
