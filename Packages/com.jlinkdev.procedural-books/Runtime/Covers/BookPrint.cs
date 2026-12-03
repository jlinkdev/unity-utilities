using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JLink.Books
{
    /// <summary>Print helpers shared by covers and page layouts. Rectangles use bottom-left pixel coordinates.</summary>
    public static class BookPrint
    {
        static Font defaultFont;
        public static void DrawText(Color32[] pixels, int width, int height, RectInt area, string text, Color color, Font font = null)
        {
            if (string.IsNullOrWhiteSpace(text) || area.width < 1 || area.height < 1) return;
            var lines = text.Replace("\r","").Split('\n');
            var tint = (Color32)color;
            if(!font && BookLetterpress.Draw(pixels,width,height,area,lines,tint)) return;
            if (font == null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                font = defaultFont;
            }
            if (font && TryDrawGlyphs(pixels,width,height,area,lines,tint,font)) return;
            if (!BookLetterpress.Draw(pixels,width,height,area,lines,tint))
                DrawBlockLetters(pixels,width,height,area,lines,tint);
        }

        static bool TryDrawGlyphs(Color32[] dst,int w,int h,RectInt area,string[] lines,Color32 tint,Font font)
        {
            int em = font.dynamic ? Mathf.Clamp(area.height / lines.Length,12,96) : font.fontSize;
            int request = font.dynamic ? em : 0;
            if (font.dynamic) font.RequestCharactersInTexture(string.Join("",lines),em);
            var atlas = font.material == null ? null : font.material.mainTexture as Texture2D;
            Color32[] ink = Read(atlas);
            if (ink == null) return false;
            var glyphs = new Dictionary<char,CharacterInfo>();
            var lengths = new float[lines.Length];
            int minY = int.MaxValue,maxY = int.MinValue;
            for(int i=0;i<lines.Length;i++)
                foreach(char letter in lines[i])
                {
                    if (!glyphs.TryGetValue(letter,out var g))
                    {
                        if (!font.GetCharacterInfo(letter,out g,request)) continue;
                        glyphs.Add(letter,g);
                    }
                    lengths[i] += g.advance;
                    minY = Mathf.Min(minY,g.minY); maxY = Mathf.Max(maxY,g.maxY);
                }
            if (maxY <= minY) return false;
            int channel = GlyphChannel(ink,atlas.width,atlas.height,glyphs);
            // Different graphics backends expose single-channel font coverage in alpha or red.
            // An unreadable/placeholder atlas has no strokes and would fill whole letter bounds.
            if(channel<0) return false;
            int leading = Mathf.Max(maxY-minY+2,Mathf.CeilToInt(em*1.18f));
            float textHeight = maxY-minY + (lines.Length-1)*leading;
            float longest = Mathf.Max(lengths);
            if (longest <= 0) return false;
            float scale = Mathf.Min(area.width/longest,area.height/textHeight);
            float baseline = area.y + (area.height + textHeight*scale)*.5f-maxY*scale;
            for(int i=0;i<lines.Length;i++)
            {
                float cursor = area.x+(area.width-lengths[i]*scale)*.5f;
                foreach(char letter in lines[i])
                {
                    if (!glyphs.TryGetValue(letter,out var g)) continue;
                    float x0=cursor+g.minX*scale, x1=cursor+g.maxX*scale;
                    float y0=baseline+g.minY*scale,y1=baseline+g.maxY*scale;
                    for(int y=Mathf.Max(0,Mathf.CeilToInt(y0-.5f)); y<h && y+.5f<y1;y++)
                    for(int x=Mathf.Max(0,Mathf.CeilToInt(x0-.5f)); x<w && x+.5f<x1;x++)
                    {
                        float u=(x+.5f-x0)/(x1-x0),v=(y+.5f-y0)/(y1-y0);
                        Vector2 uv=Vector2.Lerp(Vector2.Lerp(g.uvBottomLeft,g.uvBottomRight,u),Vector2.Lerp(g.uvTopLeft,g.uvTopRight,u),v);
                        var sample = Sample(ink,atlas.width,atlas.height,uv.x,uv.y);
                        float a = (channel==0 ? sample.a : sample.r)/255f;
                        Blend(dst,y*w+x,tint,a);
                    }
                    cursor+=g.advance*scale;
                }
                baseline-=leading*scale;
            }
            return true;
        }

        internal static int GlyphChannel(Color32[] atlas,int w,int h,Dictionary<char,CharacterInfo> glyphs)
        {
            int count=0, alphaClear=0,alphaInk=0,redClear=0,redInk=0;
            foreach(var pair in glyphs)
            {
                var g=pair.Value;
                if(g.maxX<=g.minX || g.maxY<=g.minY) continue;
                for(int y=0;y<10;y++) for(int x=0;x<10;x++)
                {
                    float u=(x+.5f)/10f,v=(y+.5f)/10f;
                    Vector2 uv=Vector2.Lerp(Vector2.Lerp(g.uvBottomLeft,g.uvBottomRight,u),
                        Vector2.Lerp(g.uvTopLeft,g.uvTopRight,u),v);
                    var pixel=Sample(atlas,w,h,uv.x,uv.y);
                    if(pixel.a<48) alphaClear++;
                    if(pixel.a>128) alphaInk++;
                    if(pixel.r<48) redClear++;
                    if(pixel.r>128) redInk++;
                    count++;
                }
            }
            int threshold=Mathf.Max(1,count/50);
            if(alphaClear>=threshold && alphaInk>=threshold) return 0;
            if(redClear>=threshold && redInk>=threshold) return 1;
            return -1;
        }

        // A small engraved block alphabet keeps printed labels available in headless mesh bakes.
        const string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-.,!?:/";
        static readonly string[] Letters={
            "0E11111F111111","1E11111E11111E","0F10101010100F","1E11111111111E",
            "1F10101E10101F","1F10101E101010","0F10101711110F","1111111F111111",
            "1F04040404041F","0702020212120C","11121418141211","1010101010101F",
            "111B1515111111","11191915131311","0E11111111110E","1E11111E101010",
            "0E11111115120D","1E11111E141211","0F10100E01011E","1F040404040404",
            "1111111111110E","11111111110A04","11111115151B11","11110A040A1111",
            "11110A04040404","1F01020408101F","0E11131519110E","040C040404040E",
            "0E11010204081F","1E01010601011E","02060A121F0202","1F10101E01011E",
            "0610101E11110E","1F010204080808","0E11110E11110E","0E11110F01010C",
            "0000001F000000","00000000000C0C","00000000000604","04040404040004",
            "0E110102040004","000C0C000C0C00","01020204080810"};
        static readonly byte[][] Rows=Array.ConvertAll(Letters,Decode);
        static byte[] Decode(string glyph)
        {
            var rows=new byte[7];
            for(int i=0;i<rows.Length;i++) rows[i]=Convert.ToByte(glyph.Substring(i*2,2),16);
            return rows;
        }
        static void DrawBlockLetters(Color32[] dst,int w,int h,RectInt r,string[] lines,Color32 tint)
        {
            int longest=1;
            foreach(string line in lines) longest=Mathf.Max(longest,line.Length);
            float s=Mathf.Min((float)r.width/(6*longest-1),(float)r.height/(9*lines.Length-2));
            for(int y=Mathf.Max(0,r.yMin);y<Mathf.Min(h,r.yMax);y++)
            {
                int row=Mathf.FloorToInt((r.center.y + s*(9*lines.Length-2)*.5f-y-.5f)/s);
                if(row<0 || row/9>=lines.Length || row%9>=7) continue;
                string line=lines[row/9];
                for(int x=Mathf.Max(0,r.xMin);x<Mathf.Min(w,r.xMax);x++)
                {
                    int col=Mathf.FloorToInt((x+.5f-r.center.x+s*(6*line.Length-1)*.5f)/s);
                    if(col<0 || col/6>=line.Length || col%6==5) continue;
                    int entry=Alphabet.IndexOf(char.ToUpperInvariant(line[col/6])); if(entry<0) continue;
                    if ((Rows[entry][row%9] & (16>>(col%6)))!=0)
                        Blend(dst,y*w+x,tint,1);
                }
            }
        }

        public static void DrawImage(Color32[] pixels,int width,int height,RectInt area,Texture2D image,BookImageFit fit=BookImageFit.Contain)
            => DrawImage(pixels,width,height,area,image,fit,new Rect(0,0,1,1));
        internal static void DrawImage(Color32[] pixels,int width,int height,RectInt area,Texture2D image,BookImageFit fit,Rect source)
        {
            var data=Read(image);
            if(data==null || area.width<1 || area.height<1) return;
            float aspect=(source.width*image.width*area.height)/(source.height*image.height*area.width);
            float sx=1, sy=1;
            if(fit==BookImageFit.Crop){ if(aspect>1) sx=1/aspect; else sy=aspect; }
            if(fit==BookImageFit.Contain){ if(aspect>1) sy=aspect; else sx=1/aspect; }
            for(int y=Mathf.Max(0,area.y);y<Mathf.Min(height,area.yMax);y++)
            for(int x=Mathf.Max(0,area.x);x<Mathf.Min(width,area.xMax);x++)
            {
                float u=((x+.5f-area.x)/area.width-.5f)*sx+.5f;
                float v=((y+.5f-area.y)/area.height-.5f)*sy+.5f;
                if(u<0 || u>1 || v<0 || v>1) continue;
                Blend(pixels,y*width+x,Sample(data,image.width,image.height,source.x+u*source.width,source.y+v*source.height),1);
            }
        }

        internal static Color32[] Read(Texture2D texture)
        {
            if(texture==null) return null;
            if(texture.isReadable) return texture.GetPixels32();
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return null;
            var previous=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D copy=null;
            try
            {
                Graphics.Blit(texture,rt); RenderTexture.active=rt;
                copy=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
                copy.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                return copy.GetPixels32();
            }
            finally { RenderTexture.active=previous; RenderTexture.ReleaseTemporary(rt); BookCoverMaps.DestroyOwned(copy); }
        }

        internal static Color32 Sample(Color32[] src,int w,int h,float u,float v)
        {
            float fx=Mathf.Clamp(u*w-.5f,0,w-1),fy=Mathf.Clamp(v*h-.5f,0,h-1);
            int x=(int)fx,y=(int)fy,xx=Mathf.Min(w-1,x+1),yy=Mathf.Min(h-1,y+1);
            return Color32.Lerp(Color32.Lerp(src[y*w+x],src[y*w+xx],fx-x),
                Color32.Lerp(src[yy*w+x],src[yy*w+xx],fx-x),fy-y);
        }
        internal static void Blend(Color32[] pixels,int i,Color32 c,float opacity)
        {
            float alpha=c.a/255f*opacity;
            if(alpha<=0) return;
            var old=pixels[i]; float a=alpha+old.a/255f*(1-alpha);
            var mixed=Color32.Lerp(old,c,alpha/a); mixed.a=(byte)Mathf.RoundToInt(a*255);
            pixels[i]=mixed;
        }
    }
}
