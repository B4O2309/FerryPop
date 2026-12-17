using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    internal sealed class Yard
    {
        readonly Puzzle puzzle;
        readonly FerryView vessel;
        readonly RectTransform ferry;
        readonly Vector2 home;
        readonly float exitY;
        readonly RawImage[] cars;
        readonly ParkingSlotView[] spaces;
        RawImage halo;
        readonly Color dim;
        readonly List<RawImage> parked = new List<RawImage>();
        readonly Spray fx;
        readonly HarborAudio sound;
        readonly float stepX, stepY, carSize, carHeightRatio;
        readonly Vector2 origin;
        static readonly Color Select = Hex("93ffff");
        static readonly Dictionary<char,Color> Paint = new Dictionary<char,Color> {
            {'R',Hex("ff4a5e")}, {'B',Hex("55caff")}, {'Y',Gold},
            {'G',Hex("71f785")}, {'P',Hex("ca8cff")}, {'O',Hex("ff9832")}
        };
        float ParkWidth => vessel.parkedWidth;
        float departure=-1;
        Vector2 Bay(int i) => Location(ferry)+vessel.LocalBay(i);
        void PositionParked(int index,Vector2 local) =>
            Pos(parked[index].rectTransform,local.x,local.y);
        Vector2 Cell(int i) => origin+new Vector2(i%puzzle.Width*stepX,i/puzzle.Width*stepY);
        public int Index(Vector2 point)
        {
            Vector2 d=point-origin;
            int x=Mathf.FloorToInt(d.x/stepX+.5f), y=Mathf.FloorToInt(d.y/stepY+.5f);
            return x<0 || x>=puzzle.Width || y<0 || y>=puzzle.Height ? -1 : y*puzzle.Width+x;
        }
        public Yard(HarborHud hud, Puzzle puzzle, RectTransform layer, Spray fx, HarborAudio sound)
        {
            this.puzzle=puzzle;
            this.fx=fx;
            this.sound=sound;
            dim=hud.car.blockedTint;
            vessel=Object.Instantiate(hud.ferry,layer,false);
            ferry=(RectTransform)vessel.transform;
            home=Location(ferry);
            var dock=Object.Instantiate(hud.dock,layer,false);
            var center=Location((RectTransform)dock.transform);
            exitY=center.y+Location(dock.exit).y;
            stepX=Mathf.Min(dock.maxCell.x,dock.grid.sizeDelta.x/puzzle.Width);
            stepY=Mathf.Min(dock.maxCell.y,dock.grid.sizeDelta.y/puzzle.Height);
            carHeightRatio=hud.car.heightRatio;
            carSize=Mathf.Min(stepX,stepY/carHeightRatio)*dock.vehicleScale;
            origin=center+Location(dock.grid)-new Vector2(stepX*(puzzle.Width-1)/2,stepY*(puzzle.Height-1)/2);
            spaces=new ParkingSlotView[puzzle.Width*puzzle.Height];
            cars=new RawImage[spaces.Length];

            for (int i=0;i<cars.Length;i++)
            {
                var pos=Cell(i);
                spaces[i]=Spawn(hud.slot,layer,pos,stepX*.985f,stepY*.985f);
                char tile=puzzle[i];
                if (tile=='#')
                {
                    float size=Mathf.Min(stepX,stepY)*.92f;
                    Spawn(hud.obstacle,layer,pos,size,size);
                }
                else if (tile!='.')
                    cars[i]=Spawn(hud.car,layer,pos,carSize,carSize*carHeightRatio).SetPaint(tile);
            }
            foreach (char c in puzzle.Tray)
            {
                var p=vessel.LocalBay(parked.Count);
                parked.Add(Spawn(hud.car,ferry,p,ParkWidth,ParkWidth*carHeightRatio).SetPaint(c));
            }
            Refresh();
        }

        static Vector2 Location(RectTransform rect) =>
            new Vector2(rect.anchoredPosition.x,-rect.anchoredPosition.y);

        static T Spawn<T>(T prefab,Transform parent,Vector2 position,float width,float height) where T:Component
        {
            T instance=Object.Instantiate(prefab,parent,false);
            var rect=(RectTransform)instance.transform;
            Pos(rect,position.x,position.y);
            rect.sizeDelta=new Vector2(width,height);
            return instance;
        }

        void Refresh()
        {
            halo=null;
            for (int i=0;i<cars.Length;i++)
            {
                bool available=puzzle.CanMove(i);
                spaces[i].SetAccess(available);
                if (cars[i] && puzzle[i]!='.')
                    cars[i].color=available?Color.white:dim;
            }
        }
        public void Tick(float time)
        {
            float launch=departure<0 ? 0 : Mathf.Clamp01((time-departure)/1.35f);
            float settle=vessel.Fly(Time.deltaTime,Mathf.Clamp01(launch*4));
            float distance=560*launch*launch - 14*Mathf.Sin(Mathf.PI*launch);
            Pos(ferry,home.x,home.y+Mathf.Sin(time*2.25f)*4+settle-distance);
            if (halo && halo.enabled) Scale(halo.rectTransform,1.02f+.033f*Mathf.Sin(time*8));
        }
        public void Depart() => departure=Time.time;
        public void Hint(int index)
        {
            var pos=Cell(index);
            if (halo) halo.enabled=false;
            halo=spaces[index].hint;
            halo.enabled=true;
            fx.Ring(pos,Gold,stepX);
        }
        public IEnumerator Block(int i)
        {
            var car=cars[i];
            if (!car) yield break;
            Vector2 pos=Cell(i);
            fx.Ring(pos,Hex("ff8c5b"),stepX*.78f);
            for (float t=0;t<1;t+=Time.deltaTime/.24f)
            {
                if (puzzle[i]=='.') yield break;
                Pos(car.rectTransform,pos.x+Mathf.Sin(t*18)*(1-t)*13,pos.y);
                yield return null;
            }
            if (puzzle[i]!='.') Pos(car.rectTransform,pos.x,pos.y);
        }
        public void Reserve(Move move)
        {
            var car=cars[move.Index];
            car.color=Color.white;
            Scale(car.transform,.88f);
            fx.Ring(Cell(move.Index),Select,stepX*.73f);
            Refresh();
        }

        // Keep the tap order even when consecutive cars are travelling different distances.
        public IEnumerator Sail(Move move, int streak, int backlog)
        {
            var car=cars[move.Index];
            var rect=car.rectTransform;
            rect.SetAsLastSibling();
            var color=Paint[move.Color];
            sound.Play("drive");
            var path=new List<Vector2>();
            foreach (int index in move.Path) path.Add(Cell(index));
            path.Add(new Vector2(path[path.Count-1].x,exitY));
            Vector2 target=Bay(move.Slot);
            path.Add(target);
            float length=0;
            for (int i=1;i<path.Count;i++) length+=Vector2.Distance(path[i-1],path[i]);
            var duration=(.19f+length*.000145f)/Mathf.Min(1.85f,1+backlog*.32f);
            float covered=0, nextPuff=0;
            int segment=1;
            float tilt=0;
            for (float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float t=elapsed/duration;
                float distance=length*t*(1.4f-.4f*t);
                Vector2 delta=path[segment]-path[segment-1];
                while (distance>covered+delta.magnitude && segment<path.Count-1)
                {
                    covered+=delta.magnitude;
                    segment++;
                    delta=path[segment]-path[segment-1];
                }
                Vector2 pt=path[segment-1]+delta.normalized*(distance-covered);
                float jump=segment==path.Count-1 ? Mathf.Sin(Mathf.PI*(distance-covered)/delta.magnitude) : 0;
                Pos(rect,pt.x,pt.y-58*jump);
                float lean=segment==path.Count-1 ? 35*jump : 72;
                tilt=Mathf.Lerp(tilt,-delta.normalized.x*lean,Mathf.Min(1,Time.deltaTime*26));
                rect.localEulerAngles=new Vector3(0,0,tilt);
                float size=Mathf.Lerp(carSize,ParkWidth,Mathf.SmoothStep(0,1,t))*(.88f+.12f*Mathf.Min(1,t*6)+jump*.2f);
                Scale(rect,size/carSize);
                if (elapsed>=nextPuff) { fx.Trail(pt,color); nextPuff+=.025f; }
                float shift=Mathf.SmoothStep(0,1,t*1.6f);
                for (int i=move.Slot;i<parked.Count;i++)
                    PositionParked(i,Vector2.Lerp(vessel.LocalBay(i),vessel.LocalBay(i+1),shift));
                yield return null;
            }
            rect.SetParent(ferry,false);
            rect.localRotation=Quaternion.identity;
            var arrival=vessel.LocalBay(move.Slot);
            Pos(rect,arrival.x,arrival.y);
            rect.sizeDelta=new Vector2(ParkWidth,ParkWidth*carHeightRatio);
            Scale(rect,1);
            parked.Insert(move.Slot,car);
            vessel.TouchDown();
            fx.Ring(Bay(move.Slot),color,100);
            if (!move.Matched)
            {
                sound.Play("park");
                for (float t=0;t<1;t+=Time.deltaTime/.085f)
                {
                    float squash=.14f*Mathf.Sin(t*Mathf.PI);
                    rect.localScale=new Vector3(1+squash,1-squash,1);
                    yield return null;
                }
                Scale(rect,1);
                yield break;
            }

            int start=move.Slot-2;
            sound.Play("match",streak);
            float beat=.085f/HarborAudio.Pitch(streak);
            int burst=0;
            for (float elapsed=0;elapsed<.36f;elapsed+=Time.deltaTime)
            {
                while (burst<3 && elapsed>=burst*beat)
                {
                    fx.Pop(Bay(start+burst),color,streak);
                    burst++;
                }
                for (int i=0;i<3;i++)
                {
                    float t=Mathf.Clamp01((elapsed-i*beat)/.18f);
                    float scale=1+.42f*Mathf.Sin(Mathf.PI*t)-t*t;
                    var item=parked[start+i].rectTransform;
                    Scale(item,Mathf.Max(0,scale));
                    var slot=vessel.LocalBay(start+i);
                    Pos(item,slot.x,slot.y-70*t*t);
                    item.localEulerAngles=new Vector3(0,0,20*(1-i)*t);
                }
                yield return null;
            }
            for (int i=0;i<3;i++) Object.Destroy(parked[start+i].gameObject);
            parked.RemoveRange(start,3);
            for (float t=0;t<1 && start<parked.Count;t+=Time.deltaTime/.12f)
            {
                for (int i=start;i<parked.Count;i++)
                    PositionParked(i,Vector2.Lerp(vessel.LocalBay(i+3),vessel.LocalBay(i),Mathf.SmoothStep(0,1,t)));
                yield return null;
            }
            for (int i=start;i<parked.Count;i++) PositionParked(i,vessel.LocalBay(i));
        }
    }
}
