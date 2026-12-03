using UnityEngine;

namespace JLink.Books
{
    /// <summary>Book-local profiles shared by mesh generation and geometric verification.</summary>
    public static class BookGeometry
    {
        // A clasped cover remains seated while the catch clears the back board.
        internal const float ClaspTravel=.12f;
        internal static float BoardOpening(BookRecipe r,float openness)
        {
            if((r.extras&BookExtras.Clasp)==0) return openness;
            float t=Mathf.Clamp01((openness-ClaspTravel)/(1-ClaspTravel));
            return t*Mathf.SmoothStep(0,1,t*12);
        }

        static float PageInset(BookRecipe s,float v)
        {
            float corner = s.cornerRadius * .5f * Mathf.Pow(Mathf.Abs(2*v-1),12);
            if(s.family!=BookFamily.ReveriesNotebook)
            {
                float radius=Mathf.Max(0,s.cornerRadius-s.Overhang);
                float dy=Mathf.Max(0,radius-s.PageHeight*Mathf.Min(v,1-v));
                corner=radius-Mathf.Sqrt(Mathf.Max(0,radius*radius-dy*dy));
            }
            if (s.edge == BookEdge.Uneven || s.edge == BookEdge.Deckled)
                corner += Mathf.PerlinNoise(v*57,3) * (s.edge == BookEdge.Deckled ? .0018f : .0006f);
            return corner;
        }
        public static float StackHeight(BookRecipe s, float u, float fraction, float openness)
        {
            float blend = Mathf.SmoothStep(0, 1, u / .65f);
            return Mathf.Lerp(s.PaperThickness * .5f, s.PaperThickness * fraction, blend)
                + s.PageArch * Mathf.Sin(Mathf.PI * u) * BoardOpening(s,openness);
        }

        public static Vector3 Fold(BookRecipe s, Vector3 point, bool left, float openness)
        {
            openness=BoardOpening(s,openness);
            float angle = left ? Mathf.Lerp(Mathf.PI - s.RestingAngle, s.RestingAngle, openness) : -s.RestingAngle;
            float z = point.z - s.PaperThickness * .5f;
            // Looking at the book from +Z, reader-left is local +X.
            var folded = new Vector3(-(Mathf.Cos(angle) * point.x + Mathf.Sin(angle) * z), point.y,
                -Mathf.Sin(angle) * point.x + Mathf.Cos(angle) * z + s.PaperThickness * .5f);
            return left ? FoldUnder(s,folded,openness) : folded;
        }

        static Vector3 FoldUnder(BookRecipe s,Vector3 point,float t)
        {
            if (!s.CanFoldBack) return point;
            float turn = Mathf.SmoothStep(0,1,t), angle = Mathf.PI*turn;
            float z = point.z + s.coverThickness;
            return new Vector3(point.x*Mathf.Cos(angle)+z*Mathf.Sin(angle),point.y,
                z*Mathf.Cos(angle)-point.x*Mathf.Sin(angle)-s.coverThickness);
        }

        /// <summary>Rounded cover outline with a shallow rolled edge, independent of page stack thickness.</summary>
        public static Vector3 Cover(BookRecipe s, float u, float v, bool top, bool left, float openness)
        {
            float w = s.PageWidth + s.Overhang, h = s.PageHeight + 2 * s.Overhang;
            float radius = s.cornerRadius, y = v * h;
            float dy = Mathf.Max(0, radius - Mathf.Min(y, h-y));
            float inset = radius - Mathf.Sqrt(Mathf.Max(0, radius * radius - dy * dy));
            float hingeInset=s.family==BookFamily.ReveriesNotebook?inset:0;
            float x = Mathf.Lerp(hingeInset, w - inset, u);
            float edge = Mathf.Min(Mathf.Min(u, 1-u) * w, Mathf.Min(v, 1-v) * h);
            float bevel = Mathf.Min(.0007f, s.coverThickness * .28f) * (1 - Mathf.Clamp01(edge / .002f));
            float z = top ? -bevel : -s.CoverThickness + bevel;
            if (left) z += s.coverFlex * w * .12f * Mathf.Sin(Mathf.PI * BoardOpening(s,openness)) * Mathf.Pow(1-u,2);
            if (left) x = -Mathf.Lerp(hingeInset, w - inset, 1-u);
            return Fold(s, new Vector3(x, y-s.Overhang, z), left, openness);
        }

        public static Vector3 Stack(BookRecipe s, float u, float v, bool top, bool left, float fraction, float openness)
            => StackLayer(s,u,v,top ? 1 : 0,left,fraction,openness);

        // Depth runs from the endpaper (0) to the visible reading face (1).
        // At the hinge each stack occupies half the backbone, regardless of how
        // many leaves have accumulated near its fore-edge.
        internal static Vector3 StackLayer(BookRecipe s,float u,float v,float depth,bool left,float fraction,float openness)
        {
            float along = left ? 1-u : u;
            float corner = PageInset(s,v);
            const float gutter=.0004f, endpaper=.00015f;
            float x = Mathf.Lerp(gutter,s.PageWidth-corner,along);
            float z = depth<=0 ? endpaper : Mathf.Lerp(endpaper,StackHeight(s,along,fraction,openness),depth);
            var page=Fold(s,new Vector3(left ? -x : x,v*s.PageHeight,z),left,openness);
            if(s.FittedBack && openness<1)
            {
                float run=s.SpineBlendWidth;
                if(along<run)
                {
                    float boardInset=.6f*s.CoverThickness;
                    float shoulder=(boardInset+Mathf.Lerp(endpaper,s.PaperThickness*.5f,depth))/(s.PaperThickness+2*boardInset);
                    float contour=s.SpineContour(left ? shoulder : 1-shoulder);
                    float lining=Mathf.Min(.0015f,s.CoverThickness*.5f);
                    float boundEdge=.001f+lining-s.SpineRise*contour;
                    float closed=1-BoardOpening(s,openness);
                    float shift=(gutter-boundEdge)*closed*(1-Mathf.SmoothStep(0,1,along/run));
                    // Both stacks share the same gutter while their boards rotate apart.
                    page.x+=shift*Mathf.Cos(s.RestingAngle);
                    page.z-=shift*Mathf.Sin(s.RestingAngle);
                }
            }
            return page;
        }

        /// <summary>Integrate a curling sheet's strip tangents, keeping its width approximately inextensible.</summary>
        public static Vector3 Sheet(BookRecipe s, float u, float v, bool top, float progress,
            bool forward, float startPosition, float endPosition)
        {
            float t = s.Ease(progress), phase = forward ? t : 1-t;
            float wave = Mathf.Sin(Mathf.PI * t);
            float startFraction = forward ? 1-s.LeftFraction(startPosition) : s.LeftFraction(startPosition);
            float endFraction = forward ? s.LeftFraction(endPosition) : 1-s.LeftFraction(endPosition);
            float fraction = Mathf.Lerp(startFraction, endFraction, t);
            float x = .0004f * Mathf.Cos(Mathf.PI * phase), z = 0;
            // Tangent angle varies linearly along each strip. Integrating that arc in closed form
            // preserves its length without a sampling loop for every animated vertex.
            float width = s.PageWidth - PageInset(s,v) - .0004f;
            float rootAngle = Mathf.Lerp(s.RestingAngle, Mathf.PI-s.RestingAngle, phase);
            float halfArc = .5f*u*wave*((forward ? -s.pageCurl : s.pageCurl)+.15f*(v-.5f));
            float chord = width*u*(Mathf.Abs(halfArc)<.0001f ? 1 : Mathf.Sin(halfArc)/halfArc);
            x += chord*Mathf.Cos(rootAngle+halfArc);
            z += chord*Mathf.Sin(rootAngle+halfArc);
            float angle=rootAngle+2*halfArc;
            float height = StackHeight(s, u, fraction, 1);
            // Match the resting stack's tilt at both endpoints.
            float tiltHeight = Mathf.Cos(s.RestingAngle) * (height-s.PaperThickness*.5f) + s.PaperThickness*.5f;
            x += Mathf.Lerp(-1, 1, phase) * Mathf.Sin(s.RestingAngle) * (height-s.PaperThickness*.5f);
            z += tiltHeight + .00012f;
            float flex = .0018f * Mathf.Sin(4*Mathf.PI*t) * wave * wave * u*u * (v-.35f);
            z += flex;
            float half = (s.binding == BookBinding.Board ? s.PaperThickness / (2 * s.leafCount) : .000055f) * (top ? 1 : -1);
            return FoldUnder(s,new Vector3(-(x-Mathf.Sin(angle)*half), v*s.PageHeight, z+Mathf.Cos(angle)*half),phase);
        }
    }
}
