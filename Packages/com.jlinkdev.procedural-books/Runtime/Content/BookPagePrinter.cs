using System;
using UnityEngine;

namespace JLink.Books
{
    public static class BookPagePrinter
    {
        public static int CountUnplacedCharacters(BookRecipe recipe) => new BookTypesetting().Unplaced(recipe);

        public static Texture2D Print(BookRecipe recipe, int number, Texture2D runtimeImage = null) =>
            Print(recipe,number,runtimeImage,new BookTypesetting());

        internal static Texture2D Print(BookRecipe recipe,int number,Texture2D runtimeImage,BookTypesetting typesetter)
        {
            var content = recipe.content ?? new BookContent();
            var page = content.FindPage(number);
            bool inside = number == 0 || number == recipe.leafCount * 2 + 1;
            var range = inside ? null : content.FindRange(number);
            var spread = content.FindSpread(number);
            var layout = page?.layout ?? range?.layout ?? (inside ? BookPageLayout.Blank : content.layout);
            string heading = page != null ? page.heading : inside ? null : content.title;
            bool manuscript = !inside && page == null && spread == null && BookTypesetting.HasManuscript(content)
                && number >= Mathf.Max(1,content.readingStartPage);
            bool decorativeMode = !inside && content.textMode == BookTextMode.Decorative;
            string body = page != null ? page.body : inside || manuscript || decorativeMode ? null : content.body;
            bool hasBlocks = page?.blocks != null && page.blocks.Exists(block => block != null &&
                (block.kind == BookBlockKind.Text ? !string.IsNullOrWhiteSpace(block.text) : block.image));
            bool hasTextBlocks = hasBlocks && page.blocks.Exists(block =>
                block != null && block.kind == BookBlockKind.Text && !string.IsNullOrWhiteSpace(block.text));
            bool hasBody = !string.IsNullOrWhiteSpace(body);
            bool hasArt = runtimeImage || page?.image || page?.spreadArtwork || spread?.artwork;
            bool decorative = decorativeMode && !(page?.suppressDecorativePrint ?? false) && !hasArt && !hasBlocks && !hasBody;
            BookTypesetting.Size(recipe,content,manuscript || hasBody || hasTextBlocks,
                decorative && !recipe.paperMaterial && !(range?.background),out int w,out int h);
            Color32 paper = recipe.paperColor;
            var pixels = new Color32[w*h];
            Array.Fill(pixels, paper);
            var full = new RectInt(0,0,w,h);
            if (recipe.paperMaterial && recipe.paperMaterial.mainTexture is Texture2D stock)
            {
                BookPrint.DrawImage(pixels,w,h,full,stock,BookImageFit.Stretch);
                for (int i=0;i<pixels.Length;i++) pixels[i]=(Color)pixels[i]*recipe.paperColor;
            }
            if (range?.background) BookPrint.DrawImage(pixels,w,h,full,range.background);
            var area = BookTypesetting.PrintArea(content,w,h);
            Rules(pixels,w,h,area,layout,Color.Lerp(paper,content.ink,.36f));
            Texture2D illustration = spread?.artwork ?? page?.spreadArtwork;
            if (illustration)
            {
                bool vertical = recipe.hinge == BookHinge.Top;
                int spreadWidth = vertical ? w : 2*w;
                int spreadHeight = vertical ? 2*h : h;
                var pair = new Color32[spreadWidth*spreadHeight];
                Array.Fill(pair,paper);
                BookPrint.DrawImage(pair,spreadWidth,spreadHeight,new RectInt(0,0,spreadWidth,spreadHeight),illustration);
                bool second = spread != null ? number != spread.firstPage : page.secondHalf;
                int xOffset = !vertical && (second != (recipe.hinge == BookHinge.Right)) ? w : 0;
                int yOffset = vertical && !second ? h : 0;
                for (int y=0;y<h;y++) Array.Copy(pair,(y+yOffset)*spreadWidth+xOffset,pixels,y*w,w);
            }
            if (page?.image) BookPrint.DrawImage(pixels,w,h,full,page.image);
            bool hasHeading = !string.IsNullOrWhiteSpace(heading);
            var textArea = BookTypesetting.BodyArea(area,hasHeading);
            if (hasHeading)
            {
                int headerBand = area.yMax-textArea.yMax;
                int cap = Mathf.Clamp(Mathf.RoundToInt(2.1f*BookTypesetting.Em(recipe,h)),1,headerBand);
                DrawText(pixels,w,h,new RectInt(area.x,textArea.yMax+(headerBand-cap)/2,area.width,cap),heading,content.ink,content.font);
            }
            if (manuscript) typesetter.Print(recipe,number,pixels,w,h,textArea);
            else if (hasBody) BookTypesetting.Body(recipe,pixels,w,h,textArea,body,0,content.ink,content.columns);
            else if (decorative) BookDecorativePrint.Draw(pixels,w,textArea,content,number,0,content.columns,content.ink,BookTypesetting.Em(recipe,h));
            if (page?.blocks != null)
            {
                foreach (var block in page.blocks)
                {
                    if (block == null) continue;
                    Rect r = block.bounds;
                    int x = Mathf.RoundToInt(w*Mathf.Clamp01(r.xMin)), y = Mathf.RoundToInt(h*Mathf.Clamp01(r.yMin));
                    var box = new RectInt(x,y,Mathf.RoundToInt(w*Mathf.Clamp01(r.xMax))-x,Mathf.RoundToInt(h*Mathf.Clamp01(r.yMax))-y);
                    if (box.width <= 0 || box.height <= 0) continue;
                    if (block.kind == BookBlockKind.Text) BookTypesetting.Body(recipe,pixels,w,h,box,block.text,0,block.ink,1);
                    else if (block.image) BookPrint.DrawImage(pixels,w,h,box,block.image);
                }
            }
            if (content.showPageNumbers && !inside && !(page?.suppressNumber ?? false))
            {
                int cap = Mathf.Min(area.y,Mathf.Max(3,Mathf.RoundToInt(BookTypesetting.Em(recipe,h)*.8f)));
                DrawText(pixels,w,h,new RectInt(area.x,(area.y-cap)/2,area.width,cap),number.ToString(),content.ink,content.font);
            }
            if (runtimeImage) BookPrint.DrawImage(pixels,w,h,full,runtimeImage);
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,true) {
                name = "Book page "+number, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        static void DrawText(Color32[] pixels,int w,int h,RectInt area,string text,Color32 color,Font font)
        {
            if (!string.IsNullOrWhiteSpace(text) && area.width > 0 && area.height > 0)
                BookPrint.DrawText(pixels,w,h,area,text,color,font);
        }

        static void Rules(Color32[] pixels,int w,int h,RectInt area,BookPageLayout layout,Color32 color)
        {
            if (layout == BookPageLayout.Blank || layout == BookPageLayout.Illustrated) return;
            int step = Mathf.Max(5,h / 30);
            for (int y=area.yMin;y<area.yMax;y++)
            {
                int dy = area.yMax - 1 - y;
                bool horizontal = dy % step == 0;
                if (layout == BookPageLayout.Manuscript)
                {
                    int space = Mathf.Max(2,step/3);
                    horizontal = dy % space == 0 && (dy / space) % 9 < 5;
                }
                for (int x=area.xMin;x<area.xMax;x++)
                {
                    bool vertical = (x-area.xMin) % step == 0;
                    if (layout == BookPageLayout.DotGrid ? horizontal && vertical :
                        horizontal || layout == BookPageLayout.Grid && vertical) pixels[y*w+x] = color;
                }
            }
        }
    }
}
