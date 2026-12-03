using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        int blockIndex, rangeIndex;
        BookPageBlock SelectedBlock
        {
            get
            {
                var blocks=CurrentPage?.blocks;
                return blocks==null || blocks.Count==0 ? null : blocks[Mathf.Clamp(blockIndex,0,blocks.Count-1)];
            }
        }

        void SelectPage(int number)
        {
            pageNumber=Mathf.Clamp(number,0,2*R.leafCount+1);
            blockIndex=0; RebuildInspector();
        }
        void PageNavigation()
        {
            var field=new IntegerField("Page") { isDelayed=true };
            inspector.Add(field); sync.Add(()=>field.SetValueWithoutNotify(pageNumber));
            field.RegisterValueChangedCallback(e=>SelectPage(e.newValue));
            var nav=Box(inspector,"row");
            Button(nav,"Previous",()=>SelectPage(pageNumber-1));
            Button(nav,"Next",()=>SelectPage(pageNumber+1));
        }
        void EditStructure(Action change)
        {
            sync.Clear(); Edit(change); RebuildInspector();
        }
        void SelectItem(string label,List<string> names,int index,Action<int> choose)
        {
            var field=new DropdownField(label,names,Mathf.Clamp(index,0,names.Count-1));
            inspector.Add(field);
            field.RegisterValueChangedCallback(e=>{choose(names.IndexOf(e.newValue)); RebuildInspector();});
        }
        void AdvancedPages()
        {
            Section("Page blocks");
            var blocks=CurrentPage?.blocks;
            if (blocks!=null && blocks.Count>0)
                SelectItem("Block",blocks.Select((b,i)=>(i+1)+" · "+b.kind).ToList(),blockIndex,i=>blockIndex=i);
            var row=Box(inspector,"row");
            Button(row,"Add text",()=>AddBlock(BookBlockKind.Text));
            Button(row,"Add image",()=>AddBlock(BookBlockKind.Image));
            if (SelectedBlock!=null)
            {
                Button(row,"Remove",()=>EditStructure(()=>CurrentPage.blocks.Remove(SelectedBlock)));
                if (SelectedBlock.kind==BookBlockKind.Text)
                {
                    TextInput("Block text",()=>SelectedBlock.text,v=>SelectedBlock.text=v,true);
                    ColorInput("Block ink",()=>SelectedBlock.ink,v=>SelectedBlock.ink=v);
                }
                else Art("Block art",()=>SelectedBlock.image,v=>SelectedBlock.image=v);
                Number("Block width (%)",2,100,()=>SelectedBlock.bounds.width*100,v=>{
                    var b=SelectedBlock.bounds; b.width=Mathf.Min(1-b.x,v*.01f); SelectedBlock.bounds=b;
                });
                Number("Block height (%)",2,100,()=>SelectedBlock.bounds.height*100,v=>{
                    var b=SelectedBlock.bounds; b.height=Mathf.Min(1-b.y,v*.01f); SelectedBlock.bounds=b;
                });
                Hint("Drag the block on the spread to place it. Pull its lower corner to resize it.");
            }
            Section("Page ranges");
            var ranges=R.content.ranges;
            if (ranges.Count>0)
            {
                rangeIndex=Mathf.Clamp(rangeIndex,0,ranges.Count-1);
                SelectItem("Range",ranges.Select((r,i)=>(i+1)+" · "+r.first+"–"+r.last).ToList(),rangeIndex,i=>rangeIndex=i);
            }
            var rangeActions=Box(inspector,"row");
            Button(rangeActions,"Add range",()=>EditStructure(()=>{
                ranges.Add(new BookPageRange { first=Mathf.Max(1,pageNumber),last=Mathf.Min(R.leafCount*2,Mathf.Max(1,pageNumber)+7),layout=R.content.layout });
                rangeIndex=ranges.Count-1;
            }));
            if (ranges.Count>0)
            {
                Button(rangeActions,"Remove range",()=>EditStructure(()=>ranges.RemoveAt(rangeIndex)));
                var r=ranges[rangeIndex];
                Number("First face",1,R.leafCount*2,()=>r.first,v=>{r.first=Mathf.RoundToInt(v); r.last=Mathf.Max(r.first,r.last);});
                Number("Last face",1,R.leafCount*2,()=>r.last,v=>{r.last=Mathf.RoundToInt(v); r.first=Mathf.Min(r.first,r.last);});
                Choice("Ruling",()=>r.layout,v=>r.layout=v);
                Art("Background",()=>r.background,v=>r.background=v);
            }
            Section("Leaf sequence");
            int leaf=Mathf.Clamp((pageNumber-1)/2,0,R.leafCount-1);
            var order=Box(inspector,"row");
            Button(order,"Insert before",()=>EditStructure(()=>R.InsertLeaf(leaf))).SetEnabled(R.leafCount<3000);
            Button(order,"Move earlier",()=>EditStructure(()=>{R.MoveLeaf(leaf,leaf-1);pageNumber-=2;})).SetEnabled(leaf>0);
            Button(order,"Move later",()=>EditStructure(()=>{R.MoveLeaf(leaf,leaf+1);pageNumber+=2;})).SetEnabled(leaf<R.leafCount-1);
        }
        void AddBlock(BookBlockKind kind)
        {
            EditStructure(()=>{
                var page=EnsurePage();
                page.blocks.Add(new BookPageBlock { kind=kind, text=kind==BookBlockKind.Text ? "Caption" : null,ink=R.content.ink });
                blockIndex=page.blocks.Count-1;
            });
        }
        Rect BlockRect(Rect face)
        {
            var b=SelectedBlock.bounds;
            return new Rect(face.x+face.width*b.x,face.yMax-face.height*b.yMax,face.width*b.width,face.height*b.height);
        }
        void MoveBlock(Vector2 delta,Rect face,bool size)
        {
            var b=SelectedBlock.bounds;
            if (size)
            {
                b.xMax=Mathf.Clamp(b.xMax+delta.x/face.width,b.xMin+.02f,1);
                b.yMin=Mathf.Clamp(b.yMin-delta.y/face.height,0,b.yMax-.02f);
            }
            else
            {
                b.x=Mathf.Clamp(b.x+delta.x/face.width,0,1-b.width);
                b.y=Mathf.Clamp(b.y-delta.y/face.height,0,1-b.height);
            }
            SelectedBlock.bounds=b; Changed(); Refresh();
        }
    }
}
