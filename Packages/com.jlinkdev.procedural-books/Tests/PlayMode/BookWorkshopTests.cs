#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace JLink.Books.Tests
{
    public class BookWorkshopTests
    {
        Scene loaded;

        IEnumerator LoadWorkshop()
        {
            string path = AssetDatabase.FindAssets("Book Workshop t:Scene").Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.StartsWith("Assets/") && p.EndsWith("/Book Workshop.unity"));
            if (path==null) Assert.Ignore("Import the Book Workshop sample to exercise its scene.");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Additive));
            loaded=SceneManager.GetSceneByPath(path);
            yield return null;
            yield return null;
        }
        BookWorkshop Workshop => loaded.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BookWorkshop>()).Single();

        [UnityTest]
        public IEnumerator ImportedBenchCanEditRecallBrowseAndPreview()
        {
            yield return LoadWorkshop();
            var bench=Workshop;
            var ui=bench.GetComponentsInChildren<UIDocument>().Single().rootVisualElement;
            Assert.AreEqual("ATLAS NOCTURNA",bench.Book.recipe.cover.title);
            Assert.IsNotNull(bench.Book.recipe.content.FindPage(2).image);
            Assert.IsNotNull(bench.transform.Find("Binding turntable"));
            Assert.AreEqual(0,ui.Query<Button>(className:"active-preset").ToList().Count);
            if (AssetDatabase.IsValidFolder("Packages/com.jlinkdev.sample-framework"))
            {
                Assert.IsNotNull(ui.Q(className:"studio-shelf"),"Shared workshop shelf was not loaded.");
                Assert.IsNotNull(ui.Q(className:"studio-slider"),"Shared parameter slider was not loaded.");
            }
            else
            {
                Assert.IsNotNull(ui.Q(className:"shelf-fallback"));
                Assert.IsNotNull(ui.Q<Slider>());
            }
            Click(ui,"ViewCover");
            Assert.AreEqual(3,ui.Q("BookViewport").Query<Image>().ToList().Count);
            var title=ui.Query<TextField>().ToList().Single(field=>field.label=="Title");
            title.value="A DIFFERENT TITLE";
            Assert.AreEqual(title.value,bench.Book.recipe.cover.title);
            Click(ui,"","Undo");
            Assert.AreEqual("ATLAS NOCTURNA",bench.Book.recipe.cover.title);
            Click(ui,"ViewSpread");
            Assert.AreEqual(2,ui.Q("BookViewport").Query<Image>().ToList().Count);
            Click(ui,"PresetSpiralPad");
            Assert.AreEqual(BookBinding.Coil,bench.Book.recipe.binding);
            Assert.IsTrue(ui.Q<Button>("PresetSpiralPad").ClassListContains("active-preset"));
            Click(ui,"ViewShelf");
            Assert.GreaterOrEqual(bench.transform.Find("Closed shelf preview").GetComponentsInChildren<MeshRenderer>().Length,9);
            Click(ui,"ViewModel");
            yield return null;
            Assert.IsNull(bench.transform.Find("Closed shelf preview"));
        }

        [UnityTest]
        public IEnumerator DraggingFittingsUpdatesPlacementAndSupportsUndo()
        {
            yield return LoadWorkshop();
            var bench=Workshop;
            var book=bench.Book;
            var camera=bench.GetComponentInChildren<Camera>();
            var ui=bench.GetComponentInChildren<UIDocument>().rootVisualElement;
            var viewport=ui.Q("BookViewport");
            Vector2 Point(BookExtras accessory,float value)
            {
                var screen=camera.WorldToViewportPoint(book.transform.TransformPoint(book.AccessoryAnchor(accessory,value)));
                return viewport.LocalToWorld(new Vector2(screen.x*viewport.contentRect.width,(1-screen.y)*viewport.contentRect.height));
            }
            foreach(var accessory in new[]{BookExtras.Ribbon,BookExtras.Elastic,BookExtras.Tabs,BookExtras.Clasp})
            {
                var toggle=ui.Query<Toggle>().ToList().First(t=>t.label==accessory.ToString());
                if(!toggle.value) toggle.value=true;
                yield return null;
                var choice=ui.Q<DropdownField>("AccessoryChoice");
                choice.value=accessory.ToString();
                var slider=ui.Q<Slider>("AccessoryPlacement");
                Assert.IsNotNull(slider);
                float initial=slider.value*.01f;
                float next=initial>.5f ? initial-.15f : initial+.15f;
                var start=Point(accessory,initial);
                var end=Point(accessory,next);
                Assert.That(Vector2.Distance(end,start),Is.GreaterThan(.5f));
                yield return Pointer(viewport,EventType.MouseDown,start);
                yield return Pointer(viewport,EventType.MouseDrag,end);
                yield return Pointer(viewport,EventType.MouseUp,end);
                Assert.That(slider.value,Is.EqualTo(next*100).Within(.5f),accessory.ToString());
                Click(ui,"","Undo");
                Assert.That(ui.Q<Slider>("AccessoryPlacement").value,Is.EqualTo(initial*100).Within(.1f));
            }
        }

        static IEnumerator Pointer(VisualElement viewport,EventType type,Vector2 position)
        {
            var target=viewport.panel.GetCapturingElement(PointerId.mousePointerId) ?? viewport.panel.Pick(position);
            Assert.IsNotNull(target);
            var input=new Event { type=type,mousePosition=position,button=0,clickCount=1 };
            EventBase pointer;
            if(type==EventType.MouseDown) pointer=PointerDownEvent.GetPooled(input);
            else if(type==EventType.MouseUp) pointer=PointerUpEvent.GetPooled(input);
            else pointer=PointerMoveEvent.GetPooled(input);
            using (pointer) { pointer.target=target; target.SendEvent(pointer); }
            yield return null;
        }

        static void Click(VisualElement root,string name,string text=null)
        {
            var button=text==null ? root.Q<Button>(name) : root.Query<Button>().ToList().First(b=>b.text==text);
            Assert.IsNotNull(button,name??text);
            using (var submit=NavigationSubmitEvent.GetPooled()) { submit.target=button; button.SendEvent(submit); }
        }

        [UnityTest]
        public IEnumerator ShelfBookRetainsTheDesignAndUsesOneDetailedMeshForTheRow()
        {
            yield return LoadWorkshop();
            var bench=Workshop;
            var ui=bench.GetComponentInChildren<UIDocument>().rootVisualElement;
            var source=bench.Book.recipe.Copy();
            Click(ui,"MakeShelfBook");
            var expected=source.Copy();
            expected.output=BookOutput.StaticShaped; expected.placement=BookPlacement.Shelf;
            Assert.AreEqual(JsonUtility.ToJson(expected),JsonUtility.ToJson(bench.Book.recipe));
            Click(ui,"ViewShelf");
            var row=bench.transform.Find("Closed shelf preview");
            var copies=row.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
            Assert.AreEqual(9,copies.Length);
            var mesh=copies[0].GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount,Is.GreaterThan(24));
            Assert.IsTrue(copies.All(r=>r.GetComponent<MeshFilter>().sharedMesh==mesh));
            Assert.IsTrue(copies.All(r=>r.sharedMaterials.SequenceEqual(copies[0].sharedMaterials)));
            Click(ui,"ViewModel");
            ui.Q<DropdownField>("BookOutput").value="Distance proxy";
            Assert.AreEqual(BookOutput.StaticBox,bench.Book.recipe.output);
            Click(ui,"ViewShelf");
            yield return null;
            row=bench.transform.Find("Closed shelf preview");
            Assert.AreEqual(24,row.Find("Shelf volume 1").GetComponent<MeshFilter>().sharedMesh.vertexCount);
        }

        [UnityTest]
        public IEnumerator TextModesPreviewPageSizedPrintAndPreserveTheManuscript()
        {
            yield return LoadWorkshop();
            var bench=Workshop;
            var ui=bench.GetComponentInChildren<UIDocument>().rootVisualElement;
            Click(ui,"TabPages"); Click(ui,"PreviewPrint");
            var content=bench.Book.recipe.content;
            Assert.That(content.readingText.Length,Is.GreaterThan(3000));
            var savedPlate=content.FindPage(2).image;
            Assert.AreEqual(4,content.readingStartPage);
            var readImage=ui.Q("BookViewport").Query<Image>().ToList()[0].image;
            Assert.AreSame(bench.Book.PageMaterial(4).mainTexture,readImage);
            var manuscript=ui.Q<TextField>("BookManuscript");
            string typed=content.readingText+"\n\nThe final entry.";
            manuscript.value=typed;
            Click(ui,"TextModeDecorative");
            Assert.AreEqual(BookTextMode.Decorative,content.textMode);
            Assert.IsNull(ui.Q<TextField>("BookManuscript"));
            ui.Query<Slider>().ToList().First(s=>s.label=="Ink density (%)").value=47;
            var seed=ui.Query<IntegerField>().ToList().First(f=>f.label=="Pattern seed");
            seed.value=93;
            Assert.That(content.printDensity,Is.EqualTo(.47f).Within(.001f));
            Assert.AreEqual(93,content.printSeed);
            Assert.AreSame(savedPlate,content.FindPage(2).image);
            Assert.AreSame(bench.Book.PageMaterial(4).mainTexture,ui.Q("BookViewport").Query<Image>().ToList()[0].image);
            Click(ui,"TextModeReadable");
            Assert.AreEqual(typed,ui.Q<TextField>("BookManuscript").value);
        }

        [UnityTearDown]
        public IEnumerator UnloadBench()
        {
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
        }

        [Test]
        public void BuiltInIllustrationsSurviveLocalSavesWithoutALibrary()
        {
            var book=BookRecipe.Preset(BookFamily.StapledComic);
            var spread=book.content.spreads.First(s=>s.artwork);
            string json=BookShelfSlot.Pack(book,null,null);
            StringAssert.Contains("preset/StapledComic",json);
            Assert.AreSame(spread.artwork,BookShelfSlot.Unpack(json,null,null).content.FindSpread(spread.firstPage).artwork);
        }

        [Test]
        public void SavedDesignRebindsArtUsingTheCatalogAfterReload()
        {
            var oldArt=new Texture2D(4,4) { name="Plate" };
            var loadedArt=new Texture2D(4,4) { name="Plate" };
            try
            {
                var recipe=BookRecipe.Preset(BookFamily.JacketedHardcover);
                recipe.cover.fullWrap=oldArt; recipe.content.pages.Add(new BookPage { number=3,image=oldArt });
                string saved=BookShelfSlot.Pack(recipe,null,new[]{oldArt});
                var restored=BookShelfSlot.Unpack(saved,null,new[]{loadedArt});
                Assert.AreSame(loadedArt,restored.cover.fullWrap);
                Assert.AreSame(loadedArt,restored.content.FindPage(3).image);
            }
            finally { Object.DestroyImmediate(oldArt); Object.DestroyImmediate(loadedArt); }
        }
    }
}
#endif
