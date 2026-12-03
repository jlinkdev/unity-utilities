using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        readonly List<Image> flatImages = new List<Image>();
        readonly List<Rect> panels = new List<Rect>();
        static readonly BookCoverFace[] faces = { BookCoverFace.Back, BookCoverFace.Spine, BookCoverFace.Front };
        Rect lastArea;
        GameObject shelfPreview;
        Mesh shelfMesh;
        Vector2 previous, flatPan;
        const int PanGrip=8;
        int grip = -1, selectedFace = 2;
        float viewHeight;
        Vector3 orbitCentre;
        VisualElement overlay;
        static readonly Color ToolColor = new Color(.99f,.74f,.43f);

        void BuildInteractions()
        {
            overlay = Box(viewport,"canvas"); overlay.pickingMode = PickingMode.Ignore;
            overlay.generateVisualContent += DrawGrips;
            viewport.RegisterCallback<PointerDownEvent>(Down);
            viewport.RegisterCallback<PointerMoveEvent>(Move);
            viewport.RegisterCallback<PointerUpEvent>(e => {
                if (viewport.HasPointerCapture(e.pointerId)) viewport.ReleasePointer(e.pointerId);
            });
            viewport.RegisterCallback<PointerCaptureOutEvent>(_ => {
                if(grip==AccessoryGrip) Book.AutomaticPlayback=resumeAfterPlacement;
                grip=-1; End();
            });
            viewport.RegisterCallback<WheelEvent>(e => {
                float oldZoom=zoom;
                zoom=Mathf.Clamp(zoom*Mathf.Exp(e.delta.y*.035f),.05f,4);
                if(benchView==BenchView.Cover || benchView==BenchView.Spread)
                {
                    Vector2 focus=(Vector2)e.localMousePosition-viewport.contentRect.center-Vector2.up*9;
                    flatPan=focus+(flatPan-focus)*(oldZoom/zoom);
                }
                UpdateView(); e.StopPropagation();
            });
        }
        void SetView(BenchView next)
        {
            benchView = next; zoom=1; flatPan=Vector2.zero; grip=-1;
            canvas.EnableInClassList("flat",next==BenchView.Cover || next==BenchView.Spread);
            spreadTools.style.display=next==BenchView.Spread ? DisplayStyle.Flex : DisplayStyle.None;
            proofCaption.style.display=next==BenchView.Spread ? DisplayStyle.Flex : DisplayStyle.None;
            if (next == BenchView.Shelf) BuildShelfPreview(); else ReleaseShelfPreview();
            if (next == BenchView.Cover && tool != Tool.Tooling) SelectTool(Tool.Tooling);
            if (next == BenchView.Spread && tool != Tool.Pages) SelectTool(Tool.Pages);
            foreach (BenchView item in System.Enum.GetValues(typeof(BenchView)))
                tools.Q<Button>("View"+item).EnableInClassList("selected",item==next);
            canvas.Clear(); flatImages.Clear();
            int count = next == BenchView.Cover ? 3 : next == BenchView.Spread ? 2 : 0;
            for (int i=0; i<count; i++)
            {
                var image = new Image { scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
                image.style.position = Position.Absolute;
                canvas.Add(image); flatImages.Add(image);
            }
            UpdateView(); UpdateCanvas();
        }

        void UpdateView()
        {
            if (viewport == null) return;
            Rect area = viewport.worldBound, outer = root.worldBound;
            if (!(area.width>1 && area.height>1 && outer.width>1 && outer.height>1)) return;
            lastArea = area;
            view.rect = new Rect((area.x-outer.x)/outer.width,1-(area.yMax-outer.y)/outer.height,area.width/outer.width,area.height/outer.height);
            bool onShelf = benchView == BenchView.Shelf && shelfPreview;
            Vector3 center = onShelf ? shelfPreview.transform.position : Book.transform.position;
            var bounds = new Bounds(center,Vector3.zero);
            bool found=false;
            var source = onShelf ? shelfPreview : Book.gameObject;
            foreach (var renderer in source.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                if (found) bounds.Encapsulate(renderer.bounds); else bounds=renderer.bounds;
                found=true;
            }
            FitStage(bounds,onShelf);
            orbitCentre = bounds.center;
            viewHeight = Mathf.Max(.05f,Mathf.Max(bounds.size.y,bounds.size.z)*.65f,bounds.size.x*.65f/(area.width/area.height));
            // Keep the entire opening envelope framed when a closed interactive volume animates.
            if (!onShelf && R.output == BookOutput.Interactive && (Book.Motion?.Openness > .03f || Book.Motion?.Busy==true))
            {
                Vector3 hinge = Book.transform.TransformPoint(Book.ProjectDesignPoint(new Vector3(0,R.PageHeight*.5f,0)));
                orbitCentre=hinge;
                viewHeight=Mathf.Max(viewHeight,R.PageWidth*1.3f/(area.width/area.height));
            }
            view.orthographicSize = viewHeight*zoom;
            Quaternion rotation = Quaternion.Euler(pitch,yaw,0);
            view.transform.SetPositionAndRotation(orbitCentre - rotation*Vector3.forward*(viewHeight*4+1),rotation);
            overlay.MarkDirtyRepaint();
            UpdateCanvas();
        }

        void UpdateCanvas()
        {
            if (viewport == null || overlay == null) return;
            overlay.MarkDirtyRepaint();
            if (flatImages.Count==0) return;
            var rect = viewport.contentRect;
            if (!(rect.width>1 && rect.height>1)) return;
            bool cover = benchView == BenchView.Cover;
            float board = R.pageWidth + (cover ? R.coverOverhang : 0);
            float height = R.pageHeight + (cover ? R.coverOverhang*2 : 0);
            float spine = cover ? R.PaperThickness+R.coverThickness*2 : 0;
            bool vertical=!cover && R.hinge==BookHinge.Top;
            float flatWidth=vertical ? board : 2*board+spine, flatHeight=vertical ? 2*height : height;
            float scale=Mathf.Max(1,Mathf.Min((rect.width*.89f)/flatWidth,Mathf.Max(1,rect.height-92)/flatHeight))/zoom;
            float limitX=flatWidth*scale*.5f+rect.width*.3f, limitY=flatHeight*scale*.5f+rect.height*.3f;
            flatPan=new Vector2(Mathf.Clamp(flatPan.x,-limitX,limitX),Mathf.Clamp(flatPan.y,-limitY,limitY));
            float x = (rect.width - flatWidth*scale)*.5f+flatPan.x;
            float y = (rect.height-flatHeight*scale)*.5f+9+flatPan.y;
            int first = Mathf.Clamp(pageNumber,0,2*R.leafCount+1)/2*2;
            if(!cover) UpdateProofCaption(first);
            panels.Clear();
            for (int i=0;i<flatImages.Count;i++)
            {
                var image=flatImages[i];
                float width = cover && i==1 ? spine : board;
                var panel = new Rect(x,y,width*scale,height*scale);
                panels.Add(panel);
                image.style.left=x; image.style.top=y; image.style.width=panel.width; image.style.height=panel.height;
                if (cover)
                {
                    var maps=Book.GetCoverMaps(faces[i]);
                    image.image=maps?.ColorMap;
                    image.style.backgroundColor=R.coverColor*(i==1 ? R.cover.spineColor : R.cover.boardColor);
                }
                else
                {
                    int face = R.hinge==BookHinge.Right ? 1-i : i;
                    image.image=Book.PageMaterial(first+face).mainTexture;
                    image.style.backgroundColor=R.paperColor;
                }
                if (vertical) y+=panel.height; else x+=panel.width;
            }
        }

        void BuildShelfPreview()
        {
            ReleaseShelfPreview();
            shelfPreview = new GameObject("Closed shelf preview") { hideFlags=HideFlags.DontSave };
            shelfPreview.transform.SetParent(transform,false);
            shelfPreview.transform.localPosition = new Vector3(12,0,0);
            var source = new GameObject("Shelf design"); source.SetActive(false);
            source.transform.SetParent(shelfPreview.transform,false);
            var book=source.AddComponent<ProceduralBook>();
            book.recipe=R.Copy();
            book.recipe.output=R.output==BookOutput.StaticBox ? BookOutput.StaticBox : BookOutput.StaticShaped;
            book.recipe.placement=BookPlacement.Shelf;
            book.recipe.addCollider=false;
            source.SetActive(true); book.Rebuild();
            shelfMesh=BookMeshBake.Capture(book,out var finishes);
            shelfMesh.name="Bound shelf book"; shelfMesh.hideFlags=HideFlags.DontSave;
            // The source owns the finishes and artwork for the lifetime of the nine shared meshes.
            foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>()) renderer.enabled=false;
            float spacing=shelfMesh.bounds.size.z+.005f;
            var orientation=Quaternion.Euler(0,R.hinge==BookHinge.Right ? 90 : -90,0);
            for (int i=0;i<9;i++)
            {
                var copy=new GameObject("Shelf volume "+(i+1));
                copy.transform.SetParent(shelfPreview.transform,false);
                copy.transform.localPosition=new Vector3(i*spacing,0,0);
                copy.transform.localRotation=orientation;
                copy.AddComponent<MeshFilter>().sharedMesh=shelfMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials=finishes;
            }
        }
        void ReleaseShelfPreview()
        {
            if (!shelfPreview) return;
            shelfPreview.SetActive(false); Destroy(shelfPreview); shelfPreview=null;
            if(shelfMesh) Destroy(shelfMesh);
            shelfMesh=null;
        }

        Vector2 Project(Vector3 local)
        {
            var p = view.WorldToViewportPoint(Book.transform.TransformPoint(Book.ProjectDesignPoint(local)));
            return new Vector2(p.x*viewport.contentRect.width,(1-p.y)*viewport.contentRect.height);
        }
        Vector3 GripPoint(int i)
        {
            float open=Book.Motion?.Openness ?? R.initialOpenness;
            if (R.hinge==BookHinge.Top && i<2) i=1-i;
            switch (i)
            {
                case 0: return BookGeometry.Cover(R,1,.5f,true,false,open);
                case 1: return BookGeometry.Cover(R,.55f,1,true,false,open);
                default: return new Vector3(0,0,R.PaperThickness);
            }
        }

        static void Dot(Painter2D pen,Vector2 p)
        {
            pen.BeginPath(); pen.Arc(p,6,0,360); pen.fillColor=new Color(.12f,.13f,.15f); pen.Fill();
            pen.BeginPath(); pen.Arc(p,4,0,360); pen.fillColor=ToolColor; pen.Fill();
        }
        void DrawGrips(MeshGenerationContext context)
        {
            var pen=context.painter2D;
            if (benchView==BenchView.Model && tool==Tool.Form)
            {
                for (int i=0;i<3;i++) Dot(pen,Project(GripPoint(i)));
                DrawAccessory(pen);
                return;
            }
            if (benchView==BenchView.Spread && tool==Tool.Pages && SelectedBlock!=null && panels.Count==2)
            {
                int idx=pageNumber%2;
                if (R.hinge==BookHinge.Right) idx=1-idx;
                var rect=BlockRect(panels[idx]);
                pen.BeginPath(); pen.MoveTo(rect.min); pen.LineTo(new Vector2(rect.xMax,rect.yMin)); pen.LineTo(rect.max);
                pen.LineTo(new Vector2(rect.xMin,rect.yMax)); pen.ClosePath();
                pen.strokeColor=ToolColor; pen.lineWidth=1; pen.Stroke(); Dot(pen,rect.max);
            }
            if (benchView!=BenchView.Cover || CurrentLayer==null || panels.Count!=3 || tool!=Tool.Tooling) return;
            int index=ClampFace();
            Rect face=panels[index];
            Vector2 anchor=LayerHandle(face,index);
            if (DrawContour(pen,face)) return;
            Dot(pen,anchor);
            if (BoundedLayer) return;
            Vector2 extent=LayerExtent(face);
            pen.BeginPath(); pen.MoveTo(anchor-extent); pen.LineTo(anchor+new Vector2(extent.x,-extent.y));
            pen.LineTo(anchor+extent); pen.LineTo(anchor+new Vector2(-extent.x,extent.y)); pen.ClosePath();
            pen.strokeColor=ToolColor; pen.lineWidth=1; pen.Stroke();
            Dot(pen,anchor+extent);
        }

        bool BoundedLayer => CurrentLayer.kind==BookLayerKind.Rules || CurrentLayer.kind==BookLayerKind.Border ||
            CurrentLayer.kind==BookLayerKind.Field || CurrentLayer.kind==BookLayerKind.SpineBands || CurrentLayer.kind==BookLayerKind.SpinePanels || CurrentLayer.kind==BookLayerKind.Corners;
        int ClampFace()
        {
            if (LayerOn(selectedFace)) return selectedFace;
            for (int i=2;i>=0;i--) if (LayerOn(i)) return i;
            return selectedFace;
        }
        bool LayerOn(int face) => (CurrentLayer.faces & (BookCoverTargets)(1<<(int)faces[face]))!=0;
        float PixelsPerMm(Rect face) => face.height/((R.pageHeight+2*R.coverOverhang)*1000);
        Vector2 LayerExtent(Rect face) => CurrentLayer.sizeMm*PixelsPerMm(face)*.5f;
        Vector2 LayerHandle(Rect face,int index)
        {
            float inset=CurrentLayer.insetMm*PixelsPerMm(face);
            if (BoundedLayer) return new Vector2(face.center.x,face.yMin+inset);
            return new Vector2(face.x+CurrentLayer.anchor.x*face.width,face.yMax-CurrentLayer.anchor.y*face.height);
        }
        void Down(PointerDownEvent e)
        {
            if (viewport.HasPointerCapture(e.pointerId)) return;
            // Toolbar buttons are children of the viewport and handle their own input.
            if (e.target is VisualElement target && tools.Contains(target)) return;
            previous=e.localPosition; grip=-1;
            bool flat=benchView==BenchView.Cover || benchView==BenchView.Spread;
            if(flat && (e.button==2 || (e.button==0 && e.altKey)))
            {
                grip=PanGrip; viewport.CapturePointer(e.pointerId); e.StopPropagation(); return;
            }
            if(benchView==BenchView.Cover && tool==Tool.Tooling && CurrentLayer?.contour==BookContour.Custom &&
                TryContourPointer(e)) return;
            if(e.button!=0) return;
            if (benchView==BenchView.Model && tool==Tool.Form)
            {
                if(!BeginAccessory(previous))
                    for (int i=0;i<3;i++)
                        if (Vector2.Distance(previous,Project(GripPoint(i)))<14) { grip=i; Begin(); break; }
            }
            else if (benchView==BenchView.Cover && CurrentLayer!=null && tool==Tool.Tooling)
            {
                int idx=panels.FindIndex(p=>p.Contains(previous));
                if (idx<0 || !LayerOn(idx)) return;
                selectedFace=idx;
                var face=panels[idx]; var anchor=LayerHandle(face,idx);
                grip=!BoundedLayer && Vector2.Distance(previous,anchor+LayerExtent(face))<14 ? 4 : 3;
                Begin(); overlay.MarkDirtyRepaint();
            }
            else if (benchView==BenchView.Spread)
            {
                int idx=panels.FindIndex(p=>p.Contains(previous));
                grip=PanGrip;
                if(idx>=0)
                {
                    int face=(pageNumber/2)*2+(R.hinge==BookHinge.Right ? 1-idx : idx);
                    if (face!=pageNumber) SelectPage(face);
                    if (SelectedBlock!=null && tool==Tool.Pages)
                    {
                        Rect block=BlockRect(panels[idx]);
                        if (Vector2.Distance(block.max,previous)<14) grip=6;
                        else if (block.Contains(previous)) grip=5;
                        if(grip!=PanGrip) { selectedFace=idx; Begin(); }
                    }
                }
            }
            viewport.CapturePointer(e.pointerId); e.StopPropagation();
        }
        void Move(PointerMoveEvent e)
        {
            if (!viewport.HasPointerCapture(e.pointerId)) return;
            Vector2 p=e.localPosition,delta=p-previous; previous=p;
            if(grip==PanGrip) { flatPan+=delta; UpdateCanvas(); return; }
            if(grip==AccessoryGrip) { DragAccessory(p); return; }
            if (grip>=10)
            {
                var panel=ContourRect(panels[selectedFace]);
                CurrentLayer.contourPoints[grip-10]=new Vector2(Mathf.Clamp01((p.x-panel.x)/panel.width),Mathf.Clamp01((panel.yMax-p.y)/panel.height));
                Changed(); overlay.MarkDirtyRepaint(); return;
            }
            if (grip==5 || grip==6) { MoveBlock(delta,panels[selectedFace],grip==6); return; }
            if (grip>=0 && grip<3)
            {
                var origin=GripPoint(grip);
                bool across=R.hinge==BookHinge.Top ? grip==1 : grip==0;
                var axis=grip==2 ? Vector3.forward : across ? Vector3.left : Vector3.up;
                Vector2 projected=Project(origin+axis)-Project(origin);
                if(projected.sqrMagnitude<2) return;
                float step=Vector2.Dot(projected,delta)/projected.sqrMagnitude;
                if(grip==0) R.pageWidth=Mathf.Clamp(R.pageWidth+step,.025f,2);
                if(grip==1) R.pageHeight=Mathf.Clamp(R.pageHeight+step,.025f,2);
                if(grip==2 && !R.useLeafThickness) R.paperThickness=Mathf.Clamp(R.paperThickness+step,.0006f,.25f);
                if(grip==2 && R.useLeafThickness) R.leafThickness=Mathf.Clamp(R.leafThickness+step/R.leafCount,.00002f,.01f);
                Changed(); Refresh();
            }
            else if (grip==3 || grip==4)
            {
                Rect face=panels[selectedFace];
                if (grip==4) CurrentLayer.sizeMm=Vector2.Max(Vector2.one,CurrentLayer.sizeMm+delta*2/PixelsPerMm(face));
                else if (BoundedLayer) CurrentLayer.insetMm=Mathf.Max(0,CurrentLayer.insetMm+delta.y/PixelsPerMm(face));
                else CurrentLayer.anchor=new Vector2(Mathf.Clamp01(CurrentLayer.anchor.x+delta.x/face.width),Mathf.Clamp01(CurrentLayer.anchor.y-delta.y/face.height));
                Changed(); Refresh();
            }
            else if (benchView==BenchView.Model || benchView==BenchView.Shelf)
            {
                yaw+=delta.x*.35f; pitch=Mathf.Clamp(pitch-delta.y*.35f,-84,84); UpdateView();
            }
        }
    }
}
