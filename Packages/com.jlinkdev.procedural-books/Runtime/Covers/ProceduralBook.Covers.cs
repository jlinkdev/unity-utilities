using UnityEngine;

namespace JLink.Books
{
    public sealed partial class BookRecipe
    {
        public BookCoverDesign cover = new BookCoverDesign();
    }

    public partial class ProceduralBook
    {
        readonly BookCoverMaps[] coverMaps = new BookCoverMaps[3];
        string coverSignature;
        Vector2 boardSize;
        float spineSize;
        BookHinge printedHinge;
        Color coverTint;

        /// <summary>The book owns these maps. Plain covers without artwork use only the material.</summary>
        public BookCoverMaps GetCoverMaps(BookCoverFace face) => coverMaps[(int)face];

        partial void DecorateCovers(Material front,Material back,Material spine)
        {
            BookCoverDesign art=recipe.cover;
            if(art==null) { ReleaseCoverArt(); return; }
            var size=BookCoverArtwork.BoardDimensions(recipe);
            float thickness=recipe.PaperThickness+2*recipe.coverThickness;
            if(art.grain==BookGrain.Smooth && !art.fullWrap && !art.frontImage && !art.backImage && !art.spineImage &&
                (art.layers==null || art.layers.TrueForAll(layer=>layer==null || !layer.enabled)))
            {
                ReleaseCoverArt();
                if(front) front.color=art.boardColor*recipe.coverColor;
                if(back) back.color=art.boardColor*recipe.coverColor;
                if(spine) spine.color=art.spineColor*recipe.bindingColor;
                return;
            }
            string signature=JsonUtility.ToJson(art);
            bool regenerate=signature!=coverSignature || size!=boardSize || thickness!=spineSize ||
                coverTint!=recipe.coverColor || printedHinge!=recipe.hinge;
            if(regenerate)
            {
                ReleaseCoverArt();
                for(int i=0;i<coverMaps.Length;i++)
                {
                    coverMaps[i]=BookCoverArtwork.Render(recipe,(BookCoverFace)i,art.textureHeight);
                }
                coverSignature=signature; boardSize=size; spineSize=thickness; coverTint=recipe.coverColor; printedHinge=recipe.hinge;
            }
            coverMaps[0].Apply(front); coverMaps[1].Apply(back); coverMaps[2].Apply(spine);
        }

        partial void ReleaseCoverArt()
        {
            for(int i=0;i<coverMaps.Length;i++){coverMaps[i]?.Dispose();coverMaps[i]=null;}
            coverSignature=null;
        }
    }
}
