using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        void EnsureContour()
        {
            var layer=CurrentLayer;
            layer.contourPoints ??= new List<Vector2>();
            if (layer.contourPoints.Count>=3) return;
            layer.contourPoints.Clear();
            layer.contourPoints.AddRange(new[] { Vector2.zero,Vector2.right,Vector2.one,Vector2.up });
        }

        Rect ContourRect(Rect face)
        {
            if (CurrentLayer.kind==BookLayerKind.Centerpiece)
            {
                var size=CurrentLayer.sizeMm*PixelsPerMm(face);
                return new Rect(LayerHandle(face,selectedFace)-size*.5f,size);
            }
            float inset=Mathf.Clamp(CurrentLayer.insetMm*PixelsPerMm(face),0,Mathf.Min(face.width,face.height)*.47f);
            return new Rect(face.x+inset,face.y+inset,face.width-2*inset,face.height-2*inset);
        }
        static Vector2 ToScreen(Rect panel,Vector2 p) => new Vector2(panel.x+p.x*panel.width,panel.yMax-p.y*panel.height);
        bool DrawContour(Painter2D pen, Rect face)
        {
            var layer=CurrentLayer;
            if(layer.contour!=BookContour.Custom || layer.contourPoints==null || layer.contourPoints.Count<3) return false;
            var panel=ContourRect(face);
            pen.BeginPath(); pen.MoveTo(ToScreen(panel,layer.contourPoints[0]));
            for(int i=1;i<layer.contourPoints.Count;i++) pen.LineTo(ToScreen(panel,layer.contourPoints[i]));
            pen.ClosePath(); pen.strokeColor=ToolColor; pen.lineWidth=1; pen.Stroke();
            foreach(var p in layer.contourPoints) Dot(pen,ToScreen(panel,p));
            return true;
        }

        bool TryContourPointer(PointerDownEvent e)
        {
            var layer=CurrentLayer;
            int faceIndex=panels.FindIndex(p=>p.Contains(previous));
            if(faceIndex<0 || !LayerOn(faceIndex) || layer.contourPoints==null || layer.contourPoints.Count<3) return false;
            selectedFace=faceIndex;
            var panel=ContourRect(panels[faceIndex]);
            float best=14; int vertex=-1,edge=-1; float edgeDistance=18;
            for(int i=0;i<layer.contourPoints.Count;i++)
            {
                var a=ToScreen(panel,layer.contourPoints[i]);
                var ab=ToScreen(panel,layer.contourPoints[(i+1)%layer.contourPoints.Count])-a;
                float distance=Vector2.Distance(previous,a);
                if(distance<best) {best=distance;vertex=i;}
                float t=Mathf.Clamp01(Vector2.Dot(previous-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
                distance=Vector2.Distance(previous,a+t*ab);
                if(distance<edgeDistance) {edgeDistance=distance;edge=i;}
            }
            if(vertex>=0 && e.button==1)
            {
                if(layer.contourPoints.Count>3) Edit(()=>layer.contourPoints.RemoveAt(vertex));
            }
            else if(e.button==0 && vertex>=0)
            { grip=10+vertex; Begin();viewport.CapturePointer(e.pointerId); }
            else if(e.button==0 && e.clickCount==2 && edge>=0)
            {
                Edit(()=>layer.contourPoints.Insert(edge+1,new Vector2(Mathf.Clamp01((previous.x-panel.x)/panel.width),
                    Mathf.Clamp01((panel.yMax-previous.y)/panel.height))));
            }
            else return false;
            overlay.MarkDirtyRepaint(); e.StopPropagation(); return true;
        }

        void ProfileControl()
        {
            var graph=Box(inspector,"profile-pad");
            graph.tooltip="Drag to shape the spine. Double-click to add a point. Right-click to remove an interior point.";
            int active=-1;
            Vector2 GraphPoint(float x,float y) => new Vector2(8+Mathf.Clamp01(x)*(graph.contentRect.width-16),
                graph.contentRect.height-8-Mathf.Clamp01(y)*(graph.contentRect.height-16));
            Vector2 FromGraph(Vector2 p) => new Vector2(Mathf.Clamp01((p.x-8)/Mathf.Max(1,graph.contentRect.width-16)),
                Mathf.Clamp01((graph.contentRect.height-8-p.y)/Mathf.Max(1,graph.contentRect.height-16)));
            AnimationCurve initial=new AnimationCurve(new Keyframe(0,0,3.14f,3.14f),new Keyframe(.5f,1,0,0),new Keyframe(1,0,-3.14f,-3.14f));
            AnimationCurve Curve() => R.spineProfile!=null && R.spineProfile.length>=2 ? R.spineProfile : initial;
            graph.generateVisualContent+=context=>{
                var c=Curve();var pen=context.painter2D;
                pen.BeginPath();pen.MoveTo(GraphPoint(0,c.Evaluate(0)));
                for(int i=1;i<=40;i++) pen.LineTo(GraphPoint(i/40f,c.Evaluate(i/40f)));
                pen.lineWidth=1.7f;pen.strokeColor=ToolColor;pen.Stroke();
                foreach(var k in c.keys) Dot(pen,GraphPoint(k.time,k.value));
            };
            graph.RegisterCallback<PointerDownEvent>(e=>{
                var c=Curve(); int nearest=-1; float best=12;
                for(int i=0;i<c.length;i++)
                {
                    var k=c[i];float d=Vector2.Distance(e.localPosition,GraphPoint(k.time,k.value));
                    if(d<best){best=d;nearest=i;}
                }
                if(e.button==1 && nearest>0 && nearest<c.length-1)
                    Edit(()=>{R.spineProfile=new AnimationCurve(c.keys);R.spineProfile.RemoveKey(nearest);});
                else if(e.button==0 && (nearest>=0 || e.clickCount==2))
                {
                    Begin();R.spineProfile=new AnimationCurve(c.keys);
                    if(nearest>=0) active=nearest;
                    else {var point=FromGraph(e.localPosition);active=R.spineProfile.AddKey(point.x,point.y);Changed();}
                    graph.CapturePointer(e.pointerId);
                }
                graph.MarkDirtyRepaint();e.StopPropagation();
            });
            graph.RegisterCallback<PointerMoveEvent>(e=>{
                if(!graph.HasPointerCapture(e.pointerId)||active<0) return;
                var c=R.spineProfile;var k=c[active];var p=FromGraph(e.localPosition);
                if(active>0 && active<c.length-1) k.time=Mathf.Clamp(p.x,c[active-1].time+.002f,c[active+1].time-.002f);
                k.value=p.y;active=c.MoveKey(active,k);c.SmoothTangents(active,0);Changed();graph.MarkDirtyRepaint();
            });
            graph.RegisterCallback<PointerUpEvent>(e=>{if(graph.HasPointerCapture(e.pointerId))graph.ReleasePointer(e.pointerId);});
            graph.RegisterCallback<PointerCaptureOutEvent>(_=>{active=-1;End();});
        }
    }
}
