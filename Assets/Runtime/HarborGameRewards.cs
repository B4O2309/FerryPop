using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.HarborStyle;
using static FerryPop.Ui;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        // The wallet is already saved. These tokens only present the difference.
        sealed class Prize
        {
            public RectTransform icon, button;
            public Vector2 origin, target;
            public Counter counter;
            public int balance;
            public Color tint;
            public bool landed;
        }

        readonly List<Prize> prizes=new List<Prize>(4);
        bool revealing, collecting;
        RectTransform prizePanel;

        void LogStock(string context) => Debug.Log($"[Ferry Pop] {context} • stock {stock.undo}/{stock.shuffle}/{stock.reserve}/{stock.magnet}");

        void ResetPrize()
        {
            revealing=collecting=false;
            prizePanel=null;
            prizes.Clear();
        }

        static RawImage Art(Transform parent,string asset,float x,float y,float w,float h)
        {
            var image=Group(parent,asset,x,y,w,h).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            image.texture=Resources.Load<Texture2D>("Art/Harbor/"+asset);
            return image;
        }

        void PreparePrize(BoosterReward reward,bool trophy,bool assistance)
        {
            var card=results.card;
            foreach (var star in results.stars) star.gameObject.SetActive(false);
            results.primary.gameObject.SetActive(!assistance);
            results.restart.gameObject.SetActive(!assistance);
            float top=assistance ? -344 : -424;
            Sheet(card,assistance ? 764 : 730,-2*top);
            string title=assistance ? "Quà tiếp sức" : trophy ? results.headline.text : "Qua bến!";
            string detail=assistance ? $"Thêm trợ giúp sau {campaign.Losses} lần kẹt bến" :
                trophy ? results.detail.text : $"Đã ghép {total/3} bộ ba";
            ResultHeader(top,true,title,detail);
            if (assistance)
                Label(card,"Delivery","Đang chuyển quà vào kho…",heading.font,0,275,ContentWidth,52,31,TicketMuted);
            else
            {
                string action=reward==null ? results.primaryText.text :
                    current+1<levels.Length ? "Nhận quà và đi tiếp" : "Nhận quà và chọn bến";
                ActionButton(results.primary,action,0,207,ContentWidth,true);
                ActionButton(results.restart,"Chơi lại",0,330,ContentWidth,false);
            }
            prizePanel=Panel(card,"Prize",0,top+405,ContentWidth,298,28,TicketSky).rectTransform;
            var glow=Art(prizePanel,"PrizeGlow",0,0,278,278);
            glow.color=new Color(1,.94f,.64f,.44f);
            string caption=assistance ? "Cảng Mây gửi bạn" : trophy ? "Cúp Cảng Mây" : "Quà vượt màn";
            Label(prizePanel,"Heading",caption,heading.font,0,-103,540,49,30,TicketTeal);
            var box=Group(prizePanel,"Surprise",0,12);
            Art(box,"GiftBase",0,0,205,205);
            var lid=Art(box,"GiftLid",0,0,205,205);

            int count=trophy ? 1 : 0;
            if (reward!=null)
            {
                if (reward.undo>0) count++;
                if (reward.shuffle>0) count++;
                if (reward.reserve>0) count++;
                if (reward.magnet>0) count++;
            }
            // Distribute the actual award list. The final stage can have four
            // booster types in addition to its cup.
            float pitch=Mathf.Min(208,(ContentWidth-24)/count);
            float width=Mathf.Min(173,pitch*.85f);
            int index=0;
            float Column() => (index++-(count-1)*.5f)*pitch;
            RectTransform cup=null;
            if (trophy)
            {
                float size=count==1 ? 202 : width;
                cup=Art(prizePanel,"Trophy",Column(),count==1?28:4,size,size).rectTransform;
                Scale(cup,0);
            }
            if (reward!=null)
            {
                void Token(int amount,Boost kind,string name,RectTransform button,Counter counter,int balance,string hex)
                {
                    if (amount==0) return;
                    float x=Column();
                    var token=Group(prizePanel,kind+" Prize",x,5,width,width);
                    Art(token,kind.ToString(),0,0,width,width*.856f);
                    float diameter=Mathf.Clamp(width*.43f,53,67);
                    var badge=Panel(token,"Quantity",width*.30f,width*.24f,diameter,diameter,diameter*.5f,TicketInk);
                    Label(badge.transform,"Quantity","+"+amount,heading.font,0,0,diameter*.86f,
                        diameter*.72f,amount<10?31:25,"FFFFFF");
                    var label=Label(prizePanel,"Booster",name,heading.font,x,104,pitch-8,49,29,TicketInk);
                    label.enabled=false;
                    Scale(token,0);
                    prizes.Add(new Prize{icon=token,button=button,counter=counter,
                        balance=balance,tint=Hex(hex),origin=new Vector2(x,5)});
                }
                Token(reward.undo,Boost.Undo,"Hoàn tác",hud.undo,undoCount,stock.undo,"74e8ff");
                Token(reward.shuffle,Boost.Shuffle,"Tráo xe",hud.shuffle,shuffleCount,stock.shuffle,"65ffce");
                Token(reward.reserve,Boost.Reserve,"Dự bị",hud.reserve,reserveCount,stock.reserve,"ffcb58");
                Token(reward.magnet,Boost.Magnet,"Nam châm",hud.magnet,magnetCount,stock.magnet,"ff7394");
            }
            revealing=true;
            StartCoroutine(OpenBox(box,lid,glow,cup));
        }

        static float Spring(float t)
        {
            float u=Mathf.Clamp01(t)-1;
            return 1+u*u*(3.5f*u+2.5f);
        }

        IEnumerator OpenBox(RectTransform box,RawImage lid,RawImage glow,RectTransform cup)
        {
            var center=CanvasPoint(prizePanel);
            for (float t=0;t<.82f;t+=Time.deltaTime)
            {
                float shake=Mathf.Clamp01((t-.29f)*2);
                float angle=Mathf.Sin(t*37)*shake;
                box.localRotation=Quaternion.Euler(0,0,angle*8);
                float squash=.16f*shake*Mathf.Abs(angle);
                box.localScale=Spring(t/.39f)*new Vector3(1+squash,1-squash,1);
                glow.rectTransform.localEulerAngles=new Vector3(0,0,t*53);
                yield return null;
            }
            sound.Play("reveal");
            fx.Pop(center,Gold,2);
            fx.Ring(center,Color.white,301);
            box.localRotation=Quaternion.identity;
            var fade=box.gameObject.AddComponent<CanvasGroup>();
            var labels=prizePanel.GetComponentsInChildren<Text>();
            for (float t=0;t<.64f;t+=Time.deltaTime)
            {
                float u=Mathf.Clamp01(t/.42f);
                Pos(lid.rectTransform,83*u,-268*u+100*u*u);
                lid.rectTransform.localEulerAngles=new Vector3(0,0,-47*u);
                fade.alpha=1-Mathf.SmoothStep(0,1,u);
                Pos(box,0,12+56*u*u);
                Scale(box,1+.13f*Mathf.Sin(Mathf.PI*u));
                glow.color=new Color(1,.96f,.72f,Mathf.Lerp(.87f,.25f,u));
                if (cup) Scale(cup,Spring(t/.48f));
                for (int i=0;i<prizes.Count;i++)
                {
                    var item=prizes[i];
                    float f=Mathf.Clamp01((t-.045f*i)/.45f);
                    float wave=Mathf.Sin(Mathf.PI*f);
                    Scale(item.icon,Spring(f));
                    Pos(item.icon,Mathf.Lerp(0,item.origin.x,Mathf.SmoothStep(0,1,f)),
                        item.origin.y+45*(1-f)-27*wave);
                    item.icon.localRotation=Quaternion.Euler(0,0,(i%2==0?1:-1)*wave*12);
                }
                if (t>.15f && labels!=null)
                {
                    foreach (var label in labels) label.enabled=true;
                    labels=null;
                }
                yield return null;
            }
            box.gameObject.SetActive(false);
            if (cup) Scale(cup,1);
            if (labels!=null) foreach (var label in labels) label.enabled=true;
            foreach (var item in prizes)
            {
                Scale(item.icon,1);
                item.icon.localRotation=Quaternion.identity;
                Pos(item.icon,item.origin.x,item.origin.y);
                fx.Twinkle(center.x+item.origin.x-47,center.y-43);
            }
            revealing=false;
            float glint=0;
            while (glow && !collecting && mode!=ScreenMode.Play)
            {
                glow.rectTransform.Rotate(0,0,Time.deltaTime*17);
                if (Time.time>=glint)
                {
                    fx.Twinkle(center.x+Random.Range(-233,234),center.y+Random.Range(-57,58));
                    glint=Time.time+.48f;
                }
                yield return null;
            }
        }

        // Convert actual canvas transforms so token destinations track the HUD
        // at every aspect ratio, including a designer's rearranged toolbar.
        Vector2 CanvasPoint(RectTransform rect)
        {
            var point=modal.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            return new Vector2(point.x,-point.y);
        }

        IEnumerator FlyPrizes()
        {
            while (revealing) yield return null;
            if (prizes.Count==0) yield break;
            var card=results.card.gameObject.AddComponent<CanvasGroup>();
            var shade=modal.Find("Backdrop").GetComponent<RawImage>();
            var tint=shade.color;
            foreach (var p in prizes)
            {
                p.origin=CanvasPoint(p.icon);
                p.target=CanvasPoint(p.button)+new Vector2(0,-15);
                p.icon.SetParent(modal,false);
                Pos(p.icon,p.origin.x,p.origin.y);
            }
            const float flight=.61f, stagger=.11f;
            float duration=flight+stagger*(prizes.Count-1);
            float trailAt=0;
            for (float time=0;;time+=Time.deltaTime)
            {
                float fade=1-Mathf.SmoothStep(0,1,time/.34f);
                card.alpha=fade;
                Scale(results.card,.85f+.15f*fade);
                shade.color=new Color(tint.r,tint.g,tint.b,tint.a*fade);
                for (int i=0;i<prizes.Count;i++)
                {
                    var p=prizes[i];
                    if (p.landed || time<i*stagger) continue;
                    float t=Mathf.Clamp01((time-i*stagger)/flight);
                    float arc=Mathf.Sin(Mathf.PI*t);
                    var pos=Vector2.Lerp(p.origin,p.target,t*t);
                    pos+=new Vector2((p.target.x<450?-1:1)*83,-115)*arc;
                    Pos(p.icon,pos.x,pos.y);
                    Scale(p.icon,1+.12f*arc-.40f*t);
                    p.icon.localRotation=Quaternion.Euler(0,0,arc*(p.target.x<450?-18:18));
                    if (time>=trailAt) fx.Trail(pos,p.tint,(p.target-pos).normalized);
                    if (t>=1 || time>=duration)
                    {
                        p.landed=true;
                        p.icon.gameObject.SetActive(false);
                        p.counter.Show(p.balance);
                        sound.Play("collect",i);
                        fx.Pop(p.target,p.tint);
                        StartCoroutine(Bounce(p.button));
                    }
                }
                if (time>=duration) break;
                if (time>=trailAt) trailAt=time+.027f;
                yield return null;
            }
            RefreshCounters();
            LogStock("Collected "+Level.id);
            yield return new WaitForSeconds(.38f);
        }

        void LeaveVictory(bool retry)
        {
            if (collecting) return;
            sound.Play("click");
            if (prizes.Count==0) { ContinueJourney(retry); return; }
            collecting=true;
            StartCoroutine(CollectVictory(retry));
        }

        IEnumerator CollectVictory(bool retry)
        {
            yield return FlyPrizes();
            ContinueJourney(retry);
        }

        void ContinueJourney(bool retry)
        {
            if (retry) Load(current);
            else if (current+1<levels.Length) Load(current+1);
            else { Load(0); SelectPage(0); }
        }

        IEnumerator AssistanceGift(BoosterReward reward)
        {
            collecting=true;
            CreateResult(true);
            hud.spray.SetAsLastSibling();
            PreparePrize(reward,false,true);
            yield return new WaitForSeconds(1.94f);
            yield return FlyPrizes();
            Destroy(modal.gameObject);
            ResetPrize();
            CreateResult(false);
            ShowRescue();
        }
    }
}
