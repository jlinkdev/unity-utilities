using UnityEngine;

namespace JLink.Books
{
    public static class BookCoverPresets
    {
        public static BookCoverDesign ForFamily(BookFamily family)
        {
            switch(family)
            {
                case BookFamily.JacketedHardcover: return BookCoverDesign.Preset(BookCoverStyle.Filigree);
                case BookFamily.LeatherLedger: return BookCoverDesign.Preset(BookCoverStyle.GiltScroll);
                case BookFamily.MangaPaperback:
                    return Printed("MOON SIGNAL","VOLUME 01",new Color(.11f,.12f,.19f),new Color(1,.9f,.77f),BookMotif.Diamond,BookContour.Oval);
                case BookFamily.StapledComic:
                    return Printed("NIGHT FLIGHT","ISSUE 07",new Color(.53f,.14f,.09f),new Color(1,.86f,.54f),BookMotif.Teeth,BookContour.Clipped);
                case BookFamily.BoardBook:
                    return Printed("LITTLE SUN","A BOOK OF SHAPES",new Color(.08f,.42f,.44f),new Color(1,.86f,.42f),BookMotif.Rosette,BookContour.Oval);
                case BookFamily.SpiralPad:
                    return Printed("FIELD NOTES","SURVEY No. 12",Color.white,new Color(.20f,.17f,.13f),BookMotif.Vine,BookContour.Rectangle);
                case BookFamily.RingManual:
                    return Printed("FIELD MANUAL","REFERENCE EDITION",new Color(.11f,.25f,.29f),new Color(.84f,.89f,.76f),BookMotif.GreekKey,BookContour.Rectangle);
                default: return BookCoverDesign.Preset(BookCoverStyle.Plain);
            }
        }

        static BookCoverDesign Printed(string title,string subtitle,Color stock,Color ink,BookMotif emblem,BookContour contour)
        {
            var art=new BookCoverDesign {title=title,author=subtitle,boardColor=stock,spineColor=stock,grain=BookGrain.Paper};
            art.layers.Add(new BookCoverLayer { label="Printed rule",kind=BookLayerKind.Rules,faces=BookCoverTargets.Boards,contour=contour,
                finish=BookToolFinish.Ink,ink=ink,insetMm=7,lines=2,lineMm=.42f,gapMm=1.3f });
            art.layers.Add(new BookCoverLayer {label="Publisher device",kind=BookLayerKind.Stamp,faces=BookCoverTargets.Front,
                finish=BookToolFinish.Ink,motif=emblem,ink=ink,anchor=new Vector2(.5f,.62f),sizeMm=new Vector2(37,41),lineMm=1.3f});
            art.layers.Add(new BookCoverLayer {label="Title",kind=BookLayerKind.Title,faces=BookCoverTargets.Front,
                finish=BookToolFinish.Ink,ink=ink,anchor=new Vector2(.5f,.38f),sizeMm=new Vector2(83,14)});
            art.layers.Add(new BookCoverLayer {label="Edition",kind=BookLayerKind.Author,faces=BookCoverTargets.Front,
                finish=BookToolFinish.Ink,ink=ink,anchor=new Vector2(.5f,.29f),sizeMm=new Vector2(43,4)});
            art.layers.Add(new BookCoverLayer {label="Spine title",kind=BookLayerKind.Title,faces=BookCoverTargets.Spine,
                finish=BookToolFinish.Ink,ink=ink,rotation=90,sizeMm=new Vector2(56,3)});
            return art;
        }
    }
}
