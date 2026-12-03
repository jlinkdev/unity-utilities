using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    public enum BookPageLayout { Blank, Lined, Grid, DotGrid, Manuscript, Illustrated }
    public enum BookBlockKind { Text, Image }
    public enum BookTextMode { Readable, Decorative }

    [Serializable]
    public sealed class BookPageBlock
    {
        public BookBlockKind kind;
        [Tooltip("Page-relative rectangle, measured from the lower left.")]
        public Rect bounds = new Rect(.12f, .12f, .76f, .22f);
        [TextArea] public string text;
        public Texture2D image;
        public Color ink = Color.black;
    }

    [Serializable]
    public sealed class BookPage
    {
        [Min(0)] public int number = 1;
        public string bookmark;
        public BookPageLayout layout;
        public Texture2D image;
        public string heading;
        [TextArea] public string body;
        public bool suppressNumber;
        public bool suppressDecorativePrint;
        [HideInInspector] public Texture2D spreadArtwork;
        [HideInInspector] public bool secondHalf;
        public List<BookPageBlock> blocks = new List<BookPageBlock>();
    }

    [Serializable]
    public sealed class BookPageRange
    {
        [Min(1)] public int first = 1, last = 8;
        public BookPageLayout layout;
        public Texture2D background;
    }

    [Serializable]
    public sealed class BookSpread
    {
        [Tooltip("First face in reading order. Set to 2 for the spread containing pages 2 and 3.")]
        [Min(0)] public int firstPage = 2;
        public Texture2D artwork;
    }

    [Serializable]
    public sealed class BookContent
    {
        public BookTextMode textMode;
        [TextArea(4,12)] public string readingText;
        [Min(1)] public int readingStartPage = 1;
        [Range(1.5f,10f)] public float typeSizeMm = 3.5f;
        [Range(1f,2f)] public float lineSpacing = 1.35f;
        [Range(1,2)] public int columns = 1;
        [Range(0,1)] public float printDensity = .68f;
        public int printSeed = 123;
        public BookPageLayout layout;
        public bool showPageNumbers;
        public string title;
        [TextArea] public string body;
        [Range(.02f,.3f)] public float margin = .10f;
        [Range(128,2048)] public int resolution = 512;
        public Color ink = new Color(.14f,.11f,.09f);
        public Font font;
        public List<BookPageRange> ranges = new List<BookPageRange>();
        public List<BookSpread> spreads = new List<BookSpread>();
        public List<BookPage> pages = new List<BookPage>();

        public BookPage FindPage(int number) => pages?.FindLast(p => p != null && p.number == number);

        public int FindBookmark(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || pages == null) return -1;
            var page = pages.Find(p => p != null && string.Equals(p.bookmark, name, StringComparison.OrdinalIgnoreCase));
            return page == null ? -1 : page.number;
        }

        public BookPageRange FindRange(int number) => ranges?.FindLast(r => r != null && number >= r.first && number <= r.last);

        public BookSpread FindSpread(int number) => spreads?.FindLast(s => s != null && s.artwork &&
            (number == s.firstPage || number == s.firstPage + 1));
    }

    public partial class BookRecipe
    {
        public BookContent content = new BookContent();

        // Leaf indices are zero-based. Each leaf carries its recto and verso together.
        public void MoveLeaf(int from, int to)
        {
            if (from < 0 || to < 0 || from >= leafCount || to >= leafCount)
                throw new ArgumentOutOfRangeException();
            if (from == to) return;
            RemapContents(n =>
            {
                if (n <= 0 || n > 2 * leafCount) return n;
                int leaf = (n - 1) / 2;
                if (leaf == from) return n + 2 * (to - from);
                if (leaf > from && leaf <= to) return n - 2;
                if (leaf >= to && leaf < from) return n + 2;
                return n;
            });
        }

        public void InsertLeaf(int index)
        {
            if (index < 0 || index > leafCount) throw new ArgumentOutOfRangeException(nameof(index));
            if (leafCount >= 3000) throw new InvalidOperationException("The book already has 3000 leaves.");
            int first = 2 * index + 1;
            RemapContents(n => n < first ? n : n + 2);
            leafCount++;
        }

        void RemapContents(Func<int,int> map)
        {
            if (content == null) return;
            if (!string.IsNullOrEmpty(content.readingText))
                content.readingStartPage = map(Mathf.Max(1,content.readingStartPage));
            // Each half of an illustrated spread follows its leaf, even after the facing pair changes.
            if (content.spreads != null)
            {
                foreach (var spread in content.spreads)
                {
                    if (spread == null || !spread.artwork) continue;
                    for (int half = 0; half < 2; half++)
                    {
                        int number = spread.firstPage + half;
                        if (number == map(number)) continue;
                        // Both halves are materialized below if either changes.
                        BreakSpread(spread);
                        break;
                    }
                }
                content.spreads.RemoveAll(s => s != null && !s.artwork);
            }
            if (content.pages != null)
                foreach (var page in content.pages) if (page != null) page.number = map(page.number);
            if (content.ranges == null) return;
            var updated = new List<BookPageRange>();
            foreach (var range in content.ranges)
            {
                if (range == null) continue;
                var faces = new List<int>();
                for (int n = Mathf.Max(0,range.first); n <= Mathf.Min(2*leafCount+1,range.last); n++)
                    faces.Add(map(n));
                faces.Sort();
                BookPageRange run = null;
                foreach (int face in faces)
                {
                    if (run != null && run.last + 1 == face) { run.last = face; continue; }
                    run = new BookPageRange { first = face, last = face, layout = range.layout, background = range.background };
                    updated.Add(run);
                }
            }
            content.ranges = updated;
        }

        void BreakSpread(BookSpread spread)
        {
            content.pages ??= new List<BookPage>();
            for (int half = 0; half < 2; half++)
            {
                int number = spread.firstPage + half;
                var page = content.FindPage(number);
                if (page == null)
                {
                    page = new BookPage { number = number, layout = content.FindRange(number)?.layout ?? content.layout,
                        heading = content.title, body = content.body };
                    content.pages.Add(page);
                }
                page.spreadArtwork = spread.artwork;
                page.secondHalf = half == 1;
            }
            spread.artwork = null;
        }
    }
}
