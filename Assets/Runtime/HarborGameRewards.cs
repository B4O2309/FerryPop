using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
        const float CardY=743, PanelY=-51;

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

        Text PrizeText(Transform parent,string label,float x,float y,float w,int size,Color color)
        {
            var text=Group(parent,"Caption",x,y,w,size*1.55f).gameObject.AddComponent<Text>();
            text.font=heading.font;
            text.fontSize=size;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=16;
            text.resizeTextMaxSize=size;
            text.alignment=TextAnchor.MiddleCenter;
            text.alignByGeometry=true;
            text.raycastTarget=false;
            text.color=color;
            text.text=label;
            return text;
        }

        void PreparePrize(BoosterReward reward,bool trophy,bool assistance)
        {
            var card=results.card;
            Pos(card,450,CardY);
            card.sizeDelta=new Vector2(750,950);
            card.GetComponent<RawImage>().texture=Resources.Load<Texture2D>("Art/Harbor/Card950");
            // Keep both side stars clear of the longest headline during their bounce.
            foreach (var star in results.stars)
                star.anchoredPosition+=Vector2.up*201;
            Pos(results.headline.rectTransform,0,-377);
            Pos(results.detail.rectTransform,0,-262);
            Pos(results.primary,0,194);
            Pos(results.restart,0,329);
            prizePanel=Art(card,"PrizePanel",0,PanelY,632,316).rectTransform;
            var glow=Art(prizePanel,"PrizeGlow",0,-2,316,316);
            glow.color=new Color(1,.95f,.65f,.36f);
            string title=assistance?"Quà tiếp sức":reward!=null?"Quà vượt màn":"Cúp Cảng Mây";
            PrizeText(prizePanel,title,0,-111,552,38,Hex("ffdf66"));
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
            float pitch=Mathf.Min(205,596f/count);
            float width=Mathf.Min(185,pitch*.96f);
            int index=0;
            float Column() => (index++-(count-1)*.5f)*pitch;
            RectTransform cup=null;
            if (trophy)
            {
                float size=count==1 ? 219 : width;
                cup=Art(prizePanel,"Trophy",Column(),count==1?30:5,size,size).rectTransform;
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
                    float diameter=Mathf.Clamp(width*.48f,65,81);
                    var badge=Art(token,"BoosterCount",width*.33f,width*.25f,diameter,diameter);
                    PrizeText(badge.transform,"+"+amount,0,-1,diameter*.73f,amount<10?33:25,Color.white);
                    var label=PrizeText(prizePanel,name,x,105,pitch-4,28,Color.white);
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
            var center=new Vector2(450,CardY+PanelY);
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
            foreach (var star in results.stars) star.gameObject.SetActive(false);
            results.headline.text="Cảng Mây gửi bạn";
            results.detail.text=$"Thêm trợ giúp sau {campaign.Losses} lần kẹt bến";
            results.primary.gameObject.SetActive(false);
            results.restart.gameObject.SetActive(false);
            PreparePrize(reward,false,true);
            PrizeText(results.card,"Đang chuyển quà vào kho…",0,240,620,34,Hex("344a91"));
            yield return new WaitForSeconds(1.94f);
            yield return FlyPrizes();
            Destroy(modal.gameObject);
            ResetPrize();
            CreateResult(false);
            ShowRescue();
        }
    }
}
