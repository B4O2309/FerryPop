using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    internal sealed class Yard
    {
        readonly Ui ui;
        readonly Puzzle puzzle;
        readonly RectTransform layer, ferry;
        readonly RawImage[] cars, spaces;
        readonly RawImage halo;
        readonly List<RawImage> parked = new List<RawImage>();
        readonly Spray fx;
        readonly HarborAudio sound;
        readonly float stepX, stepY, carSize;
        readonly Vector2 origin;
        static readonly Color Dim = Hex("b3bad5");
        static readonly Color Select = Hex("78fcfa");
        static readonly Dictionary<char,Color> Paint = new Dictionary<char,Color> {
            {'R',Hex("ff4a5e")}, {'B',Hex("55caff")}, {'Y',Gold},
            {'G',Hex("5bff50")}, {'P',Hex("ea83ff")}, {'O',Hex("ff9820")}
        };
        const float FerryY=304;
        float departure=-1;
        static Vector2 Bay(int i) => new Vector2(120+110*i,FerryY);
        Vector2 Cell(int i) => origin+new Vector2(i%puzzle.Width*stepX,i/puzzle.Width*stepY);
        public int Index(Vector2 point)
        {
            Vector2 d=point-origin;
            int x=Mathf.FloorToInt(d.x/stepX+.5f), y=Mathf.FloorToInt(d.y/stepY+.5f);
            return x<0 || x>=puzzle.Width || y<0 || y>=puzzle.Height ? -1 : y*puzzle.Width+x;
        }
        public Yard(Ui ui, Puzzle puzzle, RectTransform layer, Spray fx, HarborAudio sound)
        {
            this.ui=ui;
            this.layer=layer;
            this.puzzle=puzzle;
            this.fx=fx;
            this.sound=sound;
            ferry=Group(layer,"Ferry");
            ui.Picture(ferry,"Ferry",450,FerryY-4,900,290);
            ui.Picture(layer,"Dock",450,875,900,890);
            stepX=Mathf.Min(220,744f/puzzle.Width);
            stepY=Mathf.Min(238,730f/puzzle.Height);
            carSize=Mathf.Min(stepX*.92f,stepY*.79f);
            origin=new Vector2(450-stepX*(puzzle.Width-1)/2,867-stepY*(puzzle.Height-1)/2);
            spaces=new RawImage[puzzle.Width*puzzle.Height];
            cars=new RawImage[spaces.Length];
            for (int i=0;i<cars.Length;i++)
            {
                var pos=Cell(i);
                spaces[i]=ui.Picture(layer,"Space",pos.x,pos.y,stepX*.99f,stepY*.99f);
                char tile=puzzle[i];
                if (tile=='#')
                {
                    float size=Mathf.Min(stepX,stepY)*.9f;
                    ui.Picture(layer,"Crate",pos.x,pos.y,size,size);
                }
                else if (tile!='.')
                    cars[i]=ui.Picture(layer,tile.ToString(),pos.x,pos.y,carSize,carSize*1.25f);
            }
            halo=ui.Picture(layer,"Halo",0,0,stepX,stepY);
            halo.enabled=false;
            foreach (char c in puzzle.Tray)
            {
                var p=Bay(parked.Count);
                parked.Add(ui.Picture(ferry,c.ToString(),p.x,p.y,96,120));
            }
            Refresh();
        }
        public void Refresh()
        {
            halo.enabled=false;
            for (int i=0;i<cars.Length;i++)
            {
                bool available=puzzle.CanMove(i);
                spaces[i].texture=ui.Texture(available?"Focus":"Space");
                if (cars[i] && puzzle[i]!='.')
                    cars[i].color=available?Color.white:Dim;
            }
        }
        public void Tick(float time)
        {
            float distance=departure<0?0:Mathf.SmoothStep(0,475,(time-departure)/1.5f);
            Pos(ferry,0,Mathf.Sin(time*2)*3-distance);
            if (halo.enabled) Scale(halo.rectTransform,1.02f+.033f*Mathf.Sin(time*8));
        }
        public void Depart() => departure=Time.time;
        public void Hint(int index)
        {
            var pos=Cell(index);
            Pos(halo.rectTransform,pos.x,pos.y);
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
            path.Add(new Vector2(path[path.Count-1].x,474));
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
                float size=Mathf.Lerp(carSize,96,Mathf.SmoothStep(0,1,t))*(.88f+.12f*Mathf.Min(1,t*6)+jump*.2f);
                Scale(rect,size/carSize);
                if (elapsed>=nextPuff) { fx.Trail(pt,color); nextPuff+=.025f; }
                float shift=Mathf.SmoothStep(0,1,t*1.6f);
                for (int i=move.Slot;i<parked.Count;i++)
                    Pos(parked[i].rectTransform,Bay(i).x+110*shift,FerryY);
                yield return null;
            }
            rect.SetParent(ferry,false);
            rect.localRotation=Quaternion.identity;
            Pos(rect,target.x,target.y);
            rect.sizeDelta=new Vector2(96,120);
            Scale(rect,1);
            parked.Insert(move.Slot,car);
            fx.Ring(target,color,100);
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
            int burst=0;
            for (float elapsed=0;elapsed<.36f;elapsed+=Time.deltaTime)
            {
                while (burst<3 && elapsed>=burst*.085f)
                {
                    fx.Pop(Bay(start+burst),color);
                    burst++;
                }
                for (int i=0;i<3;i++)
                {
                    float t=Mathf.Clamp01((elapsed-i*.085f)/.18f);
                    float scale=1+.42f*Mathf.Sin(Mathf.PI*t)-t*t;
                    var item=parked[start+i].rectTransform;
                    Scale(item,Mathf.Max(0,scale));
                    Pos(item,Bay(start+i).x,FerryY-70*t*t);
                    item.localEulerAngles=new Vector3(0,0,20*(1-i)*t);
                }
                yield return null;
            }
            for (int i=0;i<3;i++) Object.Destroy(parked[start+i].gameObject);
            parked.RemoveRange(start,3);
            for (float t=0;t<1 && start<parked.Count;t+=Time.deltaTime/.12f)
            {
                for (int i=start;i<parked.Count;i++)
                    Pos(parked[i].rectTransform,Bay(i).x+330*(1-Mathf.SmoothStep(0,1,t)),FerryY);
                yield return null;
            }
            for (int i=start;i<parked.Count;i++) Pos(parked[i].rectTransform,Bay(i).x,FerryY);
        }
    }
}
