using System.Numerics;
using static System.MathF;
using V = System.Numerics.Vector3;

readonly partial struct Riviera
{
    float Occlusion(V p,V n)
    {
        float ao=0;
        for(int i=0;i<4;i++)
        {
            float h=.028f*(1<<i);
            ao+=Sat((h-D(p+n*h))/h);
        }
        return 1-.130f*ao;
    }

    // Softbox reflection in a virtual photographic studio.
    static float Softbox(V r,V center,V basis,float w,float h,float blur)
    {
        var normal=V.Normalize(center);
        float face=V.Dot(normal,r);
        if(face<=.15f)return 0;
        var right=V.Normalize(V.Cross(basis,normal));
        float x=V.Dot(r,right)/face,y=V.Dot(r,V.Cross(normal,right))/face;
        return Ramp(blur,-blur,Rect(x,y,w,h,Min(.065f,.62f*Min(w,h))));
    }

    static float Badge(float x,float y,char code)
    {
        x=Abs(x);
        switch(code)
        {
            case 'R':
                y=-y+.029f;
                if(x-y>.19f) return Sqrt(Sq(x-.11f)+Sq(y+.080f))-.14f;
                return Min((x+y-.228f)*.7071f,Sqrt(Sq(x-.11f)+Sq(y+.080f))-.14f);
            case 'B':return (x+Abs(y)-.268f)*.7071f;
            case 'G':return Min(Rect(x,y,.079f,.237f,.03f),Rect(x,y,.237f,.079f,.03f));
            case 'P':return Abs(Sqrt(x*x+y*y)-.176f)-.064f;
            case 'O':return Max(-y-.168f,(y+1.73205f*x-.294f)*.5f);
            case 'Y':
                float angle=Atan2(x,y);
                float sector=angle-Round(angle/(PI*.4f))*PI*.4f;
                float radius=Sqrt(x*x+y*y);
                return (radius*Cos(sector)+1.805f*Abs(radius*Sin(sector))-.298f)*.48f;
            default:return Rect(x,y,.209f,.209f,.043f);
        }
    }

    V Shade(V p,V n,Surface mat)
    {
        float x=p.X,y=p.Y,z=p.Z;
        float ndl=V.Dot(Key,n);
        float nv=Sat(V.Dot(n,View));
        V r=V.Reflect(-View,n);
        float ao=Occlusion(p,n);
        float key=Sat(.19f+.68f*ndl+.08f*n.Z-.107f*x+.110f*y);
        float rim=Pow(1-nv,3.2f);
        float broad=Softbox(r,new V(-.75f,.53f,.99f),new V(.13f,0,1),.4f,.22f,.31f);
        float glint=Softbox(r,new V(-.61f,.6f,.81f),new V(.07f,0,1),.37f,.082f,.046f);
        float strip=Softbox(r,new V(-1,.03f,.36f),V.UnitZ,.82f,.099f,.095f);
        float kicker=Softbox(r,new V(1,.28f,.55f),V.UnitZ,.71f,.093f,.11f);
        float bar=Softbox(r,new V(.1f,.99f,.21f),V.UnitZ,.92f,.084f,.092f);
        float spec=.23f*broad+.55f*glint+.47f*strip+.35f*kicker+.52f*bar;
        spec+=.28f*Softbox(r,new V(-.61f,-.34f,.94f),V.UnitZ,.28f,.059f,.085f);
        V reflected=Rgb(0xfff9ea)*spec+Rgb(0xafeaff)*(.35f*rim);
        V color=V.Lerp(deep,baseColor,Sat(key*1.7f+.16f));
        color=V.Lerp(color,sunlit,Sat((key-.52f)*1.72f));
        color*=.86f+.14f*Sat(n.Z+n.Y)-.045f*n.X;
        color+=reflected;
        if(mat==Surface.Body && y>.58f && n.Z>.18f)
        {
            float seam=Rect(x,y-.847f+.105f*x*x,.409f,.51f,.174f);
            color*=1-.24f*Ramp(.019f,.003f,Abs(seam));
            color+=.095f*White*Ramp(.02f,.005f,Abs(seam+.015f));
        }
        if (mat==Surface.Roof && n.Z>.83f)
        {
            float py=(y-canopyY)*.88f;
            float badge=Badge(x,py,code);
            float shadow=Badge(x+.001f,py+.029f,code);
            float emboss=Ramp(.032f,-.005f,shadow);
            color=V.Lerp(color,deep*.70f,emboss*.84f);
            color=V.Lerp(color,deep*.75f,Ramp(.020f,.010f,badge)*.59f);
            color=V.Lerp(color,Rgb(0xfffdeb),Ramp(.004f,-.003f,badge));
        }
        if(mat==Surface.Glass)
        {
            float shade=Sat(.16f+.61f*r.Z+.29f*r.Y+.35f*(y+.08f)-.14f*x);
            float side=Sat((Abs(x)-.618f)*7);
            color=V.Lerp(Rgb(0x101632),Rgb(0x265380),shade);
            color+=Rgb(0x5bdbff)*Ramp(.55f,1f,shade)*.36f;
            float back=Ramp(-.883f,-1.08f,y-.27f*x*x)*Ramp(.718f,.568f,Abs(x));
            color+=Rgb(0x5bdbff)*Ramp(-1.25f,-.985f,y-.23f*x*x)*back*.51f;
            color+=Rgb(0x94e9ff)*Ramp(.127f,.018f,Abs(x-.49f*y-.15f))*back*.095f;
            float stripe=Ramp(.015f,-.015f,Abs(x-.39f*y+.48f)-.125f);
            float slim=Ramp(.015f,-.015f,Abs(x-.39f*y+.692f)-.038f);
            float front=Ramp(.048f,.35f,y)*Ramp(.72f,.59f,Abs(x));
            color+=Rgb(0xbdfbff)*(.21f*stripe+.14f*slim)*front;
            color+=reflected*.82f;
            color+=Rgb(0x82beff)*side*(.32f*Ramp(.778f,.915f,z));
            color*=.62f+.38f*Ramp(.72f,.842f,p.Z);
            float post=Abs(y+.384f-.37f*(1.16f-z));
            float jamb=Min(Abs(y-.169f-1.31f*(1.155f-z)),Abs(y+.919f+.30f*(1.155f-z)));
            float divider=Min(post-.037f,jamb-.056f);
            color=V.Lerp(color,V.Lerp(deep,baseColor,.71f)+reflected,
                Ramp(.014f,-.002f,divider)*side);
            color+=Rgb(0xb0efff)*Ramp(.021f,.005f,Abs(divider))*side*.38f;
            float chrome=Ramp(.022f,.004f,Abs(z-.825f+.078f*x*x));
            color+=Rgb(0xbdeeff)*chrome*(front*.57f+.26f*back+.24f*side);
        }
        if(mat==Surface.Tire)
            color=V.Lerp(Rgb(0x10162b),Rgb(0x36415a),Sat(.16f+.62f*n.Z+.135f*ndl));
        if(mat==Surface.Black)color=Rgb(0x182441)*(.72f+.42f*n.Z)+reflected*.21f;
        if(mat==Surface.Chrome)
            color=V.Lerp(Rgb(0x375076),Rgb(0xe6f9ff),Sat(.26f+n.Z+.24f*ndl))+reflected;
        if(mat==Surface.Bezel)color=V.Lerp(deep,baseColor,.52f)+reflected*.76f;
        if(mat==Surface.Headlamp)color=V.Lerp(Rgb(0xffbb51),Rgb(0xfffee7),Sat(.08f+.98f*n.Z));
        if(mat==Surface.Taillamp)
        {
            float inner=Rect(Abs(x)-.588f,z-.546f-.112f*(Abs(x)-.62f),.137f,.034f,.033f);
            color=V.Lerp(Rgb(0x9d0733),Rgb(0xff243a),Sat(n.Z+.25f))+reflected*.84f;
            color=V.Lerp(color,Rgb(0xffeabd),Ramp(.006f,-.007f,inner));
        }
        if(mat==Surface.Plate)
        {
            color=Rgb(0xe3f3ff)*(.84f+.2f*key);
            float slit=Rect(x,z-.481f,.12f,.023f,.02f);
            color=V.Lerp(color,Rgb(0x2e4c71),Ramp(.004f,-.004f,slit));
        }
        return color*ao;
    }
}
