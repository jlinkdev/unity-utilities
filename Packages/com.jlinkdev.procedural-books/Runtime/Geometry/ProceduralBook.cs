using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace JLink.Books
{
    [ExecuteAlways,DisallowMultipleComponent,AddComponentMenu("JLink/Procedural Book")]
    public partial class ProceduralBook : MonoBehaviour
    {
        public BookRecipe recipe = BookRecipe.Preset(BookFamily.ReveriesNotebook);
        [SerializeField] UnityEvent onTurnCompleted = new UnityEvent();
        [SerializeField] UnityEvent onMotionCompleted = new UnityEvent();
        public BookMotion Motion { get; private set; }
        public UnityEvent OnTurnCompleted => onTurnCompleted;
        public UnityEvent OnMotionCompleted => onMotionCompleted;
        public event Action<BookAction> Completed;
        public int MeshUpdates { get; private set; }
        public bool AutomaticPlayback { get; set; } = true;

        Transform holder;
        BookSurface front,back,left,right,spine;
        BookSurface[] sheets;
        BookFittings hardware,fittings;
        Mesh box;
        BoxCollider generatedCollider;
        Material frontMat,backMat,spineMat,paperMat,edgeMat,trimMat,hardwareMat;
        Material leftEdgePrint,rightEdgePrint;
        Texture2D edgePattern;
        readonly List<Material> owned = new List<Material>();
        readonly List<MeshFilter> cachedParts = new List<MeshFilter>();
        bool dirty;
        int sheet;
        float leftFraction,rightFraction;
        float renderedOpenness=float.NaN, renderedLeft=float.NaN, renderedRight=float.NaN;
        float[] spineBandHeights;
        Func<float,float,bool,Vector3> frontSample,backSample,leftSample,rightSample,sheetSample,spineSample;
        Func<float,float,float,Vector3> leftLayer,rightLayer;
        public IEnumerable<MeshFilter> GeneratedParts => cachedParts;
        public Vector3 ProjectDesignPoint(Vector3 p) => holder ? transform.InverseTransformPoint(holder.TransformPoint(p)) : p;

        partial void DecorateCovers(Material front,Material back,Material spine);
        partial void ReleaseCoverArt();

        void OnEnable() { dirty=true; }
        void OnValidate() { dirty=true; }
        void Update()
        {
            if(dirty) Rebuild();
            if(Application.isPlaying && AutomaticPlayback) Tick(Time.deltaTime);
        }
        void OnDisable() { Release(); ReleaseCoverArt(); }
        void OnDestroy() { Release(); ReleaseCoverArt(); }

        public void Apply(BookRecipe design) { recipe=design?.Copy() ?? BookRecipe.Preset(BookFamily.ReveriesNotebook); Rebuild(); }

        public void Rebuild()
        {
            Release(); dirty=false;
            if(!isActiveAndEnabled || !gameObject.scene.IsValid()) return;
            recipe ??= BookRecipe.Preset(BookFamily.ReveriesNotebook); recipe.Sanitize();
            var child=new GameObject("Generated book"){hideFlags=HideFlags.HideAndDontSave,layer=gameObject.layer};
            holder=child.transform;holder.SetParent(transform,false);
            SetPlacement();
            frontMat=Make("Front cover",recipe.coverMaterial,recipe.coverColor);
            backMat=Make("Back cover",recipe.coverMaterial,recipe.coverColor);
            spineMat=Make("Spine",recipe.bindingMaterial,recipe.bindingColor);
            DecorateCovers(frontMat,backMat,spineMat);
            bool dyed=recipe.edge==BookEdge.Gilded || recipe.edge==BookEdge.Colored;
            edgeMat=Make("Page edges",recipe.paperMaterial,dyed?recipe.edgeColor:recipe.paperColor);
            BuildEdgeFinish();
            bool printed=recipe.edge==BookEdge.Printed && recipe.foreEdgeArt;
            if(printed)
            {
                rightEdgePrint=Make("Fore-edge print",null,Color.white);rightEdgePrint.mainTexture=recipe.foreEdgeArt;
            }
            if(recipe.output==BookOutput.StaticBox)
            {
                box=BookBox.Build(recipe);holder.gameObject.AddComponent<MeshFilter>().sharedMesh=box;
                holder.gameObject.AddComponent<MeshRenderer>().sharedMaterials=printed
                    ? new[]{frontMat,backMat,spineMat,edgeMat,rightEdgePrint} : new[]{frontMat,backMat,spineMat,edgeMat};
                if(recipe.addCollider) generatedCollider=holder.gameObject.AddComponent<BoxCollider>();
                holder.GetComponentsInChildren(true,cachedParts);
                FitCollider();MeshUpdates++;return;
            }
            paperMat=Make("Paper",recipe.paperMaterial,recipe.paperColor);
            float openness=recipe.output==BookOutput.StaticShaped?0:recipe.output==BookOutput.StaticOpen?1:recipe.initialOpenness;
            Motion=new BookMotion(openness,recipe.initialPosition);
            bool punched=BookFittings.Punched(recipe.binding);
            int punches=punched?BookFittings.PunchCount(recipe):0;
            int coverPunches=recipe.binding==BookBinding.Rings?0:punches;
            front=Surface("Front board",coverPunches,true);back=Surface("Back board",coverPunches,false);
            bool roundBlock=recipe.FittedBack && recipe.output!=BookOutput.StaticOpen;
            left=Surface("Left page stack",punches,true,printed,roundBlock);right=Surface("Right page stack",punches,false,printed,roundBlock);
            if(printed) {leftEdgePrint=Make("Turned fore-edge print",null,Color.white);leftEdgePrint.mainTexture=recipe.foreEdgeArt;}
            if(!punched || recipe.binding==BookBinding.Rings)
            {
                int segments=HasSpineBands() ? 96 : 3;
                spineBandHeights=new float[segments+1];
                for(int i=0;i<=segments;i++) spineBandHeights[i]=SpineBand((float)i/segments);
                spine=new BookSurface(holder,"Binding",16,segments,recipe.hinge==BookHinge.Top ? BookHinge.Left : recipe.hinge);
            }
            if(recipe.output==BookOutput.Interactive)
            {
                sheets=new BookSurface[BookMotion.MaxSheets];
                for(int i=0;i<sheets.Length;i++) sheets[i]=Surface("Turning leaf "+(i+1),punches,false);
            }
            if(punched || recipe.binding==BookBinding.SaddleStitched || recipe.binding==BookBinding.Sewn && recipe.exposedStitches)
            {
                bool thread=recipe.binding==BookBinding.Sewn;
                hardwareMat=Make(thread?"Binding thread":"Binding hardware",recipe.bindingMaterial,
                    thread?recipe.accessoryColor:recipe.bindingColor);
                if(!thread) SetMetal(hardwareMat,.78f);
                hardware=new BookFittings(holder,"Binding hardware",hardwareMat);
            }
            if(recipe.extras!=BookExtras.None)
            {
                trimMat=Make("Book fittings",null,recipe.accessoryColor);
                var metal=Make("Book corner metal",null,new Color(.73f,.51f,.22f));SetMetal(metal,.82f);
                var frontFlap=Make("Front jacket flap",null,recipe.frontFlapArt?Color.white:recipe.paperColor);
                var backFlap=Make("Back jacket flap",null,recipe.backFlapArt?Color.white:recipe.paperColor);
                frontFlap.mainTexture=recipe.frontFlapArt;backFlap.mainTexture=recipe.backFlapArt;
                fittings=new BookFittings(holder,"Book fittings",trimMat,metal,frontFlap,backFlap);
            }
            if(recipe.addCollider) generatedCollider=holder.gameObject.AddComponent<BoxCollider>();
            holder.GetComponentsInChildren(true,cachedParts);
            frontSample=(u,v,top)=>BookGeometry.Cover(recipe,u,v,top,true,Motion.Openness);
            backSample=(u,v,top)=>BookGeometry.Cover(recipe,u,v,top,false,Motion.Openness);
            leftSample=(u,v,top)=>BookGeometry.Stack(recipe,u,v,top,true,leftFraction,Motion.Openness);
            rightSample=(u,v,top)=>BookGeometry.Stack(recipe,u,v,top,false,rightFraction,Motion.Openness);
            leftLayer=(u,v,depth)=>BookGeometry.StackLayer(recipe,u,v,depth,true,leftFraction,Motion.Openness);
            rightLayer=(u,v,depth)=>BookGeometry.StackLayer(recipe,u,v,depth,false,rightFraction,Motion.Openness);
            sheetSample=(u,v,top)=>BookGeometry.Sheet(recipe,u,v,top,Motion.SheetProgress(sheet),
                Motion.TargetPosition>Motion.StartPosition,Motion.SheetStart(sheet),Motion.SheetEnd(sheet));
            spineSample=SampleSpine;
            RenderPose();
        }

        BookSurface Surface(string name,int punches,bool leftSide,bool printed=false,bool roundBack=false)
        {
            float[] columns=null;
            if(recipe.output==BookOutput.StaticShaped && punches==0)
            {
                // The shut boards are straight across their width. Keep the bevel at its
                // physical scale and the page shoulders at their original fractions.
                // Punched surfaces retain the full grid because its cells locate the rings.
                float bevel=Mathf.Min(.095f,.002f/(recipe.PageWidth+recipe.Overhang));
                columns=new[]{0,bevel,.17f,.35f,.5f,.65f,.83f,1-bevel,1};
            }
            return new BookSurface(holder,name,recipe.widthSegments,recipe.heightSegments,recipe.hinge,punches,leftSide,printed,columns,
                roundBack ? recipe.SpineBlendWidth : 0);
        }

        void SetPlacement()
        {
            bool top=recipe.hinge==BookHinge.Top;
            holder.localScale=new Vector3(recipe.hinge==BookHinge.Right?-1:1,1,1);
            holder.localRotation=top?Quaternion.AngleAxis(90,Vector3.forward):Quaternion.identity;
            holder.localPosition=top?new Vector3(recipe.pageWidth*.5f,recipe.pageHeight,0):Vector3.zero;
            if(recipe.placement==BookPlacement.Tabletop)
            {
                Quaternion lay=Quaternion.Euler(-90,0,0);
                holder.localPosition=lay*holder.localPosition+Vector3.up*(recipe.coverThickness+.0025f);
                holder.localRotation=lay*holder.localRotation;
            }
            else if(recipe.placement==BookPlacement.Shelf)
                holder.localPosition+=Vector3.up*recipe.coverOverhang;
        }

        Material Make(string name,Material source,Color color)
        {
            var mat=source?new Material(source):BookMaterials.Create(name,color);
            mat.name=name;mat.hideFlags=HideFlags.HideAndDontSave;owned.Add(mat);
            return mat;
        }

        static void SetMetal(Material mat,float amount)
        {
            if(mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic",amount);
            if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",.65f);
            if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",.65f);
        }

        void BuildEdgeFinish()
        {
            if(recipe.edge==BookEdge.Gilded) SetMetal(edgeMat,.74f);
            if(recipe.edge!=BookEdge.Layered && recipe.edge!=BookEdge.Deckled && recipe.edge!=BookEdge.Uneven) return;
            const int w=32,h=256;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float yWarp=recipe.edge==BookEdge.Layered?0:Mathf.PerlinNoise(x*.11f,y*.019f)*.015f;
                float stroke=Mathf.Repeat(((float)y/h+yWarp)*Mathf.Min(recipe.leafCount,90),1);
                byte tone=(byte)Mathf.Lerp(190,255,Mathf.SmoothStep(0,1,stroke*3));
                pixels[y*w+x]=new Color32(tone,tone,tone,255);
            }
            edgePattern=new Texture2D(w,h,TextureFormat.RGBA32,true){name="Page edge grain",hideFlags=HideFlags.HideAndDontSave};
            edgePattern.SetPixels32(pixels);edgePattern.Apply(true,true);edgeMat.mainTexture=edgePattern;
        }

        Vector3 SampleSpine(float u,float v,bool top)
        {
            Vector3 a=BookGeometry.Fold(recipe,new Vector3(-.001f,0,-recipe.coverThickness*.6f),true,Motion.Openness);
            Vector3 b=BookGeometry.Fold(recipe,new Vector3(.001f,0,-recipe.coverThickness*.6f),false,Motion.Openness);
            Vector3 p=Vector3.Lerp(a,b,u);
            float bulge=recipe.SpineContour(u);
            float band=spineBandHeights[Mathf.RoundToInt(v*(spineBandHeights.Length-1))];
            float opening=BookGeometry.BoardOpening(recipe,Motion.Openness);
            float rise=bulge*(recipe.SpineRise+band)*(1-opening);
            if(recipe.FittedBack)
            {
                // Bow along the same closed-book axis as the bound leaves, even
                // when the book rests at an angle. Give its case a real lining.
                p.x+=rise*Mathf.Cos(recipe.RestingAngle);
                p.z-=rise*Mathf.Sin(recipe.RestingAngle);
                var normal=Vector3.Cross(b-a,Vector3.up).normalized;
                float halfCover=Mathf.Min(.0004f,recipe.coverThickness*.35f);
                p+=normal*(top ? -halfCover : halfCover);
            }
            else
            {
                p.x+=rise;
                p.z+=top?.0004f:-.0004f;
            }
            p.z-=bulge*(.002f+band)*opening;
            p.y=Mathf.Lerp(-recipe.Overhang,recipe.PageHeight+recipe.Overhang,v);
            return p;
        }

        bool HasSpineBands()
        {
            var layers=recipe.cover?.layers;
            if(layers==null || recipe.raisedBandHeight<=0) return false;
            foreach(var layer in layers)
                if(layer!=null && layer.enabled && layer.kind==BookLayerKind.SpineBands &&
                    (layer.faces&BookCoverTargets.Spine)!=0) return true;
            return false;
        }

        float SpineBand(float v)
        {
            var layers=recipe.cover?.layers;
            if(layers==null || recipe.raisedBandHeight<=0) return 0;
            float h=(recipe.PageHeight+2*recipe.Overhang)*1000,relief=0;
            foreach(var layer in layers)
            {
                if(layer==null || !layer.enabled || layer.kind!=BookLayerKind.SpineBands ||
                    (layer.faces&BookCoverTargets.Spine)==0) continue;
                float spineWidth=(recipe.PaperThickness+2*recipe.coverThickness)*1000;
                float inset=Mathf.Clamp(layer.insetMm,0,Mathf.Min(spineWidth,h)*.47f);
                int count=BookCoverArtwork.Compartments(h-2*inset,layer.repeatMm);
                float start=inset+Mathf.Clamp(layer.gapMm,.2f,30),span=Mathf.Max(1,h-2*start);
                float center=start+Mathf.Clamp(Mathf.RoundToInt((v*h-start)*count/span),0,count)*span/count;
                float distance=Mathf.Abs(v*h-center)/Mathf.Max(2,layer.bandWidthMm*.65f);
                relief=Mathf.Max(relief,Mathf.SmoothStep(1,0,distance)*layer.relief);
            }
            return relief*recipe.raisedBandHeight;
        }

        public bool Open() => Interactive && Motion.TrySetOpen(true,recipe.coverDuration);
        public bool Close() => Interactive && Motion.TrySetOpen(false,recipe.coverDuration);
        public bool TurnForward() => Interactive && TurnTo((Leaf(Motion.Position)+1f)/recipe.leafCount,1);
        public bool TurnBackward() => Interactive && TurnTo((Leaf(Motion.Position)-1f)/recipe.leafCount,1);
        public bool TurnTo(float position,int sheetCount=BookMotion.MaxSheets) => Interactive &&
            float.IsFinite(position) && Motion.TryTurn(position,Mathf.Min(sheetCount,Mathf.Max(1,Mathf.Abs(Leaf(position)-Leaf(Motion.Position)))),
                recipe.pageDuration,recipe.thumbStagger);
        public bool TurnToPage(int pageNumber) => pageNumber>=0 && pageNumber<=2*recipe.leafCount+1 &&
            TurnTo((float)(pageNumber/2)/recipe.leafCount);
        public bool TurnToRibbon() => (recipe.extras&BookExtras.Ribbon)!=0 && TurnTo(recipe.ribbonPosition);
        public bool TurnToTab(int zeroBasedTab) => (recipe.extras&BookExtras.Tabs)!=0 && zeroBasedTab>=0 &&
            zeroBasedTab<recipe.tabCount && TurnTo((zeroBasedTab+1f)/(recipe.tabCount+1f));
        bool Interactive => recipe.output==BookOutput.Interactive && Motion!=null;

        public void RestorePose() => PreviewPose(recipe.initialOpenness,recipe.initialPosition);
        public void PreviewPose(float openness,float position)
        {
            if(!Interactive || !float.IsFinite(openness) || !float.IsFinite(position)) return;
            Motion.Reset(openness,position);RenderPose();
        }

        public void RefreshPageContent() {ReleasePageMaterials();if(Motion!=null) RenderPose();}

        /// <summary>Current root-local placement handle for a ribbon, elastic, clasp or tab group.</summary>
        public Vector3 AccessoryAnchor(BookExtras accessory)
        {
            float placement=accessory switch
            {
                BookExtras.Elastic=>recipe.elasticAcross, BookExtras.Ribbon=>recipe.ribbonAcross,
                BookExtras.Clasp=>recipe.claspHeight, BookExtras.Tabs=>recipe.tabGroupOffset,
                _=>throw new ArgumentOutOfRangeException(nameof(accessory))
            };
            return AccessoryAnchor(accessory,placement);
        }

        /// <summary>Sample a handle at an alternate placement in the current pose. Tab groups use -1 to 1.</summary>
        public Vector3 AccessoryAnchor(BookExtras accessory,float placement)
        {
            float openness=Motion?.Openness??0, position=Motion?.Position??recipe.initialPosition;
            return ProjectDesignPoint(BookFittings.Anchor(recipe,accessory,openness,position,placement));
        }

        /// <summary>Update fitting positions in the current pose while retaining the page meshes and animation clock.</summary>
        public void RefreshAccessories()
        {
            if(Motion==null || fittings==null) return;
            fittings.BuildExtras(recipe,Motion.Openness,Motion.Position);
            FitCollider();MeshUpdates++;
        }

        public void Tick(float seconds)
        {
            if(!Interactive || !Motion.Busy || !float.IsFinite(seconds) || seconds<=0) return;
            BookAction action=Motion.Action;
            bool done=Motion.Advance(seconds); RenderPose();
            if(!done) return;
            if(action==BookAction.Turning) onTurnCompleted.Invoke();
            onMotionCompleted.Invoke(); Completed?.Invoke(action);
        }

        int Leaf(float normalized) => Mathf.RoundToInt(Mathf.Clamp01(normalized)*recipe.leafCount);

        void RenderPose()
        {
            if(Motion==null) return;
            Motion.StackFractions(recipe,out leftFraction,out rightFraction);
            bool closedShelf=recipe.output==BookOutput.StaticShaped;
            front.Materials(closedShelf?paperMat:PageMaterial(0),frontMat,frontMat);
            back.Materials(closedShelf?paperMat:PageMaterial(2*recipe.leafCount+1),backMat,backMat);
            bool boardsMoved=Motion.Openness!=renderedOpenness;
            if(boardsMoved)
            {
                front.Write(frontSample);back.Write(backSample);
                spine?.Materials(spineMat,spineMat,spineMat);spine?.Write(spineSample);
                if(hardware!=null && (float.IsNaN(renderedOpenness) || !BookFittings.Punched(recipe.binding)))
                    hardware.BuildBinding(recipe,spineSample);
            }
            int leftLeaf=Leaf(Motion.Action==BookAction.Turning?Motion.StartPosition:Motion.Position),rightLeaf=leftLeaf;
            bool forward=Motion.TargetPosition>Motion.StartPosition;
            if(sheets!=null)
            for(int i=0;i<sheets.Length;i++)
            {
                bool participates=Motion.Action==BookAction.Turning && i<Motion.SheetCount;
                float t=participates?Motion.SheetProgress(i):0;
                bool visible=t>0 && t<1;
                if(sheets[i].Object.activeSelf!=visible) sheets[i].Object.SetActive(visible);
                if(!participates || t<=0) continue;
                int start=Leaf(Motion.SheetStart(i)),end=Leaf(Motion.SheetEnd(i));
                if(forward) {rightLeaf=end;if(t>=1) leftLeaf=end;}
                else {leftLeaf=end;if(t>=1) rightLeaf=end;}
                if(!visible) continue;
                sheet=i;
                sheets[i].Materials(PageMaterial(Mathf.Min(start,end)*2+1),PageMaterial(Mathf.Max(start,end)*2),edgeMat);
                sheets[i].Write(sheetSample);
            }
            if(leftEdgePrint && rightEdgePrint)
            {
                leftEdgePrint.mainTextureScale=new Vector2(1,-leftFraction);
                leftEdgePrint.mainTextureOffset=Vector2.up;
                rightEdgePrint.mainTextureScale=new Vector2(1,rightFraction);
            }
            left.Materials(closedShelf?paperMat:PageMaterial(2*leftLeaf),paperMat,edgeMat,leftEdgePrint);
            right.Materials(closedShelf?paperMat:PageMaterial(2*rightLeaf+1),paperMat,edgeMat,rightEdgePrint);
            if(boardsMoved || leftFraction!=renderedLeft) left.Write(leftSample,Motion.Openness<1 ? leftLayer : null);
            if(boardsMoved || rightFraction!=renderedRight) right.Write(rightSample,Motion.Openness<1 ? rightLayer : null);
            renderedOpenness=Motion.Openness;renderedLeft=leftFraction;renderedRight=rightFraction;
            fittings?.BuildExtras(recipe,Motion.Openness,Motion.Position);FitCollider();MeshUpdates++;
        }

        void FitCollider()
        {
            if(!generatedCollider && recipe.placement!=BookPlacement.Tabletop) return;
            bool has=false;var bounds=new Bounds();
            foreach(var part in cachedParts)
            {
                if(!part.gameObject.activeSelf || !part.sharedMesh || part.sharedMesh.vertexCount==0) continue;
                if(has) bounds.Encapsulate(part.sharedMesh.bounds);else {bounds=part.sharedMesh.bounds;has=true;}
            }
            if(recipe.placement==BookPlacement.Tabletop && has)
            {
                var p=holder.localPosition;
                p.y=-bounds.min.z;
                holder.localPosition=p;
            }
            if(generatedCollider)
            {
                generatedCollider.center=bounds.center;generatedCollider.size=bounds.size;
            }
        }

        internal static void DestroyOwned(UnityEngine.Object resource)
        {
            if(!resource) return;
            if(Application.isPlaying) Destroy(resource);else DestroyImmediate(resource);
        }

        void Release()
        {
            if(holder) holder.gameObject.SetActive(false);
            front?.Dispose();back?.Dispose();left?.Dispose();right?.Dispose();spine?.Dispose();
            if(sheets!=null) foreach(var s in sheets) s?.Dispose();
            fittings?.Dispose();hardware?.Dispose();DestroyOwned(box);DestroyOwned(edgePattern);
            if(holder) DestroyOwned(holder.gameObject);
            foreach(var material in owned) DestroyOwned(material);
            owned.Clear();cachedParts.Clear();ReleasePageMaterials();
            front=back=left=right=spine=null;sheets=null;hardware=fittings=null;Motion=null;holder=null;
            box=null;edgePattern=null;generatedCollider=null;spineBandHeights=null;leftEdgePrint=rightEdgePrint=null;
            renderedOpenness=renderedLeft=renderedRight=float.NaN;
        }
    }
}
