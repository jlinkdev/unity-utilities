using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        static string Nice(string name) => System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])", " ");
        void Section(string name) => Label(inspector,name,"section");
        void Hint(string value) => Label(inspector,value,"help");

        Slider Number(string name,float low,float high,Func<float> get,Action<float> set,bool design = true)
        {
            Slider field = sliderTemplate ? sliderTemplate.Instantiate().Q<Slider>() : null;
            if (field == null) field = new Slider { showInputField = true };
            field.label = name; field.lowValue = low; field.highValue = high;
            inspector.Add(field);
            sync.Add(() => field.SetValueWithoutNotify(get()));
            if (design)
            {
                field.RegisterCallback<PointerDownEvent>(_ => Begin(),TrickleDown.TrickleDown);
                field.RegisterCallback<PointerUpEvent>(_ => End());
                field.RegisterCallback<PointerCaptureOutEvent>(_ => End());
            }
            field.RegisterValueChangedCallback(e => { if (design) Edit(() => set(e.newValue)); else set(e.newValue); });
            return field;
        }
        void Millimetres(string label,float low,float high,Func<float> get,Action<float> set)
            => Number(label + " (mm)",low,high,() => get()*1000,v => set(v*.001f));
        void Choice<T>(string label,Func<T> get,Action<T> set,bool rebuild = false) where T : Enum
        {
            var values = (T[])Enum.GetValues(typeof(T)); var names = values.Select(v => Nice(v.ToString())).ToList();
            var field = new DropdownField(label,names,Mathf.Max(0,Array.IndexOf(values,get())));
            inspector.Add(field);
            sync.Add(() => field.SetValueWithoutNotify(Nice(get().ToString())));
            field.RegisterValueChangedCallback(e => {
                int i = names.IndexOf(e.newValue); if (i < 0) return;
                if (rebuild) sync.Clear();
                Edit(() => set(values[i]));
                if (rebuild) RebuildInspector();
            });
        }
        void TextInput(string name,Func<string> get,Action<string> set,bool multiline = false)
        {
            var field = new TextField(name) { isDelayed = true, multiline = multiline };
            inspector.Add(field); sync.Add(() => field.SetValueWithoutNotify(get() ?? ""));
            field.RegisterValueChangedCallback(e => Edit(() => set(e.newValue)));
        }
        void Check(string name,Func<bool> get,Action<bool> set,bool rebuild = false)
        {
            var field = new Toggle(name); inspector.Add(field);
            sync.Add(() => field.SetValueWithoutNotify(get()));
            field.RegisterValueChangedCallback(e => { Edit(() => set(e.newValue)); if (rebuild) RebuildInspector(); });
        }

        void Art(string name,Func<Texture2D> get,Action<Texture2D> set)
        {
            var textures = new List<Texture2D> { null };
            if (artworkLibrary != null)
                foreach (var texture in artworkLibrary)
                    if (texture && !textures.Contains(texture)) textures.Add(texture);
            var assigned=get();
            if (assigned && !textures.Contains(assigned)) textures.Add(assigned);
            var names=textures.Select(t=>t ? t.name : "None").ToList();
            var field=new DropdownField(name,names,Mathf.Max(0,textures.IndexOf(assigned)));
            inspector.Add(field); sync.Add(()=>field.SetValueWithoutNotify(get() ? get().name : "None"));
            field.RegisterValueChangedCallback(e => { int i=names.IndexOf(e.newValue); if(i>=0) Edit(()=>set(textures[i])); });
        }
        void OutputControls()
        {
            var names=new List<string> { "Interactive","Detailed closed","Open spread","Distance proxy" };
            var outputs=new[] { BookOutput.Interactive,BookOutput.StaticShaped,BookOutput.StaticOpen,BookOutput.StaticBox };
            var field=new DropdownField("Output",names,Mathf.Max(0,Array.IndexOf(outputs,R.output))) { name="BookOutput" };
            inspector.Add(field);
            field.RegisterValueChangedCallback(e=>{
                int index=names.IndexOf(e.newValue);
                if (index>=0) EditStructure(()=>R.output=outputs[index]);
            });
            var actions=Box(inspector,"row");
            var shelfBook=Button(actions,"Shelf book",()=>{
                EditStructure(()=>{ R.output=BookOutput.StaticShaped; R.placement=BookPlacement.Shelf; });
                SetView(BenchView.Model);
            });
            shelfBook.name="MakeShelfBook";
            shelfBook.tooltip="Close this design for shelf placement with its binding, trimmed page edges and fittings.";
            shelfBook.SetEnabled(R.output!=BookOutput.StaticShaped || R.placement!=BookPlacement.Shelf);
            if(R.output==BookOutput.StaticShaped && SavePrefabRequested!=null)
                Button(actions,"Save prefab",()=>SavePrefabRequested.Invoke(Book)).tooltip="Bake this closed book and its artwork as a project prefab.";
            if(R.output==BookOutput.StaticBox) Hint("Six-sided proxy for distant books. Shelf book restores the binding and fittings.");
        }
        void FormControls()
        {
            Section("Construction");
            OutputControls();
            Choice("Binding",() => R.binding,v => R.binding=v,true);
            if (R.binding==BookBinding.Sewn) Check("Exposed stitches",()=>R.exposedStitches,v=>R.exposedStitches=v);
            if (R.binding==BookBinding.Coil || R.binding==BookBinding.WireO) Check("Fold back",()=>R.foldBack,v=>R.foldBack=v);
            Choice("Hinge",() => R.hinge,v => R.hinge=v);
            Choice("Placement",() => R.placement,v => R.placement=v);
            Section("Trim and paper");
            Millimetres("Width",25,560,() => R.pageWidth,v => R.pageWidth=v);
            Millimetres("Height",25,600,() => R.pageHeight,v => R.pageHeight=v);
            Number("Leaves",1,1000,() => R.leafCount,v => R.leafCount=Mathf.RoundToInt(v));
            Check("Use thickness per leaf",() => R.useLeafThickness,v => R.useLeafThickness=v,true);
            if (R.useLeafThickness) Millimetres("Single leaf",.02f,8,() => R.leafThickness,v => R.leafThickness=v);
            else Millimetres("Paper block",.6f,150,() => R.paperThickness,v => R.paperThickness=v);
            Choice("Page edges",() => R.edge,v => R.edge=v,true);
            ColorInput("Paper color",() => R.paperColor,v => R.paperColor=v);
            if (R.edge==BookEdge.Printed) Art("Fore-edge print",() => R.foreEdgeArt,v => R.foreEdgeArt=v);
            ColorInput("Edge color",() => R.edgeColor,v => R.edgeColor=v);
            Section("Boards and spine");
            Millimetres("Cover thickness",.2f,16,() => R.coverThickness,v => R.coverThickness=v);
            Millimetres("Overhang",0,30,() => R.coverOverhang,v => R.coverOverhang=v);
            Millimetres("Corner radius",0,36,() => R.cornerRadius,v => R.cornerRadius=v);
            Millimetres("Raised band height",0,8,()=>R.raisedBandHeight,v=>R.raisedBandHeight=v);
            ProfileControl();
            Number("Spine roundness",0,1,() => R.spineRoundness,v => R.spineRoundness=v);
            Millimetres("Binding spacing",0,100,() => R.bindingSpacing,v => R.bindingSpacing=v);
            Section("Accessories");
            foreach (BookExtras extra in Enum.GetValues(typeof(BookExtras)))
            {
                if (extra == BookExtras.None) continue;
                Check(Nice(extra.ToString()),() => (R.extras & extra) != 0,v => ToggleAccessory(extra,v),true);
            }
            PlacementControls();
            if ((R.extras & BookExtras.Ribbon) != 0) Number("Marked position",0,1,() => R.ribbonPosition,v => R.ribbonPosition=v);
            if ((R.extras & BookExtras.Tabs) != 0) Number("Tab count",1,12,() => R.tabCount,v => R.tabCount=Mathf.RoundToInt(v));
            ColorInput("Accessory color",() => R.accessoryColor,v => R.accessoryColor=v);
            Check("Generate collider",() => R.addCollider,v => R.addCollider=v);
        }

        void ColorInput(string name,Func<Color> get,Action<Color> set)
        {
            var field = new TextField(name) { isDelayed = true, tooltip = "Hex color, for example #452723" };
            inspector.Add(field);
            sync.Add(() => field.SetValueWithoutNotify("#"+ColorUtility.ToHtmlStringRGB(get())));
            field.RegisterValueChangedCallback(e => {
                string value = e.newValue.TrimStart('#');
                if (ColorUtility.TryParseHtmlString("#"+value,out var color)) Edit(() => set(color));
                else { Refresh(); Notice("Enter a hex color such as #452723."); }
            });
        }

        BookCoverLayer CurrentLayer => R.cover.layers.Count == 0 ? null : R.cover.layers[Mathf.Clamp(layerIndex,0,R.cover.layers.Count-1)];
        void CoverControls()
        {
            Number("Finish light (°)",0,360,() => lightAngle,v => { lightAngle=v; finishLight.transform.rotation=Quaternion.Euler(32,v,0); },false);
            Section("Cover design");
            Choice("Starting style",() => R.cover.style,v => { R.cover=BookCoverDesign.Preset(v); layerIndex=0; },true);
            TextInput("Title",() => R.cover.title,v => R.cover.title=v);
            TextInput("Author",() => R.cover.author,v => R.cover.author=v);
            TextInput("Volume",() => R.cover.volume,v => R.cover.volume=v);
            Choice("Grain",() => R.cover.grain,v => R.cover.grain=v);
            ColorInput("Board color",() => R.cover.boardColor,v => R.cover.boardColor=v);
            ColorInput("Spine color",() => R.cover.spineColor,v => R.cover.spineColor=v);
            Art("Full wrap",() => R.cover.fullWrap,v => { R.cover.fullWrap=v; RebuildInspector(); });
            if (R.cover.fullWrap)
            {
                Number("Crop left (%)",0,99.9f,()=>R.cover.EffectiveWrapCrop.x*100,v=>{
                    Rect rect=R.cover.EffectiveWrapCrop; rect.x=v*.01f; R.cover.wrapCrop=rect;
                });
                Number("Crop bottom (%)",0,99.9f,()=>R.cover.EffectiveWrapCrop.y*100,v=>{
                    Rect rect=R.cover.EffectiveWrapCrop; rect.y=v*.01f; R.cover.wrapCrop=rect;
                });
                Number("Crop width (%)",.1f,100,()=>R.cover.EffectiveWrapCrop.width*100,v=>{
                    Rect rect=R.cover.EffectiveWrapCrop; rect.width=v*.01f; R.cover.wrapCrop=rect;
                });
                Number("Crop height (%)",.1f,100,()=>R.cover.EffectiveWrapCrop.height*100,v=>{
                    Rect rect=R.cover.EffectiveWrapCrop; rect.height=v*.01f; R.cover.wrapCrop=rect;
                });
                Button(inspector,"Use entire wrap",()=>Edit(()=>R.cover.wrapCrop=new Rect(0,0,1,1)));
            }
            Art("Front print",() => R.cover.frontImage,v => R.cover.frontImage=v);
            Art("Back print",() => R.cover.backImage,v => R.cover.backImage=v);
            Art("Spine print",() => R.cover.spineImage,v => R.cover.spineImage=v);
            Choice("Print fit",() => R.cover.imageFit,v => R.cover.imageFit=v);
            if ((R.extras & BookExtras.Jacket)!=0)
            {
                Art("Front flap",()=>R.frontFlapArt,v=>R.frontFlapArt=v);
                Art("Back flap",()=>R.backFlapArt,v=>R.backFlapArt=v);
            }
            Section("Tooling layers");
            if (R.cover.layers.Count > 0)
            {
                layerIndex = Mathf.Clamp(layerIndex,0,R.cover.layers.Count-1);
                var names = R.cover.layers.Select((l,i) => (i+1) + " · " + l.label).ToList();
                var layer = new DropdownField("Edit",names,layerIndex);
                inspector.Add(layer);
                layer.RegisterValueChangedCallback(e => { layerIndex=names.IndexOf(e.newValue); RebuildInspector(); });
            }
            var row = Box(inspector,"row");
            Button(row,"Add layer",() => { Edit(() => { R.cover.layers.Add(new BookCoverLayer()); layerIndex=R.cover.layers.Count-1; }); RebuildInspector(); });
            if (CurrentLayer == null) return;
            Button(row,"Duplicate",() => { Edit(() => { var copy=JsonUtility.FromJson<BookCoverLayer>(JsonUtility.ToJson(CurrentLayer)); R.cover.layers.Insert(++layerIndex,copy); }); RebuildInspector(); });
            Button(row,"Remove",() => { sync.Clear(); Edit(() => R.cover.layers.RemoveAt(layerIndex)); RebuildInspector(); });
            Check("Visible",() => CurrentLayer?.enabled ?? false,v => CurrentLayer.enabled=v);
            TextInput("Layer name",() => CurrentLayer?.label,v => CurrentLayer.label=v);
            Choice("Element",() => CurrentLayer.kind,v => CurrentLayer.kind=v,true);
            Choice("Faces",() => CurrentLayer.faces,v => CurrentLayer.faces=v);
            Choice("Finish",() => CurrentLayer.finish,v => CurrentLayer.finish=v);
            Choice("Motif",() => CurrentLayer.motif,v => CurrentLayer.motif=v);
            Choice("Outline",() => CurrentLayer.contour,v => { CurrentLayer.contour=v; if(v==BookContour.Custom) EnsureContour(); },true);
            if (CurrentLayer.contour!=BookContour.Rectangle && CurrentLayer.contour!=BookContour.Oval && CurrentLayer.contour!=BookContour.Custom)
                Number("Outline radius (mm)",.1f,75,()=>CurrentLayer.radiusMm,v=>CurrentLayer.radiusMm=v);
            if (CurrentLayer.contour==BookContour.Custom) Hint("Drag contour dots in Flat cover. Double-click an edge to insert a point; right-click a dot to remove it.");
            if(CurrentLayer.kind==BookLayerKind.Title || CurrentLayer.kind==BookLayerKind.Author || CurrentLayer.kind==BookLayerKind.Volume)
                TextInput("Text override",()=>CurrentLayer.text,v=>CurrentLayer.text=v);
            ColorInput("Ink",() => CurrentLayer.ink,v => CurrentLayer.ink=v);
            if ((CurrentLayer.faces & BookCoverTargets.Spine)!=0)
                Number("Compartment (-1 free)",-1,32,()=>CurrentLayer.spineCompartment,v=>CurrentLayer.spineCompartment=Mathf.RoundToInt(v));
            Check("Fit within face",()=>CurrentLayer.fitInsideFace,v=>CurrentLayer.fitInsideFace=v);
            if(CurrentLayer.kind==BookLayerKind.Stamp) Choice("Stamp channel",()=>CurrentLayer.stampChannel,v=>CurrentLayer.stampChannel=v);
            Number("Inset (mm)",0,90,() => CurrentLayer.insetMm,v => CurrentLayer.insetMm=v);
            Number("Band width (mm)",.2f,28,() => CurrentLayer.bandWidthMm,v => CurrentLayer.bandWidthMm=v);
            Number("Stroke (mm)",.1f,7,() => CurrentLayer.lineMm,v => CurrentLayer.lineMm=v);
            Number("Repeat spacing (mm)",.5f,65,() => CurrentLayer.repeatMm,v => CurrentLayer.repeatMm=v);
            if (CurrentLayer.kind==BookLayerKind.Image || CurrentLayer.kind==BookLayerKind.Stamp)
                Art("Tool artwork",() => CurrentLayer.image,v => CurrentLayer.image=v);
            Number("Relief",0,1,() => CurrentLayer.relief,v => CurrentLayer.relief=v);
            Number("Rules",1,8,() => CurrentLayer.lines,v => CurrentLayer.lines=Mathf.RoundToInt(v));
            Number("Rule gap (mm)",.25f,10,() => CurrentLayer.gapMm,v => CurrentLayer.gapMm=v);
            Number("Width (mm)",1,220,() => CurrentLayer.sizeMm.x,v => CurrentLayer.sizeMm.x=v);
            Number("Height (mm)",1,280,() => CurrentLayer.sizeMm.y,v => CurrentLayer.sizeMm.y=v);
            Number("Rotation (°)",-180,180,() => CurrentLayer.rotation,v => CurrentLayer.rotation=v);
            Check("Reserve title area",() => CurrentLayer.reserveCenter,v => CurrentLayer.reserveCenter=v,true);
            if(CurrentLayer.reserveCenter)
            {
                Number("Clear width (mm)",1,160,()=>CurrentLayer.clearAreaMm.x,v=>CurrentLayer.clearAreaMm.x=v);
                Number("Clear height (mm)",1,180,()=>CurrentLayer.clearAreaMm.y,v=>CurrentLayer.clearAreaMm.y=v);
            }
            if (CurrentLayer.kind == BookLayerKind.Corners)
                for (int i=0;i<4;i++)
                {
                    int bit=1<<i;
                    Check(new[]{"Bottom left","Bottom right","Top right","Top left"}[i],() => (CurrentLayer.cornerMask&bit)!=0,
                        on => CurrentLayer.cornerMask=on ? CurrentLayer.cornerMask|bit : CurrentLayer.cornerMask&~bit);
                }
            Hint("Use Flat cover to drag the selected tool. Use 3D book to inspect its relief under the finish light.");
        }

        BookPage CurrentPage => R.content.pages.Find(p => p != null && p.number == pageNumber);
        BookPage EnsurePage()
        {
            var page = CurrentPage;
            if (page != null) return page;
            page = new BookPage { number=pageNumber,layout=R.content.layout,heading=R.content.title,body=R.content.body };
            R.content.pages.Add(page); return page;
        }
        void PageControls()
        {
            PrintControls();
            Section("Default pages");
            Choice("Ruling",() => R.content.layout,v => R.content.layout=v);
            TextInput("Running heading",() => R.content.title,v => R.content.title=v);
            TextInput("Default body",() => R.content.body,v => R.content.body=v,true);
            Check("Folio numbers",() => R.content.showPageNumbers,v => R.content.showPageNumbers=v);
            ColorInput("Printing ink",() => R.content.ink,v => R.content.ink=v);
            Number("Margin (%)",2,30,() => R.content.margin*100,v => R.content.margin=v*.01f);
            Section("Individual page");
            PageNavigation();
            Choice("Page ruling",() => CurrentPage?.layout ?? R.content.layout,v => EnsurePage().layout=v);
            TextInput("Page heading",() => CurrentPage?.heading ?? R.content.title,v => EnsurePage().heading=v);
            TextInput("Page body",() => CurrentPage?.body ?? R.content.body,v => EnsurePage().body=v,true);
            TextInput("Bookmark",() => CurrentPage?.bookmark,v => EnsurePage().bookmark=v);
            Art("Page image",() => CurrentPage?.image,v => EnsurePage().image=v);
            Check("Hide folio",() => CurrentPage?.suppressNumber ?? false,v => EnsurePage().suppressNumber=v);
            if(R.content.textMode==BookTextMode.Decorative)
                Check("Omit decorative print",()=>CurrentPage?.suppressDecorativePrint ?? false,v=>EnsurePage().suppressDecorativePrint=v);
            Art("Spread art",() => R.content.FindSpread(pageNumber)?.artwork,v => {
                int first=pageNumber/2*2;
                R.content.spreads.RemoveAll(p=>p!=null && p.firstPage==first);
                if (v) R.content.spreads.Add(new BookSpread { firstPage=first,artwork=v });
            });
            Button(inspector,"Restore default page",() => Edit(() => R.content.pages.RemoveAll(p => p != null && p.number==pageNumber)));
            Button(inspector,"View spread",() => SetView(BenchView.Spread));
            AdvancedPages();
        }

        void MotionControls()
        {
            Section("Playback");
            var row = Box(inspector,"row");
            Button(row,"Open",() => Request(Book.Open()));
            Button(row,"Close",() => Request(Book.Close()));
            Button(row,"Previous",() => Request(Book.TurnBackward()));
            Button(row,"Next",() => Request(Book.TurnForward()));
            Number("Destination page",1,R.leafCount*2,() => Mathf.Max(1,pageNumber),v => { pageNumber=Mathf.RoundToInt(v); },false);
            Button(inspector,"Thumb to page",() => Request(Book.TurnToPage(pageNumber)));
            if ((R.extras&BookExtras.Ribbon)!=0) Button(inspector,"Turn to ribbon",()=>Request(Book.TurnToRibbon()));
            if ((R.extras&BookExtras.Tabs)!=0)
            {
                var tabRow=Box(inspector,"row");
                for(int i=0;i<R.tabCount;i++) { int index=i; Button(tabRow,"Tab "+(i+1),()=>Request(Book.TurnToTab(index))); }
            }
            Number("Scrub page turn (%)",0,100,() => scrub*100,Scrub,false);
            Number("Openness (%)",0,100,() => Book.Motion?.Openness * 100 ?? 0,v => Book.PreviewPose(v*.01f,Book.Motion?.Position ?? .5f),false);
            Number("Reading position (%)",0,100,() => Book.Motion?.Position * 100 ?? 0,v => Book.PreviewPose(1,v*.01f),false);
            Button(inspector,"Resume motion",() => Book.AutomaticPlayback=true);
            Section("Motion design");
            Number("Cover duration (s)",.05f,6,() => R.coverDuration,v => R.coverDuration=v);
            Number("Leaf duration (s)",.05f,6,() => R.pageDuration,v => R.pageDuration=v);
            Number("Thumb stagger",.15f,.8f,() => R.thumbStagger,v => R.thumbStagger=v);
            Number("Page curl",0,1.4f,() => R.pageCurl,v => R.pageCurl=v);
            Number("Cover flex",0,1,() => R.coverFlex,v => R.coverFlex=v);
            Number("Resting angle (°)",0,30,() => R.restingAngle,v => R.restingAngle=v);
            Millimetres("Page arch",0,30,() => R.pageArch,v => R.pageArch=v);
            Number("Starting openness",0,1,() => R.initialOpenness,v => R.initialOpenness=v);
            Number("Starting position",0,1,() => R.initialPosition,v => R.initialPosition=v);
        }
        float scrub;
        void Scrub(float percent)
        {
            if (R.output != BookOutput.Interactive) { Notice("Choose Interactive to preview a turn."); return; }
            Book.AutomaticPlayback = false;
            scrub = Mathf.Clamp01(percent*.01f);
            float start = Mathf.Clamp01(Mathf.Clamp(pageNumber/2-1,0,R.leafCount-1)/(float)R.leafCount);
            Book.PreviewPose(1,start);
            Book.TurnForward();
            Book.Tick(scrub*R.pageDuration);
        }
        void Request(bool accepted)
        {
            Book.AutomaticPlayback = true;
            UpdateView();
            if (!accepted) Notice(R.output == BookOutput.Interactive ? "Finish the current motion or open the book before turning." : "Choose Interactive to play book motion.");
        }
    }
}
