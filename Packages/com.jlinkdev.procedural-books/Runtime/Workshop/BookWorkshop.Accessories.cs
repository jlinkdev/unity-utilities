using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        static readonly BookExtras[] MovableAccessories =
            { BookExtras.Ribbon, BookExtras.Elastic, BookExtras.Tabs, BookExtras.Clasp };
        const int AccessoryGrip = 7;
        BookExtras placementAccessory;
        bool resumeAfterPlacement;
        Vector2 placementStart, placementAxis;
        float placementInitial;

        bool CanPlaceAccessory => R.output!=BookOutput.StaticBox && placementAccessory!=BookExtras.None &&
                                  (R.extras&placementAccessory)!=0;
        float PlacementMin => placementAccessory==BookExtras.Tabs ? -1 : 0;
        float PlacementValue
        {
            get
            {
                switch(placementAccessory)
                {
                    case BookExtras.Ribbon: return R.ribbonAcross;
                    case BookExtras.Elastic: return R.elasticAcross;
                    case BookExtras.Tabs: return R.tabGroupOffset;
                    case BookExtras.Clasp: return R.claspHeight;
                    default: return 0;
                }
            }
        }
        void ToggleAccessory(BookExtras accessory,bool enabled)
        {
            if (enabled) R.extras|=accessory;
            else R.extras&=~accessory;
            if(enabled && System.Array.IndexOf(MovableAccessories,accessory)>=0)
            {
                placementAccessory=accessory;
                if (benchView!=BenchView.Model) SetView(BenchView.Model);
            }
        }
        void PlacementControls()
        {
            var choices=new List<string>();
            var enabled=new List<BookExtras>();
            foreach(var accessory in MovableAccessories)
                if((R.extras&accessory)!=0) { choices.Add(accessory.ToString()); enabled.Add(accessory); }
            if(enabled.Count==0) { placementAccessory=BookExtras.None; return; }
            if(!enabled.Contains(placementAccessory)) placementAccessory=enabled[0];
            if(R.output==BookOutput.StaticBox)
            {
                Hint("Choose a shaped or interactive output to place accessories.");
                return;
            }
            var choice=new DropdownField("Place fitting",choices,enabled.IndexOf(placementAccessory));
            choice.name="AccessoryChoice";
            inspector.Add(choice);
            choice.RegisterValueChangedCallback(e=>{
                placementAccessory=enabled[choices.IndexOf(e.newValue)];
                if(benchView!=BenchView.Model) SetView(BenchView.Model);
                RebuildInspector();
            });
            string label=placementAccessory==BookExtras.Tabs ? "Tab group offset" :
                placementAccessory==BookExtras.Clasp ? "Clasp height" : placementAccessory+" across";
            var slider=Number(label+" (%)",PlacementMin*100,100,()=>PlacementValue*100,v=>SetPlacement(v*.01f),false);
            slider.name="AccessoryPlacement";
            slider.RegisterCallback<PointerDownEvent>(_=>Begin(),TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerUpEvent>(_=>End());
            slider.RegisterCallback<PointerCaptureOutEvent>(_=>End());
            Hint("Drag the blue handle on the book to place the selected fitting.");
        }
        void SetPlacement(float next)
        {
            next=Mathf.Clamp(next,PlacementMin,1);
            if(Mathf.Approximately(next,PlacementValue)) return;
            bool atomic=gesture==null; Begin();
            switch(placementAccessory)
            {
                case BookExtras.Ribbon: R.ribbonAcross=next; break;
                case BookExtras.Elastic: R.elasticAcross=next; break;
                case BookExtras.Tabs: R.tabGroupOffset=next; break;
                case BookExtras.Clasp: R.claspHeight=next; break;
            }
            gestureChanged=true;
            Book.RefreshAccessories();
            if(atomic) End(); else Refresh();
        }
        Vector2 ProjectAccessory(float value)
        {
            Vector3 point=Book.transform.TransformPoint(Book.AccessoryAnchor(placementAccessory,value));
            var p=view.WorldToViewportPoint(point);
            return new Vector2(p.x*viewport.contentRect.width,(1-p.y)*viewport.contentRect.height);
        }
        Vector2 AccessoryAxis()
        {
            // Sampling inside the travel limits avoids the half-width clearance clamped at each edge.
            float near=Mathf.Lerp(PlacementMin,1,.25f), far=Mathf.Lerp(PlacementMin,1,.75f);
            Vector2 axis=(ProjectAccessory(far)-ProjectAccessory(near))*2;
            if(axis.sqrMagnitude>=64) return axis;
            // An edge-on track can project to a single point. Retain an operable screen-space grip.
            bool horizontal=placementAccessory==BookExtras.Ribbon || placementAccessory==BookExtras.Elastic;
            return (horizontal ? Vector2.right : Vector2.up)*120;
        }
        bool BeginAccessory(Vector2 point)
        {
            if(!CanPlaceAccessory || Vector2.Distance(point,ProjectAccessory(PlacementValue))>14) return false;
            grip=AccessoryGrip; placementInitial=PlacementValue; placementStart=point; placementAxis=AccessoryAxis();
            resumeAfterPlacement=Book.AutomaticPlayback;
            Book.AutomaticPlayback=false; Begin(); return true;
        }
        void DragAccessory(Vector2 point)
        {
            float advance=Vector2.Dot(point-placementStart,placementAxis)/placementAxis.sqrMagnitude;
            SetPlacement(placementInitial+advance*(1-PlacementMin));
        }
        void DrawAccessory(Painter2D pen)
        {
            if(!CanPlaceAccessory) return;
            var center=ProjectAccessory(PlacementValue); var axis=AccessoryAxis().normalized;
            var ink=new Color(.45f,.86f,.93f);
            pen.strokeColor=ink;pen.lineWidth=2;pen.BeginPath();
            pen.MoveTo(center-axis*13);pen.LineTo(center+axis*13);pen.Stroke();
            pen.fillColor=new Color(.07f,.15f,.17f);pen.BeginPath();pen.Arc(center,7,0,360);pen.Fill();
            pen.fillColor=ink;pen.BeginPath();pen.Arc(center,4.6f,0,360);pen.Fill();
        }
    }
}
