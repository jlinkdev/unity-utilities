using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    public sealed class BookCoverMaps : IDisposable
    {
        public Texture2D ColorMap { get; private set; }
        public Texture2D NormalMap { get; private set; }
        public Texture2D FinishMap { get; private set; }
        internal BookCoverMaps(BookToolCanvas c,BookCoverFace face)
        {
            ColorMap=Map(c.width,c.height,c.color,face+" print",false);
            NormalMap=Map(c.width,c.height,c.Normals(),face+" tooling normal",true);
            FinishMap=Map(c.width,c.height,c.finish,face+" metallic smoothness",true);
        }
        static Texture2D Map(int w,int h,Color32[] pixels,string name,bool linear)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true,linear){name=name,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            tex.SetPixels32(pixels); tex.Apply(); return tex;
        }
        public void Apply(Material material)
        {
            if(material==null) return;
            material.mainTexture=ColorMap; material.color=Color.white;
            if(material.HasProperty("_BumpMap")){material.SetTexture("_BumpMap",NormalMap);material.EnableKeyword("_NORMALMAP");}
            if(material.HasProperty("_MetallicGlossMap"))
            {
                material.SetTexture("_MetallicGlossMap",FinishMap);
                material.EnableKeyword("_METALLICGLOSSMAP"); material.EnableKeyword("_METALLICSPECGLOSSMAP");
                if(material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",1);
                if(material.HasProperty("_GlossMapScale")) material.SetFloat("_GlossMapScale",1);
            }
        }
        internal static void DestroyOwned(UnityEngine.Object asset)
        {
            if(asset==null) return;
            if(Application.isPlaying) UnityEngine.Object.Destroy(asset); else UnityEngine.Object.DestroyImmediate(asset);
        }
        public void Dispose()
        {
            DestroyOwned(ColorMap); DestroyOwned(NormalMap); DestroyOwned(FinishMap);
            ColorMap=null; NormalMap=null; FinishMap=null;
        }
    }

    public static class BookCoverArtwork
    {
        /// <summary>Render a face at the recipe's physical size, including board overhang and the actual spine width.</summary>
        public static BookCoverMaps Render(BookRecipe recipe,BookCoverFace face,int heightPixels=512)
        {
            if(recipe==null) throw new ArgumentNullException(nameof(recipe));
            var board=BoardDimensions(recipe);
            float thickness=recipe.PaperThickness+2*recipe.coverThickness;
            return Render(recipe.cover,face,face==BookCoverFace.Spine ? new Vector2(thickness,recipe.PageHeight+2*recipe.Overhang) : board,
                heightPixels,recipe.coverColor,recipe.PageWidth+recipe.Overhang,thickness);
        }

        internal static Vector2 BoardDimensions(BookRecipe recipe) => recipe.hinge==BookHinge.Top ?
            new Vector2(recipe.pageWidth+2*recipe.coverOverhang,recipe.pageHeight+recipe.coverOverhang) :
            new Vector2(recipe.pageWidth+recipe.coverOverhang,recipe.pageHeight+2*recipe.coverOverhang);

        /// <summary>Render an isolated sample swatch. Use the recipe overload for an exact full-wrap crop.</summary>
        public static BookCoverMaps Render(BookCoverDesign design, BookCoverFace face, Vector2 sizeMetres, int heightPixels=512)
            => Render(design,face,sizeMetres,heightPixels,Color.white,face==BookCoverFace.Spine ? sizeMetres.y*.7f : sizeMetres.x,
                face==BookCoverFace.Spine ? sizeMetres.x : sizeMetres.y*.08f);

        internal static BookCoverMaps Render(BookCoverDesign d,BookCoverFace face,Vector2 metres,int resolution,Color tint,float boardWidth,float spineWidth)
        {
            Vector2 mm=Vector2.Max(Vector2.one,metres*1000);
            float scale=Mathf.Min(Mathf.Clamp(resolution,32,2048)/mm.y,2048/mm.x);
            int w=Mathf.Max(1,Mathf.RoundToInt(mm.x*scale)),h=Mathf.Max(1,Mathf.RoundToInt(mm.y*scale));
            var c=new BookToolCanvas(w,h,mm);
            d=d??new BookCoverDesign();
            c.Clear((face==BookCoverFace.Spine ? d.spineColor : d.boardColor)*tint,d.grain);
            var r=new RectInt(0,0,w,h);
            if(d.fullWrap!=null)
            {
                float total=2*boardWidth+spineWidth;
                float x=face==BookCoverFace.Back ? 0 : face==BookCoverFace.Spine ? boardWidth : boardWidth+spineWidth;
                Rect crop=d.EffectiveWrapCrop;
                float faceWidth=face==BookCoverFace.Spine ? spineWidth : boardWidth;
                var source=new Rect(crop.x+crop.width*x/total,crop.y,crop.width*faceWidth/total,crop.height);
                BookPrint.DrawImage(c.color,w,h,r,d.fullWrap,BookImageFit.Stretch,source);
            }
            Texture2D image=face==BookCoverFace.Front ? d.frontImage : face==BookCoverFace.Back ? d.backImage : d.spineImage;
            if(image!=null) BookPrint.DrawImage(c.color,w,h,r,image,d.imageFit);
            var target=(BookCoverTargets)(1<<(int)face);
            if(d.layers!=null)
                foreach(var layer in d.layers)
                {
                    if(layer==null || !layer.enabled || (layer.faces&target)==0) continue;
                    Draw(c,d,layer,face); c.Commit(layer);
                }
            return new BookCoverMaps(c,face);
        }

        static Vector2 SafeSize(Vector2 v,Vector2 max)
            => new Vector2(Mathf.Clamp(v.x,.2f,Mathf.Max(.2f,max.x)),Mathf.Clamp(v.y,.2f,Mathf.Max(.2f,max.y)));

        internal static int Compartments(float length,float spacing) =>
            Mathf.Clamp(2*Mathf.RoundToInt((length/Mathf.Max(.6f,spacing)-1)*.5f)+1,1,31);

        static void Draw(BookToolCanvas c,BookCoverDesign d,BookCoverLayer l,BookCoverFace face)
        {
            float line=Mathf.Clamp(l.lineMm,.06f,10f), inset=Mathf.Clamp(l.insetMm,0,Mathf.Min(c.mm.x,c.mm.y)*.47f);
            float repeat=Mathf.Clamp(l.repeatMm,.6f,1000),gap=Mathf.Clamp(l.gapMm,.2f,30);
            Vector2 center=Vector2.Scale(c.mm,new Vector2(Mathf.Clamp01(l.anchor.x),Mathf.Clamp01(l.anchor.y)));
            if(face==BookCoverFace.Spine && l.spineCompartment>=0)
            {
                var bands=d.layers.Find(layer=>layer!=null && layer.enabled && layer.kind==BookLayerKind.SpineBands && (layer.faces&BookCoverTargets.Spine)!=0);
                if(bands!=null)
                {
                    float margin=Mathf.Clamp(bands.insetMm,0,Mathf.Min(c.mm.x,c.mm.y)*.47f)+Mathf.Max(.2f,bands.gapMm);
                    float length=Mathf.Max(.1f,c.mm.y-2*margin);
                    int n=Compartments(c.mm.y-2*Mathf.Max(0,bands.insetMm),bands.repeatMm);
                    center.y=margin+length*(Mathf.Min(l.spineCompartment,n-1)+.5f)/n;
                }
            }
            Vector2 size=SafeSize(l.sizeMm,2*Vector2.one*Mathf.Max(c.mm.x,c.mm.y));
            Vector2 axis=Quaternion.Euler(0,0,l.rotation)*Vector3.right;
            Vector2 perp=new Vector2(-axis.y,axis.x);
            Rect panel=new Rect(inset,inset,c.mm.x-2*inset,c.mm.y-2*inset);
            int lines=Mathf.Clamp(l.lines,1,8);
            switch(l.kind)
            {
                case BookLayerKind.Rules:
                case BookLayerKind.Centerpiece:
                    if(l.kind==BookLayerKind.Centerpiece) panel=new Rect(center-size*.5f,size);
                    for(int i=0;i<lines;i++)
                    {
                        var box=Inset(panel,i*gap);
                        if(box.width<=line || box.height<=line) break;
                        Trace(c,Outline(box,l),line);
                    }
                    if(l.kind==BookLayerKind.Centerpiece && l.motif!=BookMotif.Plain)
                        new BookOrnament(c,center,axis*size.x*.76f,perp*size.y*.76f,line).Draw(l.motif);
                    break;
                case BookLayerKind.Border:
                    Border(c,l,panel,line,repeat); break;
                case BookLayerKind.Corners:
                    for(int i=0;i<4;i++)
                    {
                        if((l.cornerMask&(1<<i))==0)continue;
                        float sx=(i==0 || i==3) ? 1 : -1,sy=i<2 ? 1 : -1;
                        Vector2 a=new Vector2(sx>0 ? panel.xMin : panel.xMax,sy>0 ? panel.yMin : panel.yMax);
                        Vector2 u=new Vector2(sx*size.x,0),v=new Vector2(0,sy*size.y);
                        var tool=new BookOrnament(c,a+(u+v)*.5f,axis.x*u+axis.y*v,-axis.y*u+axis.x*v,line);
                        if(l.motif==BookMotif.Scroll) tool.CornerSpray(); else tool.Draw(l.motif);
                    }
                    break;
                case BookLayerKind.Field:
                    Field(c,l,panel,line,repeat);break;
                case BookLayerKind.SpineBands:
                case BookLayerKind.SpinePanels:
                    // An odd count always leaves an uninterrupted central compartment for the label.
                    int count=Compartments(panel.height,repeat);
                    if(l.kind==BookLayerKind.SpinePanels)
                    {
                        float step=panel.height/count;
                        for(int i=0;i<count;i++)
                        {
                            if(l.reserveCenter && i==count/2) continue;
                            Vector2 p=new Vector2(panel.center.x,panel.yMin+(i+.5f)*step);
                            float width=panel.width*.82f,height=step*.76f;
                            var stamp=new BookOrnament(c,p,Vector2.right*width*.87f,Vector2.up*height*.74f,line);
                            stamp.Draw(l.motif);
                            new BookOrnament(c,p-Vector2.up*height*.43f,Vector2.right*width,Vector2.up*height*.095f,line*.85f).Draw(BookMotif.Vine);
                            new BookOrnament(c,p+Vector2.up*height*.43f,Vector2.left*width,Vector2.down*height*.095f,line*.85f).Draw(BookMotif.Vine);
                            if(l.motif==BookMotif.Leaves) new BookOrnament(c,p,Vector2.left*width*.87f,Vector2.down*height*.74f,line).Draw(l.motif);
                        }
                        break;
                    }
                    for(int k=0;k<=count;k++) for(int i=0;i<lines;i++)
                    {
                        float y=Mathf.Lerp(panel.yMin+gap,panel.yMax-gap,(float)k/count)+(i-(lines-1)*.5f)*gap;
                        c.Stroke(new Vector2(panel.xMin,y),new Vector2(panel.xMax,y),line);
                    }
                    break;
                case BookLayerKind.Stamp:
                    if(!l.image) new BookOrnament(c,center,axis*size.x,perp*size.y,line).Draw(l.motif);
                    else Print(c,l,d,center,size,axis,perp);
                    break;
                default: Print(c,l,d,center,size,axis,perp); break;
            }
        }
        static void Print(BookToolCanvas c,BookCoverLayer l,BookCoverDesign d,Vector2 p,Vector2 size,Vector2 u,Vector2 v)
        {
            if(l.fitInsideFace)
            {
                float width=Mathf.Abs(u.x)*size.x+Mathf.Abs(v.x)*size.y;
                float height=Mathf.Abs(u.y)*size.x+Mathf.Abs(v.y)*size.y;
                float scale=Mathf.Min(1,2*Mathf.Min(p.x,c.mm.x-p.x)/width,2*Mathf.Min(p.y,c.mm.y-p.y)/height);
                size*=scale;
                if(size.x<=.01f || size.y<=.01f)return;
            }
            int w=Mathf.Clamp(Mathf.RoundToInt(size.x*c.scale),1,2048),h=Mathf.Clamp(Mathf.RoundToInt(size.y*c.scale),1,2048);
            var tmp=new Color32[w*h]; var r=new RectInt(0,0,w,h);
            if(l.kind==BookLayerKind.Image || l.kind==BookLayerKind.Stamp)
            {
                if(!l.image) return;
                BookPrint.DrawImage(tmp,w,h,r,l.image,l.fit);
            }
            else
            {
                string words=!string.IsNullOrEmpty(l.text) ? l.text : l.kind==BookLayerKind.Author ? d.author : l.kind==BookLayerKind.Volume ? d.volume : d.title;
                Font font=l.font ? l.font : d.font;
                BookPrint.DrawText(tmp,w,h,r,words,Color.white,font);
            }
            Vector2 ext=.5f*new Vector2(Mathf.Abs(u.x)*size.x+Mathf.Abs(v.x)*size.y,Mathf.Abs(u.y)*size.x+Mathf.Abs(v.y)*size.y);
            int xmax=Mathf.Min(c.width,Mathf.CeilToInt((p.x+ext.x)*c.scale)),ymax=Mathf.Min(c.height,Mathf.CeilToInt((p.y+ext.y)*c.scale));
            for(int y=Mathf.Max(0,(int)((p.y-ext.y)*c.scale));y<ymax;y++)
            for(int x=Mathf.Max(0,(int)((p.x-ext.x)*c.scale));x<xmax;x++)
            {
                Vector2 local=new Vector2(x+.5f,y+.5f)/c.scale-p;
                float s=Vector2.Dot(local,u)/size.x+.5f,t=Vector2.Dot(local,v)/size.y+.5f;
                if(s<0 || s>1 || t<0 || t>1) continue;
                var pixel=BookPrint.Sample(tmp,w,h,s,t);
                if(l.kind==BookLayerKind.Image) BookPrint.Blend(c.color,y*c.width+x,pixel,1);
                else
                {
                    byte mask=pixel.a;
                    if(l.kind==BookLayerKind.Stamp && l.stampChannel!=BookStampChannel.Alpha)
                    {
                        float light=(.2126f*pixel.r+.7152f*pixel.g+.0722f*pixel.b)/255f;
                        mask=(byte)Mathf.RoundToInt(pixel.a*(l.stampChannel==BookStampChannel.DarkInk ? 1-light : light));
                    }
                    c.Mark(y*c.width+x,mask);
                }
            }
        }
        static Rect Inset(Rect r,float mm) => new Rect(r.x+mm,r.y+mm,r.width-2*mm,r.height-2*mm);
        static void Trace(BookToolCanvas c,List<Vector2> path,float width)
        {
            for(int i=0;i<path.Count;i++) c.Stroke(path[i],path[(i+1)%path.Count],width);
        }
        static List<Vector2> Outline(Rect r,BookCoverLayer l)
        {
            var path=new List<Vector2>();
            if(l.contour==BookContour.Custom && l.contourPoints!=null && l.contourPoints.Count>=3)
            {
                foreach(var p in l.contourPoints) path.Add(new Vector2(Mathf.Lerp(r.xMin,r.xMax,p.x),Mathf.Lerp(r.yMin,r.yMax,p.y)));
                return path;
            }
            if(l.contour==BookContour.Oval || l.contour==BookContour.Arch)
            {
                float top=l.contour==BookContour.Arch ? .18f*r.height : r.height*.5f;
                Vector2 center=new Vector2(r.center.x,r.yMax-top);
                int count=l.contour==BookContour.Arch ? 40 : 80;
                for(int i=0;i<(l.contour==BookContour.Arch ? count+1 : count);i++)
                {
                    float a=i*Mathf.PI/40;
                    path.Add(center+new Vector2(Mathf.Cos(a)*r.width*.5f,Mathf.Sin(a)*top));
                }
                if(l.contour==BookContour.Arch){path.Add(r.min);path.Add(new Vector2(r.xMax,r.yMin));}
                return path;
            }
            float radius=Mathf.Clamp(l.radiusMm,0,.48f*Mathf.Min(r.width,r.height));
            Vector2[] corners={r.min,new Vector2(r.xMax,r.yMin),r.max,new Vector2(r.xMin,r.yMax)};
            for(int i=0;i<4;i++)
            {
                Vector2 p=corners[i];
                Vector2 a=(corners[(i+3)%4]-p).normalized*radius,b=(corners[(i+1)%4]-p).normalized*radius;
                switch(l.contour)
                {
                    case BookContour.Rounded: case BookContour.Concave:
                        for(int k=0;k<=10;k++)
                        {
                            float t=k*Mathf.PI/20;
                            path.Add(l.contour==BookContour.Concave ? p+a*Mathf.Cos(t)+b*Mathf.Sin(t) : p+a+b-b*Mathf.Cos(t)-a*Mathf.Sin(t));
                        }
                        break;
                    case BookContour.Stepped:path.Add(p+a);path.Add(p+a+b*.46f);path.Add(p+a*.46f+b*.46f);path.Add(p+a*.46f+b);path.Add(p+b);break;
                    case BookContour.Clipped:path.Add(p+a);path.Add(p+b);break;
                    default:path.Add(p);break;
                }
            }
            return path;
        }
        static void Border(BookToolCanvas c,BookCoverLayer l,Rect panel,float pen,float repeat)
        {
            var path=Outline(panel,l); int n=path.Count;
            if(l.motif==BookMotif.Plain){Trace(c,path,pen);return;}
            float band=Mathf.Max(.25f,l.bandWidthMm);
            if(l.contour==BookContour.Rectangle)
            {
                for(int i=0;i<n;i++)
                {
                    Vector2 a=path[i],b=path[(i+1)%n],u=(b-a).normalized,v=new Vector2(-u.y,u.x);
                    float len=Vector2.Distance(a,b); int count=Mathf.Clamp(Mathf.RoundToInt(len/repeat),1,400);
                    float step=len/count;
                    for(int k=0;k<count;k++) new BookOrnament(c,a+u*(k+.5f)*step,u*step,v*band,pen).Draw(l.motif);
                }
                return;
            }
            var arcs=new float[n+1]; for(int i=0;i<n;i++) arcs[i+1]=arcs[i]+Vector2.Distance(path[i],path[(i+1)%n]);
            int repeats=Mathf.Clamp(Mathf.RoundToInt(arcs[n]/repeat),1,1600);
            float stride=arcs[n]/repeats; int j=0;
            for(int i=0;i<repeats;i++)
            {
                float t=(i+.5f)*stride;while(j<n-1 && arcs[j+1]<=t)j++;
                Vector2 tangent=(path[(j+1)%n]-path[j]).normalized;
                new BookOrnament(c,path[j]+tangent*(t-arcs[j]),tangent*stride,new Vector2(-tangent.y,tangent.x)*band,pen).Draw(l.motif);
            }
        }
        static void Field(BookToolCanvas c,BookCoverLayer l,Rect panel,float pen,float repeat)
        {
            if(l.motif==BookMotif.Acanthus)
            {
                // A mirrored central bouquet with two smaller fans growing towards each end of the panel.
                float centreBand=Mathf.Clamp(l.reserveCenter ? l.clearAreaMm.y : 0,0,panel.height*.37f);
                float high=(panel.height-centreBand)*.5f;
                for(int sx=-1;sx<=1;sx+=2) for(int sy=-1;sy<=1;sy+=2)
                {
                    Vector2 u=Vector2.right*(panel.width*.48f*sx),v=Vector2.up*(high*.90f*sy);
                    Vector2 root=panel.center+Vector2.up*(centreBand*.48f*sy);
                    new BookOrnament(c,root+u*.5f+v*.50f,u,v,pen).Acanthus();
                    var fanCenter=panel.center+Vector2.right*(panel.width*.41f*sx);
                    new BookOrnament(c,fanCenter+Vector2.up*(centreBand*.24f*sy),u*.28f,v*.39f,pen*.72f).Acanthus();
                }
                return;
            }
            var path=Outline(panel,l);
            int nx=Mathf.Clamp(Mathf.RoundToInt(panel.width/repeat),1,96),ny=Mathf.Clamp(Mathf.RoundToInt(panel.height/repeat),1,120);
            float dx=panel.width/nx,dy=panel.height/ny;
            var clear=new Rect(Vector2.Scale(l.anchor,c.mm)-l.clearAreaMm*.5f,l.clearAreaMm);
            for(int y=0;y<ny;y++) for(int x=0;x<nx;x++)
            {
                Vector2 p=panel.min+new Vector2((x+.5f)*dx,(y+.5f)*dy);
                Vector2 size=new Vector2(dx*.90f,dy*.90f);
                if(l.reserveCenter && clear.Overlaps(new Rect(p-size*.5f,size))) continue;
                if(!Inside(path,p-size*.5f) || !Inside(path,p+size*.5f) ||
                    !Inside(path,p+new Vector2(size.x,-size.y)*.5f) || !Inside(path,p+new Vector2(-size.x,size.y)*.5f)) continue;
                new BookOrnament(c,p,Vector2.right*size.x*((x%2)==0 ? 1 : -1),Vector2.up*size.y*((y%2)==0 ? 1 : -1),pen).Draw(l.motif);
            }
        }
        static bool Inside(List<Vector2> polygon,Vector2 point)
        {
            bool inside=false;
            for(int i=0,j=polygon.Count-1;i<polygon.Count;j=i++)
            {
                var a=polygon[i];var b=polygon[j];
                if((a.y>point.y)!=(b.y>point.y) && point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
            }
            return inside;
        }
    }
}
