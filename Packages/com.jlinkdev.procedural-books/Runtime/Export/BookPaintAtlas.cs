using System;
using UnityEngine;

namespace JLink.Books
{
    /// <summary>Transfer printed color into a non-overlapping UV layout. Supply a mesh with unwrapped UV2.</summary>
    public static class BookPaintAtlas
    {
        public static Texture2D Transfer(Mesh mesh,Material[] materials,int size=2048)
        {
            if (!mesh || materials == null || materials.Length != mesh.subMeshCount)
                throw new ArgumentException("A source material is required per submesh.");
            var printUV=mesh.uv;
            var atlasUV=mesh.uv2;
            if (printUV.Length != mesh.vertexCount || atlasUV.Length != mesh.vertexCount)
                throw new ArgumentException("Both print UV and unwrapped UV2 coordinates are required.");
            size=Mathf.Clamp(size,64,4096);
            var color=new Color32[size*size];
            var filled=new byte[color.Length];
            for(int group=0;group<mesh.subMeshCount;group++)
            {
                Material material=materials[group];
                var texture=material ? material.mainTexture as Texture2D : null;
                Color32[] image=BookPrint.Read(texture);
                Color tint=material ? material.color : Color.white;
                var scale=material ? material.mainTextureScale : Vector2.one;
                var offset=material ? material.mainTextureOffset : Vector2.zero;
                var indices=mesh.GetTriangles(group);
                for(int i=0;i<indices.Length;i+=3)
                {
                    int a=indices[i], b=indices[i+1], c=indices[i+2];
                    Vector2 origin=atlasUV[a]*size, s=atlasUV[b]*size-origin, t=atlasUV[c]*size-origin;
                    float det=Cross(s,t);
                    if(Mathf.Abs(det)<.000001f) continue;
                    Vector2 lo=Vector2.Min(origin,Vector2.Min(origin+s,origin+t));
                    Vector2 hi=Vector2.Max(origin,Vector2.Max(origin+s,origin+t));
                    int minX=Mathf.Clamp(Mathf.FloorToInt(lo.x),0,size-1), maxX=Mathf.Clamp(Mathf.CeilToInt(hi.x),0,size-1);
                    int minY=Mathf.Clamp(Mathf.FloorToInt(lo.y),0,size-1), maxY=Mathf.Clamp(Mathf.CeilToInt(hi.y),0,size-1);
                    for(int y=minY;y<=maxY;y++)
                    for(int x=minX;x<=maxX;x++)
                    {
                        Vector2 d=new Vector2(x+.5f,y+.5f)-origin;
                        float u=Cross(d,t)/det,v=Cross(s,d)/det;
                        if(u<0 || v<0 || u+v>1) continue;
                        Color pixel=tint;
                        if(image!=null)
                        {
                            Vector2 uv=printUV[a]+u*(printUV[b]-printUV[a])+v*(printUV[c]-printUV[a]);
                            uv=Vector2.Scale(uv,scale)+offset;
                            if(texture.wrapModeU==TextureWrapMode.Repeat) uv.x=Mathf.Repeat(uv.x,1);
                            if(texture.wrapModeV==TextureWrapMode.Repeat) uv.y=Mathf.Repeat(uv.y,1);
                            pixel *= (Color)BookPrint.Sample(image,texture.width,texture.height,uv.x,uv.y);
                        }
                        color[y*size+x]=pixel; filled[y*size+x]=1;
                    }
                }
            }
            // Extend island colours into the gutter before filtering and mipmapping.
            for(byte pass=1;pass<=3;pass++)
            for(int y=1;y<size-1;y++)
            for(int x=1;x<size-1;x++)
            {
                int i=y*size+x;
                if(filled[i]!=0) continue;
                int n = filled[i-1]==pass ? i-1 : filled[i+1]==pass ? i+1 :
                    filled[i-size]==pass ? i-size : filled[i+size]==pass ? i+size : -1;
                if(n<0) continue;
                color[i]=color[n]; filled[i]=(byte)(pass+1);
            }
            var atlas=new Texture2D(size,size,TextureFormat.RGBA32,true) {name="Book painter atlas",wrapMode=TextureWrapMode.Clamp};
            atlas.SetPixels32(color); atlas.Apply();
            return atlas;
        }

        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
    }
}
