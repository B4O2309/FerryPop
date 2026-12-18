using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    internal sealed partial class Yard
    {
        CanvasGroup shelf;
        RawImage[] spareCars;
        bool crossing;
        int actionId;

        // A slot keeps the same x coordinate as the berth above, including
        // the wider five-berth layouts. The shelf retracts when empty.
        Vector2 SparePoint(int slot) => Bay(slot)+Vector2.up*(carSize.y+7);
        Vector2 SourcePoint(int id) => id<0 ? SparePoint(-1-id) : Cell(id);
        RawImage SourceCar(int id) => id<0 ? spareCars[-1-id] : cars[id];

        void InitReserve(CarView car)
        {
            var row=Group(deck,"Reserve");
            shelf=row.gameObject.AddComponent<CanvasGroup>();
            shelf.blocksRaycasts=false;
            spareCars=new RawImage[puzzle.Capacity];
            var tile=Resources.Load<Texture2D>("Art/Harbor/ReserveBay");
            for (int i=0;i<spareCars.Length;i++)
            {
                var p=SparePoint(i);
                var size=vessel.berths[i].sizeDelta;
                var bay=Group(row,"Reserve "+(i+1),p.x,p.y,size.x,size.y);
                var art=bay.gameObject.AddComponent<RawImage>();
                art.texture=tile;
                art.raycastTarget=false;
                if (puzzle.Reserve[i]!='.')
                    spareCars[i]=SpawnCar(car,row,p,puzzle.Reserve[i]);
            }
            SyncReserve();
        }

        void SyncReserve()
        {
            foreach (var car in spareCars)
                if (car)
                {
                    shelf.gameObject.SetActive(true);
                    return;
                }
            shelf.gameObject.SetActive(false);
        }

        public int SpareAt(Vector2 point)
        {
            for (int i=0;i<spareCars.Length;i++)
            {
                if (!puzzle.CanReturn(i)) continue;
                var d=point-SparePoint(i);
                var size=vessel.berths[i].sizeDelta;
                if (Mathf.Abs(d.x)<size.x*.5f && Mathf.Abs(d.y)<size.y*.5f) return i;
            }
            return -1;
        }

        void TickReserve()
        {
            if (!shelf.gameObject.activeSelf) return;
            // The spare deck retracts locally under crossing traffic. Only
            // the occupied projection is tucked away, all slot IDs stay fixed.
            for (int j=0;j<spareCars.Length;j++)
            {
                if (!spareCars[j]) continue;
                float scale=1;
                for (int i=0;i<Lane.Count;i++)
                {
                    float separation=Vector2.Distance(Lane[i].point,SparePoint(j));
                    scale=Mathf.Min(scale,Mathf.Clamp01(2*separation/carSize.y-1.1f));
                }
                Scale(spareCars[j].rectTransform,scale);
            }
            float target=crossing || Lane.Count>0 ? .42f : 1;
            if (shelf.alpha!=target)
                shelf.alpha=Mathf.MoveTowards(shelf.alpha,target,Time.deltaTime*6);
        }

        void BeginBoost()
        {
            actionId++;
            for (int i=0;i<cars.Length;i++)
                if (cars[i])
                {
                    var p=Cell(i);
                    Pos(cars[i].rectTransform,p.x,p.y);
                }
            Refresh();
        }

        // Every reserve operation is a single model transition. Play each
        // car in the transferred suffix with a small visual offset.
        public IEnumerator Stow(int[] slots)
        {
            BeginBoost();
            int first=parked.Count-slots.Length;
            shelf.gameObject.SetActive(true);
            sound.Play("stow");
            for (int j=0;j<slots.Length;j++)
            {
                var car=parked[first+j];
                car.rectTransform.SetParent(deck,false);
                var p=Bay(first+j);
                Pos(car.rectTransform,p.x,p.y);
                fx.Ring(p,Select,carSize.x);
            }
            float length=.32f+(slots.Length-1)*.05f;
            for (float elapsed=0;elapsed<length;elapsed+=Time.deltaTime)
            {
                for (int j=0;j<slots.Length;j++)
                {
                    float t=Mathf.Clamp01((elapsed-j*.05f)/.32f);
                    var p=Vector2.Lerp(Bay(first+j),SparePoint(slots[j]),Mathf.SmoothStep(0,1,t));
                    Pos(parked[first+j].rectTransform,p.x,p.y-25*Mathf.Sin(Mathf.PI*t));
                }
                yield return null;
            }
            for (int j=0;j<slots.Length;j++)
            {
                int slot=slots[j];
                var car=spareCars[slot]=parked[first+j];
                car.rectTransform.SetParent(shelf.transform,false);
                var p=SparePoint(slot);
                Pos(car.rectTransform,p.x,p.y);
                fx.Ring(p,Select,carSize.x*.85f);
            }
            parked.RemoveRange(first,slots.Length);
            sound.Play("park");
            vessel.TouchDown();
        }

        public IEnumerator Shuffle(string previous)
        {
            BeginBoost();
            // Pair only changed cells of equal paint. Every visible moving
            // car lands exactly on its solver-approved destination.
            var flights=new List<(RawImage car,int from,int to)>();
            for (int i=0;i<cars.Length;i++)
            {
                if (!cars[i] || previous[i]==puzzle[i]) continue;
                for (int j=0;j<cars.Length;j++)
                {
                    if (previous[j]==puzzle[j] || puzzle[j]!=previous[i]) continue;
                    bool taken=false;
                    foreach (var other in flights) if (other.to==j) { taken=true; break; }
                    if (taken) continue;
                    flights.Add((cars[i],i,j));
                    cars[i].color=Color.white;
                    cars[i].rectTransform.SetAsLastSibling();
                    break;
                }
            }
            sound.Play("shuffle");
            for (float t=0;t<1;t+=Time.deltaTime/.64f)
            {
                float arc=Mathf.Sin(t*Mathf.PI);
                foreach (var f in flights)
                {
                    var a=Cell(f.from);
                    var b=Cell(f.to);
                    var p=Vector2.Lerp(a,b,Mathf.SmoothStep(0,1,t));
                    p+=Vector2.Perpendicular((b-a).normalized)*(arc*step*.38f);
                    Pos(f.car.rectTransform,p.x,p.y-arc*22);
                    f.car.rectTransform.localEulerAngles=new Vector3(0,0,Mathf.Sign(a.x-b.x)*arc*16);
                }
                yield return null;
            }
            foreach (var f in flights)
            {
                cars[f.to]=f.car;
                var p=Cell(f.to);
                Pos(f.car.rectTransform,p.x,p.y);
                f.car.rectTransform.localRotation=Quaternion.identity;
                fx.Ring(p,Select,carSize.x*.68f);
            }
            Refresh();
        }

        // Use the real berth pitch, even on a full ferry. The selected car(s)
        // keep their current slots. Borrow only the columns the triple lacks.
        internal static int MagnetStart(int occupied,int incoming,int capacity) =>
            Mathf.Min(occupied-(3-incoming),capacity-3);

        public IEnumerator Attract(int[] sources,char paint,int streak)
        {
            BeginBoost();
            var color=Paint[paint];
            int waiting=3-sources.Length;
            int first=parked.Count-waiting;
            int start=MagnetStart(parked.Count,sources.Length,puzzle.Capacity);
            var group=new RawImage[3];
            var origins=new Vector2[3];
            int next=0;
            for (int i=0;i<3;i++)
            {
                int slot=start+i;
                if (slot>=first && slot<parked.Count)
                {
                    group[i]=parked[slot];
                    origins[i]=Bay(slot);
                }
                else
                {
                    int id=sources[next++];
                    origins[i]=SourcePoint(id);
                    group[i]=SourceCar(id);
                    if (id<0) spareCars[-1-id]=null;
                    else cars[id]=null;
                    group[i].rectTransform.SetParent(deck,false);
                    group[i].rectTransform.SetAsLastSibling();
                    Pos(group[i].rectTransform,origins[i].x,origins[i].y);
                }
                group[i].color=Color.white;
                fx.Ring(origins[i],color,carSize.y*1.18f);
            }
            parked.RemoveRange(first,waiting);
            sound.Play("magnet");
            crossing=true;
            float puff=0;
            for (float elapsed=0;elapsed<.57f;elapsed+=Time.deltaTime)
            {
                // On a full queue, briefly tuck the unaffected cars underneath
                // the incoming ones. Never shift their slot or change the model.
                for (int j=start;j<first;j++)
                    Scale(parked[j].rectTransform,1-Mathf.SmoothStep(0,1,(elapsed-.22f)/.22f));
                for (int i=0;i<3;i++)
                {
                    int slot=start+i;
                    if (slot>=first && slot<first+waiting) continue;
                    float t=Mathf.Clamp01((elapsed-.04f*i)/.49f);
                    float arc=Mathf.Sin(t*Mathf.PI);
                    var target=Bay(slot);
                    var delta=target-origins[i];
                    var p=Vector2.Lerp(origins[i],target,Mathf.SmoothStep(0,1,t));
                    p.x+=arc*(i-1)*Mathf.Min(delta.magnitude*.24f,80);
                    p.y-=arc*38;
                    Pos(group[i].rectTransform,p.x,p.y);
                    if (elapsed>=puff) fx.Trail(p,color,delta.normalized);
                }
                if (elapsed>=puff) puff=elapsed+.025f;
                yield return null;
            }
            crossing=false;
            SyncReserve();
            for (int i=0;i<3;i++)
            {
                // Parent to the spring-driven ship before landing. Each pop
                // then tracks its own slot instead of a stale world position.
                var rect=group[i].rectTransform;
                rect.SetParent(ferry,false);
                rect.localRotation=Quaternion.identity;
                var bay=vessel.LocalBay(start+i);
                Pos(rect,bay.x,bay.y);
            }
            vessel.TouchDown();
            yield return new WaitForSeconds(.08f);
            sound.Play("match",streak);
            float beat=.085f/HarborAudio.Pitch(streak);
            int burst=0;
            for (float time=0;time<.38f;time+=Time.deltaTime)
            {
                while (burst<3 && time>=burst*beat) fx.Pop(Bay(start+burst++),color,streak);
                for (int i=0;i<3;i++)
                {
                    float t=Mathf.Clamp01((time-i*beat)/.18f);
                    Scale(group[i].rectTransform,1-t*t);
                }
                for (int j=start;j<first;j++)
                    Scale(parked[j].rectTransform,Mathf.SmoothStep(0,1,(time-(j-start)*beat-.16f)/.13f));
                yield return null;
            }
            foreach (var car in group) Object.Destroy(car.gameObject);
            for (int j=start;j<first;j++) Scale(parked[j].rectTransform,1);
            Refresh();
        }
    }
}
