using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    // The drawing space is measured in millimetres. Pixel coverage is evaluated only around each stroke.
    internal sealed class BookToolCanvas
    {
        internal readonly int width,height;
        internal readonly Vector2 mm;
        internal readonly float scale;
        internal readonly Color32[] color,finish;
        internal readonly float[] relief;
        readonly byte[] mask;
        readonly List<int> touched = new List<int>();
        public BookToolCanvas(int width,int height,Vector2 mm)
        {
            this.width=width; this.height=height; this.mm=mm; scale=height/mm.y;
            color=new Color32[width*height]; finish=new Color32[color.Length];
            relief=new float[color.Length]; mask=new byte[color.Length];
        }
        public void Clear(Color ground,BookGrain grain)
        {
            var baseColor=(Color32)ground;
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                int i=y*width+x;
                float variation=0;
                switch(grain)
                {
                    case BookGrain.Leather:
                        variation = Mathf.PerlinNoise(x/scale*.9f+.42f,y/scale*1.7f+.32f)-.5f;
                        variation += (Mathf.PerlinNoise(x/scale*5+.85f,y/scale*4+.72f)-.5f)*.5f; break;
                    case BookGrain.Cloth:
                        variation=.3f*(Mathf.Sin(x/scale*7f)+Mathf.Sin(y/scale*9f)); break;
                    case BookGrain.Paper:
                        variation = Mathf.PerlinNoise(x/scale*8+.5f,y/scale*8+.5f)-.5f; break;
                }
                float delta=variation*(grain==BookGrain.Paper ? 9 : 22);
                color[i]=new Color32(Channel(baseColor.r+delta),Channel(baseColor.g+delta),Channel(baseColor.b+delta),255);
                relief[i]=variation*.085f;
                finish[i]=new Color32(0,0,0,(byte)(grain==BookGrain.Cloth ? 50 : 85));
            }
        }
        static byte Channel(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v),0,255);

        public void Stroke(Vector2 a,Vector2 b,float lineMm)
        {
            a*=scale; b*=scale;
            Vector2 dir=b-a; float len=dir.sqrMagnitude;
            float r=Mathf.Max(.2f,lineMm*scale*.5f),pad=r+.65f;
            int xmin=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-pad));
            int xmax=Mathf.Min(width-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+pad));
            int ymin=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-pad));
            int ymax=Mathf.Min(height-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+pad));
            for(int y=ymin;y<=ymax;y++) for(int x=xmin;x<=xmax;x++)
            {
                Vector2 p=new Vector2(x+.5f,y+.5f)-a;
                if(len>0) p-=dir*Mathf.Clamp01(Vector2.Dot(p,dir)/len);
                float alpha=Mathf.Clamp01(r+.5f-p.magnitude);
                Mark(y*width+x,Channel(alpha*255));
            }
        }
        public void Mark(int i,byte coverage)
        {
            if(coverage<=mask[i]) return;
            if(mask[i]==0) touched.Add(i);
            mask[i]=coverage;
        }
        public void Commit(BookCoverLayer layer)
        {
            Color32 ink=layer.ink;
            float depth=.35f*Mathf.Clamp01(layer.relief); byte metal=0,gloss=90;
            bool tint=true;
            switch(layer.finish)
            {
                case BookToolFinish.GoldFoil: ink=new Color32(223,176,83,255); metal=217; gloss=198; depth*=-.55f; break;
                case BookToolFinish.SilverFoil: ink=new Color32(205,214,224,255); metal=232; gloss=204; depth*=-.55f; break;
                case BookToolFinish.Blind: depth*=-1; tint=false; gloss=124; break;
                case BookToolFinish.Raised: tint=false; gloss=112; break;
                case BookToolFinish.Ink: depth=0; break;
            }
            foreach(int i in touched)
            {
                float a=mask[i]/255f;
                if(tint) BookPrint.Blend(color,i,ink,a);
                else
                {
                    // Subtle burnish keeps blind marks visible under diffuse illumination.
                    var c=color[i]; float k=layer.finish==BookToolFinish.Blind ? 1-.19f*a : 1+.12f*a;
                    color[i]=new Color32(Channel(c.r*k),Channel(c.g*k),Channel(c.b*k),255);
                }
                relief[i]+=a*depth;
                finish[i]=Color32.Lerp(finish[i],new Color32(metal,0,0,gloss),a);
                mask[i]=0;
            }
            touched.Clear();
        }
        public Color32[] Normals()
        {
            var normal=new Color32[color.Length];
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                int i=y*width+x;
                float dx=(relief[y*width+Mathf.Min(x+1,width-1)]-relief[y*width+Mathf.Max(0,x-1)])*.5f*scale;
                float dy=(relief[Mathf.Min(y+1,height-1)*width+x]-relief[Mathf.Max(0,y-1)*width+x])*.5f*scale;
                Vector3 n=new Vector3(-dx,-dy,1).normalized;
                normal[i]=new Color32(Channel((n.x+1)*127.5f),Channel((n.y+1)*127.5f),Channel((n.z+1)*127.5f),255);
            }
            return normal;
        }
    }
}
