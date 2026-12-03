using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Books
{
    public enum BookCoverStyle { Plain, GiltScroll, BlindPanel, Filigree, OrnamentalCloth }
    public enum BookCoverFace { Front, Back, Spine }
    [Flags] public enum BookCoverTargets { Front = 1, Back = 2, Spine = 4, Boards = Front | Back, All = Boards | Spine }
    public enum BookLayerKind { Border, Rules, Corners, Centerpiece, Field, SpineBands, Title, Author, Volume, Image, Stamp, SpinePanels }
    public enum BookToolFinish { GoldFoil, Blind, SilverFoil, Ink, Raised }
    public enum BookMotif { Plain, Bead, Teeth, Rope, GreekKey, Vine, Leaves, Scroll, Fan, Knot, Fleur, Rosette, Diamond, Acanthus }
    public enum BookContour { Rectangle, Rounded, Clipped, Stepped, Concave, Arch, Oval, Custom }
    public enum BookImageFit { Contain, Crop, Stretch }
    public enum BookStampChannel { Alpha, DarkInk, LightInk }
    public enum BookGrain { Smooth, Paper, Leather, Cloth }

    [Serializable]
    public sealed class BookCoverLayer
    {
        public string label = "Border";
        public bool enabled = true;
        public BookLayerKind kind = BookLayerKind.Border;
        public BookCoverTargets faces = BookCoverTargets.Boards;
        public BookToolFinish finish = BookToolFinish.GoldFoil;
        public BookMotif motif = BookMotif.Scroll;
        public BookContour contour = BookContour.Rectangle;
        [Min(0)] public float insetMm = 7;
        [Min(.05f)] public float lineMm = .45f;
        [Min(.5f)] public float repeatMm = 10;
        [Range(0,1)] public float relief = .7f;
        public Vector2 anchor = new Vector2(.5f,.5f);
        public Vector2 sizeMm = new Vector2(44,22);
        [Min(0)] public float bandWidthMm = 5;
        [Range(1,8)] public int lines = 1;
        [Min(.25f)] public float gapMm = 1;
        [Min(0)] public float radiusMm = 10;
        public float rotation;
        public Color ink = new Color(.22f,.09f,.035f);
        public Texture2D image;
        public BookImageFit fit;
        [Tooltip("Alpha for transparent stamps, Dark Ink for dark linework on white, Light Ink for light linework on black.")]
        public BookStampChannel stampChannel;
        public bool fitInsideFace = true;
        [Tooltip("On the spine, snap to this compartment counted from the foot. -1 keeps the free anchor.")]
        public int spineCompartment = -1;
        public Font font;
        public string text;
        public bool reserveCenter;
        public Vector2 clearAreaMm = new Vector2(64,26);
        [Tooltip("BL, BR, TR, TL. Disable individual corners or give each its own layer.")]
        [Range(0,15)] public int cornerMask = 15;
        [Tooltip("Normalized ordered points for a closed custom panel.")]
        public List<Vector2> contourPoints = new List<Vector2>();
    }

    [Serializable]
    public sealed class BookCoverDesign
    {
        public BookCoverStyle style;
        public string title = "", author = "", volume = "";
        public Color boardColor = Color.white, spineColor = Color.white;
        public BookGrain grain = BookGrain.Smooth;
        public Font font;
        [Tooltip("A print wrap laid out back, spine, front from left to right.")]
        public Texture2D fullWrap;
        [Tooltip("Normalized source rectangle for the entire wrap, measured from the image's lower-left corner.")]
        public Rect wrapCrop = new Rect(0,0,1,1);
        public Rect EffectiveWrapCrop
        {
            get
            {
                if(!float.IsFinite(wrapCrop.x) || !float.IsFinite(wrapCrop.y) || !float.IsFinite(wrapCrop.width) ||
                    !float.IsFinite(wrapCrop.height) || wrapCrop.width<=0 || wrapCrop.height<=0)
                    return new Rect(0,0,1,1);
                float x=Mathf.Clamp(wrapCrop.x,0,.999f), y=Mathf.Clamp(wrapCrop.y,0,.999f);
                return new Rect(x,y,Mathf.Clamp(wrapCrop.width,.001f,1-x),Mathf.Clamp(wrapCrop.height,.001f,1-y));
            }
        }
        public Texture2D frontImage, backImage, spineImage;
        public BookImageFit imageFit = BookImageFit.Crop;
        [Range(128,2048)] public int textureHeight = 512;
        public List<BookCoverLayer> layers = new List<BookCoverLayer>();

        public static BookCoverDesign Preset(BookCoverStyle style)
        {
            var d = new BookCoverDesign { style = style };
            if (style == BookCoverStyle.Plain) return d;
            d.grain = style == BookCoverStyle.OrnamentalCloth ? BookGrain.Cloth : BookGrain.Leather;
            d.boardColor = style == BookCoverStyle.Filigree ? new Color(.068f,.17f,.21f) :
                style == BookCoverStyle.OrnamentalCloth ? new Color(.20f,.23f,.25f) :
                style == BookCoverStyle.BlindPanel ? new Color(.36f,.19f,.14f) : new Color(.30f,.095f,.065f);
            d.spineColor = style == BookCoverStyle.OrnamentalCloth ? new Color(.22f,.116f,.07f) : d.boardColor;
            d.title = style == BookCoverStyle.GiltScroll ? "THE GARDEN" :
                style == BookCoverStyle.BlindPanel ? "COLLECTED LETTERS" :
                style == BookCoverStyle.Filigree ? "NIGHT STUDIES" : "BOTANICA";
            d.volume = "III";
            var gold = BookToolFinish.GoldFoil;
            var blind = BookToolFinish.Blind;
            var ornate = style == BookCoverStyle.OrnamentalCloth;
            var panel = style == BookCoverStyle.BlindPanel;
            var filigree = style == BookCoverStyle.Filigree;
            d.Add("Outer rules",BookLayerKind.Rules, BookMotif.Plain, ornate || panel ? blind : gold, 5).lines = filigree ? 4 : 2;
            var border = d.Add("Running border",BookLayerKind.Border, ornate ? BookMotif.Vine : panel ? BookMotif.Teeth : filigree ? BookMotif.Bead : BookMotif.Scroll, ornate || panel ? blind : gold, filigree ? 4 : 10);
            border.bandWidthMm = filigree ? 1.6f : panel ? 4 : 7;
            border.repeatMm = filigree || panel ? 2 : 11;
            var inner = d.Add("Panel rules",BookLayerKind.Rules,BookMotif.Plain,ornate || panel ? blind : gold,16);
            inner.contour = ornate || panel ? BookContour.Stepped : filigree ? BookContour.Oval : BookContour.Rectangle;
            inner.radiusMm = 15; inner.lines = 2; inner.gapMm = 1.4f;
            var corners = d.Add("Linked corner tools",BookLayerKind.Corners, filigree ? BookMotif.Scroll : ornate ? BookMotif.Leaves : panel ? BookMotif.Fleur : BookMotif.Fan, ornate || panel ? blind : gold, filigree ? 9 : 17);
            corners.sizeMm = filigree ? new Vector2(67,79) : new Vector2(16,19);
            corners.lineMm = filigree ? .55f : .45f;
            if (ornate)
            {
                var field = d.Add("Foliated field",BookLayerKind.Field,BookMotif.Acanthus,blind,22);
                field.repeatMm = 19; field.reserveCenter = true; field.contour = BookContour.Stepped;
                field.clearAreaMm = new Vector2(60,48); field.lineMm=.85f;
                inner.lineMm=.96f; inner.gapMm=2f; border.lineMm=.72f; border.bandWidthMm=9;
            }
            if (panel || ornate || filigree)
            {
                var plate = d.Add("Center plaque",BookLayerKind.Centerpiece, ornate ? BookMotif.Rosette : BookMotif.Plain, ornate ? blind : gold,0);
                plate.faces = ornate ? BookCoverTargets.Boards : BookCoverTargets.Front;
                plate.contour = panel ? BookContour.Rectangle : BookContour.Oval;
                plate.sizeMm = panel ? new Vector2(68,37) : new Vector2(62,50);
                plate.lines = 2;
                if (panel)
                {
                    foreach (int sign in new[]{-1,1})
                    {
                        var flourish = d.Add("Label flourish",BookLayerKind.Stamp,BookMotif.Fleur,gold,0);
                        flourish.anchor = new Vector2(.5f,.5f + sign*.104f); flourish.sizeMm = new Vector2(16,10);
                        flourish.rotation = sign == 1 ? 0 : 180; flourish.faces = BookCoverTargets.Front;
                    }
                }
            }
            var title = d.Add("Front title",BookLayerKind.Title,BookMotif.Plain,gold,0);
            title.sizeMm = new Vector2(panel ? 55 : filigree ? 49 : 67,8); title.faces = BookCoverTargets.Front;
            if (ornate) title.enabled = false;
            var bands = d.Add("Spine dividers",BookLayerKind.SpineBands,BookMotif.Plain,gold,0);
            bands.faces = BookCoverTargets.Spine; bands.lines = 2; bands.repeatMm = 50; bands.gapMm = 1.8f;
            var spine = d.Add("Compartment tools",BookLayerKind.SpinePanels,ornate ? BookMotif.Leaves : filigree ? BookMotif.Fleur : BookMotif.Scroll,gold,0);
            spine.faces = BookCoverTargets.Spine; spine.repeatMm = bands.repeatMm; spine.reserveCenter = true;
            spine.bandWidthMm = 2.1f; spine.lineMm=.58f;
            var spineTitle = d.Add("Spine label",ornate ? BookLayerKind.Volume : BookLayerKind.Title,BookMotif.Plain,gold,0);
            spineTitle.faces = BookCoverTargets.Spine; spineTitle.sizeMm = ornate ? new Vector2(9,22) : new Vector2(42,6);
            spineTitle.rotation = ornate ? 0 : 90;
            return d;
        }

        BookCoverLayer Add(string label, BookLayerKind kind, BookMotif motif, BookToolFinish finish, float inset)
        {
            var layer = new BookCoverLayer { label = label, kind = kind, motif = motif, finish = finish, insetMm = inset };
            layers.Add(layer);
            return layer;
        }
    }
}
