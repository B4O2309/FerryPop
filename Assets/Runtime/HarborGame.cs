using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed class HarborGame : MonoBehaviour
    {
        const float ActionsY = 1450;
        enum ScreenMode { Play, Select, Won, Lost }
        ScreenMode mode;
        Ui ui;
        HarborAudio sound;
        LevelData[] levels;
        int current, page, total, streak, displayed;
        Puzzle puzzle;
        Yard yard;
        Spray fx;
        RectTransform world, surface, modal, actionUndo, actionHint, actionRestart;
        Text heading, count, note, popup;
        Image progress, notePanel;
        RawImage speaker;
        float messageUntil, nextShimmer, lastMatch;
        bool animating;
        readonly Queue<Move> pending = new Queue<Move>();
        static readonly Color Aqua = Hex("2debba"), Sea = Hex("0b6595"), Coral = Hex("ee4e48");
        LevelData Level => levels[current];
        static string WinKey(int id) => "ferrypop.done." + id;

        void Awake()
        {
            Application.targetFrameRate = 60;
            AudioListener.volume=1;
            levels=Catalog.Load();
            sound=new HarborAudio(gameObject);
            ui=new Ui(transform);
            ui.Picture(ui.Root,"Water",450,800,900,1600);
            surface=Group(ui.Root,"Play area");
            BuildHud();
            fx=new Spray(ui,Group(ui.Root,"Spray"));
            Load(0);
        }

        void BuildHud()
        {
            var hud=Group(ui.Root,"HUD");
            ui.Picture(hud,"Levels",87,81,119,126);
            speaker=ui.Picture(hud,sound.Enabled?"Sound":"Mute",813,81,119,126);
            heading=ui.Label(hud,"",450,53,575,51,Color.white,true);
            ui.Box(hud,450,115,424,51,Navy,26);
            ui.Box(hud,450,115,408,36,Sea,18);
            progress=ui.Box(hud,252,115,0,35,Aqua,18);
            count=ui.Label(hud,"",450,115,350,32,Color.white,true);
            notePanel=ui.Box(hud,450,1338,710,74,Navy,37);
            note=ui.Label(hud,"",450,1338,680,33,Color.white,false,false);
            actionUndo=ActionIcon(hud,204,"Undo","Hoàn tác");
            actionHint=ActionIcon(hud,450,"Hint","Gợi ý");
            actionRestart=ActionIcon(hud,696,"Restart","Chơi lại");
            popup=ui.Label(hud,"",450,450,610,55,Gold,true);
            popup.enabled=false;
        }
        RectTransform ActionIcon(Transform parent, float x, string name, string title)
        {
            var group=Group(parent,name,x,ActionsY);
            ui.Picture(group,name,0,0,134,142);
            ui.Label(group,title,0,106,210,34,Color.white,true);
            return group;
        }
        void Load(int index)
        {
            current=index;
            puzzle=new Puzzle(Level);
            total=puzzle.Remaining;
            Redraw();
            Debug.Log($"[Ferry Pop] Ready {Level.id}");
        }
        void Redraw()
        {
            StopAllCoroutines();
            animating=false;
            pending.Clear();
            fx.Clear();
            Close();
            if (world) Destroy(world.gameObject);
            world=Group(surface,"Level "+Level.id);
            yard=new Yard(ui,puzzle,world,fx,sound);
            heading.text=$"Màn {Level.id}  ·  {Level.title}";
            messageUntil=streak=0;
            popup.enabled=false;
            Scale(actionUndo,1); Scale(actionHint,1); Scale(actionRestart,1);
            UpdateProgress(total-puzzle.Remaining-puzzle.Tray.Length);
            DefaultNote();
            if (puzzle.Status==GameStatus.Lost) Finish(false);
        }
        void UpdateProgress(int cleared)
        {
            displayed=cleared;
            count.text=$"{cleared} / {total} xe";
            float width=406f*cleared/total;
            progress.enabled=width>0;
            progress.rectTransform.sizeDelta=new Vector2(width,35);
            Pos(progress.rectTransform,247+width/2,115);
        }
        void DefaultNote()
        {
            bool warning=puzzle.Tray.Length==6;
            notePanel.color=warning?Coral:Navy;
            note.text=warning?"Còn 1 chỗ! Cần ghép bộ ba ngay.":
                puzzle.Turns==0 && !string.IsNullOrEmpty(Level.tip)?Level.tip:
                puzzle.Turns<3 && current==0?"Ghép 3 xe cùng màu để giải phóng chỗ.":
                $"Trên phà có {puzzle.Tray.Length} / 7 xe. Ghép 3 xe cùng màu.";
        }
        void Message(string text, bool warn=false)
        {
            notePanel.color=warn?Coral:Sea;
            note.text=text;
            messageUntil=Time.time+2.25f;
        }
        void Update()
        {
            float time=Time.time;
            fx.Tick(Time.deltaTime);
            if (time>nextShimmer && mode==ScreenMode.Play)
            {
                nextShimmer=time+.32f;
                fx.Twinkle(Random.value<.5f?Random.Range(10,155):Random.Range(745,890),
                    Random.value<.5f?Random.Range(165,220):Random.Range(1330,1540));
            }
            yard.Tick(time);
            if (messageUntil>0 && time>=messageUntil) { messageUntil=0; DefaultNote(); }
            if (Input.touchCount>0)
            {
                for (int i=0;i<Input.touchCount;i++)
                {
                    var touch=Input.GetTouch(i);
                    if (touch.phase==TouchPhase.Began) Tap(ToBoard(touch.position));
                }
            }
            else if (Input.GetMouseButtonDown(0)) Tap(ToBoard(Input.mousePosition));
            if (Input.GetKeyDown(KeyCode.R)) Load(current);
            else if (Input.GetKeyDown(KeyCode.Escape) && mode==ScreenMode.Select) Close();
            else if (mode==ScreenMode.Play)
            {
                if (Input.GetKeyDown(KeyCode.Z)) Undo();
                if (Input.GetKeyDown(KeyCode.H)) Hint();
            }
        }
        static Vector2 ToBoard(Vector2 point)
        {
            float s=Mathf.Min(Screen.width/900f,Screen.height/1600f);
            return new Vector2(450+(point.x-Screen.width*.5f)/s,800-(point.y-Screen.height*.5f)/s);
        }
        static bool Hit(Vector2 p,float x,float y,float w,float h) =>
            Mathf.Abs(p.x-x)<=w*.5f && Mathf.Abs(p.y-y)<=h*.5f;
        void Tap(Vector2 p)
        {
            if (mode!=ScreenMode.Play) { DialogTap(p); return; }
            if (Hit(p,813,81,145,158))
            {
                sound.Toggle();
                speaker.texture=ui.Texture(sound.Enabled?"Sound":"Mute");
                return;
            }
            if (Hit(p,696,1490,211,208)) { sound.Play("click"); Load(current); StartCoroutine(Bounce(actionRestart)); return; }
            if (Hit(p,204,1490,211,208)) { Undo(); return; }
            if (Hit(p,450,1490,211,208)) { Hint(); return; }
            if (Hit(p,87,81,145,158))
            {
                sound.Play("click");
                if (animating)
                {
                    if (puzzle.Status!=GameStatus.Playing) return;
                    Redraw();
                }
                SelectPage(current/5);
                return;
            }
            if (puzzle.Status!=GameStatus.Playing) return;
            int cell=yard.Index(p);
            if (cell<0 || puzzle[cell]=='.') return;
            if (!puzzle.TryMove(cell,out var move))
            {
                sound.Play("block");
                Message(puzzle[cell]=='#'?"Thùng hàng cố định. Hãy đi vòng.":"Xe bị chắn. Cần một đường trống lên phà.",true);
                StartCoroutine(yard.Block(cell));
                return;
            }
            sound.Play("tap");
            yard.Reserve(move);
            pending.Enqueue(move);
            messageUntil=0;
            DefaultNote();
            if (!animating) StartCoroutine(Drain());
        }
        IEnumerator Drain()
        {
            animating=true;
            while (pending.Count>0)
            {
                var move=pending.Dequeue();
                if (move.Matched)
                {
                    streak=Time.time-lastMatch<3.2f ? streak+1 : 1;
                    lastMatch=Time.time;
                }
                yield return yard.Sail(move,streak-1,pending.Count);
                if (move.Matched)
                {
                    UpdateProgress(displayed+3);
                    StartCoroutine(Toast(streak>1?$"Liên tiếp ×{streak}":"Đủ bộ!"));
                }
            }
            if (puzzle.Status!=GameStatus.Playing)
            {
                yield return new WaitForSeconds(.24f);
                Finish(puzzle.Status==GameStatus.Won);
            }
            animating=false;
        }
        IEnumerator Toast(string message)
        {
            popup.enabled=true;
            popup.text=message;
            for (float t=0;t<1;t+=Time.deltaTime/.53f)
            {
                Pos(popup.rectTransform,450,471-t*70);
                Scale(popup.rectTransform,.86f+.22f*Mathf.Sin(t*Mathf.PI));
                popup.color=new Color(1,.93f,.25f,Mathf.Clamp01(3-3*t));
                yield return null;
            }
            popup.enabled=false;
        }
        static IEnumerator Bounce(RectTransform item)
        {
            for (float t=0;t<1;t+=Time.deltaTime/.2f)
            {
                Scale(item,1-.12f*Mathf.Sin(t*2*Mathf.PI)*(1-t));
                yield return null;
            }
            Scale(item,1);
        }
        void Undo()
        {
            if (!puzzle.Undo())
            {
                sound.Play("block");
                Message("Bạn chưa đưa xe nào lên phà.");
                return;
            }
            sound.Play("undo");
            Redraw();
            StartCoroutine(Bounce(actionUndo));
            Message("Đã đưa xe trở lại bến.");
        }
        void Hint()
        {
            if (puzzle.Status!=GameStatus.Playing) return;
            StartCoroutine(Bounce(actionHint));
            var answer=Solver.Solve(puzzle);
            sound.Play("hint");
            if (answer.Moves==null)
                Message(answer.Exhausted?"Chưa tìm kịp đường đi. Thử hoàn tác.":"Không còn cách thắng. Hãy hoàn tác.",true);
            else
            {
                yard.Hint(answer.Moves[0]);
                Message("Chạm xe có viền vàng để đi tiếp.");
            }
        }

        // Dialog actions are routed separately so touches never pass through to a car.
        void Close()
        {
            if (modal) Destroy(modal.gameObject);
            modal=null;
            mode=ScreenMode.Play;
        }
        RectTransform Window(float height)
        {
            modal=Group(ui.Root,"Dialog");
            ui.Box(modal,450,800,940,1650,new Color(.025f,.106f,.234f,.72f));
            var card=Group(modal,"Card",450,800);
            ui.Box(card,0,14,736,height,Navy,65);
            ui.Box(card,0,0,730,height,Color.white,65);
            ui.Box(card,0,0,700,height-30,Hex("e5f7ff"),54);
            StartCoroutine(Bounce(card));
            return card;
        }
        void Button(RectTransform parent, string value, float x, float y, float w, Color fill)
        {
            ui.Box(parent,x,y+8,w,102,Navy,42);
            ui.Box(parent,x,y,w,100,fill,42);
            ui.Label(parent,value,x,y,w-30,40,Color.white,true);
        }
        void SelectPage(int index)
        {
            Close();
            page=index;
            mode=ScreenMode.Select;
            var card=Window(950);
            ui.Label(card,"Chọn bến",0,-369,500,62,Navy);
            ui.Picture(card,"Close",299,-411,102,109);
            for (int j=0;j<5 && page*5+j<levels.Length;j++)
            {
                int i=page*5+j;
                var level=levels[i];
                float y=-236+j*126;
                ui.Box(card,0,y+7,600,106,Hex("1372a8"),36);
                ui.Box(card,0,y,600,106,i==current?Hex("ffae18"):Hex("1ab1e6"),36);
                ui.Label(card,$"{level.id}  ·  {level.title}",-17,y,464,40,Color.white,true);
                if (PlayerPrefs.GetInt(WinKey(level.id),0)!=0) ui.Picture(card,"Star",239,y,75,75);
            }
            if (page>0) Button(card,"Trước",-152,385,262,Sea);
            if ((page+1)*5<levels.Length) Button(card,"Sau",152,385,262,Sea);
            if (levels.Length<=5) ui.Label(card,"FERRY POP",0,382,420,36,Sea);
        }
        void Finish(bool won)
        {
            Debug.Log($"[Ferry Pop] {puzzle.Status} {Level.id} in {puzzle.Turns} taps");
            mode=won?ScreenMode.Won:ScreenMode.Lost;
            bool last=current==levels.Length-1;
            if (won)
            {
                PlayerPrefs.SetInt(WinKey(Level.id),1);
                PlayerPrefs.Save();
            }
            sound.Play(won?"win":"lose");
            var card=Window(700);
            if (won)
            {
                fx.Celebrate();
                yard.Depart();
                for (int i=-1;i<=1;i++)
                {
                    float s=i==0?194:138;
                    var star=ui.Picture(card,"Star",i*160,-307+Mathf.Abs(i)*38,s,s);
                    star.rectTransform.localEulerAngles=new Vector3(0,0,-i*15);
                    StartCoroutine(Reward(star.rectTransform,i+1));
                }
            }
            else ui.Picture(card,"R",0,-300,165,206);
            ui.Label(card,won?(last?"Hết chuyến!":"Phà rời bến!"):"Kẹt bến!",0,-141,664,68,Navy);
            string detail=won?$"{Level.title}  ·  Đã ghép {total/3} bộ xe":
                puzzle.Tray.Length>=7?"Phà đã đầy cả 7 chỗ.":"Không còn đường lên phà.";
            ui.Label(card,detail,0,-48,628,37,Sea,false,false);
            Button(card,won?(last?"Chọn bến":"Màn tiếp theo"):"Hoàn tác",0,87,574,Hex("12bd92"));
            Button(card,"Chơi lại",0,228,358,Hex("139fe0"));
        }
        IEnumerator Reward(RectTransform star,int number)
        {
            Scale(star,0);
            yield return new WaitForSeconds(.09f+number*.12f);
            if (!star) yield break;
            for (float t=0;t<1;t+=Time.deltaTime/.34f)
            {
                if (!star) yield break;
                float u=t-1;
                Scale(star,1+u*u*(3.3f*u+2.3f));
                yield return null;
            }
            if (star) Scale(star,1);
        }
        void DialogTap(Vector2 p)
        {
            if (mode==ScreenMode.Select)
            {
                if (Hit(p,749,389,130,130) || !Hit(p,450,800,740,950)) { sound.Play("click"); Close(); return; }
                for (int j=0;j<5 && page*5+j<levels.Length;j++)
                    if (Hit(p,450,564+j*126,604,115))
                    { sound.Play("click"); Load(page*5+j); return; }
                if (page>0 && Hit(p,298,1185,265,112)) SelectPage(page-1);
                else if ((page+1)*5<levels.Length && Hit(p,602,1185,265,112)) SelectPage(page+1);
            }
            else if (Hit(p,450,1028,375,120)) { sound.Play("click"); Load(current); }
            else if (Hit(p,450,887,585,120))
            {
                if (mode==ScreenMode.Lost) { Undo(); return; }
                sound.Play("click");
                if (current+1<levels.Length) Load(current+1);
                else { Load(0); SelectPage(0); }
            }
        }
    }
}
