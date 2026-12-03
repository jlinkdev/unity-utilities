using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JLink.Books.Tests
{
    public sealed class InteriorPrintTests
    {
        static BookRecipe Recipe()
        {
            var recipe = BookRecipe.Preset(BookFamily.ReveriesNotebook);
            recipe.pageWidth = .075f;
            recipe.pageHeight = .105f;
            recipe.leafCount = 5;
            recipe.content = new BookContent { resolution=512,typeSizeMm=6,margin=.12f };
            return recipe;
        }

        static Color32[] Face(BookRecipe recipe,int number)
        {
            var texture = BookPagePrinter.Print(recipe,number);
            try { return texture.GetPixels32(); }
            finally { Object.DestroyImmediate(texture); }
        }

        static uint Fingerprint(Color32[] pixels)
        {
            uint hash = 2166136261;
            foreach (var pixel in pixels) hash = unchecked((hash^pixel.r)*16777619);
            return hash;
        }

        [Test] public void DecorativePrintNeedsNoCopyAndIsStableAcrossSavesAndPageTurns()
        {
            var r = Recipe();
            r.content.textMode = BookTextMode.Decorative;
            var ink = Face(r,3);
            Assert.That(ink.Any(c => c.r < 150),Is.True);
            Assert.That(Fingerprint(Face(r.Copy(),3)),Is.EqualTo(Fingerprint(ink)));
            Assert.That(Fingerprint(Face(r,4)),Is.Not.EqualTo(Fingerprint(ink)));
            r.content.printSeed++;
            Assert.That(Fingerprint(Face(r,3)),Is.Not.EqualTo(Fingerprint(ink)));
            r.content.printDensity = 0;
            Assert.That(Face(r,3).All(c => c.Equals((Color32)r.paperColor)),Is.True);
        }

        [Test] public void DecorativeModeProtectsEndpapersAndAuthoredContent()
        {
            var r = Recipe();
            r.content.textMode = BookTextMode.Decorative;
            r.content.pages.Add(new BookPage { number=4, suppressDecorativePrint=true });
            foreach (int n in new[]{0,4,2*r.leafCount+1})
                Assert.That(Face(r,n).All(c => c.Equals((Color32)r.paperColor)),Is.True);
            r.content.pages.Add(new BookPage { number=2,body="The key is beneath the last stair." });
            var saved = Fingerprint(Face(r,2));
            r.content.textMode = BookTextMode.Readable;
            Assert.That(Fingerprint(Face(r,2)),Is.EqualTo(saved));
            var picture = new Texture2D(2,2);
            try
            {
                picture.SetPixels(Enumerable.Repeat(Color.red,4).ToArray()); picture.Apply();
                r.content.spreads.Add(new BookSpread { firstPage=6,artwork=picture });
                saved = Fingerprint(Face(r,7));
                r.content.textMode = BookTextMode.Decorative;
                Assert.That(Fingerprint(Face(r,7)),Is.EqualTo(saved));
            }
            finally { Object.DestroyImmediate(picture); }
        }

        [Test] public void ColumnsAndMarginsRemainOpenInDecorativePrint()
        {
            var r = Recipe();
            r.content.textMode = BookTextMode.Decorative;
            r.content.columns = 2;
            r.content.resolution = 2048;
            var texture = BookPagePrinter.Print(r,1);
            try
            {
                Assert.That(texture.height,Is.LessThanOrEqualTo(384));
                var pixels = texture.GetPixels32();
                var stock = (Color32)r.paperColor;
                for (int y=0;y<texture.height;y++)
                {
                    Assert.AreEqual(stock,pixels[y*texture.width+1]);
                    Assert.AreEqual(stock,pixels[y*texture.width+texture.width/2]);
                }
                Assert.That(texture.mipmapCount,Is.GreaterThan(1));
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void FlowResumesAfterAnIllustrationAndANumberedOverride(int columns)
        {
            var r = Recipe();
            r.content.columns = columns;
            string text = string.Join("\n\n",Enumerable.Range(1,60).Select(i =>
                $"Observation {i}. Low water exposed another course of stones. The steps were dry by noon."));
            r.content.readingText = text;
            r.leafCount = 1;
            r.content.readingStartPage = 2;
            int remaining = BookPagePrinter.CountUnplacedCharacters(r);
            Assert.That(remaining,Is.InRange(1,text.Length-1));
            int consumed = text.Length-remaining;
            r.content.readingText = text.Substring(consumed);
            var expected = Fingerprint(Face(r,2));
            r.leafCount = 4;
            r.content.readingStartPage = 1;
            r.content.readingText = text;
            var plate = new Texture2D(2,2);
            try
            {
                r.content.spreads.Add(new BookSpread { firstPage=2,artwork=plate });
                r.content.pages.Add(new BookPage { number=4,body="Plate index" });
                Assert.That(Fingerprint(Face(r,5)),Is.EqualTo(expected));
                Assert.That(Fingerprint(Face(r,1)),Is.Not.EqualTo(expected));
                Assert.That(BookPagePrinter.CountUnplacedCharacters(r),Is.LessThan(remaining));
                r.content.readingText = "Fin.";
                Assert.That(BookPagePrinter.CountUnplacedCharacters(r),Is.Zero);
                Assert.That(Face(r,5).All(c => c.Equals((Color32)r.paperColor)),Is.True);
            }
            finally { Object.DestroyImmediate(plate); }
        }

        [Test] public void LandscapePagesPreserveTypeProportionsAtTextureLimit()
        {
            var r = Recipe();
            r.pageWidth=.32f; r.pageHeight=.16f;
            r.content.resolution=2048; r.content.readingText="The long shore.";
            var texture=BookPagePrinter.Print(r,1);
            try
            {
                Assert.That(texture.width,Is.EqualTo(2048));
                Assert.That(texture.height,Is.EqualTo(1024));
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [Test] public void AColumnTooNarrowForTheFirstGlyphReportsOverflow()
        {
            var r=Recipe();
            r.pageWidth=.025f; r.content.margin=.3f; r.content.columns=2; r.content.typeSizeMm=10;
            r.content.readingText="Wide capitals require more space.";
            Assert.That(BookPagePrinter.CountUnplacedCharacters(r),Is.EqualTo(r.content.readingText.Length));
        }

        [Test] public void PrintedMaterialsFollowTheChangingPageAndRefreshAfterEdits()
        {
            var go = new GameObject("Book page cache");
            try
            {
                var r = Recipe();
                r.content.textMode = BookTextMode.Decorative;
                var book = go.AddComponent<ProceduralBook>();
                book.Apply(r);
                var first = book.PageMaterial(1);
                Assert.AreNotSame(first,book.PageMaterial(2));
                Assert.AreSame(first,book.PageMaterial(1));
                var before = Fingerprint(((Texture2D)first.mainTexture).GetPixels32());
                book.recipe.content.printSeed++;
                book.RefreshPageContent();
                var after = Fingerprint(((Texture2D)book.PageMaterial(1).mainTexture).GetPixels32());
                Assert.AreNotEqual(before,after);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
