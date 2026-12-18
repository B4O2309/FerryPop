using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;
using static FerryPop.HarborStyle;

namespace FerryPop
{
    // Splash and Home share the same camera framing. Only the controls change.
    internal sealed class LaunchArt
    {
        readonly RectTransform ship, port, starboard, balloon, cloud;
        readonly RectTransform[] lights=new RectTransform[5];
        readonly Vector2[] places = {new(90,402),new(746,485),new(810,950),new(214,980),new(48,812)};

        public static RawImage Paint(Transform parent,string asset,float x,float y,float w,float h)
        {
            var image=Group(parent,asset,x,y,w,h).gameObject.AddComponent<RawImage>();
            Face(image,asset);
            return image;
        }

        public LaunchArt(RectTransform root,Font font)
        {
            Paint(root,"Sky",450,800,900,1600);
            balloon=Paint(root,"Balloon",100,565,113,113).rectTransform;
            cloud=Paint(root,"CloudBar",450,1260,1290,635).rectTransform;
            Paint(root,"CloudBar",450,1435,1210,478);
            Paint(root,"Wordmark",450,264,608,340);
            Paint(root,"SignalBanner",450,467,419,95);
            var name=Label(root,"Port","CẢNG MÂY",font,450,452,273,65,39,"FFF9E3");
            Emboss(name,"A11B38",3);
            ship=Group(root,"Flying ferry",450,800,820,610);
            Paint(ship,"SkyshipHull",0,0,820,610);
            port=Paint(ship,"SkyshipFan",77.38f-410,312-305,154,154).rectTransform;
            starboard=Paint(ship,"SkyshipFan",685.64f-410,370-305,212,212).rectTransform;
            Scale(ship,.885f);
            for(int i=0;i<lights.Length;i++)
                lights[i]=Paint(root,"Spark",places[i].x,places[i].y,33,40).rectTransform;
            Tick();
        }

        public void Tick()
        {
            float t=Time.unscaledTime;
            Pos(ship,450+6*Mathf.Sin(1.36f*t),788+14*Mathf.Sin(2*t));
            ship.localRotation=Quaternion.Euler(0,0,1.65f*Mathf.Sin(1.58f*t));
            port.localRotation=Quaternion.Euler(0,0,11+211*t);
            starboard.localRotation=Quaternion.Euler(0,0,-21-245*t);
            Pos(balloon,93+17*Mathf.Sin(.8f*t),554+31*Mathf.Cos(1.13f*t));
            Pos(cloud,450+48*Mathf.Sin(.41f*t),1260+10*Mathf.Cos(.81f*t));
            for(int i=0;i<lights.Length;i++)
                Scale(lights[i],Mathf.Max(0,Mathf.Sin(i*2.4f+3.1f*t)));
        }
    }
}
