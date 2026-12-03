using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    /// <summary>Reusable buffers for the hardware and optional fittings of a bound volume.</summary>
    internal sealed class BookFittings
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int>[] groups;
        List<int> indices;
        readonly Mesh mesh;
        public BookFittings(Transform parent,string name,params Material[] materials)
        {
            mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
            var part=new GameObject(name){hideFlags=HideFlags.HideAndDontSave,layer=parent.gameObject.layer};
            part.transform.SetParent(parent,false);part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterials=materials;
            groups=new List<int>[materials.Length];
            for(int i=0;i<groups.Length;i++) groups[i]=new List<int>();
            indices=groups[0];
        }

        public void Dispose() => ProceduralBook.DestroyOwned(mesh);

        void Clear() { vertices.Clear();uv.Clear();foreach(var g in groups) g.Clear();indices=groups[0]; }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }

        void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float thickness)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized*thickness;
            Quad(a,b,c,d);Quad(d-n,c-n,b-n,a-n);
            Quad(b,a,a-n,b-n);Quad(c,b,b-n,c-n);Quad(d,c,c-n,d-n);Quad(a,d,d-n,a-n);
        }

        void Finish()
        {
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=groups.Length;
            for(int i=0;i<groups.Length;i++) mesh.SetTriangles(groups[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
        }

        // A swept wire in the binding's X/Z cross section. Pitch along the binding makes the coil continuous.
        void Wire(Vector3 center,float radiusX,float radiusZ,float gauge,float rise,float turns,bool pairedHoles=false)
        {
            const int sides=6;
            int segments=Mathf.Max(12,Mathf.CeilToInt(Mathf.Abs(turns)*18));
            int start=vertices.Count;
            for (int i=0;i<=segments;i++)
            {
                float t=(float)i/segments, a=t*turns*2*Mathf.PI;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float advance=t*rise;
                if(pairedHoles)
                {
                    // Both halves cross the paper at the row of paired punches. Carry the
                    // pitch between rows along the exposed return of the continuous coil.
                    float cycle=t*turns,whole=Mathf.Floor(cycle);
                    advance=(whole+Mathf.SmoothStep(0,1,2*(cycle-whole)-1))*rise/turns;
                }
                Vector3 p=center+new Vector3(radiusX*radial.x,advance,radiusZ*radial.z);
                for(int j=0;j<sides;j++)
                {
                    float b=(float)j/sides*2*Mathf.PI;
                    vertices.Add(p+gauge*(radial*Mathf.Cos(b)+Vector3.up*Mathf.Sin(b)));
                    uv.Add(new Vector2(t,(float)j/sides));
                    if(i==segments) continue;
                    int f=start+i*sides+j,g=start+i*sides+(j+1)%sides;
                    indices.Add(f);indices.Add(g);indices.Add(f+sides);
                    indices.Add(g);indices.Add(g+sides);indices.Add(f+sides);
                }
            }
        }

        public static int PunchCount(BookRecipe r)
        {
            float pitch=r.bindingSpacing>0?r.bindingSpacing:r.binding==BookBinding.Rings?.085f:.010f;
            return Mathf.Clamp(Mathf.RoundToInt(r.PageHeight/pitch),1,36);
        }

        public static bool Punched(BookBinding binding) => binding==BookBinding.Coil || binding==BookBinding.WireO || binding==BookBinding.Rings;

        void Rod(Vector3 a,Vector3 b,float radius)
        {
            Vector3 axis=(b-a).normalized;
            if(axis.sqrMagnitude<.5f) return;
            Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.y)<.9f?Vector3.up:Vector3.right).normalized*radius;
            Vector3 y=Vector3.Cross(axis,x);
            const int sides=6;
            int start=vertices.Count;
            for(int i=0;i<sides;i++)
            {
                float t=(float)i/sides,angle=t*2*Mathf.PI;
                Vector3 p=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                vertices.Add(a+p);vertices.Add(b+p);uv.Add(new Vector2(t,0));uv.Add(new Vector2(t,1));
                int j=start+i*2,k=start+((i+1)%sides)*2;
                indices.Add(j);indices.Add(k);indices.Add(k+1);indices.Add(j);indices.Add(k+1);indices.Add(j+1);
            }
        }

        void Rivet(BookRecipe r,float v)
        {
            // A ring binder's mounting rivets remain visible on the outer back board
            // when its paper block and shut boards conceal the ring mechanism.
            const int sides=12;
            Vector3 center=BoardPoint(r,1,.04f,v,false,false);
            Vector3 normal=(BookGeometry.Fold(r,Vector3.back,false,1)-BookGeometry.Fold(r,Vector3.zero,false,1)).normalized;
            Vector3 across=Vector3.Cross(normal,Vector3.up).normalized;
            float radius=Mathf.Min(.0035f,r.PageWidth*.02f);
            int start=vertices.Count;
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides;
                Vector3 dir=across*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);
                vertices.Add(center+dir*radius);uv.Add(new Vector2(.5f+.5f*Mathf.Cos(a),.5f+.5f*Mathf.Sin(a)));
                vertices.Add(center+dir*radius*.78f+normal*radius*.24f);uv.Add(new Vector2(.5f+.39f*Mathf.Cos(a),.5f+.39f*Mathf.Sin(a)));
            }
            int cap=vertices.Count;vertices.Add(center+normal*radius*.29f);uv.Add(new Vector2(.5f,.5f));
            for(int i=0;i<sides;i++)
            {
                int j=start+2*i,k=start+2*((i+1)%sides);
                indices.Add(j);indices.Add(k+1);indices.Add(k);indices.Add(j);indices.Add(j+1);indices.Add(k+1);
                indices.Add(j+1);indices.Add(cap);indices.Add(k+1);
            }
        }

        public void BuildBinding(BookRecipe r,Func<float,float,bool,Vector3> spine)
        {
            Clear();
            float h=r.PageHeight, depth=r.PaperThickness;
            if(Punched(r.binding))
            {
                int count=PunchCount(r);
                float pitch=h/count, rx=r.PageWidth*1.5f/r.widthSegments;
                float rz=r.binding==BookBinding.Rings?depth*.45f:depth*.65f+.003f;
                float gauge=Mathf.Min(pitch*.105f,r.binding==BookBinding.Rings?.00135f:.00065f);
                if(r.binding==BookBinding.Coil)
                    Wire(new Vector3(0,pitch*.625f,depth*.5f),rx,rz,gauge,pitch*(count-.5f),count-.5f,true);
                else for(int i=0;i<count;i++)
                {
                    float y=pitch*(i+.625f);
                    Wire(new Vector3(0,y,depth*.5f),rx,rz,gauge,0,1);
                    if(r.binding==BookBinding.WireO) Wire(new Vector3(0,y-pitch*.12f,depth*.5f),rx,rz,gauge,0,1);
                }
                if(r.binding==BookBinding.Rings) { Rivet(r,.12f);Rivet(r,.88f); }
            }
            Vector3 OnSpine(float u,float v,float offset)
            {
                Vector3 tangent=spine(u+.005f,v,true)-spine(u-.005f,v,true);
                Vector3 outward=Vector3.Cross(tangent,Vector3.up).normalized;
                return (spine(u,v,true)+spine(u,v,false))*.5f+outward*offset;
            }
            if(r.binding==BookBinding.SaddleStitched)
            {
                int count=r.bindingSpacing>0?Mathf.Clamp(Mathf.RoundToInt(h/r.bindingSpacing),1,10):2;
                for(int i=0;i<count;i++)
                {
                    float v=(i+1f)/(count+1), half=Mathf.Min(.005f/h,.22f/count);
                    var a=OnSpine(.5f,v-half,.00065f);var b=OnSpine(.5f,v+half,.00065f);
                    Rod(a,b,.00032f);
                    Rod(a,OnSpine(.5f,v-half,-.00035f),.00032f);
                    Rod(b,OnSpine(.5f,v+half,-.00035f),.00032f);
                }
            }
            if(r.binding==BookBinding.Sewn && r.exposedStitches)
            {
                int n=Mathf.Clamp(Mathf.RoundToInt(h/(r.bindingSpacing>0?r.bindingSpacing:.018f)),2,50);
                for(int i=0;i<n;i++)
                {
                    // Each thread follows the actual curved spine into its next sewing station.
                    Vector3 previous=default;
                    for(int step=0;step<=8;step++)
                    {
                        float t=step/8f;
                        float u=Mathf.Lerp(.22f,.78f,(i&1)==0?t:1-t);
                        var p=OnSpine(u,(i+.15f+.7f*t)/n,.00059f);
                        if(step!=0) Rod(previous,p,.00042f);
                        previous=p;
                    }
                }
            }
            Finish();
        }

        static float ElasticU(float value) => 1-Mathf.Clamp(value,.0225f,.9775f);
        static float ClaspV(float value) => Mathf.Clamp(value,.035f,.965f);
        static float RibbonU(float value) => Mathf.Clamp(value,.025f,.945f);
        static float TabV(BookRecipe r,int tab,float offset)
        {
            float spacing=1f/(r.tabCount+1);
            float travel=spacing-.28f/r.tabCount;
            return 1-(tab+1)*spacing+Mathf.Clamp(offset,-1,1)*travel;
        }

        static Vector3 BoardPoint(BookRecipe r,float openness,float u,float v,bool front,bool inside)
        {
            var p=BookGeometry.Cover(r,u,v,inside,front,openness);
            var n=(BookGeometry.Fold(r,Vector3.forward,front,openness)-BookGeometry.Fold(r,Vector3.zero,front,openness)).normalized;
            return p+n*(inside?.00036f:-.00042f);
        }

        static Vector3 MarkPoint(BookRecipe r,float openness,float index,bool left,float u,float v)
        {
            float fraction=r.LeftFraction(index);
            return BookGeometry.Fold(r,new Vector3((left?-1:1)*u*r.PageWidth,v*r.PageHeight,
                r.PaperThickness*(left?fraction:1-fraction)),left,openness);
        }

        internal static Vector3 Anchor(BookRecipe r,BookExtras extra,float openness,float position,float value)
        {
            switch(extra)
            {
                case BookExtras.Elastic:
                    // The stretched strap runs straight between its two attachment edges.
                    // A rounded board can be wider halfway up than at either attachment.
                    float u=ElasticU(value);
                    return (BoardPoint(r,openness,u,-.004f,true,false)+BoardPoint(r,openness,u,1.004f,true,false))*.5f;
                case BookExtras.Clasp: return BoardPoint(r,openness,.10f,ClaspV(value),true,false);
                case BookExtras.Ribbon: return MarkPoint(r,openness,r.ribbonPosition,position>r.ribbonPosition,RibbonU(value)+.03f,-.073f);
                case BookExtras.Tabs:
                    int tab=r.tabCount/2;
                    float index=(tab+1f)/(r.tabCount+1);
                    return MarkPoint(r,openness,index,position>=index,1.025f,TabV(r,tab,value));
                default: throw new ArgumentOutOfRangeException(nameof(extra),"Select one movable book accessory.");
            }
        }

        public void BuildExtras(BookRecipe r,float openness,float position)
        {
            Clear();
            bool Has(BookExtras flag) => (r.extras & flag)!=0;
            Vector3 Board(float u,float v,bool front,bool inside) => BoardPoint(r,openness,u,v,front,inside);
            void Patch(float x,float y,float dx,float dy,bool front,bool inside)
            {
                var a=Board(x,y,front,inside);var b=Board(x+dx,y,front,inside);
                var c=Board(x+dx,y+dy,front,inside);var d=Board(x,y+dy,front,inside);
                Strip(a,b,c,d,.0003f);
            }
            void Flap(float x,bool front)
            {
                // At either end the visible endpaper sits over the board. The flap
                // rests on that endpaper and tucks below subsequent turned leaves.
                float revealed=1-Mathf.Clamp01((front?position:1-position)*r.leafCount);
                Vector3 P(float u,float v)
                {
                    var p=Board(u,v,front,true);
                    if(revealed<=0) return p;
                    float fraction=front?r.LeftFraction(position):1-r.LeftFraction(position);
                    var normal=BookGeometry.Fold(r,Vector3.forward,front,openness)-BookGeometry.Fold(r,Vector3.zero,front,openness);
                    var endpaper=BookGeometry.Stack(r,u,v,true,front,fraction,openness)+normal*.00042f;
                    return Vector3.Lerp(p,endpaper,revealed);
                }
                var a=P(x,.005f);var b=P(x+.21f,.005f);
                var c=P(x+.21f,.995f);var d=P(x,.995f);
                int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                uv.Add(BookSurface.OrientedUV(0,0,r.hinge));uv.Add(BookSurface.OrientedUV(1,0,r.hinge));
                uv.Add(BookSurface.OrientedUV(1,1,r.hinge));uv.Add(BookSurface.OrientedUV(0,1,r.hinge));
                indices.Add(n);indices.Add(n+2);indices.Add(n+1);indices.Add(n);indices.Add(n+3);indices.Add(n+2);
            }
            if(Has(BookExtras.Jacket))
            {
                indices=groups[2];
                Flap(.002f,true);
                Strip(Board(.002f,.005f,true,false),Board(.002f,.995f,true,false),
                    Board(.002f,.995f,true,true),Board(.002f,.005f,true,true),.00022f);
                indices=groups[3];
                Flap(.788f,false);
                Strip(Board(.998f,.005f,false,true),Board(.998f,.995f,false,true),
                    Board(.998f,.995f,false,false),Board(.998f,.005f,false,false),.00022f);
            }
            indices=groups[0];
            if(Has(BookExtras.RearPocket)) Patch(.04f,.035f,.91f,.31f,false,true);
            if(Has(BookExtras.Elastic)) Patch(ElasticU(r.elasticAcross)-.0225f,-.004f,.045f,1.008f,true,false);
            if(Has(BookExtras.Clasp))
            {
                indices=groups[1];
                float release=Mathf.SmoothStep(0,1,openness/BookGeometry.ClaspTravel);
                float v=ClaspV(r.claspHeight), slide=.055f*release;
                Patch(slide,v-.035f,.15f-slide,.07f,true,false);
                if(release<.9999f)
                {
                    // The lip catches the back board with the book shut. Retract it
                    // along the edge, then slide it onto the still-seated front board.
                    Vector3 lip(float y,bool tip)
                    {
                        var front=Board(slide,y,true,false);
                        var outward=(Board(0,y,true,false)-Board(.02f,y,true,false)).normalized;
                        var back=Board(1,y,false,false);
                        return (tip?Vector3.Lerp(back,front,release):front)+outward*(.0011f*(1-release));
                    }
                    float lo=v-.023f,hi=v+.023f;
                    Strip(lip(lo,false),lip(hi,false),lip(hi,true),lip(lo,true),.00036f);
                }
            }
            if(Has(BookExtras.MetalCorners))
            {
                indices=groups[1];
                foreach(bool front in Both)
                foreach(float y in Ends)
                {
                    float x=front ? .001f:.999f, dx=front ? .11f:-.11f, dy=y<.5f?.08f:-.08f;
                    var a=Board(x,y,front,false);var b=Board(x+dx,y,front,false);
                    var c=Board(x+dx*.50f,y+dy*.48f,front,false);var d=Board(x,y+dy,front,false);
                    Strip(a,b,c,d,.0005f);
                }
            }
            indices=groups[0];
            if(Has(BookExtras.Ribbon))
            {
                bool left=position>r.ribbonPosition;
                float u=RibbonU(r.ribbonAcross);
                Vector3 P(float x,float y) => MarkPoint(r,openness,r.ribbonPosition,left,x,y);
                Strip(P(u-.025f,.85f),P(u+.025f,.85f),P(u+.055f,-.065f),P(u+.005f,-.092f),.00018f);
            }
            if(Has(BookExtras.Tabs))
            {
                for(int i=0;i<r.tabCount;i++)
                {
                    float index=(i+1f)/(r.tabCount+1), y=TabV(r,i,r.tabGroupOffset), half=.28f/r.tabCount;
                    bool left=position>=index;
                    Vector3 P(float x,float yy) => MarkPoint(r,openness,index,left,x,yy);
                    Strip(P(.955f,y-half),P(1.048f,y-half*.84f),P(1.048f,y+half*.84f),P(.955f,y+half),.00025f);
                }
            }
            if(Has(BookExtras.Sleeves))
            {
                // Thin retaining strips at the outside corners of each displayed album page.
                foreach(bool left in Both)
                foreach(float v in Ends)
                {
                    float u=left?.075f:.925f, du=left?.13f:-.13f, dv=v<.5f?.12f:-.12f;
                    Vector3 P(float x,float y) => BookGeometry.Stack(r,x,y,true,left,left?r.LeftFraction(position):1-r.LeftFraction(position),openness)+Vector3.forward*.0006f;
                    Strip(P(u,v+dv),P(u+du,v),P(u+du*.74f,v),P(u,v+dv*.74f),.00018f);
                }
            }
            Finish();
        }
        static readonly bool[] Both={false,true};
        static readonly float[] Ends={.005f,.995f};
    }
}
