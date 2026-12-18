using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FerryPop.Editor
{
    public static class TrafficTests
    {
        [MenuItem("Ferry Pop/Tests/Traffic")]
        public static void Run()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameplayHUD.prefab");
            var hud=prefab.GetComponent<HarborHud>();
            var scene=EditorSceneManager.NewPreviewScene();
            int levels=0, moves=0;
            try
            {
                foreach (var level in Catalog.Load())
                {
                    var puzzle=new Puzzle(level);
                    var solution=Solver.Solve(puzzle,300000).Moves;
                    if (solution==null) throw new InvalidOperationException($"[Traffic] No solution for level {level.id}.");
                    var root=new GameObject("Traffic test",typeof(RectTransform));
                    SceneManager.MoveGameObjectToScene(root,scene);
                    using var rim=new DeckRim();
                    var yard=new Yard(hud,puzzle,(RectTransform)root.transform,null,null,rim);
                    var route=new (Move move,DeckPath path)[solution.Length];
                    for (int i=0;i<solution.Length;i++)
                    {
                        if (!puzzle.TryMove(solution[i],out var move))
                            throw new InvalidOperationException($"[Traffic] Illegal move {i} on level {level.id}.");
                        route[i]=(move,yard.Route(move,true));
                    }
                    if (puzzle.Status!=GameStatus.Won)
                        throw new InvalidOperationException($"[Traffic] Incomplete solution for level {level.id}.");
                    foreach (int fps in new[] {60,30,12}) Simulate(yard.Lane,route,level.id,fps);
                    levels++;
                    moves+=solution.Length;
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            Debug.Log($"[Traffic] PASS {levels} levels, {moves} simultaneous requests at each of 60, 30 and 12 FPS, clearance and ordered docking.");
        }

        // Burst every tap at once, including those that depend on earlier cars
        // clearing the same junction or the previous triple vacating its bays.
        static void Simulate(BoardingLane lane,(Move move,DeckPath path)[] route,int level,int fps)
        {
            Exception Failure(string reason) => new InvalidOperationException($"[Traffic] Level {level} at {fps} FPS: {reason}");
            foreach (var item in route) lane.Add(item.move,item.path);
            float dt=1f/fps, nextDock=0, gap=lane.Clearance-1.5f;
            if (!(gap>0)) throw Failure("No clearance.");
            int landed=0, peak=0, stalled=0;
            while (lane.Count>0)
            {
                if (++stalled>fps*3) throw Failure($"No arrival for three seconds at move {landed+1}.");
                bool admit=nextDock<=0;
                lane.Step(dt,admit);
                nextDock-=dt;
                int moving=0;
                for (int i=0;i<lane.Count;i++)
                {
                    var trip=lane[i];
                    if (!(trip.point.sqrMagnitude<float.PositiveInfinity && trip.heading.sqrMagnitude<float.PositiveInfinity &&
                        trip.distance>=0 && trip.distance<=trip.route.Length && trip.speed>=0 && trip.speed<float.PositiveInfinity))
                        throw Failure($"Invalid travel state at move {landed+i+1}.");
                    if (trip.speed>0) moving++;
                    if ((i!=0 || !admit) && trip.distance>trip.gate+.01f)
                        throw Failure($"Move {landed+i+1} entered a closed berth.");
                    for (int j=0;j<i;j++)
                    {
                        Vector2 delta=trip.point-lane[j].point;
                        if (delta.sqrMagnitude<gap*gap)
                            throw Failure($"Moves {landed+j+1} and {landed+i+1} are {delta.magnitude:F2} apart, expected at least {gap:F2}.");
                    }
                }
                peak=Math.Max(peak,moving);
                if (!lane.Arrived) continue;
                if (!admit || lane[0].move!=route[landed].move) throw Failure($"Wrong arrival at move {landed+1}.");
                if (lane[0].move.Matched) nextDock=.32f;
                lane.RemoveFirst();
                landed++;
                stalled=0;
            }
            if (landed!=route.Length || peak<2) throw Failure($"Arrivals {landed}/{route.Length}, peak concurrency {peak}.");
        }
    }
}
