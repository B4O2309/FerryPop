using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FerryPop.Ui;

namespace FerryPop
{
    internal sealed partial class Yard
    {
        readonly Puzzle puzzle;
        readonly FerryView vessel;
        readonly RectTransform ferry;
        readonly RectTransform deck;
        readonly float exitY,step,radius;
        readonly RoadGraphic trail;
        readonly Font badgeFont;
        DeckPath preview,hintRoute;
        RectTransform order;
        float orderUntil;
        readonly RawImage[] cars;
        readonly RectTransform focus;
        readonly RawImage halo;
        readonly Color dim;
        readonly List<RawImage> parked = new List<RawImage>();
        readonly Spray fx;
        readonly HarborAudio sound;
        readonly float stepX, stepY;
        readonly Vector2 carSize;
        readonly Vector2 origin;
        static readonly Color Select = Hex("93ffff");
        static readonly Dictionary<char,Color> Paint = new Dictionary<char,Color> {
            {'R',Hex("ff4a5e")}, {'B',Hex("55caff")}, {'Y',Gold},
            {'G',Hex("71f785")}, {'P',Hex("ca8cff")}, {'O',Hex("ff9832")}
        };
        float departure=-1;
        Vector2 Bay(int i) => Location(ferry)+vessel.LocalBay(i);
        void PositionParked(int index,Vector2 local) =>
            Pos(parked[index].rectTransform,local.x,local.y);
        Vector2 Cell(int i) => origin+new Vector2(i%puzzle.Width*stepX,i/puzzle.Width*stepY);
        public int Index(Vector2 point)
        {
            Vector2 d=point-origin;
            int x=Mathf.FloorToInt(d.x/stepX+.5f), y=Mathf.FloorToInt(d.y/stepY+.5f);
            if (x<0 || x>=puzzle.Width || y<0 || y>=puzzle.Height) return -1;
            int index=y*puzzle.Width+x;
            return puzzle.IsBorder(index) ? -1 : index;
        }
        public Yard(HarborHud hud, Puzzle puzzle, RectTransform layer, Spray fx, HarborAudio sound, DeckRim rim)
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
            var cell=dock.Arrange(puzzle,vessel);
            stepX=cell.x;
            stepY=cell.y;
            step=Mathf.Min(stepX,stepY);
            radius=step*dock.turnRadius;
            badgeFont=hud.heading.font;
            carSize=hud.car.SizeFor(new Vector2(stepX,stepY),vessel);
            origin=center+Location(dock.grid)-new Vector2(stepX*(puzzle.Width-1)/2,stepY*(puzzle.Height-1)/2);
            // Keep the shared turning lane between the rim and the active berths.
            float bayY=Bay(0).y;
            exitY=Mathf.Max(center.y+Location(dock.exit).y,bayY+carSize.y+5);
            Lane=new BoardingLane(Mathf.Min(step*.985f,carSize.y*1.05f),bayY+carSize.y+2);
            float shelfBottom=SparePoint(0).y+vessel.berths[0].sizeDelta.y*.5f+10;
            rim.Attach(vessel.hull,puzzle,origin-cell*.5f,cell,Mathf.Max(exitY+carSize.x*.5f,shelfBottom));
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
            InitReserve(hud.car);
            var slot=Spawn(hud.slot,layer,origin,stepX,stepY);
            focus=(RectTransform)slot.transform;
            halo=slot.hint;
            trail=RoadGraphic.Create(layer);
            for(int i=0;i<cars.Length;i++)
            {
                char tile=puzzle[i];
                if (tile!='#' && tile!='.')
                    cars[i]=SpawnCar(hud.car,layer,Cell(i),tile);
            }
            foreach (char c in puzzle.Tray)
            {
                var p=vessel.LocalBay(parked.Count);
                parked.Add(SpawnCar(hud.car,ferry,p,c));
            }
            Refresh();
        }

        RawImage SpawnCar(CarView prefab,Transform parent,Vector2 position,char paint) =>
            Spawn(prefab,parent,position,carSize.x,carSize.y).SetPaint(paint);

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
        internal DeckPath Route(Move move, bool boarding=false)
        {
            if (move.Index<0)
            {
                var from=SparePoint(-1-move.Index);
                var to=Bay(move.Slot);
                // Use the lower row as a transverse lane. Traversing the
                // midpoint would cut into the silhouettes of parked cars.
                return new DeckPath(new[] { from, new Vector2(to.x,from.y), to },radius);
            }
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

        void DisplayTrail()
        {
            // Temporarily hide a guided route while the obstruction numbers are visible.
            halo.enabled=hintRoute!=null && preview==null && !order;
            trail.Draw(preview ?? (order ? null : hintRoute),preview==null);
        }

        void Refresh()
        {
            ClearOrder();
            hintRoute=null;
            for(int i=0;i<cars.Length;i++)
                if(cars[i] && puzzle[i]!='.')
                    cars[i].color=puzzle.CanMove(i) ? Color.white : dim;
            DisplayTrail();
        }

        public void Preview(int index)
        {
            if(!puzzle.TryPlan(index,out var plan))return;
            ClearOrder();
            preview=Route(plan);
            DisplayTrail();
        }

        public void ClearPreview()
        {
            if(preview==null)return;
            preview=null;
            DisplayTrail();
        }

        void ClearOrder()
        {
            if(!order)return;
            order.gameObject.SetActive(false);
            Object.Destroy(order.gameObject);
            order=null;
            DisplayTrail();
        }

        public string BlockMessage(int index)
        {
            ClearOrder();
            var blockers=puzzle.Blockers(index);
            if(blockers.Length==0)return "Không có đường qua các khối chắn.";
            order=Group(deck,"Order to clear the deck");
            DisplayTrail();
            orderUntil=Time.time+2.25f;
            var dot=Resources.Load<Texture2D>("Art/Harbor/Dot");
            float d=Mathf.Min(48,carSize.x*.49f);
            for(int i=0;i<blockers.Length;i++)
            {
                var p=Cell(blockers[i])+new Vector2(0,carSize.y*.22f);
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
            if(puzzle.Tray.Length==puzzle.Capacity-1)return "Còn 1 chỗ! Phải ghép bộ trước.";
            return blockers.Length==1?"Xe số 1 đang chắn lối.":"Thứ tự mở lối. Nhớ giữ chỗ trên phà.";
        }
        public void Tick(float time)
        {
            AdvanceTraffic(Time.deltaTime);
            TickReserve();
            if(order && time>=orderUntil) ClearOrder();
            float launch=departure<0 ? 0 : Mathf.Clamp01((time-departure)/1.35f);
            float settle=vessel.Fly(Time.deltaTime,Mathf.Clamp01(launch*4));
            float distance=1520*launch*launch - 14*Mathf.Sin(Mathf.PI*launch);
            Pos(deck,0,Mathf.Sin(time*2.25f)*1.6f+settle-distance);
            if (halo.enabled) Scale(halo.rectTransform,1.02f+.033f*Mathf.Sin(time*8));
        }
        public void Depart() => departure=Time.time;
        public Vector2 LessonPoint(int index) => Cell(index);
        public void DismissHint()
        {
            hintRoute=null;
            DisplayTrail();
        }
        public void Hint(int index)
        {
            var pos=SourcePoint(index);
            ClearOrder();
            if(!puzzle.TryPlan(index,out var plan))return;
            hintRoute=Route(plan);
            DisplayTrail();
            Pos(focus,pos.x,pos.y);
            fx.Ring(pos,Gold,stepX);
        }
        public IEnumerator Block(int i)
        {
            int generation=actionId;
            var car=cars[i];
            if (!car) yield break;
            Vector2 pos=Cell(i);
            fx.Ring(pos,Hex("ff8c5b"),stepX*.78f);
            for (float t=0;t<1;t+=Time.deltaTime/.24f)
            {
                if (generation!=actionId || puzzle[i]=='.') yield break;
                Pos(car.rectTransform,pos.x+Mathf.Sin(t*18)*(1-t)*13,pos.y);
                yield return null;
            }
            if (generation==actionId && puzzle[i]!='.') Pos(car.rectTransform,pos.x,pos.y);
        }
        // The model records releases immediately. Bind a car once, then let
        // steering and movement run independently of the arrival animation.
        internal BoardingLane Lane { get; }
        readonly Queue<Move> waiting=new();
        readonly List<Rider> rolling=new(7);
        sealed class Rider
        {
            public RawImage image;
            public bool audible;
            public float nextPuff;
        }
        bool docking;
        float opening;
        public bool Boarding => Lane.Count>0 || waiting.Count>0;
        public bool ReadyToDock => Lane.Arrived;
        public Move FirstMove => Lane[0].move;

        public void Dispatch(Move move)
        {
            var car=SourceCar(move.Index);
            car.color=Color.white;
            var start=SourcePoint(move.Index);
            Pos(car.rectTransform,start.x,start.y);
            fx.Ring(start,Select,stepX*.73f);
            waiting.Enqueue(move);
            Launch();
            Refresh();
        }

        // Cars returning from the lower deck use a short lift through the
        // crossing lane. Keep those transitions exclusive to that lane.
        void Launch()
        {
            while (waiting.Count>0 && Lane.Count<7)
            {
                bool lift=waiting.Peek().Index<0;
                if (Lane.Count>0 && (lift || Lane[0].move.Index<0)) break;
                if (lift && docking) break;
                var move=waiting.Dequeue();
                var car=SourceCar(move.Index);
                if (lift)
                {
                    spareCars[-1-move.Index]=null;
                    car.rectTransform.SetParent(deck,false);
                    Scale(car.rectTransform,1);
                    SyncReserve();
                }
                else cars[move.Index]=null;
                car.rectTransform.SetAsLastSibling();
                Lane.Add(move,Route(move,true));
                rolling.Add(new Rider { image=car });
            }
        }

        void AdvanceTraffic(float dt)
        {
            if (waiting.Count>0) Launch();
            if (Lane.Count==0) return;
            if (!docking)
            {
                int slot=FirstMove.Slot;
                opening=slot>=parked.Count ? 1 : Mathf.Min(1,opening+dt/.105f);
                float shift=Mathf.SmoothStep(0,1,opening);
                for (int i=slot;i<parked.Count;i++)
                    PositionParked(i,Vector2.Lerp(vessel.LocalBay(i),vessel.LocalBay(i+1),shift));
            }
            // Bound the substep on frame stalls. Intersections are swept even
            // inside a substep, including a car braking at a merge.
            dt=Mathf.Min(dt,.1f);
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt*60));
            for (int k=0;k<steps;k++) Lane.Step(dt/steps,!docking && opening>=1);
            for (int i=0;i<Lane.Count;i++)
            {
                var trip=Lane[i];
                var view=rolling[i];
                var rect=view.image.rectTransform;
                Pos(rect,trip.point.x,trip.point.y);
                var turn=DeckPath.RotationFor(trip.heading);
                rect.localRotation=trip.turn>=trip.steering ? turn :
                    Quaternion.Slerp(Quaternion.identity,turn,Mathf.SmoothStep(0,1,trip.turn/trip.steering));
                if (trip.speed<=0) continue;
                if (!view.audible)
                {
                    view.audible=true;
                    sound.PlayDrive(trip.duration,Lane.Count);
                }
                if (Time.time>=view.nextPuff)
                {
                    fx.Trail(trip.point-trip.heading*(carSize.y*.43f),Paint[trip.move.Color],trip.heading);
                    view.nextPuff=Time.time+.022f+.004f*Lane.Count;
                }
            }
        }

        public IEnumerator Dock(int streak)
        {
            var move=FirstMove;
            var car=rolling[0].image;
            var rect=car.rectTransform;
            var color=Paint[move.Color];
            Lane.RemoveFirst();
            rolling.RemoveAt(0);
            opening=0;
            rect.SetParent(ferry,false);
            rect.localRotation=Quaternion.identity;
            var arrival=vessel.LocalBay(move.Slot);
            Pos(rect,arrival.x,arrival.y);
            parked.Insert(move.Slot,car);
            for (int i=move.Slot+1;i<parked.Count;i++) PositionParked(i,vessel.LocalBay(i));
            vessel.TouchDown();
            fx.Ring(Bay(move.Slot),color,carSize.y);
            if (!move.Matched)
            {
                sound.Play("park");
                // Next car can approach on the very next frame.
                yield break;
            }

            docking=true;
            int start=move.Slot-2;
            sound.Play("match",streak);
            float beat=.085f/HarborAudio.Pitch(streak);
            int burst=0;
            for (float elapsed=0;elapsed<.335f;elapsed+=Time.deltaTime)
            {
                while (burst<3 && elapsed>=burst*beat)
                {
                    fx.Pop(Bay(start+burst),color,streak);
                    burst++;
                }
                for (int i=0;i<3;i++)
                {
                    float t=Mathf.Clamp01((elapsed-i*beat)/.155f);
                    float scale=1-t*t;
                    var item=parked[start+i].rectTransform;
                    Scale(item,Mathf.Max(0,scale));
                    var slot=vessel.LocalBay(start+i);
                    Pos(item,slot.x,slot.y-70*t*t);
                    item.localEulerAngles=new Vector3(0,0,9*(1-i)*t);
                }
                yield return null;
            }
            for (int i=0;i<3;i++) Object.Destroy(parked[start+i].gameObject);
            parked.RemoveRange(start,3);
            for (float t=0;t<1 && start<parked.Count;t+=Time.deltaTime/.095f)
            {
                for (int i=start;i<parked.Count;i++)
                    PositionParked(i,Vector2.Lerp(vessel.LocalBay(i+3),vessel.LocalBay(i),Mathf.SmoothStep(0,1,t)));
                yield return null;
            }
            for (int i=start;i<parked.Count;i++) PositionParked(i,vessel.LocalBay(i));
            docking=false;
        }
    }
}
