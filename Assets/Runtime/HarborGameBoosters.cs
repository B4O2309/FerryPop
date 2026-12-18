using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        enum Boost { None, Undo, Shuffle, Reserve, Magnet }
        readonly System.Random deals=new System.Random();
        Boost queued;
        bool boosting;
        RectTransform rescueReserve,rescueMagnet;

        BoosterStock stock;
        Counter undoCount,shuffleCount,reserveCount,magnetCount;

        // One wallet for the whole campaign. Save spent amounts independently
        // of level progress. A designer playtest never spends the player's stock.
        const string SpentKey="ferrypop.spent.";
        void LoadStock()
        {
            stock=Catalog.LoadBoosters();
            if (testing || Application.isEditor) return;
            int Balance(Boost action,int initial) =>
                initial-Mathf.Clamp(PlayerPrefs.GetInt(SpentKey+action,0),0,initial);
            stock.undo=Balance(Boost.Undo,stock.undo);
            stock.shuffle=Balance(Boost.Shuffle,stock.shuffle);
            stock.reserve=Balance(Boost.Reserve,stock.reserve);
            stock.magnet=Balance(Boost.Magnet,stock.magnet);
        }

        void RecordUse(Boost action)
        {
            if (testing || Application.isEditor) return;
            string key=SpentKey+action;
            int spent=Mathf.Clamp(PlayerPrefs.GetInt(key,0),0,BoosterStock.MaxUses-1);
            PlayerPrefs.SetInt(key,spent+1);
            PlayerPrefs.Save();
        }

        // Counters stay legible when the artwork is dimmed. They are children of
        // the original buttons, so the loss dialog gets the same values on clone.
        sealed class Counter
        {
            readonly Text number;
            readonly RawImage icon;

            public Counter(RectTransform button,Texture2D face,Font font,float x=66,float y=-68)
            {
                icon=button.GetComponentInChildren<RawImage>();
                var badge=Group(button,"Uses",x,y,65,65);
                var image=badge.gameObject.AddComponent<RawImage>();
                image.texture=face;
                image.raycastTarget=false;
                number=Group(badge,"Remaining",0,-1,62,56).gameObject.AddComponent<Text>();
                number.font=font;
                number.alignment=TextAnchor.MiddleCenter;
                number.alignByGeometry=true;
                number.raycastTarget=false;
                number.horizontalOverflow=HorizontalWrapMode.Overflow;
                number.verticalOverflow=VerticalWrapMode.Overflow;
            }

            public void Show(int value)
            {
                number.fontSize=value<10 ? 38 : 31;
                number.text=value.ToString();
                if (icon) icon.color=value>0 ? Color.white : new Color(.55f,.63f,.75f,.65f);
            }
        }

        Texture2D counterFace;
        void CreateCounters()
        {
            counterFace=Resources.Load<Texture2D>("Art/Harbor/BoosterCount");
            undoCount=new Counter(hud.undo,counterFace,heading.font);
            shuffleCount=new Counter(hud.shuffle,counterFace,heading.font);
            reserveCount=new Counter(hud.reserve,counterFace,heading.font);
            magnetCount=new Counter(hud.magnet,counterFace,heading.font);
        }

        void RefreshCounters()
        {
            undoCount.Show(puzzle.UndoLeft);
            shuffleCount.Show(puzzle.ShuffleLeft);
            reserveCount.Show(puzzle.ReserveLeft);
            magnetCount.Show(puzzle.MagnetLeft);
        }

        void ResetBoosters()
        {
            boosting=false;
            queued=Boost.None;
            RefreshCounters();
            Scale(hud.reserve,1);
            Scale(hud.magnet,1);
            Scale(hud.shuffle,1);
        }

        void Request(Boost action)
        {
            if (boosting || queued!=Boost.None || puzzle.Status==GameStatus.Won) return;
            CancelPress();
            if (action==Boost.Reserve && puzzle.ReserveLeft==0 ||
                action==Boost.Magnet && puzzle.MagnetLeft==0 ||
                action==Boost.Shuffle && puzzle.ShuffleLeft==0)
            {
                sound.Play("block");
                Message("Đã hết lượt dùng trợ giúp này.",true);
                return;
            }
            if (animating)
            {
                // Boardings are committed on release. Let the corresponding cars
                // reach the visual queue before inspecting its last position.
                queued=action;
                return;
            }
            StartCoroutine(UseBooster(action));
        }

        IEnumerator UseBooster(Boost action)
        {
            bool rescue=mode==ScreenMode.Lost;
            var button=action==Boost.Reserve ? hud.reserve : action==Boost.Magnet ? hud.magnet : hud.shuffle;
            StartCoroutine(Bounce(button));
            int[] slots=null;
            string previous=null;
            string before=puzzle.Tray;
            string error=null;
            switch (action)
            {
                case Boost.Reserve:
                    if (!puzzle.TryReserve(out slots))
                        error=before.Length==0 ? "Chưa có xe trên phà." : "Dự bị đã đầy. Chạm xe để lấy ra.";
                    break;
                case Boost.Magnet:
                    if (!puzzle.TryMagnet(out slots))
                        error=before.Length==0 ? "Đưa một xe lên phà trước nhé!" : "Chưa đủ xe cùng màu.";
                    break;
                case Boost.Shuffle:
                    var colors=new char[puzzle.Width*puzzle.Height];
                    for (int i=0;i<colors.Length;i++) colors[i]=puzzle[i];
                    previous=new string(colors);
                    if (!puzzle.TryShuffle(deals))
                        error="Chưa thể tráo. Hãy thử nước khác.";
                    break;
            }
            if (error!=null)
            {
                sound.Play("block");
                if (rescue) results.detail.text=error;
                else
                {
                    Message(error,true);
                    yield return CheckResult();
                }
                yield break;
            }

            RecordUse(action);
            RefreshCounters();
            if (rescue) Close();
            boosting=true;
            messageUntil=0;
            DefaultNote();
            Debug.Log($"[Ferry Pop] {action} • {Level.id} • tray {puzzle.Tray.Length} • reserve {puzzle.ReserveCount}");
            switch (action)
            {
                case Boost.Reserve:
                    yield return yard.Stow(slots);
                    if (puzzle.Tray.Length<puzzle.Capacity-1)
                        Message("Chạm xe dự bị để đưa lên phà.");
                    break;
                case Boost.Shuffle:
                    yield return yard.Shuffle(previous);
                    Message("Đã tráo xe. Có đường thắng!");
                    break;
                case Boost.Magnet:
                    NextMatch();
                    yield return yard.Attract(slots,before[before.Length-1],streak-1);
                    ShowMatch();
                    break;
            }
            boosting=false;
            yield return CheckResult();
        }

        // Offer valid rescues above the dimmed controls. A failed rescue must
        // leave the original dialog and the undo action fully usable.
        void ShowRescue()
        {
            results.detail.text=puzzle.Tray.Length>=puzzle.Capacity?
                $"Phà đã đầy cả {puzzle.Capacity} chỗ.":"Không còn đường lên phà.";
            rescueReserve=rescueMagnet=null;
            notePanel.gameObject.SetActive(false);
            messageUntil=0;
            if (puzzle.CanUndo)
                new Counter(results.primary,counterFace,heading.font,219,-6).Show(puzzle.UndoLeft);
            else
            {
                results.primary.gameObject.SetActive(false);
                Pos(results.restart,0,139);
            }

            bool stow=puzzle.Tray.Length>0 && puzzle.ReserveLeft>0 && puzzle.ReserveCount<puzzle.Capacity;
            bool pull=puzzle.Tray.Length>0 && puzzle.MagnetLeft>0;
            if (!stow && !pull)
            {
                SetToolbar(false);
                return;
            }
            var prompt=Group(modal,"Rescue",450,1219,680,60).gameObject.AddComponent<Text>();
            prompt.font=heading.font;
            prompt.fontSize=36;
            prompt.text="Dùng trợ giúp để tiếp tục";
            prompt.alignment=TextAnchor.MiddleCenter;
            prompt.raycastTarget=false;
            if (stow) rescueReserve=RescueButton(hud.reserve,pull ? 339 : 450);
            if (pull) rescueMagnet=RescueButton(hud.magnet,stow ? 561 : 450);
            SetToolbar(false);
        }

        void SetToolbar(bool visible)
        {
            hud.undo.gameObject.SetActive(visible);
            hud.shuffle.gameObject.SetActive(visible);
            hud.reserve.gameObject.SetActive(visible);
            hud.magnet.gameObject.SetActive(visible);
            hud.hint.gameObject.SetActive(visible);
            hud.restart.gameObject.SetActive(visible);
        }

        RectTransform RescueButton(RectTransform source,float x)
        {
            var button=Instantiate(source,modal,false);
            Pos(button,x,1390);
            Scale(button,1.04f);
            var title=button.GetComponentInChildren<Text>();
            if (title) title.color=Color.white;
            return button;
        }
    }
}
