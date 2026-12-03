using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace JLink.Books.Tests
{
    public sealed class GeometryBookTests
    {
        GameObject root;
        ProceduralBook book;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Procedural book test");
            book = root.AddComponent<ProceduralBook>();
            book.recipe = BookRecipe.Preset(BookFamily.ReveriesNotebook);
            book.recipe.content.resolution = 128;
            book.recipe.cover.textureHeight = 128;
            book.recipe.widthSegments = 12;
            book.recipe.heightSegments = 5;
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void ShelfBoxHasOneMeshFourPrintSlotsAndTwelveTriangles()
        {
            book.recipe.output=BookOutput.StaticBox;
            book.Rebuild();
            var parts=book.GeneratedParts.ToArray();
            Assert.That(parts.Length,Is.EqualTo(1));
            Assert.That(parts[0].sharedMesh.vertexCount,Is.EqualTo(24));
            Assert.That(parts[0].sharedMesh.triangles.Length,Is.EqualTo(36));
            Assert.That(parts[0].sharedMesh.subMeshCount,Is.EqualTo(4));
            Assert.That(book.Motion,Is.Null);
            Assert.That(book.Open(),Is.False);
        }

        [Test]
        public void SingleTurnMovesBothPrintedFacesAndRevealsTheCorrectDestination()
        {
            var r=book.recipe;
            r.leafCount=20;
            r.content.showPageNumbers=true;
            r.initialPosition=.25f;
            book.Rebuild();
            var left=Part("Left page stack");
            var right=Part("Right page stack");
            var sheet=Part("Turning leaf 1");
            int completions=0;
            book.Completed+=_=>completions++;
            Assert.That(left.sharedMaterials[0],Is.SameAs(book.PageMaterial(10)));
            Assert.That(right.sharedMaterials[0],Is.SameAs(book.PageMaterial(11)));
            Assert.That(book.TurnForward(),Is.True);
            Assert.That(book.Close(),Is.False);
            book.Tick(r.pageDuration*.5f);
            Assert.That(sheet.gameObject.activeSelf,Is.True);
            Assert.That(sheet.sharedMaterials[0],Is.SameAs(book.PageMaterial(11)));
            Assert.That(sheet.sharedMaterials[1],Is.SameAs(book.PageMaterial(12)));
            Assert.That(right.sharedMaterials[0],Is.SameAs(book.PageMaterial(13)));
            book.Tick(2);
            Assert.That(sheet.gameObject.activeSelf,Is.False);
            Assert.That(left.sharedMaterials[0],Is.SameAs(book.PageMaterial(12)));
            Assert.That(completions,Is.EqualTo(1));
            int count=book.MeshUpdates;book.Tick(5);
            Assert.That(book.MeshUpdates,Is.EqualTo(count));
            Assert.That(book.TurnBackward(),Is.True);book.Tick(2);
            Assert.That(left.sharedMaterials[0],Is.SameAs(book.PageMaterial(10)));
        }

        [Test]
        public void RebuildAndDisableReleaseOwnedMeshes()
        {
            book.Rebuild();
            var meshes=book.GeneratedParts.Select(p=>p.sharedMesh).ToArray();
            book.recipe.output=BookOutput.StaticOpen;book.Rebuild();
            Assert.That(meshes.All(m=>!m),Is.True);
            Assert.That(book.GeneratedParts.Count(),Is.EqualTo(5));
            book.enabled=false;
            Assert.That(book.GeneratedParts.Count(),Is.Zero);
            Assert.That(book.Motion,Is.Null);
        }

        [Test]
        public void ReveriesMotionKeepsItsBoundedTimingAndLandsAtBothStacks()
        {
            var r=book.recipe;
            var clock=new BookMotion(1,.1f);
            Assert.That(clock.TryTurn(.95f,12,r.pageDuration,r.thumbStagger),Is.True);
            Assert.That(clock.SheetCount,Is.EqualTo(5));
            Assert.That(clock.Duration,Is.EqualTo(2.688f).Within(.0001f));
            for(int k=0;k<=8;k++)
            {
                float u=k/8f;
                var start=BookGeometry.Sheet(r,u,.65f,true,0,true,.1f,.95f);
                var end=BookGeometry.Sheet(r,u,.65f,false,1,true,.1f,.95f);
                var right=BookGeometry.Stack(r,u,.65f,true,false,1-r.LeftFraction(.1f),1);
                var left=BookGeometry.Stack(r,1-u,.65f,true,true,r.LeftFraction(.95f),1);
                Assert.That(Vector3.Distance(start,right),Is.LessThan(.00025f));
                Assert.That(Vector3.Distance(end,left),Is.LessThan(.00025f));
            }
        }

        [Test]
        public void TopBoundPadOpensPastHingeAndCanFoldBehindTheBack()
        {
            var r=BookRecipe.Preset(BookFamily.SpiralPad);r.foldBack=true;
            var front=BookGeometry.Cover(r,0,.5f,false,true,1);
            var back=BookGeometry.Cover(r,1,.5f,false,false,1);
            Assert.That(front.x,Is.LessThan(0));
            Assert.That(back.x,Is.LessThan(0));
            Assert.That(front.z,Is.LessThan(back.z));
            book.recipe=r;
            r.cover.textureHeight=r.content.resolution=128;
            book.Rebuild();
            Assert.That(book.GeneratedParts.Any(p=>p.name=="Binding hardware"),Is.True);
            Vector3 axis=book.ProjectDesignPoint(Vector3.right)-book.ProjectDesignPoint(Vector3.zero);
            Assert.That(Vector3.Dot(axis,Vector3.up),Is.GreaterThan(.99f));
        }

        [TestCase(BookFamily.MangaPaperback)]
        [TestCase(BookFamily.StapledComic)]
        [TestCase(BookFamily.BoardBook)]
        public void IllustratedPresetsHavePrintedSpreadsAtOpeningPosition(BookFamily family)
        {
            var r=BookRecipe.Preset(family);int n=2*Mathf.RoundToInt(r.leafCount*r.initialPosition);
            var spread=r.content.FindSpread(n);
            Assert.That(spread,Is.Not.Null);
            Assert.That(spread.artwork,Is.Not.Null);
        }

        [Test]
        public void TabletopTouchesTheSupportPlaneDuringCoverAndPageMotion()
        {
            book.recipe.placement=BookPlacement.Tabletop;
            book.recipe.addCollider=true;
            book.Rebuild();
            void Check()
            {
                var coll=book.GetComponentInChildren<BoxCollider>(true);
                Assert.That(coll.bounds.min.y,Is.EqualTo(0).Within(.0001f));
            }
            Check(); Assert.That(book.Close(),Is.True);book.Tick(.5f);Check();book.Tick(2);Check();
            Assert.That(book.Open(),Is.True);book.Tick(2);
            Assert.That(book.TurnForward(),Is.True);book.Tick(.55f);Check();
        }

        [Test]
        public void ClosedForeEdgePrintUsesOneImageAcrossTheTwoStacks()
        {
            book.recipe.edge=BookEdge.Printed;book.recipe.foreEdgeArt=Texture2D.whiteTexture;
            book.Rebuild();book.PreviewPose(0,.73f);
            var left=Part("Left page stack").sharedMaterials;
            var right=Part("Right page stack").sharedMaterials;
            Assert.That(left[3].mainTexture,Is.SameAs(Texture2D.whiteTexture));
            Assert.That(right[3].mainTexture,Is.SameAs(Texture2D.whiteTexture));
            Assert.That(left[2].mainTexture,Is.Not.SameAs(Texture2D.whiteTexture));
            Assert.That(right[3].mainTextureScale.y,Is.EqualTo(1+left[3].mainTextureScale.y).Within(.00001f));
        }

        MeshRenderer Part(string name) => book.GeneratedParts.Single(p=>p.name==name).GetComponent<MeshRenderer>();

        [TestCase(BookExtras.Elastic)]
        [TestCase(BookExtras.Clasp)]
        [TestCase(BookExtras.Ribbon)]
        [TestCase(BookExtras.Tabs)]
        public void PlacementMovesTheAccessoryMeshAndItsHandleDuringAMotion(BookExtras extra)
        {
            book.recipe.extras=extra;book.Rebuild();
            book.TurnForward();book.Tick(.15f);
            var part=Part("Book fittings").GetComponent<MeshFilter>();
            var mesh=part.sharedMesh;
            var start=mesh.bounds.center;
            var handle=book.AccessoryAnchor(extra);
            var predicted=book.AccessoryAnchor(extra,.1f);
            switch(extra)
            {
                case BookExtras.Elastic: book.recipe.elasticAcross=.1f;break;
                case BookExtras.Clasp: book.recipe.claspHeight=.1f;break;
                case BookExtras.Ribbon: book.recipe.ribbonAcross=.1f;break;
                case BookExtras.Tabs: book.recipe.tabGroupOffset=.1f;break;
            }
            book.RefreshAccessories();
            Assert.That(part.sharedMesh,Is.SameAs(mesh));
            Vector3 shift=mesh.bounds.center-start;
            Assert.That(shift.magnitude,Is.GreaterThan(.001f));
            Assert.That(book.AccessoryAnchor(extra),Is.EqualTo(predicted));
            Assert.That(Vector3.Distance(book.AccessoryAnchor(extra)-handle,shift),Is.LessThan(.0002f));
            Assert.That(book.Motion.Elapsed,Is.EqualTo(.15f).Within(.0001f));
        }

        [Test]
        public void ReadingSurfacesFaceTheViewerAndUseDiffusePaper()
        {
            book.Rebuild();
            foreach(var title in new[]{"Left page stack","Right page stack"})
            {
                var renderer=Part(title);
                var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                int center=book.recipe.widthSegments/2+(book.recipe.heightSegments/2)*(book.recipe.widthSegments+1);
                Assert.That(Vector3.Dot(mesh.normals[center],Vector3.forward),Is.GreaterThan(.95f));
                var paper=renderer.sharedMaterials[0];
                Assert.That(paper.IsKeywordEnabled("_METALLICGLOSSMAP"),Is.False);
            }
            book.TurnForward();book.Tick(.02f);
            var turning=Part("Turning leaf 1").GetComponent<MeshFilter>().sharedMesh;
            Assert.That(Vector3.Dot(turning.normals[book.recipe.widthSegments/2],Vector3.forward),Is.GreaterThan(.95f));
        }

        [Test]
        public void ClaspClearsTheBackBeforeTheFrontBoardLiftsAndReengagesAfterClosing()
        {
            book.recipe.extras=BookExtras.Clasp;book.recipe.initialOpenness=0;book.Rebuild();
            var board=Part("Front board").GetComponent<MeshFilter>().sharedMesh;
            var catchMesh=Part("Book fittings").GetComponent<MeshFilter>().sharedMesh;
            var shut=board.bounds.center;
            float latchedDepth=catchMesh.bounds.size.z;
            Assert.That(latchedDepth,Is.GreaterThan(book.recipe.PaperThickness*.85f));
            Assert.That(book.Open(),Is.True);book.Tick(.16f*book.recipe.coverDuration);
            Assert.That(Vector3.Distance(board.bounds.center,shut),Is.LessThan(.00001f));
            Assert.That(catchMesh.bounds.size.z,Is.LessThan(latchedDepth-.003f));
            book.Tick(.35f*book.recipe.coverDuration);
            Assert.That(Vector3.Distance(board.bounds.center,shut),Is.GreaterThan(.02f));
            book.Tick(3);Assert.That(book.Close(),Is.True);
            book.Tick(.87f*book.recipe.coverDuration);
            Assert.That(Vector3.Distance(board.bounds.center,shut),Is.LessThan(.00001f));
            Assert.That(catchMesh.bounds.size.z,Is.LessThan(latchedDepth-.002f));
            book.Tick(3);
            Assert.That(catchMesh.bounds.size.z,Is.EqualTo(latchedDepth).Within(.00001f));
        }
    }
}
