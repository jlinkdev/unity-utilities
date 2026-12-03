using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    // Cache manuscript offsets independently of page textures. Random access never needs
    // to rasterize the intervening leaves, and reading forward lays each face out once.
    internal sealed class BookTypesetting
    {
        readonly List<int> offsets = new List<int> { 0 };

        internal static bool HasManuscript(BookContent content) =>
            content != null && content.textMode == BookTextMode.Readable && !string.IsNullOrEmpty(content.readingText);

        internal static float Em(BookRecipe recipe,int height)
        {
            float mm = recipe.content.typeSizeMm;
            if (!float.IsFinite(mm) || mm <= 0) mm = 3.5f;
            return Mathf.Clamp(mm,1.5f,10f)*.001f*height/Mathf.Max(.001f,recipe.pageHeight);
        }

        internal static void Size(BookRecipe recipe,BookContent content,bool reading,bool useDetailCap,out int width,out int height)
        {
            height = Mathf.Clamp(content.resolution,128,2048);
            if (reading)
            {
                float em = Em(recipe,height);
                height = Mathf.Clamp(Mathf.Max(height,Mathf.CeilToInt(height*18f/em)),128,2048);
            }
            else if (useDetailCap) height = Mathf.Min(height,384);
            float aspect = Mathf.Max(.001f,recipe.pageWidth)/Mathf.Max(.001f,recipe.pageHeight);
            // When a landscape sheet hits the texture limit, preserve the printed glyph proportions.
            height = Mathf.Min(height,Mathf.Max(1,Mathf.FloorToInt(2048f/aspect)));
            width = Mathf.Clamp(Mathf.RoundToInt(height*aspect),1,2048);
        }

        internal static RectInt PrintArea(BookContent content,int width,int height)
        {
            float margin = Mathf.Clamp(content.margin,.02f,.3f);
            int x = Mathf.RoundToInt(width*margin);
            int y = Mathf.RoundToInt(height*margin);
            return new RectInt(x,y,width-2*x,height-2*y);
        }

        internal static RectInt Column(RectInt area,int columns,int index)
        {
            if (columns <= 1) return area;
            int gutter = Mathf.Max(2,Mathf.RoundToInt(area.width*.055f));
            int width = (area.width-gutter)/2;
            return new RectInt(area.x+index*(width+gutter),area.y,width,area.height);
        }

        internal static int Body(BookRecipe recipe,Color32[] pixels,int width,int height,RectInt area,
            string text,int offset,Color color,int columns)
        {
            if (string.IsNullOrEmpty(text)) return offset;
            columns = Mathf.Clamp(columns,1,2);
            float spacing = recipe.content.lineSpacing;
            if (!float.IsFinite(spacing) || spacing < 1) spacing = 1.35f;
            for (int i=0;i<columns && offset<text.Length;i++)
            {
                var box = Column(area,columns,i);
                if (box.width<=0 || box.height<=0) break;
                var lines = BookReadingText.Layout(text,offset,box,Em(recipe,height),Mathf.Min(2f,spacing),recipe.content.font);
                if (lines.NextIndex <= offset) break;
                if (pixels != null) BookReadingText.Draw(pixels,width,height,lines,color);
                offset = lines.NextIndex;
            }
            return offset;
        }

        internal static RectInt BodyArea(RectInt area,bool heading)
        {
            if (heading) area.height -= Mathf.RoundToInt(area.height*.18f);
            return area;
        }

        int StartOf(BookRecipe recipe,int face,int width,int height,RectInt area)
        {
            var content = recipe.content;
            int first = Mathf.Max(1,content.readingStartPage);
            int limit = Mathf.Min(face,recipe.leafCount*2+1);
            while (offsets.Count <= limit-first)
            {
                int nextFace = first+offsets.Count-1;
                int offset = offsets[offsets.Count-1];
                if (offset == content.readingText.Length) return offset;
                if (content.FindPage(nextFace) == null && content.FindSpread(nextFace) == null)
                    offset = Body(recipe,null,width,height,area,content.readingText,offset,content.ink,content.columns);
                offsets.Add(offset);
            }
            return face<first ? 0 : offsets[limit-first];
        }

        internal void Print(BookRecipe recipe,int face,Color32[] pixels,int width,int height,RectInt area)
        {
            int offset = StartOf(recipe,face,width,height,area);
            int next = Body(recipe,pixels,width,height,area,recipe.content.readingText,offset,recipe.content.ink,recipe.content.columns);
            if (face-Mathf.Max(1,recipe.content.readingStartPage) == offsets.Count-1)
                offsets.Add(next);
        }

        internal int Unplaced(BookRecipe recipe)
        {
            var content = recipe.content;
            if (!HasManuscript(content)) return 0;
            if (Mathf.Max(1,content.readingStartPage) > 2*recipe.leafCount) return content.readingText.Length;
            Size(recipe,content,true,false,out int w,out int h);
            var area = BodyArea(PrintArea(content,w,h),!string.IsNullOrWhiteSpace(content.title));
            return content.readingText.Length-StartOf(recipe,2*recipe.leafCount+1,w,h,area);
        }
    }
}
