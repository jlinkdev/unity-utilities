using System;
using UnityEngine;

namespace JLink.Books
{
    public enum BookFamily { ReveriesNotebook, JacketedHardcover, MangaPaperback, StapledComic, SpiralPad, RingManual, BoardBook, LeatherLedger }
    public enum BookOutput
    {
        Interactive,
        [InspectorName("Distance proxy (box)")] StaticBox,
        [InspectorName("Detailed shelf book (closed)")] StaticShaped,
        [InspectorName("Static open spread")] StaticOpen
    }
    public enum BookBinding { Casebound, PerfectBound, SaddleStitched, Sewn, Coil, WireO, Rings, Board }
    public enum BookHinge { Left, Right, Top }
    public enum BookPlacement { MusicRest, Tabletop, Shelf }
    public enum BookEdge { Clean, Layered, Uneven, Deckled, Gilded, Colored, Printed }
    [Flags] public enum BookExtras { None=0, Ribbon=1, Elastic=2, Tabs=4, RearPocket=8, Clasp=16, Jacket=32, Sleeves=64, MetalCorners=128 }

    [Serializable]
    public sealed partial class BookRecipe : ISerializationCallbackReceiver
    {
        public BookFamily family;
        public BookOutput output;
        public BookBinding binding = BookBinding.Sewn;
        public BookHinge hinge;
        public BookPlacement placement;
        public BookEdge edge = BookEdge.Clean;
        public BookExtras extras;
        public float pageWidth = .18f, pageHeight = .255f, paperThickness = .018f;
        public float coverThickness = .003f, coverOverhang = .004f, cornerRadius = .004f;
        public float spineRoundness = .48f, pageArch = .003f, restingAngle = 2;
        [Tooltip("Optional cross-section from the front hinge to the back hinge.")] public AnimationCurve spineProfile;
        public bool exposedStitches;
        [Min(0)] public float raisedBandHeight = .0018f;
        public float coverDuration = 1.15f, pageDuration = 1.2f, thumbStagger = .31f, pageCurl = .72f;
        [Range(0,1)] public float coverFlex;
        [Range(0,1)] public float initialOpenness = 1, initialPosition = .5f;
        public int leafCount = 80, widthSegments = 32, heightSegments = 12;
        public bool useLeafThickness;
        public float leafThickness = .00011f;
        [Tooltip("Zero selects a spacing suited to the binding.")] public float bindingSpacing;
        [Range(0,1)] public float ribbonPosition = .5f;
        [Tooltip("Center of the strap, from the front hinge toward the fore-edge.")]
        [Range(0,1)] public float elasticAcross=.8375f;
        [Tooltip("Ribbon placement across its marked leaf, from the binding toward the fore-edge.")]
        [Range(0,1)] public float ribbonAcross=.615f;
        [Tooltip("Clasp placement along the fore-edge, from the foot toward the head.")]
        [Range(0,1)] public float claspHeight=.5f;
        [Tooltip("Slide all divider tabs together along the fore-edge.")]
        [Range(-1,1)] public float tabGroupOffset;
        [SerializeField,HideInInspector] int fittingLayoutVersion=1;
        [Range(1,12)] public int tabCount = 4;
        public bool addCollider;
        [Tooltip("Swing the cover and turned pages underneath a coil or wire binding.")] public bool foldBack;
        internal bool CanFoldBack => foldBack && (binding==BookBinding.Coil || binding==BookBinding.WireO);
        public Color coverColor = Color.white, bindingColor = new Color(.23f,.25f,.22f), paperColor = new Color(.95f,.925f,.82f);
        public Color edgeColor = new Color(.78f,.54f,.20f), accessoryColor = new Color(.55f,.15f,.095f);
        public Material coverMaterial, paperMaterial, bindingMaterial;
        public Texture2D foreEdgeArt;
        public Texture2D frontFlapArt, backFlapArt;
        public AnimationCurve turnEase = AnimationCurve.EaseInOut(0,0,1,1);

        internal float PageWidth => hinge == BookHinge.Top ? pageHeight : pageWidth;
        internal float PageHeight => hinge == BookHinge.Top ? pageWidth : pageHeight;
        public float PaperThickness => useLeafThickness ? Mathf.Clamp(leafCount * leafThickness,.0006f,.25f) : paperThickness;
        internal float CoverThickness => coverThickness;
        internal float Overhang => coverOverhang;
        internal float PageArch => pageArch;
        internal float RestingAngle => restingAngle * Mathf.Deg2Rad;
        // Wire mechanisms need their own clearance. The original Reveries sewn notebook
        // retains its measured hinge and stack profiles for the game's existing animation.
        internal bool FittedBack => !BookFittings.Punched(binding) &&
            !(family==BookFamily.ReveriesNotebook && binding==BookBinding.Sewn);
        internal float SpineRise => (FittedBack ? Mathf.Min(PaperThickness*.25f,PageWidth*.2f) : PaperThickness)*spineRoundness;
        internal float SpineBlendWidth => Mathf.Clamp(3*SpineRise/PageWidth,.08f,.65f);
        internal float SpineContour(float u) => spineProfile!=null && spineProfile.length>=2
            ? Mathf.Clamp01(spineProfile.Evaluate(u)) : Mathf.Sin(Mathf.PI*u);

        public float Ease(float t) => t <= 0 ? 0 : t >= 1 ? 1 : Mathf.Clamp01(turnEase.Evaluate(t));
        public float LeftFraction(float position) => .025f + .95f * Mathf.Clamp01(position);
        public BookRecipe Copy() => JsonUtility.FromJson<BookRecipe>(JsonUtility.ToJson(this));

        public void OnBeforeSerialize() => fittingLayoutVersion=1;
        public void OnAfterDeserialize()
        {
            if(fittingLayoutVersion!=0) return;
            elasticAcross=.8375f;ribbonAcross=.615f;claspHeight=.5f;tabGroupOffset=0;
            fittingLayoutVersion=1;
        }

        public void Sanitize()
        {
            pageWidth = Limit(pageWidth,.025f,2f,.18f);
            pageHeight = Limit(pageHeight,.025f,2f,.255f);
            paperThickness = Limit(paperThickness,.0006f,.25f,.018f);
            coverThickness = Limit(coverThickness,.0002f,.03f,.003f);
            coverOverhang = Limit(coverOverhang,0,.05f,.004f);
            cornerRadius = Limit(cornerRadius,0,Mathf.Min(pageWidth,pageHeight)*.45f,.004f);
            spineRoundness = Limit(spineRoundness,0,1,.48f);
            raisedBandHeight = Limit(raisedBandHeight,0,.015f,.0018f);
            pageArch = Limit(pageArch,0,.03f,.003f);
            restingAngle = Limit(restingAngle,0,30,2);
            coverDuration = Limit(coverDuration,.05f,15,1.15f);
            pageDuration = Limit(pageDuration,.05f,10,1.2f);
            thumbStagger = Limit(thumbStagger,.15f,.8f,.31f);
            pageCurl = Limit(pageCurl,0,1.4f,.72f);
            coverFlex = Limit(coverFlex,0,1,0);
            initialOpenness = Limit(initialOpenness,0,1,1);
            initialPosition = Limit(initialPosition,0,1,.5f);
            leafCount = Mathf.Clamp(leafCount,1,3000);
            leafThickness = Limit(leafThickness,.00002f,.01f,.00011f);
            bindingSpacing = Limit(bindingSpacing,0,.2f,0);
            ribbonPosition = Limit(ribbonPosition,0,1,.5f);
            elasticAcross = Limit(elasticAcross,0,1,.8375f);
            ribbonAcross = Limit(ribbonAcross,0,1,.615f);
            claspHeight = Limit(claspHeight,0,1,.5f);
            tabGroupOffset = Limit(tabGroupOffset,-1,1,0);
            tabCount = Mathf.Clamp(tabCount,1,12);
            widthSegments = Mathf.Clamp(widthSegments,8,96);
            heightSegments = Mathf.Clamp(heightSegments,4,64);
            if (turnEase == null || turnEase.length < 2) turnEase = AnimationCurve.EaseInOut(0,0,1,1);
        }

        static float Limit(float value,float min,float max,float fallback) => float.IsFinite(value) ? Mathf.Clamp(value,min,max) : fallback;

        public static BookRecipe Preset(BookFamily family)
        {
            var r = new BookRecipe { family=family };
            switch (family)
            {
                case BookFamily.ReveriesNotebook:
                    r.coverColor=new Color(.095f,.19f,.17f);
                    r.paperColor=new Color(.83f,.79f,.68f);
                    r.bindingColor=new Color(.16f,.115f,.075f); break;
                case BookFamily.JacketedHardcover:
                    r.binding=BookBinding.Casebound; r.extras=BookExtras.Jacket; r.edge=BookEdge.Layered;
                    r.pageWidth=.146f; r.pageHeight=.22f; r.paperThickness=.034f; r.leafCount=184; break;
                case BookFamily.MangaPaperback:
                    r.binding=BookBinding.PerfectBound; r.hinge=BookHinge.Right; r.pageWidth=.128f; r.pageHeight=.182f;
                    r.leafCount=96; r.coverOverhang=0; r.coverThickness=.00045f; r.coverFlex=.8f; r.edge=BookEdge.Uneven; break;
                case BookFamily.StapledComic:
                    r.binding=BookBinding.SaddleStitched; r.pageWidth=.168f; r.pageHeight=.26f; r.paperThickness=.0022f;
                    r.leafCount=16; r.coverThickness=.00035f; r.coverOverhang=0; r.pageCurl=1.02f; r.coverFlex=1; break;
                case BookFamily.SpiralPad:
                    r.binding=BookBinding.Coil; r.hinge=BookHinge.Top; r.pageWidth=.115f; r.pageHeight=.181f;
                    r.paperThickness=.009f; r.leafCount=64; r.cornerRadius=.009f; r.coverColor=new Color(.69f,.52f,.25f); break;
                case BookFamily.RingManual:
                    r.binding=BookBinding.Rings; r.extras=BookExtras.Tabs|BookExtras.RearPocket; r.paperThickness=.04f;
                    r.pageWidth=.216f; r.pageHeight=.279f; r.coverOverhang=.009f; r.leafCount=160; break;
                case BookFamily.BoardBook:
                    r.binding=BookBinding.Board; r.pageWidth=.145f; r.pageHeight=.145f; r.cornerRadius=.018f;
                    r.useLeafThickness=true; r.leafCount=8; r.leafThickness=.0021f; r.pageCurl=.045f; r.pageArch=.0005f;
                    r.heightSegments=32; break;
                case BookFamily.LeatherLedger:
                    r.binding=BookBinding.Casebound; r.extras=BookExtras.Ribbon|BookExtras.MetalCorners;
                    r.edge=BookEdge.Gilded; r.paperThickness=.049f; r.pageWidth=.19f; r.pageHeight=.29f;
                    r.leafCount=224; r.spineRoundness=.85f; break;
            }
            r.cover = BookCoverPresets.ForFamily(family);
            BookPresetPages.Apply(r);
            return r;
        }
    }
}
