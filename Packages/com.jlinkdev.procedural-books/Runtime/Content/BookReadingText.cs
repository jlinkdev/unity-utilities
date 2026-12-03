using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    public readonly struct BookReadingLine
    {
        /// <summary>UTF-16 offsets in the original passage, excluding trailing whitespace.</summary>
        public readonly int Start,Length;
        public readonly float Baseline,Width;
        internal BookReadingLine(int start,int end,float baseline,float width)
        { Start=start;Length=end-start;Baseline=baseline;Width=width; }
    }

    public sealed class BookReadingLayout
    {
        readonly List<BookReadingLine> lines=new List<BookReadingLine>();
        internal readonly BookReadingFont typeface;
        public IReadOnlyList<BookReadingLine> Lines=>lines;
        public string Text { get; }
        public RectInt Area { get; }
        public float FontSizePixels { get; }
        public int StartIndex { get; }
        public int NextIndex { get; internal set; }
        public bool HasOverflow=>NextIndex<Text.Length;
        internal BookReadingLayout(string text,int start,RectInt area,float size,Font font)
        {
            Text=text;StartIndex=NextIndex=start;Area=area;FontSizePixels=size;
            typeface=BookReadingFont.Get(font,text);
        }
        internal void Add(BookReadingLine line)=>lines.Add(line);
    }

    /// <summary>Left-aligned, fixed-size book type. The box supplies the page's margins in bottom-left pixel coordinates.</summary>
    public static class BookReadingText
    {
        /// <summary>Wrap words and paginate in source-string coordinates. Blank lines add paragraph spacing in ems.
        /// A box shorter than one line returns its starting offset. Overlong words split at character boundaries.</summary>
        public static BookReadingLayout Layout(string text,int startIndex,RectInt area,float fontSizePixels,float lineSpacing=1.3f,
            Font font=null,float paragraphSpacing=.45f)
        {
            text=text??string.Empty;
            int start=Mathf.Clamp(startIndex,0,text.Length);
            if(start>0 && start<text.Length && char.IsSurrogatePair(text[start-1],text[start]))start--;
            float size=float.IsFinite(fontSizePixels) ? Mathf.Clamp(fontSizePixels,.25f,2048) : 12;
            var result=new BookReadingLayout(text,start,area,size,font);
            if(area.width<=0 || area.height<=0)return result;
            float baseline=area.yMax-result.typeface.ascent*size;
            float lowest=area.yMin+result.typeface.descent*size;
            float step=size*(float.IsFinite(lineSpacing) ? Mathf.Clamp(lineSpacing,.75f,8) : 1.3f);
            float gap=size*(float.IsFinite(paragraphSpacing) ? Mathf.Clamp(paragraphSpacing,0,8) : .45f);
            while(result.NextIndex<text.Length && baseline+.0001f>=lowest)
            {
                int cursor=result.NextIndex;
                while(cursor<text.Length && BreakSpace(text[cursor]))cursor++;
                result.NextIndex=cursor;
                if(cursor==text.Length)break;
                if(Newline(text[cursor]))
                {
                    result.NextIndex=AfterNewline(text,cursor);
                    // A paragraph continued on a fresh page starts at its top margin.
                    if(result.Lines.Count>0)baseline-=gap;
                    continue;
                }
                var line=WrapLine(result,cursor,baseline,out int next);
                if(next<=cursor)break;
                result.Add(line);
                result.NextIndex=next;
                baseline-=step;
            }
            return result;
        }

        static BookReadingLine WrapLine(BookReadingLayout page,int start,float baseline,out int next)
        {
            string text=page.Text;
            int cursor=start,lastInk=start,breakEnd=start,breakNext=start;
            float advance=0,inkWidth=0,breakWidth=0;
            while(cursor<text.Length && !Newline(text[cursor]))
            {
                char c=text[cursor];
                if(BreakSpace(c))
                {
                    breakEnd=lastInk;breakWidth=inkWidth;
                    do { advance+=page.typeface.Advance(text[cursor++],page.FontSizePixels); }
                    while(cursor<text.Length && BreakSpace(text[cursor]));
                    breakNext=cursor;
                    continue;
                }
                int count=GlyphLength(text,cursor);
                float width=page.typeface.Advance(c,page.FontSizePixels);
                if(cursor==start && width>page.Area.width)
                {
                    next=start;return default;
                }
                if(advance+width>page.Area.width && cursor>start)
                {
                    if(breakNext>start)
                    {
                        next=breakNext;return new BookReadingLine(start,breakEnd,baseline,breakWidth);
                    }
                    next=cursor;return new BookReadingLine(start,lastInk,baseline,inkWidth);
                }
                advance+=width;cursor+=count;lastInk=cursor;inkWidth=advance;
                if(c=='-' || c=='\u2010'){ breakEnd=breakNext=cursor;breakWidth=advance; }
            }
            next=cursor<text.Length ? AfterNewline(text,cursor) : cursor;
            return new BookReadingLine(start,lastInk,baseline,inkWidth);
        }
        static bool Newline(char c)=>c=='\r' || c=='\n' || c=='\u2028' || c=='\u2029';
        static bool BreakSpace(char c)=>(char.IsWhiteSpace(c) && c!='\u00a0' && c!='\u202f' && !Newline(c)) || c=='\u200b';
        static int AfterNewline(string text,int i)=>text[i]=='\r' && i+1<text.Length && text[i+1]=='\n' ? i+2 : i+1;
        static int GlyphLength(string text,int i)=>i+1<text.Length && char.IsSurrogatePair(text[i],text[i+1]) ? 2 : 1;

        /// <summary>Paint a completed layout into a readable RGBA buffer. Glyphs are clipped to its text box.</summary>
        public static void Draw(Color32[] pixels,int width,int height,BookReadingLayout layout,Color color)
        {
            if(layout==null)throw new ArgumentNullException(nameof(layout));
            if(pixels==null || width<0 || height<0 || (long)width*height>pixels.Length)
                throw new ArgumentException("The print buffer must hold the requested pixel dimensions.",nameof(pixels));
            var tint=(Color32)color;
            foreach(var line in layout.Lines)
            {
                float x=layout.Area.x;
                for(int i=line.Start;i<line.Start+line.Length;i+=GlyphLength(layout.Text,i))
                    x+=layout.typeface.DrawGlyph(pixels,width,height,layout.Area,layout.Text[i],x,line.Baseline,layout.FontSizePixels,tint);
            }
        }
    }
}
