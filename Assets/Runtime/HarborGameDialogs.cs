using UnityEngine;
using UnityEngine.UI;
using static FerryPop.HarborStyle;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        const string TicketInk="19375A", TicketTeal="087E80", TicketMuted="46627B";
        const string TicketPaper="FFFEF8", TicketSky="E4F3FA", TicketRule="CEDFE6";
        const float PaperWidth=724, ContentWidth=628;
        const TextAnchor Left=TextAnchor.MiddleLeft;

        // The interactive rects are the original prefab references. Text and background
        // share a single frame, so visual and touch bounds stay aligned through Bounce.
        void Sheet(RectTransform paper,float y,float height)
        {
            var shade=modal.Find("Backdrop").GetComponent<RawImage>();
            shade.color=new Color(.035f,.12f,.21f,.72f);
            Place(paper,450,y,PaperWidth,height);
            Skin(paper.GetComponent<RawImage>(),40,TicketPaper);
        }

        static void Caption(Text text,string value,float x,float y,float w,int size,string color,
                            TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            Place(text.rectTransform,x,y,w,size*1.6f);
            Type(text,size,color,anchor);
            text.resizeTextMinSize=Mathf.Min(21,size);
            text.text=value;
        }

        static void ActionButton(RectTransform button,string value,float x,float y,float w,bool primary)
        {
            Place(button,x,y,w,primary ? 108 : 96);
            Skin(button.GetComponent<RawImage>(),25,primary ? TicketTeal : TicketSky);
            Caption(button.GetComponentInChildren<Text>(),value,0,0,w-58,primary ? 40 : 36,
                    primary ? "FFFFFF" : TicketInk);
        }

        void LayoutPicker()
        {
            int start=page*picker.PageSize;
            int visible=Mathf.Min(levels.Length-start,picker.PageSize);
            bool paged=levels.Length>picker.PageSize;
            int cleared=0;
            foreach (var level in levels)
                if (campaign.Cleared(WinKey(level))) cleared++;

            var card=picker.card;
            float h=324+126*visible;
            Sheet(card,800,h);
            float top=-h*.5f;
            Label(card,"Port","CẢNG MÂY",heading.font,0,top+59,ContentWidth,46,27,TicketTeal,Left);
            Caption(card.Find("Heading").GetComponent<Text>(),"Chọn bến",0,top+120,ContentWidth,58,TicketInk,Left);
            Place(picker.close,266,top+91,96,96);
            Skin(picker.close.GetComponent<RawImage>(),48,TicketSky);
            foreach (float angle in new[] {-45f,45f})
                Panel(picker.close,"Cross",0,0,41,6,3,TicketInk).rectTransform.localRotation=
                    Quaternion.Euler(0,0,angle);

            for (int j=0;j<picker.PageSize;j++)
            {
                int i=start+j;
                RawImage row=picker.destinations[j];
                row.gameObject.SetActive(j<visible);
                if (j>=visible) continue;
                var level=levels[i];
                bool active=i==current;
                bool complete=campaign.Cleared(WinKey(level));
                var rect=row.rectTransform;
                Place(rect,0,top+241+126*j,ContentWidth,110);
                Skin(row,24,active ? TicketTeal : TicketPaper);
                if (!active && j>0 && i-1!=current)
                    Panel(rect,"Rule",0,-63,ContentWidth-44,2,0,TicketRule);
                Label(rect,"Index",level.id.ToString("00"),heading.font,-261,0,76,58,32,
                      active ? "FFFFFF" : TicketTeal);
                float titleWidth=active ? (complete ? 277 : 339) : 425;
                Caption(picker.titles[j],level.title,-217+titleWidth*.5f,0,titleWidth,37,
                        active ? "FFFFFF" : TicketInk,Left);
                var star=picker.stars[j];
                star.enabled=complete;
                Place(star.rectTransform,257,0,61,61);
                if (active)
                    Label(rect,"Current","Đang chơi",heading.font,complete ? 145 : 209,0,148,50,26,"FFFFFF");
            }

            float footerY=h*.5f-78;
            picker.previous.gameObject.SetActive(page>0);
            picker.next.gameObject.SetActive(start+visible<levels.Length);
            if (page>0) ActionButton(picker.previous,"Trước",-208,footerY,211,false);
            if (start+visible<levels.Length) ActionButton(picker.next,"Sau",208,footerY,211,false);
            Caption(picker.footer,paged ? $"{page+1} / {(levels.Length+picker.PageSize-1)/picker.PageSize}"
                : $"Đã qua {cleared} / {levels.Length} bến",0,footerY,paged ? 182 : ContentWidth,31,TicketMuted);
        }

        void ResultHeader(float top,bool centered,string title,string detail)
        {
            var card=results.card;
            var align=centered ? TextAnchor.MiddleCenter : Left;
            float w=centered ? ContentWidth : ContentWidth-149;
            float x=(w-ContentWidth)*.5f;
            string stage=$"MÀN {Level.id:00}   ·   {Level.title.ToUpperInvariant()}";
            Label(card,"Stage",stage,heading.font,x,top+66,w,48,27,TicketTeal,align);
            Caption(results.headline,title,x,top+141,w,58,TicketInk,align);
            Caption(results.detail,detail,0,top+217,ContentWidth,33,TicketMuted,align);
            results.detail.font=note.font;
        }

        void LayoutVictory()
        {
            var card=results.card;
            Sheet(card,800,600);
            for (int i=0;i<results.stars.Length;i++)
            {
                var star=results.stars[i];
                star.gameObject.SetActive(i==1);
                if (i==1) Place(star,244,-180,136,136);
            }
            ResultHeader(-300,false,"Qua bến!",$"Đã ghép {total/3} bộ ba.");
            Panel(card,"Rule",0,-20,ContentWidth,2,0,TicketRule);
            ActionButton(results.primary,results.primaryText.text,0,87,ContentWidth,true);
            ActionButton(results.restart,"Chơi lại",0,210,ContentWidth,false);
        }

        void ShowRescue()
        {
            bool undo=puzzle.CanUndo;
            bool stow=puzzle.Tray.Length>0 && puzzle.ReserveLeft>0 && puzzle.ReserveCount<puzzle.Capacity;
            bool pull=puzzle.Tray.Length>0 && puzzle.MagnetLeft>0;
            bool roomForChoices=stow || pull;
            rescueReserve=rescueMagnet=null;
            // The backdrop blocks input and dims the existing controls.
            // Keep the toolbar in place so the loss overlay does not leave a blank strip.
            messageUntil=0;

            // Drop unused sections instead of leaving empty slots around Restart.
            float top=undo ? 500 : 552;
            float bottom=roomForChoices ? 1250 : undo ? 1100 : 1034;
            float mid=(top+bottom)*.5f;
            var card=results.card;
            Sheet(card,mid,bottom-top);
            card.Find("Foot").gameObject.SetActive(false);
            Place((RectTransform)card.Find("Red car"),243,top-mid+113,122,133);
            string reason=campaign.HintPending ? "Chơi lại để xem gợi ý đầu màn." :
                puzzle.Tray.Length>=puzzle.Capacity ? $"Phà đã đầy cả {puzzle.Capacity} chỗ." : "Không còn đường lên phà.";
            ResultHeader(top-mid,false,"Kẹt bến",reason);
            Panel(card,"Rule",0,top-mid+280,ContentWidth,2,0,TicketRule);

            results.primary.gameObject.SetActive(undo);
            if (undo)
            {
                ActionButton(results.primary,"Hoàn tác",0,887-mid,ContentWidth,true);
                var badge=Panel(results.primary,"Available",250,0,64,64,32,TicketPaper);
                Label(badge.transform,"Uses",puzzle.UndoLeft.ToString(),heading.font,0,0,55,50,31,TicketTeal);
            }
            ActionButton(results.restart,"Chơi lại",0,(undo ? 1010 : 939)-mid,ContentWidth,!undo);
            if (stow) rescueReserve=RescueChoice("Reserve","Dự bị",puzzle.ReserveLeft,pull ? -149 : 0,1154-mid);
            if (pull) rescueMagnet=RescueChoice("Magnet","Nam châm",puzzle.MagnetLeft,stow ? 149 : 0,1154-mid);
        }

        RectTransform RescueChoice(string art,string title,int amount,float x,float y)
        {
            var button=Group(results.card,art,x,y,292,106);
            Art(button,art,-104,0,83,71);
            Label(button,"Action",title,heading.font,42,-18,198,49,31,TicketInk,Left);
            Label(button,"Uses",$"{amount} lượt",heading.font,42,21,198,42,27,TicketTeal,Left);
            return button;
        }
    }
}
