using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        enum Boost { None, Shuffle, Reserve, Magnet }
        readonly System.Random deals=new System.Random();
        Boost queued;
        bool boosting;
        RectTransform rescueReserve,rescueMagnet;

        void ResetBoosters()
        {
            boosting=false;
            queued=Boost.None;
            Scale(hud.reserve,1);
            Scale(hud.magnet,1);
            Scale(hud.shuffle,1);
        }

        void Request(Boost action)
        {
            if (boosting || queued!=Boost.None || puzzle.Status==GameStatus.Won) return;
            CancelPress();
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
            if (puzzle.Tray.Length==0) return;
            var prompt=Group(modal,"Rescue",450,1219,680,60).gameObject.AddComponent<Text>();
            prompt.font=heading.font;
            prompt.fontSize=36;
            prompt.text="Dùng trợ giúp để tiếp tục";
            prompt.alignment=TextAnchor.MiddleCenter;
            prompt.raycastTarget=false;
            notePanel.gameObject.SetActive(false);
            messageUntil=0;
            bool room=puzzle.ReserveCount<puzzle.Capacity;
            if (room) rescueReserve=RescueButton(hud.reserve,339);
            rescueMagnet=RescueButton(hud.magnet,room ? 561 : 450);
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
