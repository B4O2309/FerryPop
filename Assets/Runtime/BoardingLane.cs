using System.Collections.Generic;
using UnityEngine;

namespace FerryPop
{
    // Earlier taps own the part of their route they have not yet driven.
    // Reserving the whole remaining centreline also handles opposing turns:
    // a later car can never enter a junction and trap its predecessor.
    internal sealed class BoardingLane
    {
        internal sealed class Trip
        {
            public readonly Move move;
            public readonly DeckPath route;
            public readonly float gate, steering, duration;
            public float phase, distance, turn, speed;
            public Vector2 point, heading;

            public Trip(Move move, DeckPath path, float guardY)
            {
                this.move=move;
                route=path;
                point=path.Sample(0,out heading);
                steering=Quaternion.Angle(Quaternion.identity,path.RotationAt(0))/1250f;
                duration=.19f+path.Length*.00031f;
                // Wait below the parked row until its previous insertion or
                // triple is complete. The final approach is monotone in y.
                float a=0,b=path.Length;
                for (int i=0;i<14;i++)
                {
                    float d=(a+b)*.5f;
                    if (path.Sample(d,out _).y>=guardY) a=d;
                    else b=d;
                }
                gate=a;
            }
        }

        readonly List<Trip> trips=new(8);
        readonly float clearance, guardY;
        public int Count => trips.Count;
        public Trip this[int i] => trips[i];
        public bool Arrived => Count>0 && trips[0].distance>=trips[0].route.Length;
        public float Clearance => clearance;

        public BoardingLane(float clearance,float guardY)
        {
            this.clearance=clearance;
            this.guardY=guardY;
        }

        public void Add(Move move,DeckPath path) => trips.Add(new Trip(move,path,guardY));
        public void RemoveFirst() => trips.RemoveAt(0);

        bool Blocked(int index,Vector2 candidate)
        {
            for (int j=index-1;j>=0;j--)
            {
                Trip front=trips[j];
                if (front.route.IntersectsTail(candidate,front.distance,front.point,clearance))
                    return true;
            }
            return false;
        }

        public void Step(float dt,bool admit)
        {
            float pace=1+Mathf.Min(3,Count-1)*.13f;
            for (int i=0;i<Count;i++)
            {
                var car=trips[i];
                car.speed=0;
                if (car.turn<car.steering)
                {
                    car.turn=Mathf.Min(car.steering,car.turn+dt*pace);
                    continue;
                }

                float limit=i==0 && admit ? car.route.Length : car.gate;
                if (car.distance>=limit) continue;
                float prev=car.distance;
                float nextPhase=Mathf.Min(1,car.phase+dt*pace/car.duration);
                float desired=car.route.Length*Mathf.Lerp(nextPhase,
                    Mathf.SmoothStep(0,1,nextPhase),.54f);
                if (nextPhase==1) desired=car.route.Length;
                float goal=Mathf.Min(limit,desired);
                // Sweep a large frame in short sections, never just teleport
                // to its endpoint. A blocked trip spends no animation time.
                while (car.distance<goal)
                {
                    float d=Mathf.Min(goal,car.distance+clearance*.072f);
                    var pos=car.route.Sample(d,out var tangent);
                    if (Blocked(i,pos)) break;
                    car.distance=d;
                    car.point=pos;
                    car.heading=tangent;
                }
                car.speed=(car.distance-prev)/Mathf.Max(dt,.00001f);
                if (desired<=prev) continue;
                float fraction=(car.distance-prev)/(desired-prev);
                car.phase=Mathf.Lerp(car.phase,nextPhase,fraction);
            }
        }
    }
}
