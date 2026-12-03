using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    /// <summary>A two-sided gridded slab with independent recto, verso, and edge material slots.</summary>
    internal sealed class BookSurface
    {
        readonly int nx, ny, count;
        readonly List<Vector2Int> edges = new List<Vector2Int>();
        readonly int[] edgeSteps;
        readonly Vector3[] vertices;
        readonly float[] columns;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Material[] materials;
        public GameObject Object { get; }

        public BookSurface(Transform parent, string name, int widthSegments, int heightSegments,
            BookHinge hinge, int punches = 0, bool left = false, bool printedForeEdge = false, float[] columns=null,
            float roundBackWidth=0)
        {
            materials=new Material[printedForeEdge?4:3];
            this.columns=columns;
            nx = columns==null ? widthSegments : columns.Length-1;
            ny = punches > 0 ? punches * 4 : heightSegments;
            count = (nx+1)*(ny+1);
            var upper = new List<int>(); var lower = new List<int>(); var side = new List<int>(); var printed = new List<int>();
            for (int y=0; y<ny; y++)
            for (int x=0; x<nx; x++)
            {
                int a = y*(nx+1)+x, b=a+1, c=a+nx+1, d=c+1;
                if (punches>0 && y%4==2 && x==(left ? nx-2 : 1))
                {
                    edges.Add(new Vector2Int(b,a)); edges.Add(new Vector2Int(d,b));
                    edges.Add(new Vector2Int(c,d)); edges.Add(new Vector2Int(a,c));
                    continue;
                }
                upper.Add(a); upper.Add(c); upper.Add(b); upper.Add(b); upper.Add(c); upper.Add(d);
                lower.Add(a+count); lower.Add(b+count); lower.Add(c+count);
                lower.Add(b+count); lower.Add(d+count); lower.Add(c+count);
            }
            for (int x=0;x<nx;x++)
            {
                edges.Add(new Vector2Int(x,x+1)); int p=ny*(nx+1)+x;
                edges.Add(new Vector2Int(p+1,p));
            }
            for (int y=0;y<ny;y++)
            {
                int p=y*(nx+1);
                edges.Add(new Vector2Int(p+nx,p+nx+nx+1)); edges.Add(new Vector2Int(p+nx+1,p));
            }
            // The head, tail and bound edge of a rounded page block follow the
            // same sections through its thickness. The fore-edge stays flat.
            int outside=left?0:nx, vertexCount=count*2;
            edgeSteps=new int[edges.Count];
            for (int i=0;i<edges.Count;i++)
            {
                var edge=edges[i];
                float start=Column(edge.x%(nx+1)), end=Column(edge.y%(nx+1));
                float nearest=left ? 1-Mathf.Max(start,end) : Mathf.Min(start,end);
                edgeSteps[i]=nearest<roundBackWidth ? 8 : 1;
                vertexCount+=2*(edgeSteps[i]+1);
            }
            vertices = new Vector3[vertexCount];
            var uv = new Vector2[vertices.Length];
            for (int y=0;y<=ny;y++)
            for (int x=0;x<=nx;x++)
            {
                int i=y*(nx+1)+x; float u=Column(x),v=(float)y/ny;
                uv[i]=OrientedUV(u,v,hinge); uv[i+count]=OrientedUV(1-u,v,hinge);
            }
            int edgeVertex=count*2;
            for (int i=0;i<edges.Count;i++)
            {
                int p=edges[i].x,q=edges[i].y;
                var faces=printedForeEdge && p%(nx+1)==outside && q%(nx+1)==outside ? printed : side;
                bool horizontal = p/(nx+1)==q/(nx+1);
                float s=horizontal ? Column(p%(nx+1)) : (float)(p/(nx+1))/ny;
                float t=horizontal ? Column(q%(nx+1)) : (float)(q/(nx+1))/ny;
                for(int j=0;j<=edgeSteps[i];j++,edgeVertex+=2)
                {
                    int a=edgeVertex;
                    float depth=1-(float)j/edgeSteps[i];
                    uv[a]=new Vector2(s,depth);uv[a+1]=new Vector2(t,depth);
                    if(j==edgeSteps[i]) continue;
                    faces.Add(a); faces.Add(a+1); faces.Add(a+2); faces.Add(a+1); faces.Add(a+3); faces.Add(a+2);
                }
            }
            mesh=new Mesh { name=name,hideFlags=HideFlags.DontSave };
            mesh.MarkDynamic(); mesh.vertices=vertices; mesh.uv=uv; mesh.subMeshCount=materials.Length;
            mesh.SetTriangles(upper,0); mesh.SetTriangles(lower,1); mesh.SetTriangles(side,2);
            if(printedForeEdge) mesh.SetTriangles(printed,3);
            Object=new GameObject(name){hideFlags=HideFlags.HideAndDontSave,layer=parent.gameObject.layer};
            Object.transform.SetParent(parent,false);
            Object.AddComponent<MeshFilter>().sharedMesh=mesh;renderer=Object.AddComponent<MeshRenderer>();
        }

        internal static Vector2 OrientedUV(float u,float v,BookHinge hinge)
        {
            if (hinge==BookHinge.Top) return new Vector2(v,1-u);
            return new Vector2(hinge==BookHinge.Right ? 1-u : u,v);
        }

        float Column(int x) => columns==null ? (float)x/nx : columns[x];

        public void Materials(Material top,Material bottom,Material edge,Material foreEdge=null)
        {
            if (materials[0]==top && materials[1]==bottom && materials[2]==edge && (materials.Length<4 || materials[3]==foreEdge)) return;
            materials[0]=top;materials[1]=bottom;materials[2]=edge;
            if(materials.Length>3) materials[3]=foreEdge;
            renderer.sharedMaterials=materials;
        }

        public void Write(Func<float,float,bool,Vector3> sample,Func<float,float,float,Vector3> layerSample=null)
        {
            for (int y=0;y<=ny;y++)
            for (int x=0;x<=nx;x++)
            {
                int i=y*(nx+1)+x;
                vertices[i]=sample(Column(x),(float)y/ny,true);
                vertices[i+count]=sample(Column(x),(float)y/ny,false);
            }
            int a=count*2;
            for (int i=0;i<edges.Count;i++)
            {
                int p=edges[i].x,q=edges[i].y;
                vertices[a++]=vertices[p];vertices[a++]=vertices[q];
                for(int j=1;j<edgeSteps[i];j++)
                {
                    float depth=1-(float)j/edgeSteps[i];
                    if(layerSample==null)
                    {
                        vertices[a++]=Vector3.Lerp(vertices[p+count],vertices[p],depth);
                        vertices[a++]=Vector3.Lerp(vertices[q+count],vertices[q],depth);
                    }
                    else
                    {
                        vertices[a++]=layerSample(Column(p%(nx+1)),(float)(p/(nx+1))/ny,depth);
                        vertices[a++]=layerSample(Column(q%(nx+1)),(float)(q/(nx+1))/ny,depth);
                    }
                }
                vertices[a++]=vertices[p+count];vertices[a++]=vertices[q+count];
            }
            mesh.vertices=vertices; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        }

        public void Dispose() => ProceduralBook.DestroyOwned(mesh);
    }
}
