using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    // All coordinates follow the portrait canvas. Positive y points down the screen.
    internal sealed class Spray
    {
        enum Motion { Burst, Firefly, Paper, Lantern }

        struct Particle
        {
            public RawImage art, source;
            public Vector2 pos, speed;
            public float age, life, spin, gravity, size, grow;
            public Color tint;
            public Motion motion;
        }
        readonly HarborHud hud;
        readonly Dictionary<RawImage,Stack<RawImage>> stock =
            new Dictionary<RawImage,Stack<RawImage>>();
        readonly RectTransform layer;
        readonly Particle[] pool = new Particle[128];
        int next;
        static readonly Color Ivory=Hex("fff3b9"), Amber=Hex("ffb438");
        static readonly Color[] Paper = {Ivory, Amber, Hex("ff6547"), Hex("ff9487"), Hex("ffe375")};

        public Spray(HarborHud hud)
        {
            this.hud=hud;
            layer=hud.spray;
        }

        void Emit(RawImage source, Vector2 pos, Vector2 velocity, Color color, float life, float size,
                  float grow, float gravity=0, float spin=0, Motion motion=Motion.Burst, float delay=0)
        {
            ref Particle p = ref pool[next];
            next=(next+1)%pool.Length;
            if (p.source!=source)
            {
                if (p.art)
                {
                    p.art.enabled=false;
                    stock[p.source].Push(p.art);
                }
                if (!stock.TryGetValue(source,out var available))
                    stock.Add(source,available=new Stack<RawImage>());
                p.source=source;
                p.art=available.Count>0 ? available.Pop() : Object.Instantiate(source,layer,false);
            }
            p.art.enabled=delay<=0;
            p.pos=pos;
            p.speed=velocity;
            p.life=life;
            p.age=-delay;
            p.gravity=gravity;
            p.spin=spin;
            p.tint=color;
            p.size=size;
            p.grow=grow;
            p.motion=motion;
            if (source==hud.lantern) p.art.rectTransform.SetAsLastSibling();
            if (delay<=0) Paint(ref p);
        }

        static void Paint(ref Particle p)
        {
            // Evaluate from launch time so delayed lights and their halos stay in sync.
            float t=p.age/p.life;
            var pos=p.pos+p.speed*p.age;
            pos.y+=.5f*p.gravity*p.age*p.age;
            float angle=p.spin*p.age;
            float size=Mathf.Max(0,p.size+p.grow*t);
            float width=size;
            float alpha=1-t*t;
            switch (p.motion)
            {
                case Motion.Firefly:
                    alpha=Mathf.Sin(Mathf.PI*t);
                    pos.x+=Mathf.Sin(t*Mathf.PI*2)*5;
                    break;
                case Motion.Paper:
                    // Pieces of paper flutter and turn edge-on as they fall.
                    pos.x+=Mathf.Sin(p.age*10)*10*t;
                    width*=.18f+.82f*Mathf.Abs(Mathf.Cos(p.age*11));
                    break;
                case Motion.Lantern:
                    float sway=Mathf.Sin(3.6f*p.age+p.pos.x);
                    pos.x+=sway*5;
                    angle=sway*6;
                    alpha=Mathf.SmoothStep(0,1,t*14)*Mathf.SmoothStep(0,1,(1-t)*4);
                    break;
            }
            var rect = p.art.rectTransform;
            Pos(rect,pos.x,pos.y);
            rect.sizeDelta=new Vector2(width,size);
            rect.localEulerAngles=new Vector3(0,0,angle);
            var tint=p.tint;
            tint.a*=alpha;
            p.art.color=tint;
        }
        public void Tick(float dt)
        {
            for (int i=0;i<pool.Length;i++)
            {
                ref Particle p = ref pool[i];
                if (p.age>=p.life) continue;
                p.age+=dt;
                if (p.age<0) continue;
                if (p.age>=p.life) { p.art.enabled=false; continue; }
                if (!p.art.enabled) p.art.enabled=true;
                Paint(ref p);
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
        public void Twinkle(float x,float y)
        {
            var pos=new Vector2(x,y);
            var speed=new Vector2(0,-30);
            Emit(hud.flare,pos,speed,new Color(1,.58f,.08f,.43f),.9f,50,-10,motion:Motion.Firefly);
            Emit(hud.sparkle,pos,speed,Ivory,.9f,19,-8,spin:70,motion:Motion.Firefly);
        }
        public void Trail(Vector2 pos, Color color) =>
            Emit(hud.puff,pos,new Vector2(Random.Range(-28,28),66),Color.Lerp(color,Ivory,.3f),.19f,21,-20);
        public void Ring(Vector2 pos, Color color, float size=128) =>
            Emit(hud.ripple,pos,Vector2.zero,color,.32f,24,size);
        public void Pop(Vector2 pos, Color color, int streak=0)
        {
            // Each note of the triple opens a fan. Higher combos add a second
            // delayed ripple and more petals without extending the turn.
            int combo=Mathf.Clamp(streak,0,3);
            Ring(pos,Ivory,135+combo*10);
            Emit(hud.flare,pos,Vector2.zero,color,.26f,210,-174);
            Emit(hud.flare,pos,Vector2.zero,Ivory,.16f,140,-116);
            if (combo>0)
                Emit(hud.ripple,pos,Vector2.zero,Amber,.26f,20,106,delay:.09f);
            int count=9+2*combo;
            for (int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(-1.73f,1.73f,(float)i/(count-1));
                var v=new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*Random.Range(205,370+combo*25);
                if (i%2==0)
                    Emit(hud.sparkle,pos,v,i%4==0?Ivory:Amber,.48f,Random.Range(22,37),-18,440,145);
                else
                    Emit(hud.streamer,pos,v,Color.Lerp(color,Ivory,.17f),.58f,36,-13,560,
                         Random.Range(-310,310),Motion.Paper);
            }
        }

        public void Celebrate()
        {
            layer.SetAsLastSibling();
            for (int i=0;i<54;i++)
            {
                int side=i%2;
                var v=new Vector2((1-2*side)*Random.Range(60,310),Random.Range(-1370,-1110));
                bool paper=i%3!=0;
                var art=paper?hud.streamer:(i%6==0?hud.confetti:hud.sparkle);
                Emit(art,new Vector2(900*side,660),
                     v,paper?Paper[i%Paper.Length]:Ivory,Random.Range(1.12f,1.65f),Random.Range(18,39),
                     -12,1490,Random.Range(-380,380),paper?Motion.Paper:Motion.Burst,i%9*.025f);
            }

            // The two narrow channels outside the result card leave all actions readable.
            if (!hud.lantern) return;
            for (int i=0;i<6;i++)
            {
                int wave=i/2;
                var pos=new Vector2(i%2==0?37.5f:862.5f,1180+wave*46);
                var speed=new Vector2(0,-450+wave*26);
                float delay=wave*.54f+i%2*.15f;
                float size=wave==1?57:48;
                Emit(hud.flare,pos,speed,new Color(1,.52f,.08f,.65f),2.55f,size*2,-10,
                     -45,motion:Motion.Lantern,delay:delay);
                Emit(hud.lantern,pos,speed,Color.white,2.55f,size,-5,
                     -45,motion:Motion.Lantern,delay:delay);
            }
        }
    }
}
