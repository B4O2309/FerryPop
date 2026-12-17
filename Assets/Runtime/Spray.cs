using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    // All coordinates follow the portrait canvas. Positive y points down the screen.
    internal sealed class Spray
    {
        enum Motion { Burst, Glint, Cloud, Star, Ribbon, Balloon }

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
        static readonly Color Sky=Hex("75edff"), Cream=Hex("fffcdd");
        static readonly Color[] Candy = {Sky, Hex("ff6387"), Hex("ffe54e"), Hex("60ffb9"), Hex("b398ff")};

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
                p.art.raycastTarget=false;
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
            if (source==hud.balloon) p.art.rectTransform.SetAsLastSibling();
            if (delay<=0) Paint(ref p);
        }

        static void Paint(ref Particle p)
        {
            // Evaluate from launch time so staggered bursts stay in sync even at low frame rates.
            float t=p.age/p.life;
            var pos=p.pos+p.speed*p.age;
            pos.y+=.5f*p.gravity*p.age*p.age;
            float angle=p.spin*p.age;
            float size=Mathf.Max(0,p.size+p.grow*t);
            float width=size;
            float alpha=1-t*t;
            switch (p.motion)
            {
                case Motion.Glint:
                    alpha=Mathf.Sin(Mathf.PI*t);
                    size*=.45f+.55f*alpha;
                    width=size;
                    break;
                case Motion.Cloud:
                    // A small puff swells quickly, then floats apart and dissolves.
                    size*=.45f+.7f*Mathf.SmoothStep(0,1,t*3);
                    width=size;
                    alpha=(1-t)*(1-t);
                    break;
                case Motion.Star:
                    float spring=Mathf.Cos(13*t)*Mathf.Exp(-5*t);
                    width*=1+.36f*spring;
                    size*=1-.43f*spring;
                    alpha=Mathf.SmoothStep(0,1,(1-t)*2.8f);
                    break;
                case Motion.Ribbon:
                    // Tumbling strips narrow as they turn edge-on.
                    pos.x+=Mathf.Sin(p.age*11)*13*t;
                    width*=.18f+.82f*Mathf.Abs(Mathf.Cos(p.age*10));
                    break;
                case Motion.Balloon:
                    float sway=Mathf.Sin(3.1f*p.age+p.pos.x);
                    pos.x+=sway*5;
                    angle=sway*5;
                    alpha=Mathf.SmoothStep(0,1,t*12)*Mathf.SmoothStep(0,1,(1-t)*5);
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
            var speed=new Vector2(4,-18);
            Emit(hud.flare,pos,speed,new Color(.65f,.92f,1,.56f),.82f,52,-8,motion:Motion.Glint);
            Emit(hud.sparkle,pos,speed,Color.white,.82f,29,-4,spin:18,motion:Motion.Glint);
            Emit(hud.sparkle,pos+new Vector2(14,8),speed,Cream,.47f,14,-3,motion:Motion.Glint,delay:.25f);
        }
        public void Trail(Vector2 pos, Color color, Vector2 forward)
        {
            var mist=Color.Lerp(color,Color.white,.64f);
            mist.a=.79f;
            var drift=-forward*92+Vector2.Perpendicular(forward)*Random.Range(-70f,70f);
            Emit(hud.puff,pos,drift,mist,.24f,23,7,motion:Motion.Cloud);
        }
        public void Ring(Vector2 pos, Color color, float size=128) =>
            Emit(hud.ripple,pos,Vector2.zero,color,.31f,24,size);
        public void Pop(Vector2 pos, Color color, int streak=0)
        {
            // One star per note of the chord. Later combos add a second ring and
            // more glints without changing the three arrival times.
            int combo=Mathf.Clamp(streak,0,3);
            Ring(pos,Color.white,128+combo*10);
            Emit(hud.flare,pos,Vector2.zero,color,.25f,202,-152);
            Emit(hud.flare,pos,Vector2.zero,Color.white,.16f,134,-108);
            if (combo>0)
                Emit(hud.ripple,pos,Vector2.zero,Sky,.26f,24,145,delay:.075f);
            for (int i=-1;i<=1;i++)
            {
                var drift=new Vector2(i*122,35+58*Mathf.Abs(i));
                Emit(hud.puff,pos,drift,Color.Lerp(color,Color.white,.84f),.32f,44,10,motion:Motion.Cloud);
            }
            int count=6+2*combo;
            for (int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(-1.67f,1.67f,(float)i/(count-1));
                var v=new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*Random.Range(215,350+combo*24);
                if (i%2==0)
                    Emit(hud.sparkle,pos,v,i%4==0?Color.white:Gold,.48f,Random.Range(24,39),-16,440,145);
                else
                    Emit(hud.streamer,pos,v,color,.52f,36,-11,470,Random.Range(-310,310),Motion.Ribbon);
            }
            var hop=new Vector2(Random.Range(-54,54),-448-26*combo);
            Emit(hud.confetti,pos,hop,Color.white,.54f,51+combo*4,-18,1200,Random.Range(-95,95),
                 Motion.Star,.035f);
        }

        public void Celebrate()
        {
            layer.SetAsLastSibling();
            for (int i=0;i<54;i++)
            {
                int side=i%2;
                var v=new Vector2((1-2*side)*Random.Range(88,355),Random.Range(-1270,-1040));
                bool ribbon=i%3!=0, star=i%6==0;
                var art=ribbon?hud.streamer:(star?hud.confetti:hud.sparkle);
                var motion=ribbon?Motion.Ribbon:(star?Motion.Star:Motion.Glint);
                Emit(art,new Vector2(900*side,580),v,ribbon?Candy[i%Candy.Length]:Color.white,
                     Random.Range(1.09f,1.38f),star?51:Random.Range(20,42),-9,1490,
                     Random.Range(-310,310),motion,i%9*.026f);
            }

            // Balloons stay in the two 75-unit margins beside the result card.
            if (!hud.balloon) return;
            for (int i=0;i<6;i++)
            {
                int wave=i/2;
                var pos=new Vector2(i%2==0?37.5f:862.5f,1200+wave*38);
                var speed=new Vector2(0,-393+wave*14);
                float delay=wave*.51f+i%2*.17f;
                float size=wave==1?46:56;
                Emit(hud.balloon,pos,speed,Color.white,2.85f,size,-6,-36,motion:Motion.Balloon,delay:delay);
            }
        }
    }
}
