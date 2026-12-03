using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace JLink.Books.Tests
{
    public sealed class BookReadingTextTests
    {
        [Test] public void OverflowReassemblesEveryWordAcrossPages()
        {
            string passage=string.Join(" ",Enumerable.Repeat("A lantern casts light across the shelves above the window.",8));
            var printed=new List<string>();int next=0,pages=0;
            var box=new RectInt(8,5,129,65);
            while(next<passage.Length)
            {
                var page=BookReadingText.Layout(passage,next,box,15);
                Assert.That(page.NextIndex,Is.GreaterThan(next));
                foreach(var line in page.Lines)
                {
                    Assert.That(line.Width,Is.LessThanOrEqualTo(box.width));
                    printed.Add(passage.Substring(line.Start,line.Length));
                }
                next=page.NextIndex;pages++;
            }
            Assert.That(pages,Is.GreaterThan(2));
            Assert.That(string.Join(" ",printed),Is.EqualTo(passage));
        }
        [Test] public void HardBreaksAndBlankParagraphsKeepTheirLeading()
        {
            const string passage="First\r\nsecond\r\n\r\nthird";
            var layout=BookReadingText.Layout(passage,0,new RectInt(0,0,240,170),20,1.25f,paragraphSpacing:.5f);
            Assert.That(layout.Lines.Select(l=>passage.Substring(l.Start,l.Length)),Is.EqualTo(new[]{"First","second","third"}));
            Assert.That(layout.Lines[0].Baseline-layout.Lines[1].Baseline,Is.EqualTo(25).Within(.02));
            Assert.That(layout.Lines[1].Baseline-layout.Lines[2].Baseline,Is.EqualTo(35).Within(.02));
            Assert.That(layout.HasOverflow,Is.False);
        }
        [Test] public void PageWidthDoesNotResizeOrRecenterAnOpeningLine()
        {
            const string passage="Open this book.\nAnother line follows.";
            var narrow=BookReadingText.Layout(passage,0,new RectInt(13,10,180,64),18);
            var wide=BookReadingText.Layout(passage,0,new RectInt(13,10,280,64),18);
            var a=new Color32[320*90];var b=new Color32[a.Length];
            BookReadingText.Draw(a,320,90,narrow,Color.black);BookReadingText.Draw(b,320,90,wide,Color.black);
            Assert.That(a,Is.EqualTo(b));
            Assert.That(a.Any(p=>p.a>0),Is.True);
            for(int y=0;y<90;y++)for(int x=0;x<320;x++)
                if(x<13 || y<10 || y>=74)Assert.That(a[y*320+x].a,Is.Zero);
        }
        [Test] public void LongTokensContinueAtValidUnicodeBoundaries()
        {
            const string token="incomprehensibilities\U0001f4d6continuation";
            var lines=BookReadingText.Layout(token,0,new RectInt(0,0,26,600),18).Lines;
            Assert.That(lines.Count,Is.GreaterThan(4));
            Assert.That(string.Concat(lines.Select(l=>token.Substring(l.Start,l.Length))),Is.EqualTo(token));
            Assert.That(lines.All(l=>!char.IsLowSurrogate(token[l.Start])),Is.True);
            Assert.That(BookReadingText.Layout(token,0,new RectInt(0,0,50,3),18).NextIndex,Is.Zero);
        }
        [Test] public void AssignedFontPrintsFittedWordsInsideTheRequestedArea()
        {
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var layout=BookReadingText.Layout("Fitted words mark the margin.",0,new RectInt(8,12,100,88),16,font:font);
            Assert.That(layout.Lines.Count,Is.GreaterThan(1));
            Assert.That(layout.HasOverflow,Is.False);
            var pixels=new Color32[128*112];
            BookReadingText.Draw(pixels,128,112,layout,Color.black);
            Assert.That(pixels.Count(p=>p.a>100),Is.GreaterThan(50));
        }
    }
}
