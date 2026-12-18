using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed partial class HarborGame : MonoBehaviour
    {
        [SerializeField] HarborHud hud;
        LevelPicker picker;
        ResultView results;
        bool testing;
        enum ScreenMode { Play, Select, Won, Lost }
        ScreenMode mode;
        HarborAudio sound;
        LevelData[] levels;
        int current, page, total, streak, displayed;
        Puzzle puzzle;
        Yard yard;
        readonly DeckRim deckRim = new DeckRim();
        Spray fx;
        RectTransform world, surface, modal, actionUndo, actionHint, actionRestart;
        Text heading, count, note, popup;
        RawImage progress, notePanel;
        float progressWidth;
        RawImage speaker;
        float messageUntil, nextShimmer, lastMatch;
        bool animating;
        const int MousePointer = -1;
        // Negative source IDs belong to the reserve. Keep "no touch" distinct.
        const int NoCell=int.MinValue;
        int pressedCell=NoCell, pointer;
        readonly Queue<Move> pending = new Queue<Move>();
        LevelData Level => levels[current];
        // Keep stars across cosmetic edits, but not when a designer replaces the puzzle.
        internal static string WinKey(LevelData level)
        {
            var mask=level.border?.mask;
            string board=level.trayCapacity+"|"+string.Join("/",level.rows)+"|"+
                (mask==null ? "" : string.Join("/",mask));
            return $"ferrypop.done.{level.id}.{Hash128.Compute(board)}";
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            AudioListener.volume=1;
            levels=StartingLevels(out testing);
            sound=new HarborAudio(gameObject);
            surface=hud.world;
            actionUndo=hud.undo;
            actionRestart=hud.restart;
            actionHint=hud.hint;
            speaker=hud.speaker;
            speaker.texture=sound.Enabled?hud.audible:hud.muted;
            heading=hud.heading;
            note=hud.note;
            count=hud.count;
            popup=hud.toast;
            progress=hud.progress;
            notePanel=hud.notePanel;
            progressWidth=progress.rectTransform.sizeDelta.x;
            fx=new Spray(hud);
            LoadStock();
            CreateCounters();
            Load(0);
        }

        public static LevelData[] StartingLevels(out bool playTest)
        {
#if UNITY_EDITOR
            string raw=UnityEditor.SessionState.GetString("FerryPop.LevelDesign.PlayTestJson","");
            if (!string.IsNullOrEmpty(raw))
            {
                var draft=Catalog.FromJson(raw);
                draft.Validate();
                playTest=true;
                return new[] { draft };
            }
#endif
            playTest=false;
            return Catalog.Load();
        }

        void Load(int index)
        {
            current=index;
            bool guide=campaign.Begin(WinKey(Level));
            puzzle=new Puzzle(Level,stock);
            total=puzzle.Remaining;
            Redraw();
            if (guide)
            {
                SaveCampaign();
                Hint();
                Message("Đi theo vệt mây để bắt đầu nhé!");
                Debug.Log($"[Ferry Pop] Auto hint {Level.id}");
            }
            LogStock("Ready "+Level.id);
        }
        void Redraw()
        {
            CancelPress();
            StopAllCoroutines();
            animating=false;
            pending.Clear();
            ResetPrize();
            ResetBoosters();
            fx.Clear();
            Close();
            if (world) Destroy(world.gameObject);
            world=Group(surface,"Level "+Level.id);
            yard=new Yard(hud,puzzle,world,fx,sound,deckRim);
            heading.text=testing?$"Thử {Level.id}":$"Màn {Level.id}";
            messageUntil=streak=0;
            popup.enabled=false;
            Scale(actionUndo,1); Scale(actionHint,1); Scale(actionRestart,1);
            UpdateProgress(total-puzzle.Remaining-puzzle.Tray.Length-puzzle.ReserveCount);
            DefaultNote();
            if (puzzle.Status==GameStatus.Lost) Finish(false);
        }
        void UpdateProgress(int cleared)
        {
            displayed=cleared;
            count.text=$"{cleared} / {total}";
            float width=progressWidth*cleared/total;
            progress.enabled=width>0;
            progress.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
        }
        void DefaultNote()
        {
            bool warning=puzzle.Tray.Length==puzzle.Capacity-1;
            notePanel.color=Color.white;
            note.color=warning?Gold:Color.white;
            notePanel.gameObject.SetActive(warning || puzzle.ReserveCount>0 || puzzle.Turns==0 || current==0 && puzzle.Turns<3);
            note.text=warning?"Còn 1 chỗ! Hãy ghép ba hoặc dùng trợ giúp.":
                puzzle.ReserveCount>0?"Chạm xe ở hàng dưới để lên phà.":
                puzzle.Turns==0 && !string.IsNullOrEmpty(Level.tip)?Level.tip:
                puzzle.Turns<3 && current==0?"Ghép 3 xe cùng màu để giải phóng chỗ.":
                $"Trên phà có {puzzle.Tray.Length} / {puzzle.Capacity} xe. Ghép 3 xe cùng màu.";
        }
        void Message(string text, bool warn=false)
        {
            notePanel.gameObject.SetActive(true);
            note.color=warn?Gold:Color.white;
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
                fx.Twinkle(Random.value<.5f?Random.Range(22,94):Random.Range(806,878),
                    Random.value<.5f?Random.Range(153,218):Random.Range(1350,1490));
            }
            yard.Tick(time);
            if (messageUntil>0 && time>=messageUntil) { messageUntil=0; DefaultNote(); }
            if (collecting) return;
            ReadPointer();
            if (collecting) return;
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (mode==ScreenMode.Won) LeaveVictory(true);
                else Load(current);
            }
            else if (Input.GetKeyDown(KeyCode.Escape) && mode==ScreenMode.Select) Close();
            else if (mode==ScreenMode.Play)
            {
                if (Input.GetKeyDown(KeyCode.Z)) Undo();
                if (Input.GetKeyDown(KeyCode.H)) Hint();
            }
        }
        static bool Hit(Vector2 screen, RectTransform target) =>
            target && target.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(target,screen,null);

        int CellAt(Vector2 p)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(world,p,null,out var local)) return NoCell;
            var point=new Vector2(local.x,-local.y);
            int slot=yard.SpareAt(point);
            if (slot>=0) return -1-slot;
            int index=yard.Index(point);
            return index<0 ? NoCell:index;
        }

        void CancelPress()
        {
            if (pressedCell==NoCell) return;
            pressedCell=NoCell;
            yard.ClearPreview();
        }
        void OnApplicationFocus(bool focused) { if (!focused) CancelPress(); }
        void OnApplicationPause(bool paused) { if (paused) CancelPress(); }
        void OnDisable() => CancelPress();
        void OnDestroy() => deckRim.Dispose();

        void ReadPointer()
        {
            int touches=Input.touchCount;
            if (touches>0)
            {
                // Resolve the previous finger first, even if a new tap starts in the same frame.
                if (pressedCell!=NoCell)
                {
                    for (int i=0;i<touches;i++)
                    {
                        var t=Input.GetTouch(i);
                        if (t.fingerId!=pointer) continue;
                        if (t.phase==TouchPhase.Canceled || t.phase==TouchPhase.Began) break;
                        TrackPress(t.position,t.phase==TouchPhase.Ended);
                        if (pressedCell!=NoCell) return;
                        break;
                    }
                    CancelPress();
                }
                for (int i=0;i<touches && pressedCell==NoCell;i++)
                {
                    var t=Input.GetTouch(i);
                    if (t.phase==TouchPhase.Began) Press(t.position,t.fingerId);
                }
                return;
            }

            if (pointer!=MousePointer) CancelPress();
            Vector2 p=Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Press(p,MousePointer);
            if (pressedCell==NoCell) return;
            // A short click may report both button transitions in one update.
            if (Input.GetMouseButtonUp(0)) TrackPress(p,true);
            else if (Input.GetMouseButton(0)) TrackPress(p,false);
            else CancelPress();
        }

        void Press(Vector2 p, int id)
        {
            if (mode!=ScreenMode.Play) { DialogTap(p); return; }
            if (Hit(p,speaker.rectTransform))
            {
                sound.Toggle();
                speaker.texture=sound.Enabled?hud.audible:hud.muted;
                return;
            }
            if (Hit(p,actionRestart)) { sound.Play("click"); Load(current); StartCoroutine(Bounce(actionRestart)); return; }
            if (Hit(p,actionUndo)) { Undo(); return; }
            if (boosting || queued!=Boost.None) return;
            if (Hit(p,hud.reserve)) { Request(Boost.Reserve); return; }
            if (Hit(p,hud.magnet)) { Request(Boost.Magnet); return; }
            if (Hit(p,hud.shuffle)) { Request(Boost.Shuffle); return; }
            if (Hit(p,actionHint)) { Hint(); return; }
            if (Hit(p,hud.levels))
            {
                sound.Play("click");
                if (animating)
                {
                    if (puzzle.Status!=GameStatus.Playing) return;
                    Redraw();
                }
                SelectPage(current/hud.picker.PageSize);
                return;
            }
            if (puzzle.Status!=GameStatus.Playing) return;
            int cell=CellAt(p);
            if (cell==NoCell || (cell>=0 && puzzle[cell]=='.')) return;
            if (cell>=0 && !puzzle.CanMove(cell))
            {
                sound.Play("block");
                Message(puzzle[cell]=='#'?"Khối chắn cố định. Hãy đi vòng.":yard.BlockMessage(cell),true);
                StartCoroutine(yard.Block(cell));
                return;
            }
            pointer=id;
            pressedCell=cell;
            yard.Preview(cell);
        }

        void TrackPress(Vector2 p, bool released)
        {
            int cell=pressedCell;
            if (mode!=ScreenMode.Play || CellAt(p)!=cell) { CancelPress(); return; }
            if (!released) return;
            CancelPress();
            if (!puzzle.TryMove(cell,out var move)) return;
            sound.Play("tap");
            yard.MarkBoarding(move);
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
                if (move.Matched) NextMatch();
                yield return yard.Sail(move,streak-1,pending.Count);
                if (move.Matched) ShowMatch();
            }
            animating=false;
            if (queued!=Boost.None && puzzle.Status!=GameStatus.Won)
            {
                var action=queued;
                queued=Boost.None;
                yield return UseBooster(action);
            }
            else yield return CheckResult();
        }

        void NextMatch()
        {
            streak=Time.time-lastMatch<3.2f ? streak+1 : 1;
            lastMatch=Time.time;
        }

        void ShowMatch()
        {
            UpdateProgress(displayed+3);
            StartCoroutine(Toast(streak>1?$"Liên tiếp ×{streak}":"Đủ bộ!"));
        }

        IEnumerator CheckResult()
        {
            queued=Boost.None;
            if (puzzle.Status==GameStatus.Playing) yield break;
            boosting=true;
            yield return new WaitForSeconds(.24f);
            boosting=false;
            Finish(puzzle.Status==GameStatus.Won);
        }
        IEnumerator Toast(string message)
        {
            popup.enabled=true;
            popup.text=message;
            for (float t=0;t<1;t+=Time.deltaTime/.53f)
            {
                Pos(popup.rectTransform,450,216-t*44);
                Scale(popup.rectTransform,.86f+.22f*Mathf.Sin(t*Mathf.PI));
                popup.color=new Color(1,.99f,.9f,Mathf.Clamp01(3-3*t));
                yield return null;
            }
            popup.enabled=false;
        }
        static IEnumerator Bounce(RectTransform item)
        {
            for (float t=0;t<1;t+=Time.deltaTime/.2f)
            {
                // The picker can close or switch pages before its entrance finishes.
                if (!item) yield break;
                Scale(item,1-.12f*Mathf.Sin(t*2*Mathf.PI)*(1-t));
                yield return null;
            }
            if (item) Scale(item,1);
        }
        void Undo()
        {
            CancelPress();
            if (!puzzle.Undo())
            {
                sound.Play("block");
                Message(puzzle.UndoLeft==0 ? "Đã hết lượt Hoàn tác." : "Chưa có bước đưa xe để hoàn tác.",true);
                return;
            }
            SaveCampaign();
            sound.Play("undo");
            Redraw();
            StartCoroutine(Bounce(actionUndo));
            Message("Đã hoàn tác bước đưa xe vừa rồi.");
        }
        void Hint()
        {
            CancelPress();
            if (puzzle.Status!=GameStatus.Playing || boosting || queued!=Boost.None) return;
            StartCoroutine(Bounce(actionHint));
            var answer=Solver.Solve(puzzle);
            sound.Play("hint");
            if (answer.Moves==null)
                Message(answer.Exhausted ? "Chưa tìm kịp đường đi." :
                    puzzle.CanUndo ? "Hãy thử hoàn tác để đổi hướng." : "Thử dùng trợ giúp hoặc chơi lại.",true);
            else
            {
                yard.Hint(answer.Moves[0]);
                Message(answer.Moves[0]<0?"Đưa xe dự bị được đánh dấu lên phà.":"Theo vệt mây để lên phà.");
            }
        }

        // Dialog actions are routed separately so touches never pass through to a car.
        void Close()
        {
            if (mode==ScreenMode.Lost) SetToolbar(true);
            if (modal) Destroy(modal.gameObject);
            modal=null;
            mode=ScreenMode.Play;
        }
        void SelectPage(int index)
        {
            Close();
            page=index;
            mode=ScreenMode.Select;
            picker=Instantiate(hud.picker,hud.origin,false);
            modal=(RectTransform)picker.transform;
            int start=page*picker.PageSize;
            for (int j=0;j<picker.PageSize;j++)
            {
                int i=start+j;
                picker.destinations[j].gameObject.SetActive(i<levels.Length);
                if (i>=levels.Length) continue;
                var level=levels[i];
                picker.destinations[j].texture=i==current?picker.selected:picker.regular;
                picker.titles[j].text=$"{level.id:00}   ·   {level.title}";
                picker.stars[j].enabled=campaign.Cleared(WinKey(level));
            }
            picker.previous.gameObject.SetActive(page>0);
            picker.next.gameObject.SetActive(start+picker.PageSize<levels.Length);
            picker.footer.enabled=levels.Length<=picker.PageSize;
            picker.footer.text="Booster dùng chung cho mọi màn";
            StartCoroutine(Bounce(picker.card));
        }

        void Finish(bool won)
        {
            Debug.Log($"[Ferry Pop] {puzzle.Status} {Level.id} in {puzzle.Turns} taps");
            mode=won?ScreenMode.Won:ScreenMode.Lost;
            bool last=current==levels.Length-1;
            bool first=won && !campaign.Cleared(WinKey(Level));
            var reward=won ? campaign.Win(Level.firstClearRewards) : campaign.Lose();
            SaveCampaign();
            LogStock("Outcome "+Level.id+" first="+first+" losses="+campaign.Losses);
            sound.Play(won?"win":"lose");
            if (!won && reward!=null)
            {
                StartCoroutine(AssistanceGift(reward));
                return;
            }

            CreateResult(won);
            if (!won) { ShowRescue(); return; }
            fx.Celebrate();
            yard.Depart();
            for (int i=0;i<results.stars.Length;i++)
                StartCoroutine(Reward(results.stars[i],i));
            results.headline.text=last?"Hoàn thành!":"Cất cánh!";
            results.detail.text=$"{Level.title}  ·  Đã ghép {total/3} bộ xe";
            results.primaryText.text=last?"Chọn bến":"Màn tiếp theo";
            int cleared=0, triples=0;
            foreach (var level in levels)
                if (campaign.Cleared(WinKey(level)))
                {
                    cleared++;
                    foreach (var row in level.rows)
                        foreach (char cell in row) if (LevelData.Colors.IndexOf(cell)>=0) triples++;
                }
            bool finale=!testing && (last || first && cleared==levels.Length);
            if (reward!=null || finale)
            {
                if (finale)
                {
                    results.headline.text=cleared==levels.Length ? "Trọn hành trình!" : "Về đích!";
                    results.detail.text=$"Đã qua {cleared}/{levels.Length} bến  ·  {triples/3} bộ ba";
                }
                if (reward!=null) results.primaryText.text="Nhận & tiếp tục";
                PreparePrize(reward,finale,false);
            }
        }

        void CreateResult(bool won)
        {
            results=Instantiate(won?hud.victory:hud.defeat,hud.origin,false);
            modal=(RectTransform)results.transform;
            StartCoroutine(Bounce(results.card));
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
                if (Hit(p,picker.close) || !Hit(p,picker.card)) { sound.Play("click"); Close(); return; }
                for (int j=0;j<picker.PageSize;j++)
                    if (Hit(p,picker.destinations[j].rectTransform))
                    { sound.Play("click"); Load(page*picker.PageSize+j); return; }
                if (Hit(p,picker.previous)) SelectPage(page-1);
                else if (Hit(p,picker.next)) SelectPage(page+1);
            }
            else if (mode==ScreenMode.Lost && Hit(p,rescueReserve)) Request(Boost.Reserve);
            else if (mode==ScreenMode.Lost && Hit(p,rescueMagnet)) Request(Boost.Magnet);
            else if (Hit(p,results.restart))
            {
                if (mode==ScreenMode.Won) LeaveVictory(true);
                else { sound.Play("click"); Load(current); }
            }
            else if (Hit(p,results.primary))
            {
                if (mode==ScreenMode.Lost) { Undo(); return; }
                LeaveVictory(false);
            }
        }
    }
}
