using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    // Two meshes per board: asphalt below the cars, direction signs above them.
    // Both use the exact waypoints that the vehicle controller drives through.
    internal sealed class RoadGraphic : MaskableGraphic
    {
        static readonly Color32 Shadow=Hex("344C87"), Edge=Hex("FFFBEE"), Lip=Hex("86DDF7"),
            Road=Hex("3976A5"), White=Hex("FFFFFF"), Dash=Hex("C5EAFA"),
            Dark=Hex("17507C"), Mint=Hex("0D968E"), Warm=Hex("FFAA18"), Light=Hex("FFF287");

        readonly HashSet<(Vector2 a,Vector2 b)> links=new HashSet<(Vector2,Vector2)>();
        readonly HashSet<Vector2> nodes=new HashSet<Vector2>();
        readonly List<Vector2[]> entries=new List<Vector2[]>();
        readonly HashSet<Vector2> landings=new HashSet<Vector2>();
        Vector2[] selected;
        float junction, lane, sign;
        bool signs;

        public static RoadGraphic Create(Transform parent,bool overlay)
        {
            var rect=Group(parent,overlay?"Entry signs":"Boarding road",450,800,900,1600);
            var g=rect.gameObject.AddComponent<RoadGraphic>();
            g.raycastTarget=false;
            g.signs=overlay;
            return g;
        }

        public void Draw(List<Vector2[]> paths,int count,Vector2[] guide,float exit,float step,float width)
        {
            selected=guide;
            junction=exit;
            lane=Mathf.Min(step*.82f,width);
            sign=step;
            links.Clear(); nodes.Clear(); entries.Clear(); landings.Clear();
            if (paths.Count>0)
            {
                // Common road across the wharf. Branches merge without seams at intersections.
                Link(new Vector2(102,junction),new Vector2(798,junction));
                for(int n=0;n<paths.Count;n++)
                {
                    var p=paths[n];
                    if(n<count) entries.Add(p);
                    int k=p.Length-3;
                    for(int j=0;j<k;j++)
                    {
                        var from=p[j];
                        if(j==0) from=Vector2.MoveTowards(from,p[1],sign*.27f);
                        Link(from,p[j+1]);
                    }
                    var stop=p[k+2]+Vector2.up*62;
                    Link(p[k+1],stop);
                    landings.Add(stop);
                }
            }
            SetVerticesDirty();
        }

        void Link(Vector2 a,Vector2 b)
        {
            if((a-b).sqrMagnitude<.01f)return;
            links.Add((a,b));
            nodes.Add(a); nodes.Add(b);
        }

        static void Add(VertexHelper v,Vector2 p,Color32 color)
        {
            v.AddVert(new Vector3(p.x-450,800-p.y,0),color,Vector2.zero);
        }
        static void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color32 color)
        {
            Vector2 delta=b-a;
            if(delta.sqrMagnitude<.01f)return;
            Vector2 r=new Vector2(-delta.y,delta.x).normalized*(width*.5f);
            int i=v.currentVertCount;
            Add(v,a-r,color);Add(v,b-r,color);Add(v,b+r,color);Add(v,a+r,color);
            v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
        }
        static void Dot(VertexHelper v,Vector2 p,float radius,Color32 color)
        {
            const int sides=20;
            int first=v.currentVertCount;
            Add(v,p,color);
            for(int i=0;i<sides;i++)
            {
                float t=i*(Mathf.PI*2/sides);
                Add(v,p+radius*new Vector2(Mathf.Cos(t),Mathf.Sin(t)),color);
                v.AddTriangle(first,first+1+i,first+1+(i+1)%sides);
            }
        }
        void Pave(VertexHelper v,float w,float off,Color32 color)
        {
            var d=Vector2.up*off;
            foreach(var e in links)Line(v,e.a+d,e.b+d,w,color);
            foreach(var node in nodes)Dot(v,node+d,w*.5f,color);
        }
        static void Chevron(VertexHelper v,Vector2 p,Vector2 dir,float size,Color32 color)
        {
            var tip=p+dir*(size*.3f);
            var basePt=p-dir*(size*.32f);
            var r=new Vector2(-dir.y,dir.x)*(size*.57f);
            Line(v,basePt+r,tip,size*.33f,color);
            Line(v,basePt-r,tip,size*.33f,color);
            Dot(v,tip,size*.165f,color);
        }
        void Stroke(VertexHelper v,float width,Color32 color)
        {
            for(int i=0;i<selected.Length;i++)
            {
                if(i>0) Line(v,selected[i-1],selected[i],width,color);
                Dot(v,selected[i],width*.5f,color);
            }
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            if(links.Count==0)return;
            if(signs)
            {
                foreach(var p in entries)
                {
                    bool lit=selected!=null&&p[0]==selected[0];
                    var dir=(p[1]-p[0]).normalized;
                    var at=p[0]+dir*(sign*.496f);
                    float r=Mathf.Clamp(sign*.161f,18f,25f);
                    Dot(v,at+Vector2.up*3,r+3,Dark);
                    Dot(v,at,r+2,Edge);
                    Dot(v,at,r-1,lit?Warm:Mint);
                    Chevron(v,at,dir,r*1.02f,lit?Dark:White);
                }
                return;
            }
            Pave(v,lane+4,5,Shadow);
            Pave(v,lane+2,0,Edge);
            Pave(v,lane-7,0,Lip);
            Pave(v,lane-14,0,Road);
            foreach(var link in links)
            {
                var d=link.b-link.a;
                int n=Mathf.Max(1,Mathf.RoundToInt(d.magnitude/38));
                for(int j=0;j<n;j++)
                {
                    var at=link.a+d*((j+.5f)/n);
                    var r=d.normalized*8;
                    Line(v,at-r,at+r,4.5f,Dash);
                }
            }
            foreach(var p in landings)
            {
                var d=Vector2.down;
                Dot(v,p,27,Road);
                Chevron(v,p+d*7,d,26,White);
                Chevron(v,p-d*12,d,26,White);
                for(int i=-1;i<=1;i+=2)
                {
                    var edge=p+Vector2.right*(i*(lane-10)*.5f);
                    Line(v,edge,edge+Vector2.up*18,8,Warm);
                    Line(v,edge+Vector2.up*23,edge+Vector2.up*38,8,White);
                }
            }
            if(selected==null)return;
            Stroke(v,31,Dark);
            Stroke(v,24,Warm);
            Stroke(v,11,Light);
            var target=selected[selected.Length-1];
            Dot(v,target,28,Dark);Dot(v,target,23,Warm);Dot(v,target,14,White);Dot(v,target,8,Warm);
        }
    }
}
