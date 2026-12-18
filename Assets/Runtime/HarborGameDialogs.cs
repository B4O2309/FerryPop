using UnityEngine;
using UnityEngine.UI;
using static FerryPop.HarborStyle;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        const string TicketInk=HudInk, TicketTeal="056C89", TicketMuted="40547C";
        const string TicketSky="DCEEFF", TicketRule="D8C7AB";
        const float PaperWidth=724, ContentWidth=612;
        const TextAnchor Left=TextAnchor.MiddleLeft;

        // Artwork extends beyond the hit area. The rim, pennant and wings are
        // kept behind the editable heading and travel together on entrance.
        void Sheet(RectTransform paper,float y,float height,Text title,string caption,string wings)
        {
            var shade=modal.Find("Backdrop").GetComponent<RawImage>();
            shade.color=new Color(.035f,.09f,.25f,.68f);
            Place(paper,450,y,PaperWidth,height);
            paper.GetComponent<RawImage>().enabled=false;
            var frame=Group(paper,"Wheelhouse");
            frame.SetAsFirstSibling();
            Art(frame,"Cabin",0,height*13/804,768,height*864/804);
            float top=-height*.5f;
            bool distress=wings=="RescueWings";
            bool pickerTitle=wings=="PilotWings";
            var wing=Art(frame,wings,0,top-43,286,151);
            Art(frame,distress ? "SignalBanner" : "PortBanner",0,top+83,798,177);
            Caption(title,caption,0,top+54,pickerTitle ? 429 : 534,57,"FFFFFF");
            Emboss(title,distress ? "98203B" : "104087",4);
            StartCoroutine(RaiseBadge(wing.rectTransform));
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
            Place(button,x,y,w,primary ? 122 : 105);
            Face(button.GetComponent<RawImage>(),primary ? "Sail" : "Return");
            var title=button.GetComponentInChildren<Text>();
            Caption(title,value,0,-6,w-63,primary ? 40 : 35,primary ? "FFFFFF" : TicketInk);
            if (primary) Emboss(title,"006579",3);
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
            Sheet(card,800,h,card.Find("Heading").GetComponent<Text>(),"Chọn bến","PilotWings");
            float top=-h*.5f;
            Place(picker.close,309,top+50,104,104);
            Face(picker.close.GetComponent<RawImage>(),"Close");
            picker.close.SetAsLastSibling();

            // The numbered stops form one route. Stars are reserved for ports
            // the player has cleared, independent of which port is selected.
            if (visible>1)
            {
                var rail=Panel(card,"Route",-244,top+231+(visible-1)*63,6,(visible-1)*126,3,"BBCEDE");
                rail.transform.SetSiblingIndex(1);
            }
            for (int j=0;j<picker.PageSize;j++)
            {
                int i=start+j;
                var row=picker.destinations[j];
                row.gameObject.SetActive(j<visible);
                if (j>=visible) continue;
                var level=levels[i];
                bool active=i==current;
                bool complete=campaign.Cleared(WinKey(level));
                var rect=row.rectTransform;
                Place(rect,0,top+231+126*j,ContentWidth,124);
                if (active) Face(row,"Calling");
                else row.enabled=false;
                float cy=active ? -6 : 0;
                Art(rect,"Stop",-244,cy,78,78);
                Label(rect,"Index",level.id.ToString("00"),heading.font,-244,cy-2,58,54,30,TicketInk);
                float titleWidth=active ? (complete ? 292 : 334) : 383;
                Caption(picker.titles[j],level.title,-185+titleWidth*.5f,cy,titleWidth,37,
                        active ? "FFFFFF" : TicketInk,Left);
                var star=picker.stars[j];
                star.enabled=complete;
                Place(star.rectTransform,242,cy,71,71);
                if (active)
                    Label(rect,"Current",AtHome && !parkedGame ? "Đề xuất" : "Đang chơi",heading.font,complete ? 155 : 196,cy,
                        complete ? 94 : 150,50,26,"FFFFFF");
            }

            float footerY=h*.5f-95;
            menuHome=null;
            if(!AtHome && !testing)
                menuHome=HomeKey(card,"Return",paged ? 0 : 157,footerY,paged ? 174 : 262,94,"Trang chủ",29);
            picker.previous.gameObject.SetActive(page>0);
            picker.next.gameObject.SetActive(start+visible<levels.Length);
            if (page>0) ActionButton(picker.previous,"Trước",-196,footerY,204,false);
            if (start+visible<levels.Length) ActionButton(picker.next,"Sau",196,footerY,204,false);
            if (!paged) Panel(card,"Rule",0,footerY-55,535,2,1,TicketRule);
            if(paged && menuHome) { picker.footer.enabled=false; return; }
            Caption(picker.footer,paged ? $"{page+1} / {(levels.Length+picker.PageSize-1)/picker.PageSize}"
                : $"Đã qua {cleared} / {levels.Length} bến",menuHome ? -145 : 0,footerY,paged ? 179 : menuHome ? 288 : ContentWidth,30,TicketMuted);
        }

        void ResultHeader(float y,float top,string title,string detail,bool distress=false)
        {
            var card=results.card;
            Sheet(card,y,-2*top,results.headline,title,distress ? "RescueWings" : "StarWings");
            foreach (var star in results.stars) star.gameObject.SetActive(false);
            string stage=$"Màn {Level.id:00}  ·  {Level.title}";
            Label(card,"Stage",stage,heading.font,0,top+151,ContentWidth-32,56,36,TicketInk);
            Caption(results.detail,detail,0,top+204,ContentWidth-30,32,TicketMuted);
            results.detail.font=note.font;
        }

        void LayoutVictory()
        {
            ResultHeader(800,-300,"Qua bến!",$"Đã ghép {total/3} bộ ba.");
            Panel(results.card,"Rule",0,-29,ContentWidth-90,2,0,TicketRule);
            ActionButton(results.primary,results.primaryText.text,0,82,ContentWidth,true);
            ActionButton(results.restart,"Chơi lại",0,197,465,false);
        }

        void ShowRescue()
        {
            bool undo=puzzle.CanUndo;
            bool stow=puzzle.Tray.Length>0 && puzzle.ReserveLeft>0 && puzzle.ReserveCount<puzzle.Capacity;
            bool pull=puzzle.Tray.Length>0 && puzzle.MagnetLeft>0;
            bool roomForChoices=stow || pull;
            rescueReserve=rescueMagnet=null;
            messageUntil=0;
            float top=undo ? 500 : 552;
            float bottom=roomForChoices ? 1275 : undo ? 1122 : 1052;
            float mid=(top+bottom)*.5f;
            var card=results.card;
            card.Find("Foot").gameObject.SetActive(false);
            card.Find("Red car").gameObject.SetActive(false);
            string reason=campaign.HintPending ? "Chơi lại để xem gợi ý đầu màn." :
                puzzle.Tray.Length>=puzzle.Capacity ? $"Phà đã đầy cả {puzzle.Capacity} chỗ." : "Không còn đường lên phà.";
            ResultHeader(mid,top-mid,"Kẹt bến",reason,true);
            Panel(card,"Rule",0,top-mid+269,ContentWidth-90,2,0,TicketRule);

            results.primary.gameObject.SetActive(undo);
            if (undo)
            {
                ActionButton(results.primary,"Hoàn tác",0,887-mid,ContentWidth,true);
                var badge=Art(results.primary,"BoosterCount",233,-6,73,73);
                Label(badge.transform,"Uses",puzzle.UndoLeft.ToString(),heading.font,0,-1,52,50,31,"FFFFFF");
            }
            ActionButton(results.restart,"Chơi lại",0,(undo ? 1010 : 939)-mid,undo ? 465 : ContentWidth,!undo);
            if (stow) rescueReserve=RescueChoice("Reserve","Dự bị",puzzle.ReserveLeft,pull ? -149 : 0,1154-mid);
            if (pull) rescueMagnet=RescueChoice("Magnet","Nam châm",puzzle.MagnetLeft,stow ? 149 : 0,1154-mid);
        }

        RectTransform RescueChoice(string art,string title,int amount,float x,float y)
        {
            var button=Group(results.card,art,x,y,284,106);
            Panel(button,"Life raft",0,0,284,106,38,TicketSky);
            Art(button,art,-85,1,91,78);
            Label(button,"Action",title,heading.font,50,-19,168,47,30,TicketInk,Left);
            Label(button,"Uses",$"{amount} lượt",heading.font,50,19,168,42,27,TicketTeal,Left);
            return button;
        }
    }
}
