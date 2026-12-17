using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    // Fixed pool shared by water sparkles, wheel dust, match stars and confetti.
    internal sealed class Spray
    {
        struct Particle
        {
            public RawImage art;
            public Vector2 pos, speed;
            public float age, life, spin, gravity, size, grow;
            public Color tint;
        }
        readonly Ui ui;
        readonly RectTransform layer;
        readonly Particle[] pool = new Particle[104];
        int next;
        static readonly Color[] Candy = {Gold, Hex("ff6261"), Hex("65ffce"), Color.white, Hex("7bddff")};

        public Spray(Ui ui, RectTransform parent)
        {
            this.ui = ui;
            layer = parent;
        }
        void Emit(string name, Vector2 pos, Vector2 velocity, Color color, float life, float size,
                  float grow, float gravity=0, float spin=0)
        {
            ref Particle p = ref pool[next++ % pool.Length];
            if (p.art == null) p.art = ui.Picture(layer,name,0,0,1,1);
            p.art.enabled=true;
            p.art.texture=ui.Texture(name);
            p.pos=pos;
            p.speed=velocity;
            p.life=life;
            p.age=0;
            p.gravity=gravity;
            p.spin=spin;
            p.tint=color;
            p.size=size;
            p.grow=grow;
            Paint(ref p,0);
        }

        static void Paint(ref Particle p, float t)
        {
            var rect = p.art.rectTransform;
            Pos(rect,p.pos.x,p.pos.y);
            rect.sizeDelta=Vector2.one*Mathf.Max(0,p.size+p.grow*t);
            rect.localEulerAngles=new Vector3(0,0,p.age*p.spin);
            var tint=p.tint;
            tint.a*=1-t*t;
            p.art.color=tint;
        }
        public void Tick(float dt)
        {
            for (int i=0;i<pool.Length;i++)
            {
                ref Particle p = ref pool[i];
                if (p.age>=p.life) continue;
                p.age+=dt;
                if (p.age>=p.life) { p.art.enabled=false; continue; }
                p.speed.y+=p.gravity*dt;
                p.pos+=p.speed*dt;
                Paint(ref p,p.age/p.life);
            }
        }
        public void Clear()
        {
            for (int i=0;i<pool.Length;i++)
            {
                pool[i].age=pool[i].life;
                if (pool[i].art) pool[i].art.enabled=false;
            }
        }
        public void Twinkle(float x,float y) =>
            Emit("Spark",new Vector2(x,y),new Vector2(0,-18),Color.white,.62f,22,-22,0,90);
        public void Trail(Vector2 pos, Color color) =>
            Emit("Dot",pos,new Vector2(Random.Range(-24,24),72),color,.19f,24,-23);
        public void Ring(Vector2 pos, Color color, float size=128) =>
            Emit("Wave",pos,Vector2.zero,color,.32f,24,size);
        public void Pop(Vector2 pos, Color color)
        {
            Ring(pos,Color.white,155);
            for (int i=0;i<15;i++)
            {
                float a=2*Mathf.PI*i/15;
                var v=new Vector2(Mathf.Cos(a), Mathf.Sin(a))*Random.Range(155,420);
                Emit(i%3==0?"Dot":"Spark",pos,v,i%3==0?color:i%2==0?Gold:Color.white,
                    Random.Range(.32f,.64f),Random.Range(18,46),-16,350,Random.Range(-250,250));
            }
        }
        public void Celebrate()
        {
            layer.SetAsLastSibling();
            for (int i=0;i<80;i++)
            {
                int side=i%2;
                var v=new Vector2((1-2*side)*Random.Range(30,605),Random.Range(-1440,-860));
                Emit(i%6==0?"Star":i%3==0?"Dot":"Spark",new Vector2(900*side,789),
                    v,Candy[i%Candy.Length],Random.Range(.95f,1.68f),Random.Range(14,39),-12,1460,375);
            }
        }
    }
}
