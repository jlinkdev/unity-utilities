using UnityEngine;

namespace JLink.Books
{
    internal static class BookPresetPages
    {
        public static void Apply(BookRecipe r)
        {
            int first = 2 * Mathf.RoundToInt(r.leafCount * r.initialPosition);
            void Page(int number,string heading,string body)
            {
                r.content.pages.Add(new BookPage {number=number,heading=heading,body=body,
                    layout=r.content.layout,bookmark=heading});
            }
            void Spread(string plate)
            {
                var image=Resources.Load<Texture2D>("JLinkBooks/Plates/"+plate);
                r.content.spreads.Add(new BookSpread {firstPage=first,artwork=image});
            }
            switch (r.family)
            {
                case BookFamily.JacketedHardcover:
                    r.content.showPageNumbers=true;
                    Page(first,"NIGHT STUDIES","The hill caught the last light.\nBelow it, the road followed the river\nuntil the two lines became one.");
                    Page(first+1,"THE EVENING STAR","At dusk the first stars appeared\nabove the roofs, one at a time.\nWe left the windows open.");
                    Page(first+2,"LAMPLIGHT","In the valley each window\ncaught a little of the night.\nThe river held them all.");
                    Page(first+3,"THE LAST TRAIN","A whistle carried up the hill.\nTwo pale lights crossed the bridge\nand slipped between the trees.");
                    break;
                case BookFamily.MangaPaperback:
                    Spread("Moon Signal");Page(first+2,"The listening post","A light blinked on the receiver.\nSomeone was answering.");
                    Page(first+3,"Signal 02","At the edge of the forest\na second aerial turned west.");break;
                case BookFamily.StapledComic:
                    Spread("Night Flight");Page(first+2,"Beyond the ridge","The beacon flashed twice.\nThe pilot tipped one wing.");
                    Page(first+3,"Kilo Seven","The dispatcher marked the time.\nSeven minutes to the crossing.");break;
                case BookFamily.BoardBook:
                    Spread("Little Sun");Page(first+2,"Three soft clouds.","One, two, three.");
                    Page(first+3,"Four little boats.","One, two, three, four.");break;
                case BookFamily.SpiralPad:
                    r.content.layout=BookPageLayout.Lined;
                    Page(first,"Field notes","North trail\nFirst frost\nRiver running clear");break;
                case BookFamily.RingManual:
                    r.content.layout=BookPageLayout.Grid;r.content.showPageNumbers=true;
                    Page(first,"Survey equipment","Compass     Rangefinder\nCalipers     Field glass");
                    Page(first+1,"Station record","Bearing     Distance     Elevation");break;
                case BookFamily.LeatherLedger:
                    r.content.layout=BookPageLayout.DotGrid;r.content.showPageNumbers=true;
                    Page(first,"The garden ledger","March\nSow peas along the south wall.\nTie back the climbing rose.");
                    Page(first+1,"April","Thin the first rows.\nStake the young pear tree.");break;
            }
        }
    }
}
