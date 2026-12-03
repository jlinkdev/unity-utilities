using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        VisualElement spreadTools;
        Label proofCaption;
        Button previousSpread, nextSpread;

        void BuildSpreadTools()
        {
            spreadTools=Box(tools,"row");
            previousSpread=Button(spreadTools,"‹",()=>SelectPage(Mathf.Max(0,pageNumber-2)));
            previousSpread.tooltip="Previous spread";
            nextSpread=Button(spreadTools,"›",()=>SelectPage(Mathf.Min(2*R.leafCount+1,pageNumber+2)));
            nextSpread.tooltip="Next spread";
            var size=Button(spreadTools,Screen.dpi>0 ? "Print size" : "Pixel proof",InspectPrintSize);
            size.tooltip=Screen.dpi>0 ? "Preview at physical size using the display's reported resolution." :
                "Show one texture pixel per display pixel.";
            proofCaption=Label(viewport,"","proof-caption");
        }

        void UpdateProofCaption(int first)
        {
            previousSpread.SetEnabled(first>0);
            nextSpread.SetEnabled(first<2*R.leafCount);
            proofCaption.text=$"Pages {first}–{first+1}   ·   {R.pageWidth*1000:0.#} × {R.pageHeight*1000:0.#} mm";
        }

        void InspectPrintSize()
        {
            if (panels.Count!=2 || !(panels[0].height>0) || !(root.worldBound.width>0)) return;
            float screenPixelsPerPanelUnit=Screen.width/root.worldBound.width;
            float desiredPixels=Screen.dpi>0 ? R.pageHeight*1000/25.4f*Screen.dpi :
                Book.PageMaterial(pageNumber).mainTexture.height;
            zoom=Mathf.Clamp(zoom*panels[0].height*screenPixelsPerPanelUnit/Mathf.Max(1,desiredPixels),.05f,4);
            UpdateView();
        }

        void PrintControls()
        {
            Section("Interior print");
            var modes=Box(inspector,"row");
            foreach (BookTextMode mode in System.Enum.GetValues(typeof(BookTextMode)))
            {
                var button=Button(modes,mode.ToString(),()=>{
                    if (R.content.textMode!=mode) EditStructure(()=>R.content.textMode=mode);
                    ShowPrintProof();
                });
                button.name="TextMode"+mode;
                sync.Add(()=>button.EnableInClassList("selected",R.content.textMode==mode));
            }
            if (R.content.textMode==BookTextMode.Readable)
            {
                var manuscript=new TextField("Manuscript") { name="BookManuscript",multiline=true,isDelayed=true,
                    verticalScrollerVisibility=ScrollerVisibility.Auto };
                manuscript.AddToClassList("manuscript");
                inspector.Add(manuscript);
                sync.Add(()=>manuscript.SetValueWithoutNotify(R.content.readingText ?? ""));
                manuscript.RegisterValueChangedCallback(e=>Edit(()=>R.content.readingText=e.newValue));
                var start=new IntegerField("Start page") { isDelayed=true };
                inspector.Add(start);
                sync.Add(()=>start.SetValueWithoutNotify(R.content.readingStartPage));
                start.RegisterValueChangedCallback(e=>Edit(()=>R.content.readingStartPage=Mathf.Clamp(e.newValue,1,2*R.leafCount)));
                var source=startingDesign ? startingDesign.recipe?.content?.readingText : null;
                if (!string.IsNullOrWhiteSpace(source))
                {
                    var example=Button(inspector,"Use sample passage",()=>{
                        if(!string.IsNullOrWhiteSpace(R.content.readingText)) return;
                        EditStructure(()=>R.content.readingText=source);
                        ShowPrintProof();
                    });
                    sync.Add(()=>example.style.display=string.IsNullOrWhiteSpace(R.content.readingText) ? DisplayStyle.Flex : DisplayStyle.None);
                }
            }
            else
            {
                Number("Ink density (%)",0,100,()=>R.content.printDensity*100,v=>R.content.printDensity=v*.01f);
                var seed=new IntegerField("Pattern seed") { isDelayed=true };
                inspector.Add(seed); sync.Add(()=>seed.SetValueWithoutNotify(R.content.printSeed));
                seed.RegisterValueChangedCallback(e=>Edit(()=>R.content.printSeed=e.newValue));
            }
            Number("Type size (mm)",1.5f,10,()=>R.content.typeSizeMm,v=>R.content.typeSizeMm=v);
            Number("Line spacing (×)",1,2,()=>R.content.lineSpacing,v=>R.content.lineSpacing=v);
            var columns=new DropdownField("Columns", new List<string>{"One","Two"},R.content.columns==2 ? 1 : 0);
            inspector.Add(columns); sync.Add(()=>columns.SetValueWithoutNotify(R.content.columns==2 ? "Two" : "One"));
            columns.RegisterValueChangedCallback(e=>Edit(()=>R.content.columns=e.newValue=="Two" ? 2 : 1));
            var proof=Box(inspector,"row");
            Button(proof,"Preview text",ShowPrintProof).name="PreviewPrint";
            if(R.content.textMode==BookTextMode.Readable)
                Button(proof,"Check text fit",()=>{
                    if(string.IsNullOrWhiteSpace(R.content.readingText)) {Notice("Enter manuscript text to check its fit.");return;}
                    int remaining=BookPagePrinter.CountUnplacedCharacters(R);
                    Notice(remaining==0 ? "The manuscript fits." : $"{remaining:N0} characters exceed the available pages.");
                });
        }

        void ShowPrintProof()
        {
            int count=2*R.leafCount;
            int first=Mathf.Clamp(R.content.textMode==BookTextMode.Readable ? R.content.readingStartPage : pageNumber,1,count);
            int candidate=first;
            while(candidate<=count && (R.content.FindPage(candidate)!=null || R.content.FindSpread(candidate)!=null)) candidate++;
            pageNumber=candidate<=count ? candidate : first;
            SetView(BenchView.Spread);
            RebuildInspector();
            if(candidate>count) Notice("All remaining faces have page overrides or spread artwork.");
        }
    }
}
