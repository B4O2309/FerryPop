using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using static System.MathF;
using V = System.Numerics.Vector3;

// Render original toy cars using a small orthographic CPU renderer.
// Each sample intersects a signed-distance model, computes its normal and
// occlusion, and shades a studio light rig. No raster inputs or textures.
internal static class Program
{
    const string Codes = "RBYGPOT";
    public static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : "Assets/Resources/Art/Cars";
        Directory.CreateDirectory(dir);
        int w = args.Length > 1 ? int.Parse(args[1]) : 320, h=w*5/4;
        int spp = args.Length > 2 ? int.Parse(args[2]) : 3;
        foreach(char car in args.Length>3 ? args[3] : Codes)
        {
            var time=System.Diagnostics.Stopwatch.StartNew();
            var model=new Riviera(car);
            var pixels=new byte[w*h*4];
            Parallel.For(0,h,new ParallelOptions{MaxDegreeOfParallelism=8},y=>{
                for(int x=0;x<w;x++)
                {
                    var pixel=Vector4.Zero;
                    for(int a=0;a<spp;a++)
                    for(int b=0;b<spp;b++)
                        pixel+=model.Sample((x+(a+.5f)/spp)/w-.5f,.5f-(y+(b+.5f)/spp)/h);
                    int off=(y*w+x)*4;
                    if(pixel.W>0)
                    {
                        pixels[off]=Byte(pixel.X/pixel.W);
                        pixels[off+1]=Byte(pixel.Y/pixel.W);
                        pixels[off+2]=Byte(pixel.Z/pixel.W);
                        pixels[off+3]=Byte(pixel.W/(spp*spp));
                    }
                }
            });
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
                if((x==0||x==w-1||y==0||y==h-1) && pixels[(y*w+x)*4+3]!=0)
                    throw new InvalidOperationException($"{car} crosses the transparent border at ({x},{y}).");
            Png(Path.Combine(dir,car+".png"),w,h,pixels);
            Console.WriteLine($"{car} in {time.Elapsed.TotalSeconds:F2}s");
        }
    }

    static byte Byte(float f) => (byte)Math.Clamp(Round(255*f),0,255);

    // Straight-alpha, 8-bit sRGB. PNG chunks use big-endian lengths and CRC32.
    static void Png(string path,int w,int h,byte[] pixels)
    {
        using var file=File.Create(path);
        file.Write(new byte[]{137,80,78,71,13,10,26,10});
        var word=new byte[4];
        void Int(uint value) { BinaryPrimitives.WriteUInt32BigEndian(word,value);file.Write(word); }
        void Chunk(string name, byte[] raw)
        {
            Int((uint)raw.Length);
            var encoded=System.Text.Encoding.ASCII.GetBytes(name);
            file.Write(encoded);file.Write(raw);
            uint crc=0xffffffff;
            foreach(var buffer in new[]{encoded,raw})
                foreach(var octet in buffer)
                {
                    crc^=octet;
                    for(int bit=0;bit<8;bit++) crc=(crc>>1)^((crc&1)!=0?0xedb88320:0u);
                }
            Int(~crc);
        }
        byte[] header=new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(),w);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4),h);
        header[8]=8;header[9]=6;
        Chunk("IHDR",header);
        using var packed=new MemoryStream();
        using (var zip=new ZLibStream(packed,CompressionLevel.Optimal,true))
            for(int y=0;y<h;y++){zip.WriteByte(0);zip.Write(pixels.AsSpan(y*w*4,w*4));}
        Chunk("IDAT",packed.ToArray());
        Chunk("IEND",Array.Empty<byte>());
    }
}

readonly partial struct Riviera
{
    enum Surface { Body, Glass, Roof, Tire, Black, Chrome, Headlamp, Taillamp, Plate, Mirror, Spoiler, Bezel }
    readonly char code;
    readonly V deep, baseColor, sunlit;
    readonly float round, canopyW, canopyL, canopyY;
    static readonly V View=new(0,-.5070201f,.8619342f);
    static readonly V Up=new(0,.8619342f,.5070201f);
    static readonly V Key=V.Normalize(new V(-.52f,.51f,.76f));
    static readonly V White=V.One;
    static V Rgb(int value) => new V(value>>16,value>>8&255,value&255)/255;
    public Riviera(char code)
    {
        this.code=code;
        // Cherry coupe, blue rally, sunny city cab, lime SUV, violet bubble, tangerine sport.
        (int dark,int paint,int high,round,canopyW,canopyL,canopyY) = code switch {
            'R'=>(0x890b36,0xf41a3a,0xff5e51,.36f,.698f,.606f,-.423f),
            'B'=>(0x092686,0x005af7,0x21a8ff,.31f,.719f,.58f,-.401f),
            'Y'=>(0xd35b05,0xffbe04,0xffed44,.414f,.687f,.625f,-.402f),
            'G'=>(0x016345,0x14c445,0x8ff637,.287f,.728f,.661f,-.385f),
            'P'=>(0x5e1483,0x9630e7,0xde78ff,.444f,.671f,.61f,-.425f),
            'O'=>(0xb82805,0xff5d07,0xffa335,.32f,.701f,.583f,-.425f),
            _=>(0x026071,0x00c9ac,0x5bfff2,.32f,.702f,.638f,-.408f)
        };
        deep=Rgb(dark);baseColor=Rgb(paint);sunlit=Rgb(high);
    }

    static float Sat(float a)=>Math.Clamp(a,0,1);
    static float Sq(float a)=>a*a;
    static float Ramp(float a,float b,float v)
    {
        float u=Sat((v-a)/(b-a));return u*u*(3-2*u);
    }
    static float Box(float a,float b)=>Min(Max(a,b),0)+Sqrt(Sq(Max(a,0))+Sq(Max(b,0)));
    static float Rect(float x,float y,float w,float h,float corner)
        =>Box(Abs(x)-w+corner,Abs(y)-h+corner)-corner;
    static float Fillet(float a,float b,float r)=>Box(a+r,b+r)-r;
    static float Block(float x,float y,float z,float w,float l,float h,float corner,float bevel)
        =>Fillet(Rect(x,y,w,l,corner),Abs(z)-h,bevel);
    static float Merge(float a,float b,float k)=>Min(a,b)-.25f*k*Sq(Max(k-Abs(a-b),0)/k);
    static void Add(ref float closest,ref Surface mat,float distance,Surface material)
    {
        if(distance<closest){closest=distance;mat=material;}
    }

    // The local +Y axis points towards the bow. X is mirrored for bilateral features.
    float Scene(V p,out Surface mat)
    {
        float x=Abs(p.X),y=p.Y,z=p.Z;
        float nose=Max(y-.62f,0);
        float bodyW=1.018f-.054f*y*y-.22f*nose*nose+.044f*Sq(Max(-y-.22f,0));
        float arch=.090f*x*x+.024f*y*y;
        float body=Block(x,y-.018f,z-.486f+arch,bodyW,1.490f-.144f*x*x,.339f,round+.1f,.21f);
        mat=Surface.Body;
        if(z>.39f)
        {
            float wing=Block(x-.798f+.092f*y*y+.08f*nose*nose,y-.024f,z-.620f+.038f*y*y,.178f,1.253f,.188f,.244f,.160f);
            body=Merge(body,wing,.084f);
        }
        float d=body;
        if (z>.54f)
        {
            float roofZ=z+.181f*x*x+.142f*Sq(y-canopyY);
            float t=Sat((z-.664f)/.536f);
            float w=.898f-(.894f-canopyW+.056f)*t;
            float front=1.159f-(1.162f-canopyY-canopyL)*t-.335f*x*x-.28f*Sq(t-.5f);
            float rear=1.271f-(1.28f+canopyY-canopyL)*t-.293f*x*x-.26f*Sq(t-.5f);
            var glass=Fillet(Rect(x,y-(front-rear)*.5f,w,(front+rear)*.5f,round*.96f),Abs(z-.876f)-.286f,.083f);
            Add(ref d,ref mat,glass*.45f,Surface.Glass);
            float roof=Block(x,y-canopyY,roofZ-1.138f,canopyW-.105f*Sq(y-canopyY),canopyL,.177f,round*1.10f,.166f);
            Add(ref d,ref mat,roof,Surface.Roof);
        }
        if(z<1.21f)
        {
            if(x>.61f)
            {
                // Tires and rounded rear-view mirrors.
                float tire=Fillet(Abs(x-.891f)-.108f,Sqrt(Sq(Abs(y)-.873f)+Sq(z-.315f))-.309f,.077f);
                Add(ref d,ref mat,tire,Surface.Tire);
                if(Abs(y-.426f)<.48f)
                {
                    float mx=x-1.004f,my=y-.367f+.29f*mx;
                    Add(ref d,ref mat,Block(mx,my,z-.760f,.148f,.114f,.094f,.108f,.091f),Surface.Mirror);
                    Add(ref d,ref mat,Block(mx,my+.022f,z-.704f,.147f,.114f,.069f,.106f,.058f),Surface.Black);
                }
            }
            if(y>.87f)
            {
                float lx=x-.569f,ly=y-1.196f+.60f*lx;
                float lz=z-.634f+.17f*ly+.047f*lx;
                float lamp=Rect(lx,ly,.149f,.118f,.107f);
                Add(ref d,ref mat,Fillet(lamp-.047f,Abs(lz)-.158f,.073f),Surface.Bezel);
                Add(ref d,ref mat,Fillet(lamp-.015f,Abs(lz-.015f)-.145f,.046f),Surface.Chrome);
                Add(ref d,ref mat,Fillet(lamp,Abs(lz-.035f)-.141f,.065f),Surface.Headlamp);
            }
            if(y<-.69f)
            {
                float aft=y+1.457f-.13f*x*x;
                if(x>.431f) aft-=.81f*Sq(x-.431f);
                float lightZ=z-.549f-.112f*(x-.62f);
                float lamp=Rect(x-.597f,lightZ,.203f,.105f,.097f);
                Add(ref d,ref mat,Fillet(lamp-.022f,Abs(aft+.013f)-.064f,.043f)*.83f,Surface.Black);
                Add(ref d,ref mat,Fillet(lamp-.007f,Abs(aft+.039f)-.054f,.046f)*.83f,Surface.Taillamp);
                float plate=Rect(x,z-.482f,.214f,.104f,.045f);
                Add(ref d,ref mat,Fillet(plate-.029f,Abs(aft)-.048f,.031f),Surface.Black);
                Add(ref d,ref mat,Fillet(plate,Abs(aft+.027f)-.044f,.024f),Surface.Plate);
                Add(ref d,ref mat,Block(x,aft+.001f,z-.245f+.021f*x*x,.753f,.081f,.073f,.066f,.051f),Surface.Chrome);
                if(code=='O'||code=='B')
                {
                    Add(ref d,ref mat,Block(x,y+1.39f-.11f*x*x,z-.824f,.798f,.078f,.061f,.076f,.055f),Surface.Spoiler);
                    Add(ref d,ref mat,Block(x-.486f,y+1.38f,z-.741f,.075f,.062f,.076f,.042f,.026f),Surface.Black);
                }
            }
        }
        return d;
    }
    float D(V p)=>Scene(p,out _);
    V Normal(V p)
    {
        V x=V.UnitX*.002f,y=V.UnitY*.002f,z=V.UnitZ*.002f;
        return V.Normalize(new V(D(p+x)-D(p-x),D(p+y)-D(p-y),D(p+z)-D(p-z)));
    }

    public Vector4 Sample(float sx,float sy)
    {
        var screen=V.UnitX*(sx*2.395f)+Up*(sy*2.99375f+.181f);
        V p=screen+View*((1.54f-screen.Z)/View.Z);
        for (int i=0;i<70 && p.Z>=0;i++)
        {
            float d=Scene(p,out Surface mat);
            if(d<.00055f)
            {
                V normal=Normal(p);
                var color=Shade(p,normal,mat);
                return new Vector4(V.Clamp(color,V.Zero,V.One),1);
            }
            p-=View*(d*.69f);
        }
        // Shadow catcher. Falloff outside the vehicle uses its underside and four contact patches.
        V ground=screen-View*(screen.Z/View.Z);
        float floor=Rect(ground.X-.046f,ground.Y+.053f,.903f,1.355f-.089f*Sq(ground.X),.428f);
        float patch=Rect(Abs(ground.X)-.878f,Abs(ground.Y)-.862f,.100f,.23f,.080f);
        float a=.55f*Ramp(.30f,-.065f,floor)+.39f*Ramp(.085f,-.04f,patch);
        a*=Ramp(.496f,.437f,Max(Abs(sx),Abs(sy)));
        return new Vector4(Rgb(0x102547)*a,a);
    }
}
