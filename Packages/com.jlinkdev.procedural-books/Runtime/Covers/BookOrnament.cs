using UnityEngine;

namespace JLink.Books
{
    /// <summary>A single tool impression. U and V are oriented axes so stamps can follow a border or mirror at corners.</summary>
    internal readonly struct BookOrnament
    {
        readonly BookToolCanvas canvas;
        readonly Vector2 origin,u,v;
        readonly float pen;
        internal BookOrnament(BookToolCanvas canvas,Vector2 center,Vector2 u,Vector2 v,float pen)
        { this.canvas=canvas; origin=center; this.u=u; this.v=v; this.pen=pen; }
        Vector2 Point(float x,float y) => origin+u*x+v*y;
        void Line(float x0,float y0,float x1,float y1) => canvas.Stroke(Point(x0,y0),Point(x1,y1),pen);
        void Curve(float x0,float y0,float x1,float y1,float x2,float y2,float x3,float y3)
        {
            Vector2 a=Point(x0,y0), b=Point(x1,y1), c=Point(x2,y2), d=Point(x3,y3),prev=a;
            for(int i=1;i<=14;i++)
            {
                float t=i/14f,s=1-t;
                Vector2 p=s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d;
                canvas.Stroke(prev,p,pen); prev=p;
            }
        }
        void Spiral(float cx,float cy,float rx,float ry,float angle,float turns)
        {
            Vector2 prev=Point(cx+rx*Mathf.Cos(angle),cy+ry*Mathf.Sin(angle));
            for(int i=1;i<=30;i++)
            {
                float t=i/30f,r=1-.91f*t,a=angle+turns*2*Mathf.PI*t;
                Vector2 p=Point(cx+rx*r*Mathf.Cos(a),cy+ry*r*Mathf.Sin(a));
                canvas.Stroke(prev,p,pen); prev=p;
            }
        }
        void Leaf(float ax,float ay,float bx,float by,float breadth)
        {
            float dx=bx-ax,dy=by-ay;
            Curve(ax,ay,ax+.27f*dx-dy*breadth,ay+.27f*dy+dx*breadth,bx-.36f*dx-dy*breadth,by-.36f*dy+dx*breadth,bx,by);
            Curve(bx,by,bx-.22f*dx+dy*breadth,by-.22f*dy-dx*breadth,ax+.34f*dx+dy*breadth,ay+.34f*dy-dx*breadth,ax,ay);
        }
        // A corner tool is triangular. Its two branches fan along the adjacent edges
        // with the longest curls at the vertex and the finest tendrils at the tips.
        internal void CornerSpray()
        {
            FleurCornerBranch(false);
            FleurCornerBranch(true);
            Curve(-.48f,-.48f,-.23f,-.45f,-.42f,-.18f,-.23f,-.17f);
            Spiral(-.20f,-.22f,.073f,.065f,2.09f,-1.65f);
            Leaf(-.44f,-.44f,-.32f,-.30f,.21f);
            Leaf(-.39f,-.40f,-.28f,-.37f,.22f);
            Leaf(-.40f,-.39f,-.37f,-.28f,.22f);
        }
        void FleurCornerBranch(bool mirror)
        {
            BookOrnament b=mirror ? new BookOrnament(canvas,origin,v,u,pen) : this;
            b.Curve(-.48f,-.47f,-.45f,-.16f,-.17f,-.40f,.05f,-.32f);
            b.Curve(.05f,-.32f,.22f,-.28f,.32f,-.40f,.49f,-.42f);
            b.Curve(-.33f,-.31f,-.21f,-.25f,-.13f,-.27f,-.11f,-.18f);
            b.Spiral(-.165f,-.173f,.057f,.067f,-.1f,1.68f);
            b.Curve(-.08f,-.32f,.07f,-.31f,.15f,-.22f,.12f,-.17f);
            b.Spiral(.075f,-.202f,.052f,.060f,.57f,1.58f);
            b.Leaf(-.18f,-.31f,-.01f,-.22f,.20f);
            b.Leaf(.17f,-.33f,.30f,-.27f,.20f);
            b.Curve(-.43f,-.42f,-.36f,-.27f,-.24f,-.42f,-.10f,-.40f);
            b.Curve(-.10f,-.40f,.06f,-.39f,.13f,-.36f,.23f,-.41f);
            b.Spiral(.204f,-.435f,.036f,.033f,.85f,-1.4f);
            b.Leaf(.31f,-.39f,.44f,-.38f,.18f);
        }
        internal void Acanthus()
        {
            // Connected stems carry leaves of different lengths, with one large returning volute.
            Curve(-.47f,-.48f,-.27f,-.46f,-.31f,-.33f,-.13f,-.22f);
            Curve(-.13f,-.22f,.04f,-.10f,.35f,-.04f,.28f,.17f);
            Curve(.28f,.17f,.24f,.35f,.02f,.40f,-.01f,.46f);
            Curve(-.46f,-.46f,-.22f,-.47f,-.33f,-.29f,-.10f,-.22f);
            Curve(-.10f,-.22f,.12f,-.11f,.35f,-.04f,.30f,.13f);
            Curve(-.23f,-.32f,-.41f,-.30f,-.42f,-.14f,-.35f,-.03f);
            Spiral(-.27f,-.067f,.086f,.102f,2.77f,-1.32f);
            Curve(-.08f,-.19f,-.19f,-.10f,-.13f,.06f,-.08f,.13f);
            Spiral(.016f,.077f,.114f,.108f,2.63f,-1.42f);
            Curve(.16f,-.066f,.12f,-.18f,.31f,-.28f,.39f,-.22f);
            Spiral(.332f,-.148f,.088f,.093f,-.87f,1.38f);
            Curve(.28f,.08f,.40f,.13f,.39f,.25f,.45f,.28f);
            Leaf(-.30f,-.38f,-.12f,-.40f,.19f);Leaf(-.22f,-.30f,-.03f,-.34f,.22f);
            Leaf(-.36f,-.17f,-.48f,-.08f,.22f);Leaf(-.33f,-.24f,-.43f,-.22f,.20f);
            Leaf(-.11f,-.23f,-.02f,-.44f,.18f);Leaf(.04f,-.15f,.15f,-.34f,.22f);
            Leaf(-.14f,-.03f,-.28f,.17f,.21f);Leaf(-.12f,.06f,-.17f,.26f,.21f);
            Leaf(.27f,-.17f,.33f,-.42f,.17f);Leaf(.27f,.14f,.13f,.28f,.18f);
            Leaf(.24f,.23f,.07f,.30f,.20f);Leaf(.15f,.30f,.13f,.46f,.21f);
            Leaf(.08f,.36f,-.10f,.35f,.18f);Leaf(.38f,.19f,.47f,.19f,.19f);
        }
        internal void Draw(BookMotif motif)
        {
            switch(motif)
            {
                case BookMotif.Plain: Line(-.5f,0,.5f,0); break;
                case BookMotif.Bead: canvas.Stroke(origin,origin,Mathf.Max(pen,Mathf.Min(u.magnitude*.53f,v.magnitude*.82f)));break;
                case BookMotif.Teeth:
                    Line(-.5f,.45f,0,-.45f); Line(0,-.45f,.5f,.45f);break;
                case BookMotif.Rope:
                    Curve(-.5f,-.3f,-.24f,-.46f,.17f,.5f,.5f,.24f);
                    Curve(-.5f,.24f,-.35f,.28f,-.26f,.14f,-.16f,.02f);
                    Curve(.17f,-.04f,.29f,-.24f,.42f,-.31f,.5f,-.3f);break;
                case BookMotif.GreekKey:
                    Line(-.5f,-.4f,.4f,-.4f); Line(.4f,-.4f,.4f,.4f); Line(.4f,.4f,-.35f,.4f);
                    Line(-.35f,.4f,-.35f,-.12f); Line(-.35f,-.12f,.12f,-.12f); Line(.12f,-.12f,.12f,.14f);break;
                case BookMotif.Scroll:
                    Curve(-.5f,0,-.32f,.47f,-.08f,.33f,0,0);
                    Curve(0,0,.09f,-.36f,.33f,-.46f,.5f,0);
                    Curve(-.48f,.04f,-.30f,.25f,-.31f,-.08f,-.18f,-.12f);
                    Spiral(-.18f,.04f,.133f,.16f,-Mathf.PI*.5f,1.8f);
                    Curve(.48f,-.04f,.30f,-.25f,.31f,.08f,.18f,.12f);
                    Spiral(.18f,-.04f,.133f,.16f,Mathf.PI*.5f,1.8f);
                    Leaf(-.02f,.08f,.21f,.36f,.16f); Leaf(.02f,-.08f,-.21f,-.36f,.16f);break;
                case BookMotif.Vine:
                    Curve(-.5f,0,-.27f,.4f,.1f,-.4f,.5f,0);
                    Leaf(-.26f,.15f,.05f,.46f,.19f); Leaf(.26f,-.15f,-.05f,-.46f,.19f);break;
                case BookMotif.Leaves:
                    Curve(-.38f,-.47f,-.12f,-.28f,-.18f,.04f,.32f,.45f);
                    Leaf(-.16f,-.2f,-.45f,.12f,.19f); Leaf(-.1f,-.08f,.33f,-.28f,.21f);
                    Leaf(-.02f,.07f,-.23f,.41f,.19f); Leaf(.09f,.19f,.43f,.11f,.21f);
                    Spiral(-.30f,-.20f,.13f,.14f,.25f,1.1f); break;
                case BookMotif.Fan:
                    for(int i=0;i<7;i++)
                    {
                        float a=(i+1)*Mathf.PI/16f;
                        Vector2 end=new Vector2(-.45f+.91f*Mathf.Cos(a),-.45f+.91f*Mathf.Sin(a));
                        Curve(-.45f,-.45f,-.41f,-.18f,end.x*.7f,end.y*.8f,end.x,end.y);
                    }
                    break;
                case BookMotif.Knot:
                    Curve(-.45f,0,-.45f,.65f,.45f,-.65f,.45f,0);
                    Curve(.45f,0,.45f,.65f,-.45f,-.65f,-.45f,0);break;
                case BookMotif.Fleur:
                    Leaf(0,-.3f,0,.49f,.15f);
                    Curve(0,-.22f,-.27f,.35f,-.54f,.22f,-.40f,-.08f);
                    Curve(0,-.22f,.27f,.35f,.54f,.22f,.40f,-.08f);
                    Line(-.17f,-.18f,.17f,-.18f); Leaf(0,-.20f,0,-.47f,.27f);break;
                case BookMotif.Rosette:
                    for(int i=0;i<12;i++)
                    {
                        float a=i*Mathf.PI/6;
                        Leaf(.12f*Mathf.Cos(a),.12f*Mathf.Sin(a),.48f*Mathf.Cos(a),.48f*Mathf.Sin(a),.29f);
                        float b=a+Mathf.PI/12;
                        Leaf(.18f*Mathf.Cos(b),.18f*Mathf.Sin(b),.35f*Mathf.Cos(b),.35f*Mathf.Sin(b),.23f);
                    }
                    canvas.Stroke(origin,origin,Mathf.Min(u.magnitude,v.magnitude)*.13f);
                    break;
                case BookMotif.Acanthus:Acanthus();break;
                case BookMotif.Diamond:
                    Line(-.5f,0,0,.47f);Line(0,.47f,.5f,0);Line(.5f,0,0,-.47f);Line(0,-.47f,-.5f,0);break;
            }
        }
    }
}
