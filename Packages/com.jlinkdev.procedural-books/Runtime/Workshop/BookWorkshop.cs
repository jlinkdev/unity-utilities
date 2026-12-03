using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    /// <summary>Dedicated sample bench. Preview poses and camera controls never alter a saved design.</summary>
    [DisallowMultipleComponent]
    public sealed partial class BookWorkshop : MonoBehaviour
    {
        public BookDesign startingDesign;
        [SerializeField] Texture2D[] artworkLibrary, presetPreviews;
        [SerializeField] ProceduralBook authoredBook;
        [SerializeField] Camera view;
        [SerializeField] PanelSettings fallbackPanel;
        [SerializeField] Light finishLight;
        [SerializeField] UIDocument controlsDocument, sampleIdentity;
        [SerializeField] StyleSheet sampleStyle, workshopStyle;
        [SerializeField] VisualTreeAsset sliderTemplate, shelfTemplate;
        public ProceduralBook Book => authoredBook;
        public static event Action<ProceduralBook> SaveMeshRequested, SaveDesignRequested, SavePrefabRequested;

        enum Tool { Form, Tooling, Pages, Motion }
        enum BenchView { Model, Cover, Spread, Shelf }
        BookRecipe R => Book.recipe;
        Tool tool;
        BenchView benchView;
        VisualElement root, sidebar, viewport, canvas, tools, inspector, shelf;
        Label status;
        Button undoButton, redoButton;
        readonly List<Action> sync = new List<Action>();
        readonly List<BookRecipe> undo = new List<BookRecipe>(), redo = new List<BookRecipe>();
        readonly Dictionary<BookFamily,string> presetRecipes = new Dictionary<BookFamily,string>();
        readonly Dictionary<BookFamily, Button> cards = new Dictionary<BookFamily, Button>();
        BookRecipe gesture, startupRecipe;
        bool pendingGeometry, gestureChanged, started;
        int layerIndex, pageNumber = 1;
        float lightAngle = 145, zoom = 1, yaw = 163, pitch = 9;
        const string SaveKey = "com.jlinkdev.procedural-books.workshop.v1";

        void Start() { started = true; Initialize(); }
        void OnEnable() { if (started) Initialize(); }

        void Initialize()
        {
            if (!Book || !controlsDocument || !view || !finishLight)
            {
                Debug.LogError("Book Workshop requires a book, camera, finish light and UI Document. Open the Book Workshop sample scene.", this);
                return;
            }
            if (startingDesign) Book.recipe = startingDesign.recipe.Copy();
            startupRecipe = Book.recipe.Copy();
            pageNumber = Mathf.Clamp(Mathf.RoundToInt(R.initialPosition*R.leafCount)*2,0,2*R.leafCount);
            Book.Rebuild();
            if (!controlsDocument.panelSettings && fallbackPanel) controlsDocument.panelSettings=fallbackPanel;
            root = controlsDocument.rootVisualElement;
            root.Clear();
            if (workshopStyle) root.styleSheets.Add(workshopStyle);
            if (sampleStyle) root.styleSheets.Add(sampleStyle);
            root.AddToClassList(sampleStyle ? "sample-studio" : "book-fallback");
            root.AddToClassList("bench");
            root.AddToClassList("book-workshop");
            sidebar = Box(root,"sidebar","side");
            if (!sampleStyle) Label(sidebar,"Book Workshop","heading");
            var tabs = Box(sidebar,"tabs");
            foreach (Tool item in Enum.GetValues(typeof(Tool)))
            {
                var tab = Button(tabs,item.ToString(),() => SelectTool(item));
                tab.name = "Tab" + item;
            }
            inspector = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            inspector.AddToClassList("inspector"); sidebar.Add(inspector);
            BuildFooter();
            var work = Box(root,"work");
            viewport = Box(work,"viewport");
            viewport.name = "BookViewport";
            canvas = Box(viewport,"canvas"); canvas.pickingMode = PickingMode.Ignore;
            BuildInteractions();
            BuildStage();
            tools = Box(viewport,"view-tools");
            foreach (BenchView item in Enum.GetValues(typeof(BenchView)))
                Button(tools,item == BenchView.Model ? "3D book" : item == BenchView.Cover ? "Flat cover" : item.ToString(), () => SetView(item)).name = "View" + item;
            Button(tools,"Fit",() => { zoom=1; flatPan=Vector2.zero; UpdateView(); });
            BuildSpreadTools();
            BuildShelf(work);
            SelectTool(tool);
            SetView(benchView);
            finishLight.transform.rotation = Quaternion.Euler(32,lightAngle,0);
        }

        void BuildShelf(VisualElement work)
        {
            shelf = shelfTemplate ? shelfTemplate.Instantiate() : new VisualElement();
            work.Add(shelf);
            var host = shelf.Q("preset-cards") ?? Box(shelf,"row");
            if (!shelfTemplate) shelf.AddToClassList("shelf-fallback");
            string[] names = { "Notebook","Hardcover","Manga","Comic","Spiral","Ring manual","Board book","Ledger" };
            foreach (BookFamily family in Enum.GetValues(typeof(BookFamily)))
            {
                var card = new Button(() => {
                    sync.Clear(); Begin(); Book.recipe = BookRecipe.Preset(family); Changed(); End();
                    layerIndex = 0; pageNumber = 1; zoom = 1; RebuildInspector(); UpdateView();
                });
                card.name = "Preset" + family;
                card.AddToClassList("preset"); host.Add(card); cards.Add(family,card);
                var r = BookRecipe.Preset(family);
                r.Sanitize(); presetRecipes[family] = JsonUtility.ToJson(r);
                if (presetPreviews != null && (int)family < presetPreviews.Length && presetPreviews[(int)family])
                    card.Add(new Image { image=presetPreviews[(int)family], scaleMode=ScaleMode.ScaleToFit, pickingMode=PickingMode.Ignore });
                Label(card,names[(int)family],"preset-title");
                card.tooltip = family.ToString();
            }
        }

        void BuildFooter()
        {
            var footer = Box(sidebar,"footer");
            var history = Box(footer,"row");
            undoButton = Button(history,"Undo",() => Restore(undo,redo));
            redoButton = Button(history,"Redo",() => Restore(redo,undo));
            Button(history,"Recall",Recall);
            var files = Box(footer,"row");
            Button(files,"Keep design",Keep);
            Button(files,"OBJ",Export);
            if (SaveDesignRequested != null || SaveMeshRequested != null)
            {
                var assets = Box(footer,"row");
                if (SaveDesignRequested != null) Button(assets,"Save design",() => SaveDesignRequested?.Invoke(Book));
                if (SaveMeshRequested != null) Button(assets,"Save mesh",() => SaveMeshRequested?.Invoke(Book));
            }
            status = Label(footer,"","notice");
            status.style.display = DisplayStyle.None;
        }

        void Export()
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath,"Book Workshop");
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder,"Book-" + Guid.NewGuid().ToString("N").Substring(0,8) + ".obj");
                BookObj.Export(Book,path);
                Notice("OBJ saved",path);
                Debug.Log("Book export: " + path,this);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            { Notice(e.Message); }
        }

        void Notice(string message,string details = null)
        {
            status.text = message; status.tooltip = details ?? message;
            status.style.display = DisplayStyle.Flex;
        }

        void SelectTool(Tool value)
        {
            tool = value;
            foreach (Tool item in Enum.GetValues(typeof(Tool)))
                root.Q<Button>("Tab" + item).EnableInClassList("selected",item == tool);
            RebuildInspector();
        }
        void RebuildInspector()
        {
            sync.Clear(); inspector.Clear();
            switch (tool)
            {
                case Tool.Form: FormControls(); break;
                case Tool.Tooling: CoverControls(); break;
                case Tool.Pages: PageControls(); break;
                case Tool.Motion: MotionControls(); break;
            }
            Refresh();
        }
        void Refresh()
        {
            undoButton.SetEnabled(undo.Count > 0); redoButton.SetEnabled(redo.Count > 0);
            string current = JsonUtility.ToJson(R);
            foreach (var card in cards)
                card.Value.EnableInClassList("active-preset", card.Key==R.family && presetRecipes.TryGetValue(card.Key,out string preset) && current==preset);
            foreach (var update in sync) update();
            UpdateCanvas();
        }

        void Begin()
        {
            if (gesture == null) { gesture = R.Copy(); gestureChanged = false; }
        }
        void End()
        {
            if (gesture == null) return;
            if (gestureChanged)
            {
                if (undo.Count >= 48) undo.RemoveAt(0);
                undo.Add(gesture); redo.Clear();
            }
            gesture = null;
            Flush();
            Refresh();
        }
        void Changed()
        {
            gestureChanged = true;
            pendingGeometry = true;
        }
        void Edit(Action change)
        {
            bool standalone = gesture == null;
            Begin(); change(); Changed();
            if (standalone) End();
            else Refresh();
        }
        void Flush()
        {
            if (!pendingGeometry) return;
            pendingGeometry = false;
            pageNumber = Mathf.Clamp(pageNumber,0,2*R.leafCount+1);
            Book.Rebuild();
            if (benchView == BenchView.Shelf) BuildShelfPreview();
            UpdateView(); UpdateCanvas();
        }
        void Restore(List<BookRecipe> from,List<BookRecipe> to)
        {
            if (from.Count == 0) return;
            sync.Clear();
            int last = from.Count - 1;
            to.Add(R.Copy()); Book.recipe = from[last]; from.RemoveAt(last);
            pendingGeometry = true; Flush(); RebuildInspector();
        }
        void Keep()
        {
            try
            {
                var json = BookShelfSlot.Pack(R,startupRecipe,artworkLibrary);
                PlayerPrefs.SetString(SaveKey,json); PlayerPrefs.Save();
                Notice("Design saved on this device.");
            }
            catch (InvalidOperationException e) { Notice(e.Message); }
        }
        void Recall()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) { Notice("Keep a design first."); return; }
            try
            {
                var saved = BookShelfSlot.Unpack(PlayerPrefs.GetString(SaveKey),startupRecipe,artworkLibrary);
                if (saved == null) { Notice("Saved design is unreadable."); return; }
                sync.Clear(); Edit(() => Book.recipe = saved); RebuildInspector(); zoom = 1; UpdateView();
            }
            catch (ArgumentException e) { Notice("Saved design is unreadable.",e.Message); }
        }

        void LateUpdate()
        {
            if (viewport == null) return;
            if (viewport.worldBound != lastArea) UpdateView();
            if (benchView==BenchView.Model && tool==Tool.Form && Book.Motion?.Busy==true)
                overlay.MarkDirtyRepaint();
            if (sampleIdentity && sidebar != null)
            {
                var header = sampleIdentity.rootVisualElement?.Q(className:"sample-identity");
                if (header != null && header.worldBound.width > 0 && float.IsFinite(header.worldBound.xMax))
                {
                    float minimum = Mathf.Min(root.worldBound.width * .48f,Mathf.Max(225,header.worldBound.xMax + 8));
                    if (!Mathf.Approximately(sidebar.style.minWidth.value.value,minimum)) sidebar.style.minWidth = minimum;
                }
            }
        }
        void OnDisable()
        {
            if (root != null) root.Clear();
            ReleaseShelfPreview();
            ReleaseStage();
            cards.Clear(); presetRecipes.Clear(); sync.Clear(); undo.Clear(); redo.Clear();
            gesture = null; viewport = null; root = null;
            flatImages.Clear();
            if (view) view.enabled = true;
        }

        static VisualElement Box(VisualElement parent,params string[] classes)
        {
            var el = new VisualElement();
            foreach (var cls in classes) el.AddToClassList(cls);
            parent.Add(el); return el;
        }
        static Label Label(VisualElement parent,string value,string cls)
        {
            var el = new Label(value) { pickingMode = PickingMode.Ignore };
            el.AddToClassList(cls); parent.Add(el); return el;
        }
        static Button Button(VisualElement parent,string label,Action action)
        {
            var el = new Button(action) { text = label };
            el.AddToClassList("action-" + label.ToLowerInvariant().Replace(' ','-'));
            parent.Add(el); return el;
        }
    }
}
