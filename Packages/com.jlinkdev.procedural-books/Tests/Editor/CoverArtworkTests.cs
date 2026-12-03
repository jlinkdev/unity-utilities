using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace JLink.Books.Tests
{
    public sealed class CoverArtworkTests
    {
        [TestCase(BookCoverStyle.GiltScroll)]
        [TestCase(BookCoverStyle.BlindPanel)]
        [TestCase(BookCoverStyle.Filigree)]
        [TestCase(BookCoverStyle.OrnamentalCloth)]
        public void PresetPaintsTheBoardsAndSpine(BookCoverStyle style)
        {
            var design=BookCoverDesign.Preset(style);
            foreach(BookCoverFace face in Enum.GetValues(typeof(BookCoverFace)))
            {
                using(var maps=BookCoverArtwork.Render(design,face,new Vector2(face==BookCoverFace.Spine ? .033f : .17f,.25f),170))
                {
                    Assert.That(maps.ColorMap.height, Is.EqualTo(170));
                    Assert.That(maps.ColorMap.GetPixels32().Distinct().Count(),Is.GreaterThan(12));
                    Assert.That(maps.FinishMap.GetPixels32().Any(p=>p.r>50 || p.a>100),Is.True);
                }
            }
        }
        [Test] public void BlindToolingAffectsNormalsWhileFoilAlsoWritesMetal()
        {
            var design=BookCoverDesign.Preset(BookCoverStyle.Plain);
            var rule=new BookCoverLayer {kind=BookLayerKind.Rules,faces=BookCoverTargets.Front,finish=BookToolFinish.Blind,lineMm=1.4f,insetMm=4};
            design.layers.Add(rule);
            var size=new Vector2(.08f,.12f);
            using(var blind=BookCoverArtwork.Render(design,BookCoverFace.Front,size,240))
            using(var back=BookCoverArtwork.Render(design,BookCoverFace.Back,size,240))
            {
                Assert.That(blind.NormalMap.GetPixels32().Any(n=>Mathf.Abs(n.r-128)>5),Is.True);
                Assert.That(blind.FinishMap.GetPixels32().All(p=>p.r==0),Is.True);
                Assert.That(back.NormalMap.GetPixels32().All(n=>Mathf.Abs(n.r-128)<=1),Is.True);
            }
            rule.finish=BookToolFinish.GoldFoil;
            using(var foil=BookCoverArtwork.Render(design,BookCoverFace.Front,size,240))
                Assert.That(foil.FinishMap.GetPixels32().Any(p=>p.r>180),Is.True);
        }
        [Test] public void CenteredImagePreservesShapeAndAlpha()
        {
            var source=new Texture2D(2,1,TextureFormat.RGBA32,false);
            try
            {
                source.SetPixels(new[]{Color.red,Color.blue});source.Apply();
                var pixels=new Color32[24*24];
                BookPrint.DrawImage(pixels,24,24,new RectInt(0,0,24,24),source);
                Assert.That(pixels[2*24+12].a,Is.Zero);
                Assert.That(pixels[12*24+1].r,Is.EqualTo(255));
                Assert.That(pixels[12*24+22].b,Is.EqualTo(255));
            }
            finally {UnityEngine.Object.DestroyImmediate(source);}
        }
        [Test] public void EmptyTitleAndLetteredTitleHaveDifferentImpressions()
        {
            var design=new BookCoverDesign { title="DUSK" };
            design.layers.Add(new BookCoverLayer {kind=BookLayerKind.Title,sizeMm=new Vector2(60,16)});
            using(var art=BookCoverArtwork.Render(design,BookCoverFace.Front,new Vector2(.12f,.18f),160))
                Assert.That(art.FinishMap.GetPixels32().Count(p=>p.r>0),Is.GreaterThan(20));
            design.title="";
            using(var art=BookCoverArtwork.Render(design,BookCoverFace.Front,new Vector2(.12f,.18f),160))
                Assert.That(art.FinishMap.GetPixels32().All(p=>p.r==0),Is.True);
        }

        [Test] public void PrintedCounterformsRemainOpen()
        {
            const int w=200,h=40;
            var pixels=new Color32[w*h];
            BookPrint.DrawText(pixels,w,h,new RectInt(0,0,w,h),"OOOO",Color.white);
            int runs=0;
            bool ink=false;
            for(int x=0;x<w;x++)
            {
                bool on=pixels[h/2*w+x].a>96;
                if(on && !ink) runs++;
                ink=on;
            }
            Assert.That(runs,Is.EqualTo(8),"Four O glyphs must have eight strokes through their middle.");
        }

        [Test] public void ASpineLabelHasAnUnruledCenterCompartment()
        {
            var design=BookCoverDesign.Preset(BookCoverStyle.OrnamentalCloth);
            design.layers.RemoveAll(l=>l.kind!=BookLayerKind.SpineBands && l.kind!=BookLayerKind.SpinePanels);
            using(var maps=BookCoverArtwork.Render(design,BookCoverFace.Spine,new Vector2(.032f,.22f),320))
            {
                var pixels=maps.FinishMap.GetPixels32();
                Assert.That(pixels.Skip((320/2-4)*maps.FinishMap.width).Take(8*maps.FinishMap.width).All(p=>p.r==0),Is.True);
                Assert.That(pixels.Any(p=>p.r>80),Is.True);
            }
        }

        [Test] public void OpaqueBlackAndWhiteStampsPrintOnlyTheirInk()
        {
            var source=new Texture2D(2,1,TextureFormat.RGBA32,false);
            try
            {
                source.SetPixels(new[]{Color.black,Color.white});source.Apply();
                var design=new BookCoverDesign();
                design.layers.Add(new BookCoverLayer{kind=BookLayerKind.Stamp,image=source,stampChannel=BookStampChannel.DarkInk,sizeMm=new Vector2(60,30)});
                using(var maps=BookCoverArtwork.Render(design,BookCoverFace.Front,new Vector2(.1f,.1f),200))
                {
                    var pixels=maps.FinishMap.GetPixels32();
                    Assert.That(pixels[100*200+54].r,Is.GreaterThan(180));
                    Assert.That(pixels[100*200+146].r,Is.Zero);
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(source);}
        }

        [Test] public void WrapCropPreservesContinuityAcrossBothFoldsAndLegacyZeroRestoresFullImage()
        {
            var recipe=new BookRecipe{pageWidth=.08f,pageHeight=.1f,coverOverhang=0,coverThickness=.002f,paperThickness=.016f};
            var source=new Texture2D(180,100,TextureFormat.RGBA32,false);
            try
            {
                var gradient=new Color32[180*100];
                for(int y=0;y<100;y++) for(int x=0;x<180;x++) gradient[y*180+x]=new Color32((byte)x,(byte)y,0,255);
                source.SetPixels32(gradient);source.Apply();
                recipe.cover.fullWrap=source;
                foreach(bool crop in new[]{true,false})
                {
                    recipe.cover.wrapCrop=crop ? new Rect(.25f,.2f,.5f,.7f) : default;
                    int offset=0;
                    foreach(var face in new[]{BookCoverFace.Back,BookCoverFace.Spine,BookCoverFace.Front})
                    using(var maps=BookCoverArtwork.Render(recipe,face,100))
                    {
                        var result=maps.ColorMap.GetPixels32(); int width=maps.ColorMap.width;
                        for(int x=0;x<width;x++)
                        {
                            Color32 p=result[50*width+x];
                            float expected=crop ? 45+.5f*(offset+x+.5f)-.5f : offset+x;
                            Assert.That((int)p.r,Is.EqualTo(expected).Within(1),face+" column "+x);
                            Assert.That((int)p.g,Is.EqualTo(crop ? 55 : 50).Within(1));
                        }
                        offset+=width;
                    }
                    Assert.That(offset,Is.EqualTo(180));
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(source);}
        }
    }
}
