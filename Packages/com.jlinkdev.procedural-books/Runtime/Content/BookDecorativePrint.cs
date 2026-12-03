using UnityEngine;

namespace JLink.Books
{
    internal static class BookDecorativePrint
    {
        // Tiny silhouettes describe ascenders, bowls and descenders at shelf distance.
        // Each nibble is a row of three ink dots, starting at the baseline side.
        static readonly int[] Marks = {
            0x00657, 0x11757, 0x00343, 0x44757, 0x00763, 0x21722,
            0x00756, 0x11755, 0x02022, 0x11735, 0x01113, 0x00755,
            0x00355, 0x00252, 0x00643, 0x00326, 0x02723, 0x00557
        };

        struct Noise
        {
            uint state;
            internal Noise(int seed,int face,int block)
            {
                state = unchecked((uint)seed*747796405u+(uint)face*2891336453u+(uint)block*277803737u+1u);
                if (state == 0) state = 1;
                Next(); Next();
            }
            internal uint Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return state;
            }
            internal float Fraction() => (Next()>>8)*(1f/16777216f);
        }

        internal static void Draw(Color32[] pixels,int width,RectInt area,BookContent content,int face,int block,
            int columns,Color ink,float em)
        {
            float density = Mathf.Clamp01(content.printDensity);
            if (density <= 0 || area.width < 3 || area.height < 3) return;
            var random = new Noise(content.printSeed,face,block);
            float lineHeight = Mathf.Max(4f,em*Mathf.Clamp(content.lineSpacing,1f,2f));
            float dot = Mathf.Max(.35f,em*.136f);
            columns = Mathf.Clamp(columns,1,2);
            for (int c=0;c<columns;c++)
            {
                var col = BookTypesetting.Column(area,columns,c);
                float y = col.yMax-lineHeight*.76f;
                float fill = Mathf.Lerp(.25f,1f,Mathf.Sqrt(density))*(.95f+.05f*random.Fraction());
                float bottom = col.yMax-col.height*fill;
                while (y >= Mathf.Max(col.yMin,bottom))
                {
                    int lines = 3+(int)(random.Next()%6);
                    for (int i=0;i<lines && y>=Mathf.Max(col.yMin,bottom);i++,y-=lineHeight)
                    {
                        float x = col.xMin+(i==0 ? Mathf.Min(lineHeight*1.3f,col.width*.12f) : 0);
                        float right = col.xMin+col.width*(i==lines-1 ? .34f+.48f*random.Fraction() : .99f);
                        while (x < right)
                        {
                            int letters = 2+(int)(random.Next()%7);
                            if (x+letters*3.6f*dot>right) break;
                            for (int j=0;j<letters;j++)
                            {
                                int mark = Marks[(int)(random.Next()%(uint)Marks.Length)];
                                float glyphWidth = dot*(.82f+random.Fraction()*.28f);
                                for (int row=0;row<5;row++,mark>>=4)
                                    for (int bit=0;bit<3;bit++)
                                        if ((mark & (1<<bit))!=0)
                                            Dab(pixels,width,col,x+bit*glyphWidth,y+row*dot,glyphWidth,dot,ink);
                                x += 3.6f*glyphWidth;
                            }
                            x += dot*2.3f;
                        }
                    }
                    y -= lineHeight*.28f;
                }
            }
        }

        static void Dab(Color32[] pixels,int width,RectInt clip,float x,float y,float w,float h,Color ink)
        {
            int xEnd = Mathf.Min(clip.xMax,Mathf.CeilToInt(x+w));
            int yEnd = Mathf.Min(clip.yMax,Mathf.CeilToInt(y+h));
            for (int py=Mathf.Max(clip.yMin,Mathf.FloorToInt(y));py<yEnd;py++)
            {
                float dy = Mathf.Min(py+1,y+h)-Mathf.Max(py,y);
                for (int px=Mathf.Max(clip.xMin,Mathf.FloorToInt(x));px<xEnd;px++)
                {
                    float coverage = dy*(Mathf.Min(px+1,x+w)-Mathf.Max(px,x));
                    int index = py*width+px;
                    var paper = (Color)pixels[index];
                    var mixed = Color.Lerp(paper,ink,coverage*ink.a);
                    mixed.a = paper.a;
                    pixels[index] = mixed;
                }
            }
        }
    }
}
