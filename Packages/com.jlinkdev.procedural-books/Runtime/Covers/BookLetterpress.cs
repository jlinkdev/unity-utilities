using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace JLink.Books
{
    /// <summary>Package-local print impressions from the OFL-licensed Forum Regular.
    /// The CPU renderer uses the same glyph coverage and metrics in players and offline bakes.</summary>
    internal static class BookLetterpress
    {
        internal sealed class Letter
        {
            public float advance;
            public int left,bottom,width,height;
            public byte[] ink;
        }
        static Dictionary<char,Letter> letters;
        static int em;
        internal static int EmSize
        {
            get { if(letters==null) Load(); return em; }
        }
        internal static Letter Lookup(char c)
        {
            if(letters==null) Load();
            if(letters.TryGetValue(c,out var g)) return g;
            letters.TryGetValue('?',out g);
            return g;
        }
        static void Load()
        {
            var data=Resources.Load<TextAsset>("JLinkBooks/Letterpress");
            letters=new Dictionary<char,Letter>();
            if(!data) return;
            using(var stream=new MemoryStream(data.bytes))
            using(var zip=new GZipStream(stream,CompressionMode.Decompress))
            using(var reader=new BinaryReader(zip))
            {
                em=reader.ReadUInt16();
                int n=reader.ReadUInt16();
                for(int i=0;i<n;i++)
                {
                    char key=(char)reader.ReadUInt16();
                    var g=new Letter {advance=reader.ReadUInt16()/16f,left=reader.ReadInt16(),bottom=reader.ReadInt16(),
                        width=reader.ReadUInt16(),height=reader.ReadUInt16()};
                    g.ink=reader.ReadBytes(g.width*g.height);
                    letters.Add(key,g);
                }
            }
        }
        public static bool Draw(Color32[] dst,int w,int h,RectInt area,string[] lines,Color32 tint)
        {
            if(letters==null) Load();
            float longest=0;
            int low=int.MaxValue,high=int.MinValue;
            var lengths=new float[lines.Length];
            for(int i=0;i<lines.Length;i++)
            {
                foreach(char c in lines[i])
                {
                    if(!letters.TryGetValue(c,out var g)) return false;
                    lengths[i]+=g.advance;
                    if(g.height==0)continue;
                    low=Mathf.Min(low,g.bottom);high=Mathf.Max(high,g.bottom+g.height);
                }
                longest=Mathf.Max(longest,lengths[i]);
            }
            if(high<=low || longest<=0)return true;
            float leading=em*1.13f,textHeight=high-low+(lines.Length-1)*leading;
            float scale=Mathf.Min(area.width/longest,area.height/textHeight);
            float baseline=area.center.y+textHeight*scale*.5f-high*scale;
            for(int i=0;i<lines.Length;i++)
            {
                float x=area.center.x-lengths[i]*scale*.5f;
                foreach(char c in lines[i])
                {
                    var g=letters[c];
                    Paint(dst,w,h,area,g,x+g.left*scale,baseline+g.bottom*scale,scale,tint);
                    x+=g.advance*scale;
                }
                baseline-=leading*scale;
            }
            return true;
        }
        internal static void Paint(Color32[] dst,int w,int h,RectInt area,Letter g,float x0,float y0,float scale,Color32 tint)
        {
            if(g.width==0 || g.height==0)return;
            int xMin=Mathf.Max(Mathf.Max(0,area.xMin),Mathf.CeilToInt(x0-.5f));
            int yMin=Mathf.Max(Mathf.Max(0,area.yMin),Mathf.CeilToInt(y0-.5f));
            int xMax=Mathf.Min(Mathf.Min(w,area.xMax),Mathf.CeilToInt(x0+g.width*scale-.5f));
            int yMax=Mathf.Min(Mathf.Min(h,area.yMax),Mathf.CeilToInt(y0+g.height*scale-.5f));
            // Sample each glyph across the footprint of a destination texel, preserving thin serifs at thumbnail sizes.
            int taps=Mathf.Clamp(Mathf.CeilToInt(1/scale),1,4);
            float inv=1f/(taps*taps*255);
            for(int y=yMin;y<yMax;y++) for(int x=xMin;x<xMax;x++)
            {
                float sum=0;
                for(int j=0;j<taps;j++) for(int k=0;k<taps;k++)
                {
                    float fx=(x+(k+.5f)/taps-x0)/scale-.5f;
                    float fy=(y+(j+.5f)/taps-y0)/scale-.5f;
                    if(fx<-.5f || fy<-.5f || fx>=g.width-.5f || fy>=g.height-.5f)continue;
                    fx=Mathf.Clamp(fx,0,g.width-1);fy=Mathf.Clamp(fy,0,g.height-1);
                    int ix=(int)fx,iy=(int)fy,ix1=Mathf.Min(ix+1,g.width-1),iy1=Mathf.Min(iy+1,g.height-1);
                    float a=Mathf.Lerp(g.ink[iy*g.width+ix],g.ink[iy*g.width+ix1],fx-ix);
                    float b=Mathf.Lerp(g.ink[iy1*g.width+ix],g.ink[iy1*g.width+ix1],fx-ix);
                    sum+=Mathf.Lerp(a,b,fy-iy);
                }
                BookPrint.Blend(dst,y*w+x,tint,sum*inv);
            }
        }
    }
}
