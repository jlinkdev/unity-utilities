using System;
using System.IO;
using System.Linq;
using JLink.Books.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JLink.Books.Tests
{
    public sealed class BookPublishingTests
    {
        GameObject root;
        Texture2D illustration;

        [TearDown] public void Cleanup()
        {
            if(root) UnityEngine.Object.DestroyImmediate(root);
            if(illustration) UnityEngine.Object.DestroyImmediate(illustration);
        }

        BookRecipe PrintedPair()
        {
            var recipe = BookRecipe.Preset(BookFamily.ReveriesNotebook);
            recipe.pageWidth = recipe.pageHeight = .16f;
            recipe.content.resolution = 128;
            illustration = new Texture2D(2,1,TextureFormat.RGBA32,false);
            illustration.SetPixels(new[]{Color.red,Color.blue}); illustration.Apply();
            recipe.content.spreads.Add(new BookSpread {firstPage=2,artwork=illustration});
            return recipe;
        }

        static Color Center(BookRecipe r,int page)
        {
            var result=BookPagePrinter.Print(r,page);
            try { return result.GetPixel(result.width/2,result.height/2); }
            finally { UnityEngine.Object.DestroyImmediate(result); }
        }

        [TestCase(BookHinge.Left,true)]
        [TestCase(BookHinge.Right,false)]
        public void FacingArtworkFollowsReadingDirection(BookHinge hinge,bool firstIsRed)
        {
            var r=PrintedPair(); r.hinge=hinge;
            var a=Center(r,2); var b=Center(r,3);
            Assert.That(a.r>a.b,Is.EqualTo(firstIsRed));
            Assert.That(b.b>b.r,Is.EqualTo(firstIsRed));
        }

        [Test] public void InsertingLeafPreservesEndpapersRangesAndSeparatedArtwork()
        {
            var r=PrintedPair(); r.leafCount=4;
            r.content.pages.Add(new BookPage {number=9,bookmark="Colophon"});
            r.content.ranges.Add(new BookPageRange {first=1,last=6,layout=BookPageLayout.Grid});
            r.InsertLeaf(1);
            Assert.That(r.leafCount,Is.EqualTo(5));
            Assert.That(r.content.FindBookmark("colophon"),Is.EqualTo(11));
            Assert.That(r.content.FindRange(3),Is.Null);
            Assert.That(r.content.FindRange(5).layout,Is.EqualTo(BookPageLayout.Grid));
            Assert.That(Center(r,2).r,Is.GreaterThan(.7f));
            Assert.That(Center(r,5).b,Is.GreaterThan(.7f));
            r.MoveLeaf(2,0);
            Assert.That(Center(r,1).b,Is.GreaterThan(.7f));
            Assert.That(Center(r,4).r,Is.GreaterThan(.7f));
        }

        [Test] public void ConsecutiveTurnDisplaysAllFourFacesAndReturnsToTheSameSpread()
        {
            root=new GameObject("Page identities");
            var book=root.AddComponent<ProceduralBook>();
            var r=BookRecipe.Preset(BookFamily.ReveriesNotebook);
            r.leafCount=12; r.initialPosition=5f/12; r.content.showPageNumbers=true; r.content.resolution=128;
            book.Apply(r);
            Material Face(string mesh,int slot=0) => book.GeneratedParts.Single(m=>m.name==mesh).GetComponent<MeshRenderer>().sharedMaterials[slot];
            Assert.AreSame(book.PageMaterial(10),Face("Left page stack"));
            Assert.AreSame(book.PageMaterial(11),Face("Right page stack"));
            Assert.IsTrue(book.TurnForward()); book.Tick(r.pageDuration*.5f);
            Assert.AreSame(book.PageMaterial(10),Face("Left page stack"));
            Assert.AreSame(book.PageMaterial(11),Face("Turning leaf 1"));
            Assert.AreSame(book.PageMaterial(12),Face("Turning leaf 1",1));
            Assert.AreSame(book.PageMaterial(13),Face("Right page stack"));
            book.Tick(4); Assert.IsTrue(book.TurnBackward()); book.Tick(.6f);
            Assert.AreSame(book.PageMaterial(13),Face("Right page stack"));
            book.Tick(4); Assert.AreSame(book.PageMaterial(11),Face("Right page stack"));
        }

        [Test] public void StaticBakeRetainsItsArtAfterSourceIsDestroyedAndObjHasTwelveFaces()
        {
            root=new GameObject("Shelf book");
            var book=root.AddComponent<ProceduralBook>();
            var r=BookRecipe.Preset(BookFamily.LeatherLedger);
            r.cover.textureHeight=128; r.output=BookOutput.StaticBox; book.Apply(r);
            var other=GameObject.CreatePrimitive(PrimitiveType.Sphere); other.transform.SetParent(root.transform);
            string folder=FileUtil.GetUniqueTempPathInProject();
            string asset=AssetDatabase.GenerateUniqueAssetPath("Assets/Book bake test.asset");
            try
            {
                var mesh=BookInspector.Bake(book,asset,out var slots);
                Directory.CreateDirectory(folder);
                string obj=Path.Combine(folder,"Volume.obj"); BookObj.Export(book,obj);
                UnityEngine.Object.DestroyImmediate(root);
                Assert.That(mesh.triangles.Length,Is.EqualTo(36));
                Assert.That(slots.Length,Is.GreaterThanOrEqualTo(3));
                Assert.That(slots.Any(m=>m && m.mainTexture && AssetDatabase.Contains(m.mainTexture)),Is.True);
                Assert.That(File.ReadLines(obj).Count(l=>l.StartsWith("f ")),Is.EqualTo(12));
                Assert.That(Directory.GetFiles(folder,"*.png").Length,Is.GreaterThan(0));
            }
            finally
            {
                AssetDatabase.DeleteAsset(asset);
                if(Directory.Exists(folder)) Directory.Delete(folder,true);
            }
        }

        [Test] public void PainterExportUsesOneMaterialAndPreservesPrintedColor()
        {
            root=new GameObject("Painter proof");
            var book=root.AddComponent<ProceduralBook>();
            var recipe=BookRecipe.Preset(BookFamily.ReveriesNotebook);
            recipe.output=BookOutput.StaticBox;
            book.Apply(recipe);
            string folder=FileUtil.GetUniqueTempPathInProject();
            try
            {
                Directory.CreateDirectory(folder);
                string obj=Path.Combine(folder,"Painter.obj");
                BookInspector.ExportPaintable(book,obj);
                Assert.That(File.ReadLines(obj).Count(l=>l.StartsWith("usemtl ")),Is.EqualTo(1));
                Assert.That(File.ReadLines(obj).Count(l=>l.StartsWith("f ")),Is.EqualTo(12));
                var image=new Texture2D(2,2);
                try
                {
                    Assert.IsTrue(image.LoadImage(File.ReadAllBytes(Directory.GetFiles(folder,"*.png").Single())));
                    Assert.That(image.GetPixels32().Any(c=>c.a>250 && c.g>c.r+8),Is.True,"Green notebook cover");
                    Assert.That(image.GetPixels32().Any(c=>c.a>250 && c.r>200),Is.True,"Ivory page edges");
                }
                finally { UnityEngine.Object.DestroyImmediate(image); }
            }
            finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
        }

        [Test] public void BrowsingArtworkKeepsAnIdleBooksVisibleFacesAlive()
        {
            root=new GameObject("Page browser");
            var book=root.AddComponent<ProceduralBook>();
            var r=BookRecipe.Preset(BookFamily.ReveriesNotebook);
            r.content.showPageNumbers=true; r.content.resolution=128; r.initialPosition=0;
            book.Apply(r);
            var recto=book.PageMaterial(1);
            for(int n=4;n<60;n++) book.PageMaterial(n);
            Assert.IsTrue(recto && recto.mainTexture);
            Assert.AreSame(recto,book.PageMaterial(1));
        }
    }
}
