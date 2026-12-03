using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace JLink.Books
{
    // Freeze the requested font's glyph bitmaps before laying out a passage.
    // Other books can rebuild a dynamic Unity font atlas without moving these glyphs.
    internal sealed class BookReadingFont
    {
        static readonly BookReadingFont bundled=new BookReadingFont();
        static BookReadingFont lastCustom;
        readonly Font source;
        readonly string passage;
        readonly Dictionary<char,BookLetterpress.Letter> glyphs;
        readonly float em;
        public readonly float ascent=.8625f, descent=.25f;

        BookReadingFont() { }
        BookReadingFont(Font font,string text)
        {
            source=font;
            passage=text;
            int size=font.dynamic ? 64 : Mathf.Max(1,font.fontSize);
            var unique=new HashSet<char>(text) { ' ', '?' };
            var charset=new StringBuilder(unique.Count);
            foreach(char c in unique)
                if(!char.IsControl(c) && !char.IsSurrogate(c)) charset.Append(c);
            if(font.dynamic)font.RequestCharactersInTexture(charset.ToString(),size);
            var atlas=font.material ? font.material.mainTexture as Texture2D : null;
            var pixels=BookPrint.Read(atlas);
            if(pixels==null) return;
            var metrics=new Dictionary<char,CharacterInfo>();
            foreach(char c in unique)
                if(font.GetCharacterInfo(c,out var g,font.dynamic ? size : 0)) metrics.Add(c,g);
            int channel=BookPrint.GlyphChannel(pixels,atlas.width,atlas.height,metrics);
            if(channel<0)return;
            em=size;
            glyphs=new Dictionary<char,BookLetterpress.Letter>(metrics.Count);
            int asc=Mathf.CeilToInt(.82f*size), desc=Mathf.CeilToInt(.23f*size);
            foreach(var entry in metrics)
            {
                var m=entry.Value;
                var letter=new BookLetterpress.Letter { advance=m.advance,left=m.minX,bottom=m.minY,
                    width=Mathf.Max(0,m.maxX-m.minX),height=Mathf.Max(0,m.maxY-m.minY) };
                letter.ink=new byte[letter.width*letter.height];
                for(int y=0;y<letter.height;y++) for(int x=0;x<letter.width;x++)
                {
                    float u=(x+.5f)/letter.width,v=(y+.5f)/letter.height;
                    Vector2 uv=Vector2.Lerp(Vector2.Lerp(m.uvBottomLeft,m.uvBottomRight,u),Vector2.Lerp(m.uvTopLeft,m.uvTopRight,u),v);
                    var color=BookPrint.Sample(pixels,atlas.width,atlas.height,uv.x,uv.y);
                    letter.ink[y*letter.width+x]=channel==0 ? color.a : color.r;
                }
                glyphs.Add(entry.Key,letter);
                asc=Mathf.Max(asc,m.maxY);desc=Mathf.Max(desc,-m.minY);
            }
            ascent=asc/em;descent=desc/em;
        }
        public static BookReadingFont Get(Font font,string text)
        {
            if(!font)return bundled;
            if(lastCustom==null || lastCustom.source!=font || !ReferenceEquals(lastCustom.passage,text))
                lastCustom=new BookReadingFont(font,text);
            return lastCustom;
        }
        BookLetterpress.Letter Letter(char c,float size,out float scale)
        {
            if(glyphs!=null && glyphs.TryGetValue(c,out var g))
            { scale=size/em;return g; }
            scale=size/Mathf.Max(1,BookLetterpress.EmSize);
            return BookLetterpress.Lookup(c);
        }
        public float Advance(char c,float size)
        {
            if(c=='\u200b')return 0;
            bool tab=c=='\t';
            var g=Letter(tab || c=='\u00a0' ? ' ' : c,size,out float scale);
            return (g?.advance ?? 0)*scale*(tab ? 4 : 1);
        }
        public float DrawGlyph(Color32[] dst,int w,int h,RectInt area,char c,float x,float baseline,float size,Color32 color)
        {
            if(char.IsWhiteSpace(c) || c=='\u200b')return Advance(c,size);
            var g=Letter(c,size,out float scale);
            if(g==null)return 0;
            BookLetterpress.Paint(dst,w,h,area,g,x+g.left*scale,baseline+g.bottom*scale,scale,color);
            return g.advance*scale;
        }
    }
}
