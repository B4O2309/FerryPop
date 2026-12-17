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
        readonly RectTransform deck;
        readonly float exitY,step,radius;
        readonly RoadGraphic trail;
        readonly Font badgeFont;
        DeckPath preview,hintRoute;
        int previewIndex;
        RectTransform order;
        float orderUntil;
        readonly RawImage[] cars;
        readonly RectTransform focus;
        readonly RawImage halo;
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
            deck=layer;
            var dock=Object.Instantiate(hud.dock,layer,false);
            var center=Location((RectTransform)dock.transform);
            exitY=center.y+Location(dock.exit).y;
            stepX=Mathf.Min(dock.maxCell.x,dock.grid.sizeDelta.x/puzzle.Width);
            stepY=Mathf.Min(dock.maxCell.y,dock.grid.sizeDelta.y/puzzle.Height);
            step=Mathf.Min(stepX,stepY);
            radius=step*dock.turnRadius;
            badgeFont=hud.heading.font;
            carHeightRatio=hud.car.heightRatio;
            carSize=Mathf.Min(stepX,stepY/carHeightRatio)*dock.vehicleScale;
            origin=center+Location(dock.grid)-new Vector2(stepX*(puzzle.Width-1)/2,stepY*(puzzle.Height-1)/2);
            cars=new RawImage[puzzle.Width*puzzle.Height];
            var rows=new string[puzzle.Height];
            for (int y=0;y<rows.Length;y++)
            {
                var row=new char[puzzle.Width];
                for (int x=0;x<row.Length;x++) row[x]=puzzle[y*puzzle.Width+x];
                rows[y]=new string(row);
            }
            foreach(var block in DeckBlocks.Group(rows))
            {
                var pos=origin+Vector2.Scale(block.center-Vector2.one*.5f,new Vector2(stepX,stepY));
                var module=Spawn(hud.obstacle,layer,pos,stepX*(block.width-.035f),stepY*(block.height-.035f));
                module.texture=DeckBlocks.Texture(block);
                module.uvRect=DeckBlocks.UV(block);
            }
            var slot=Spawn(hud.slot,layer,origin,stepX,stepY);
            focus=(RectTransform)slot.transform;
            halo=slot.hint;
            trail=RoadGraphic.Create(layer);
            for(int i=0;i<cars.Length;i++)
            {
                char tile=puzzle[i];
                if (tile!='#' && tile!='.')
                    cars[i]=Spawn(hud.car,layer,Cell(i),carSize,carSize*carHeightRatio).SetPaint(tile);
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

        // Only a committed move continues into a berth. Holding a car never
        // rearranges other cars or implies that an exit owns a particular bay.
        DeckPath Route(Move move, bool boarding=false)
        {
            int n=move.Path.Length;
            var route=new Vector2[n+(boarding ? 3 : 1)];
            for(int i=0;i<n;i++) route[i]=Cell(move.Path[i]);
            route[n]=new Vector2(route[n-1].x,exitY);
            if (boarding)
            {
                var stop=Bay(move.Slot);
                route[n+1]=new Vector2(stop.x,exitY);
                route[n+2]=stop;
            }
            return new DeckPath(route,radius);
        }

        void DisplayTrail() => trail.Draw(preview ?? hintRoute,preview==null);

        void Refresh()
        {
            ClearOrder();
            halo.enabled=false;
            hintRoute=null;
            for(int i=0;i<cars.Length;i++)
                if(cars[i] && puzzle[i]!='.')
                    cars[i].color=puzzle.TryPlan(i,out _) ? Color.white : dim;
            DisplayTrail();
        }

        public void Preview(int index)
        {
            if(!puzzle.TryPlan(index,out var plan))return;
            ClearOrder();
            halo.enabled=false;
            preview=Route(plan);
            Scale(cars[index].transform,.91f);
            previewIndex=index;
            DisplayTrail();
        }

        public void ClearPreview()
        {
            if(preview==null)return;
            Scale(cars[previewIndex].transform,1);
            preview=null;
            halo.enabled=hintRoute!=null;
            DisplayTrail();
        }

        void ClearOrder()
        {
            if(!order)return;
            order.gameObject.SetActive(false);
            Object.Destroy(order.gameObject);
            order=null;
        }

        public string BlockMessage(int index)
        {
            ClearOrder();
            var blockers=puzzle.Blockers(index);
            if(blockers.Length==0)return "Không có đường qua các khối chắn.";
            halo.enabled=false;
            hintRoute=null;
            DisplayTrail();
            order=Group(deck,"Order to clear the deck");
            orderUntil=Time.time+2.25f;
            var dot=Resources.Load<Texture2D>("Art/Harbor/Dot");
            float d=Mathf.Clamp(step*.48f,49,75);
            for(int i=0;i<blockers.Length;i++)
            {
                var p=Cell(blockers[i])+new Vector2(0,step*.12f);
                var disk=Group(order,"Clear "+(i+1),p.x,p.y,d,d);
                var rim=disk.gameObject.AddComponent<RawImage>();
                rim.texture=dot;
                rim.raycastTarget=false;
                var fill=Group(disk,"Badge",0,0,d-7,d-7).gameObject.AddComponent<RawImage>();
                fill.texture=dot;
                fill.color=Hex("283D87");
                fill.raycastTarget=false;
                var label=Group(disk,"Number",0,0,d,d).gameObject.AddComponent<Text>();
                label.font=badgeFont;
                label.fontSize=(int)(d*(i>=9?.5f:.65f));
                label.text=(i+1).ToString();
                label.alignment=TextAnchor.MiddleCenter;
                label.verticalOverflow=VerticalWrapMode.Overflow;
                label.raycastTarget=false;
            }
            if(puzzle.Tray.Length==6)return "Còn 1 chỗ! Phải ghép bộ trước.";
            return blockers.Length==1?"Xe số 1 đang chắn lối.":"Thứ tự mở lối. Nhớ giữ chỗ trên phà.";
        }
        public void Tick(float time)
        {
            if(order && time>=orderUntil) ClearOrder();
            float launch=departure<0 ? 0 : Mathf.Clamp01((time-departure)/1.35f);
            float settle=vessel.Fly(Time.deltaTime,Mathf.Clamp01(launch*4));
            float distance=1520*launch*launch - 14*Mathf.Sin(Mathf.PI*launch);
            Pos(deck,0,Mathf.Sin(time*2.25f)*1.6f+settle-distance);
            if (halo.enabled) Scale(halo.rectTransform,1.02f+.033f*Mathf.Sin(time*8));
        }
        public void Depart() => departure=Time.time;
        public void Hint(int index)
        {
            var pos=Cell(index);
            ClearOrder();
            if(!puzzle.TryPlan(index,out var plan))return;
            hintRoute=Route(plan);
            DisplayTrail();
            Pos(focus,pos.x,pos.y);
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
            var path=Route(move,true);
            float duration=(.35f+path.Length*.00035f)/Mathf.Min(2.4f,1+backlog*.45f);
            float nextPuff=0;
            for (float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float t=elapsed/duration;
                float distance=path.Length*Mathf.Lerp(t,Mathf.SmoothStep(0,1,t),.66f);
                Vector2 pt=path.Sample(distance,out var tangent);
                Pos(rect,pt.x,pt.y);
                // Look a fraction of a car length ahead and behind so the
                // body eases into the bend, including closely spaced S turns.
                float lead=step*.22f;
                Vector2 direction=path.Sample(distance+lead,out _)-path.Sample(distance-lead,out _);
                var heading=Vector2.Lerp(tangent,direction.normalized,.65f);
                float angle=-Mathf.Atan2(heading.x,-heading.y)*Mathf.Rad2Deg;
                rect.localRotation=Quaternion.Euler(0,0,angle*Mathf.SmoothStep(0,1,t*8));
                float size=Mathf.Lerp(carSize*.88f,ParkWidth,Mathf.SmoothStep(0,1,t*2.25f));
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
            for (int i=move.Slot+1;i<parked.Count;i++) PositionParked(i,vessel.LocalBay(i));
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
