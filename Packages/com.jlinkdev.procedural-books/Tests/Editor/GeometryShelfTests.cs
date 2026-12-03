using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace JLink.Books.Tests
{
    public sealed class GeometryShelfTests
    {
        GameObject root;
        ProceduralBook book;

        [SetUp]
        public void SetUp()
        {
            root=new GameObject("Detailed shelf book");
            book=root.AddComponent<ProceduralBook>();
            book.recipe=BookRecipe.Preset(BookFamily.LeatherLedger);
            book.recipe.placement=BookPlacement.Shelf;
            book.recipe.output=BookOutput.StaticShaped;
            book.recipe.cover.textureHeight=book.recipe.content.resolution=128;
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        Mesh Part(string name) => book.GeneratedParts.Single(p=>p.name==name).sharedMesh;

        // Intersect a line parallel to X with the actual mesh. This measures the bound
        // edge of the paper at a fixed height and depth without assuming a grid layout.
        static float BackEdgeAt(Mesh mesh,float height,float depth)
        {
            var vertices=mesh.vertices;
            var indices=mesh.triangles;
            float back=float.NegativeInfinity;
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=vertices[indices[i]];
                var ab=vertices[indices[i+1]]-a;
                var ac=vertices[indices[i+2]]-a;
                float determinant=ab.y*ac.z-ab.z*ac.y;
                if(Mathf.Abs(determinant)<1e-11f) continue;
                float y=height-a.y,z=depth-a.z;
                float u=(y*ac.z-z*ac.y)/determinant;
                float v=(ab.y*z-ab.z*y)/determinant;
                if(u>=-.00001f && v>=-.00001f && u+v<=1.00001f)
                    back=Mathf.Max(back,a.x+u*ab.x+v*ac.x);
            }
            return back;
        }

        [TestCase(BookFamily.LeatherLedger,BookOutput.StaticShaped)]
        [TestCase(BookFamily.LeatherLedger,BookOutput.Interactive)]
        [TestCase(BookFamily.JacketedHardcover,BookOutput.StaticShaped)]
        public void ClosedRoundedCaseFollowsThePaperAcrossItsThickness(BookFamily family,BookOutput output)
        {
            var r=BookRecipe.Preset(family);
            r.output=output;r.initialOpenness=0;
            r.cover.textureHeight=r.content.resolution=128;
            book.Apply(r);
            var left=Part("Left page stack");
            var right=Part("Right page stack");
            var spine=Part("Binding");
            float thickness=r.PaperThickness;
            float leastClearance=float.PositiveInfinity,mostClearance=float.NegativeInfinity;
            float leastCrown=float.PositiveInfinity;
            foreach(float h in new[]{.39f,.985f})
            {
                float height=r.pageHeight*h;
                float Paper(float fraction) => Mathf.Max(BackEdgeAt(left,height,thickness*fraction),
                    BackEdgeAt(right,height,thickness*fraction));
                foreach(float depth in new[]{.12f,.28f,.48f,.68f,.88f})
                {
                    float cover=BackEdgeAt(spine,height,depth*thickness);
                    float paper=Paper(depth);
                    Assert.That(float.IsFinite(cover) && float.IsFinite(paper),Is.True,
                        $"The closed paper and cover must both cross depth {depth:P0}.");
                    float clearance=cover-paper;
                    leastClearance=Mathf.Min(leastClearance,clearance);
                    mostClearance=Mathf.Max(mostClearance,clearance);
                }
                float rise=Paper(.48f)-Mathf.Max(Paper(.12f),Paper(.88f));
                leastCrown=Mathf.Min(leastCrown,rise);
            }
            TestContext.WriteLine($"{family} {output}: outer case to paper {leastClearance*1000:F2}–{mostClearance*1000:F2} mm; paper crown above shoulders {leastCrown*1000:F2} mm.");
            Assert.That(leastClearance,Is.GreaterThanOrEqualTo(-.00025f),"Paper must stay inside the case.");
            Assert.That(mostClearance,Is.LessThanOrEqualTo(.004f),"The closed case must follow the bound sheets.");
            Assert.That(leastCrown,Is.GreaterThan(thickness*.025f),
                "The bound sheets should round away from both board shoulders towards the crown.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlatteningAnAuthoredSpineAlsoRetractsTheBoundPaper(bool useProfile)
        {
            var r=book.recipe;
            Vector2 MeasureCrown()
            {
                book.Rebuild();
                float y=.4f*r.pageHeight,z=.48f*r.PaperThickness;
                float paper=Mathf.Max(BackEdgeAt(Part("Left page stack"),y,z),BackEdgeAt(Part("Right page stack"),y,z));
                return new Vector2(BackEdgeAt(Part("Binding"),y,z),paper);
            }
            var round=MeasureCrown();
            if(useProfile) r.spineProfile=AnimationCurve.Linear(0,0,1,0);
            else r.spineRoundness=0;
            var flat=MeasureCrown();
            Assert.That(round.x-flat.x,Is.GreaterThan(.003f),"The cover should respond to the authored profile.");
            Assert.That(round.y-flat.y,Is.GreaterThan(.003f),"The closed text block must follow the edit.");
            Assert.That(flat.x-flat.y,Is.InRange(-.00025f,.004f));
        }

        [Test]
        public void LedgerBackMovesContinuouslyAsTheCoverBeginsToOpenAndReturnsWhenClosed()
        {
            var r=book.recipe;
            r.output=BookOutput.Interactive;r.initialOpenness=0;r.initialPosition=.72f;
            book.Rebuild();
            Vector2[] Profile()
            {
                var left=Part("Left page stack");
                var right=Part("Right page stack");
                var spine=Part("Binding");
                float y=r.pageHeight*.74f;
                return new[]{.2f,.48f,.8f}.Select(t=>
                {
                    float z=r.PaperThickness*t;
                    float paper=Mathf.Max(BackEdgeAt(left,y,z),BackEdgeAt(right,y,z));
                    return new Vector2(BackEdgeAt(spine,y,z),paper);
                }).ToArray();
            }
            var closed=Profile();
            book.PreviewPose(.001f,r.initialPosition);
            var lifting=Profile();
            for(int i=0;i<closed.Length;i++)
                Assert.That(Vector2.Distance(lifting[i],closed[i]),Is.LessThan(.001f),
                    "The rounded back should move continuously as the cover first lifts.");
            book.PreviewPose(1,r.initialPosition);
            Assert.IsTrue(book.TurnForward());book.Tick(r.pageDuration+1);
            Assert.IsTrue(book.Close());book.Tick(r.coverDuration+1);
            var reseated=Profile();
            for(int i=0;i<closed.Length;i++)
                Assert.That(Vector2.Distance(reseated[i],closed[i]),Is.LessThan(.0003f),
                    "Changing the reading position must not leave the closed binding separated.");
        }

        [Test]
        public void ClosedShelfKeepsBoardsSpineAndPrintedEdgeWhileOmittingHiddenPageArt()
        {
            var r=book.recipe;
            r.edge=BookEdge.Printed;r.foreEdgeArt=Texture2D.whiteTexture;r.content.showPageNumbers=true;
            book.Rebuild();
            var cover=Part("Front board");var pages=Part("Right page stack");var spine=Part("Binding");
            Assert.That(cover.bounds.size.y-pages.bounds.size.y,Is.EqualTo(2*r.coverOverhang).Within(.0001f));
            // Check the raised divider silhouette along the midpoint of the curved spine.
            var surface=spine.vertices;
            var crest=Enumerable.Range(0,97).Select(y=>surface[y*17+8].x).ToArray();
            Assert.That(crest.Max()-crest.Min(),Is.GreaterThan(.0005f));
            Assert.IsFalse(book.GeneratedParts.Any(p=>p.name.StartsWith("Turning leaf")));
            var slots=book.GeneratedParts.SelectMany(p=>p.GetComponent<MeshRenderer>().sharedMaterials).ToArray();
            Assert.IsFalse(slots.Any(m=>m && m.name.StartsWith("Book page")));
            Assert.IsTrue(slots.Any(m=>m && m.name=="Fore-edge print" && m.mainTexture==Texture2D.whiteTexture));
            Assert.IsTrue(slots.Any(m=>m && m.name=="Front cover" && m.mainTexture));
            Assert.IsFalse(book.Open());
            int shelfTris=(int)pages.GetIndexCount(0)/3;
            r.output=BookOutput.StaticOpen;book.Rebuild();
            Assert.That(shelfTris,Is.LessThan((int)Part("Right page stack").GetIndexCount(0)/6));
        }

        [TestCase(BookBinding.Coil)]
        [TestCase(BookBinding.WireO)]
        [TestCase(BookBinding.Rings)]
        [TestCase(BookBinding.SaddleStitched)]
        [TestCase(BookBinding.Sewn)]
        public void DetailedShelfKeepsActualBindingHardware(BookBinding binding)
        {
            var r=book.recipe;
            r.binding=binding;r.exposedStitches=true;r.extras=BookExtras.None;
            r.cover=BookCoverDesign.Preset(BookCoverStyle.Plain);
            book.Rebuild();
            Mesh hardware=Part("Binding hardware");
            Assert.That(hardware.triangles.Length,Is.GreaterThan(24));
            if(binding==BookBinding.SaddleStitched || binding==BookBinding.Sewn)
            {
                Assert.That(hardware.bounds.max.x,Is.GreaterThan(Part("Binding").bounds.max.x),
                    "The stitch or staple must extend outside the closed spine.");
            }
            else
            {
                if(binding==BookBinding.Rings)
                    Assert.That(hardware.bounds.min.z,Is.LessThan(0),"Ring mechanism rivets should show on the outside of the back board.");
                var block=Part("Right page stack");
                r.output=BookOutput.Interactive;
                int indices=(int)block.GetIndexCount(0);book.Rebuild();
                Assert.That((int)Part("Right page stack").GetIndexCount(0),Is.EqualTo(indices),
                    "The detailed closed block retains the interactive book's perforated topology.");
            }
        }
    }
}
