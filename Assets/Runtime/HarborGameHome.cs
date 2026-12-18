using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;
using static FerryPop.HarborStyle;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        LaunchArt sky;
        RectTransform home, sail, ports, rules, homeAudio, menuHome;
        RectTransform helpClose, helpPlay, helpPractice;
        Text playTitle, playLevel, homeStars;
        bool parkedGame;
        int practiceLevel;
        bool AtHome => home && home.gameObject.activeSelf;

        int FirstUncleared(out int stars)
        {
            stars=0;
            int next=-1;
            for(int i=0;i<levels.Length;i++)
            {
                if(campaign.Cleared(WinKey(levels[i]))) stars++;
                else if(next<0) next=i;
            }
            return Mathf.Max(next,0);
        }

        RectTransform HomeKey(Transform parent,string asset,float x,float y,float w,
            float h,string caption,int size)
        {
            var key=Art(parent,asset,x,y,w,h).rectTransform;
            bool blue=asset=="Calling";
            var title=Label(key,"Action",caption,heading.font,0,-6,w-44,h*.76f,size,
                blue ? "FFFFFF" : HudInk);
            if(blue) Emboss(title,"124088",3);
            return key;
        }

        void BuildHome()
        {
            home=Group(hud.origin,"Home");
            sky=new LaunchArt(home,heading.font);
            homeAudio=Art(home,"Sound",824,78,107,107).rectTransform;
            var meter=Panel(home,"Completed",104,78,154,62,31,"123E80",.86f);
            Art(meter.transform,"Star",-55,-3,76,76);
            homeStars=Label(meter.transform,"Count","",heading.font,21,0,101,55,31,"FFFFFF");

            sail=Art(home,"Sail",450,1190,650,205).rectTransform;
            playTitle=Label(sail,"Play","",heading.font,0,-37,539,88,60,"FFFFFF");
            Emboss(playTitle,"006077",4);
            playLevel=Label(sail,"Destination","",heading.font,0,23,530,52,31,"F4FFFF");
            Emboss(playLevel,"006677",2);
            ports=HomeKey(home,"Calling",289,1374,321,129,"Chọn bến",38);
            rules=HomeKey(home,"Return",611,1374,321,129,"Cách chơi",38);
        }

        void ShowHome(bool resume)
        {
            CancelPress();
            StopAllCoroutines();
            Close();
            fx.Clear();
            if(!home) BuildHome();
            parkedGame=resume && puzzle!=null && puzzle.Status==GameStatus.Playing;
            if(!parkedGame)
            {
                ResetPrize();
                animating=false;
                ClearLesson();
                if(world) Destroy(world.gameObject);
                yard=null;
                practiceLevel=0;
            }
            int next=FirstUncleared(out int done);
            if(!parkedGame) current=next;
            playTitle.text=parkedGame ? "Tiếp tục" : done==levels.Length ? "Chơi lại" :
                done==0 ? "Chơi ngay" : "Tiếp tục";
            playLevel.text=$"Màn {Level.id:00}  ·  {Level.title}";
            homeStars.text=$"{done}/{levels.Length}";
            homeAudio.GetComponent<RawImage>().texture=sound.Enabled ? hud.audible : hud.muted;
            home.gameObject.SetActive(true);
            home.SetAsLastSibling();
            mode=ScreenMode.Home;
            Scale(sail,1);
            StartCoroutine(Bounce(sail));
            Debug.Log("[Ferry Pop] Home");
        }

        void StartSailing()
        {
            sound.Play("click");
            if(!parkedGame) { Load(current); return; }
            home.gameObject.SetActive(false);
            parkedGame=false;
            Close();
            DefaultNote();
            PaintLesson();
        }

        void HomeTap(Vector2 p)
        {
            if(Hit(p,homeAudio))
            {
                sound.Toggle();
                SetSpeakerIcon();
                homeAudio.GetComponent<RawImage>().texture=sound.Enabled ? hud.audible : hud.muted;
                StartCoroutine(Bounce(homeAudio));
            }
            else if(Hit(p,sail)) StartSailing();
            else if(Hit(p,ports))
            {
                sound.Play("click");
                SelectPage(current/hud.picker.PageSize);
            }
            else if(Hit(p,rules))
            {
                sound.Play("click");
                ShowRules();
            }
        }

        void ShowRules()
        {
            mode=ScreenMode.Help;
            modal=Group(hud.origin,"Rules");
            Panel(modal,"Backdrop",450,800,920,1640,0,"071943",.70f);
            var body=Group(modal,"Guide",450,800,724,1012);
            body.gameObject.AddComponent<RawImage>();
            var title=Label(body,"Title","",heading.font,0,0,532,97,58,"FFFFFF");
            Sheet(body,800,1012,title,"Cách chơi","PilotWings");
            helpClose=Art(body,"Close",309,-456,104,104).rectTransform;

            void Line(string name,string text,float y,int size,string color)
                => Label(body,name,text,heading.font,0,y,583,82,size,color);
            Line("Goal","Dọn hết xe để thắng",-317,43,HudInk);
            Line("Tap","Chạm xe có lối ra để lên phà. Giữ xe để xem đường đi.",-236,31,TicketMuted);
            Example(body,"BYBB",0,-119,105,79);
            Line("Triple","Ba xe cùng màu tự ghép bộ.",-23,38,HudInk);
            Line("Order","Xe vàng có thể lên xen giữa. Ba xe xanh vẫn ghép, xe vàng ở lại.",57,30,TicketMuted);
            Line("Capacity","Nếu ghép xong mà phà vẫn đầy, bạn sẽ kẹt bến.",166,30,TicketMuted);
            helpPlay=HomeKey(body,"Sail",0,288,606,123,parkedGame?"Tiếp tục":"Đã hiểu",40);
            var action=helpPlay.GetComponentInChildren<Text>();
            action.color=Color.white;
            Emboss(action,"006579",3);
            helpPractice=HomeKey(body,"Return",0,401,518,98,"Thử từ màn 1",33);
            StartCoroutine(Bounce(body));
        }

        void HelpTap(Vector2 p)
        {
            if(Hit(p,helpPractice))
            {
                sound.Play("click");
                practiceLevel=1;
                Load(0);
            }
            else if(Hit(p,helpPlay))
            {
                Close();
                StartSailing();
            }
            else if(Hit(p,helpClose))
            {
                sound.Play("click");
                Close();
            }
        }
    }
}
