using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;
using static FerryPop.HarborStyle;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        int[] lesson;
        int lessonIndex;
        RectTransform lessonArea, lessonSkip, guideHand;
        RectTransform[] examples;
        Text lessonLine;
        Vector2 finger;
        string LessonKey => "ferrypop.learn.1."+WinKey(Level);

        RectTransform[] Example(Transform parent,string order,float x,float y,float gap,float size)
        {
            var icons=new RectTransform[order.Length];
            for(int i=0;i<order.Length;i++)
            {
                float at=x+(i-(order.Length-1)*.5f)*gap;
                var car=Instantiate(hud.car,parent,false);
                var icon=car.SetPaint(order[i]);
                icon.raycastTarget=false;
                icons[i]=icon.rectTransform;
                Place(icons[i],at,y,size,size*1.07f);
                if(i>0) Label(parent,"Then","›",heading.font,at-gap*.5f,y,28,58,37,"447DAF");
            }
            return icons;
        }

        void BeginLesson()
        {
            if(testing || Level.id>2 || practiceLevel!=Level.id &&
                (campaign.Cleared(WinKey(Level)) || PlayerPrefs.GetInt(LessonKey)==1)) return;
            lesson=FirstVoyage.Route(Level,puzzle);
            if(lesson==null) return;
            lessonIndex=0;
            lessonArea=Group(hud.origin,"First voyage",450,1440,900,310);
            SetToolbarVisible(false);
            Panel(lessonArea,"Hull",0,27,920,355,69,"E3A268");
            Panel(lessonArea,"Guide",0,24,920,337,67,"FFF6E4");
            string goal=Level.id==1 ? "Dọn hết xe để thắng" : "Có thể chọn xen kẽ màu";
            Label(lessonArea,"Goal",goal,heading.font,-93,-88,652,65,35,HudInk);
            lessonLine=Label(lessonArea,"Instruction","",heading.font,-93,-28,654,56,32,"335F91");
            lessonSkip=HomeKey(lessonArea,"Return",331,-38,183,100,"Bỏ qua",30);
            examples=Example(lessonArea,Level.id==1?"RRR":"BYBB",0,73,132,95);
            CreateGuideHand();
            PaintLesson();
            Debug.Log("[Ferry Pop] Tutorial "+Level.id);
        }

        void CreateGuideHand() => guideHand=Art(world,"GuideHand",0,0,102,109).rectTransform;

        void PaintLesson()
        {
            if(lesson==null) return;
            messageUntil=0;
            bool first=Level.id==1;
            notePanel.gameObject.SetActive(false);
            lessonLine.text=first ? lessonIndex==0 ? "Chạm 3 xe đỏ để ghép một bộ." :
                    lessonIndex==1 ? "Chạm thêm 2 xe đỏ." : "Thêm 1 xe đỏ là đủ bộ!" :
                lessonIndex==0 ? "Chọn xe xanh trước." :
                lessonIndex==1 ? "Bây giờ chọn xe vàng." :
                lessonIndex==2 ? "Thêm xe xanh sau xe vàng." : "Thêm 1 xe xanh để ghép bộ!";
            int next=lesson[lessonIndex];
            finger=yard.LessonPoint(next);
            yard.Hint(next);
            for(int i=0;i<examples.Length;i++)
            {
                var car=examples[i].GetComponent<RawImage>();
                car.color=i>lessonIndex ? new Color(.67f,.77f,.90f,.58f) : Color.white;
                Scale(examples[i],i==lessonIndex?1.15f:.92f);
            }
            TickLesson();
        }

        void TickLesson()
        {
            if(lesson==null) return;
            float d=6+6*Mathf.Sin(Time.time*5.5f);
            bool right=finger.x>707;
            guideHand.localScale=new Vector3(right?-1:1,1,1);
            Pos(guideHand,finger.x+(right?-1:1)*(55+d),finger.y+58+d);
            guideHand.gameObject.SetActive(presses.Count==0);
        }

        bool LessonAllows(int cell)
        {
            if(lesson==null) return true;
            // Red cars in the first lesson may be picked in any order, including
            // a simultaneous release. The second lesson illustrates one example.
            if(cell==lesson[lessonIndex] || (Level.id==1 && cell>=0 && puzzle[cell]=='R'
                && System.Array.IndexOf(lesson,cell,lessonIndex)>=0)) return true;
            Message("Chạm xe được chỉ hoặc chọn Bỏ qua.",true);
            return false;
        }

        void LessonMove(Move move)
        {
            if(lesson==null) return;
            int chosen=System.Array.IndexOf(lesson,move.Index,lessonIndex);
            if(chosen<0) { ClearLesson();return; }
            lesson[chosen]=lesson[lessonIndex];
            lessonIndex++;
            if(lessonIndex==lesson.Length) EndLesson(true);
            else PaintLesson();
        }

        void EndLesson(bool completed)
        {
            if(lesson==null) return;
            practiceLevel=completed && practiceLevel==1 && Level.id==1 ? 2 : 0;
            PlayerPrefs.SetInt(LessonKey,1);
            PlayerPrefs.Save();
            ClearLesson();
            yard.DismissHint();
            DefaultNote();
            if(completed)
                Message(Level.id==1 ? "Đủ bộ! Ghép hết các xe còn lại nhé." :
                    "Ba xe xanh rời phà. Xe vàng vẫn chờ!",false);
            Debug.Log($"[Ferry Pop] Lesson {Level.id} "+(completed?"complete":"skipped"));
        }

        void ClearLesson()
        {
            if(lesson==null) return;
            lesson=null;
            Destroy(lessonArea.gameObject);
            if(guideHand) Destroy(guideHand.gameObject);
            SetToolbarVisible(true);
        }

        void SetToolbarVisible(bool visible)
        {
            toolbar.gameObject.SetActive(visible);
            foreach(var b in new[]{hud.undo,hud.reserve,hud.shuffle,hud.magnet,hud.restart})
                b.gameObject.SetActive(visible);
        }
    }
}
