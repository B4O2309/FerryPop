using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FerryPop.Editor
{
    public static class FleetTests
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("[Fleet] " + detail);
        }

        [MenuItem("Ferry Pop/Tests/Fleet")]
        public static void Run()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameplayHUD.prefab");
            var hud = prefab.GetComponent<HarborHud>();
            var levels = Catalog.Load();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var level in levels)
                {
                    var sample = Catalog.FromJson(JsonUtility.ToJson(level));
                    for (int n = LevelData.MinCapacity; n <= LevelData.MaxCapacity; n++)
                    {
                        sample.trayCapacity = n;
                        CheckSizes(hud, sample, scene);
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }

            foreach (Vector2 direction in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                CheckHeading(new[] { Vector2.zero, direction * 200 });
            foreach (int sign in new[] { -1, 1 })
            {
                var start = new Vector2(0, 150);
                var end = new Vector2(sign * 150, 0);
                CheckHeading(new[] { start, Vector2.zero, end, end - start });
                var shift = new Vector2(sign * 4, 0);
                CheckHeading(new[] { start, Vector2.zero, shift, shift - start });
            }
            Debug.Log($"[Fleet] PASS all 3–7 berth layouts on {levels.Length} levels, cardinal headings, bends and offsets.");
        }

        static void CheckSizes(HarborHud hud, LevelData level, Scene scene)
        {
            // Rebuild a partially occupied board as on undo. Check real prefab
            // instances, including any inherited scale from the ferry hierarchy.
            var puzzle = new Puzzle(level);
            var moves = puzzle.Available();
            Check(moves.Length > 0 && puzzle.TryMove(moves[0], out _), $"Level {level.id} needs an opening move.");
            var root = new GameObject("Fleet test", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, scene);
            var yard = new Yard(hud, puzzle, (RectTransform)root.transform, null, null);
            var ferry = root.GetComponentInChildren<FerryView>();
            var dock = root.GetComponentInChildren<DockView>();
            Vector2 cell = Vector2.Min(dock.maxCell,
                new Vector2(dock.grid.sizeDelta.x / puzzle.Width, dock.grid.sizeDelta.y / puzzle.Height));
            Vector2 size = hud.car.SizeFor(cell, ferry);
            bool garden = puzzle.Width <= 4 && puzzle.Height <= 4;
            Check((ferry.hull.texture == ferry.garden) == garden, "Deck does not fit board dimensions.");
            Check(Mathf.Abs(ferry.LocalBay(0).x + ferry.LocalBay(puzzle.Capacity-1).x) < .01f,
                "Active berths are not centred.");
            Check(size.x > 0 && size.y > 0 && size.x <= cell.x && size.y <= cell.y,
                $"Level {level.id} car {size} exceeds cell {cell}.");
            for (int i = 0; i < ferry.berths.Length; i++)
            {
                Check(ferry.berths[i].gameObject.activeSelf == (i < puzzle.Capacity), "Wrong visible berth count.");
                if (i >= puzzle.Capacity) continue;
                Vector2 bay = ferry.berths[i].rect.size;
                Check(size.x <= bay.x && size.y <= bay.y, $"Level {level.id} car {size} exceeds berth {i+1} {bay}.");
                if (i > 0) Check(ferry.LocalBay(i).x - ferry.LocalBay(i-1).x >= size.x, "Adjacent cars overlap.");
            }
            int parked = 0, board = 0;
            foreach (var car in root.GetComponentsInChildren<CarView>())
            {
                var rect = (RectTransform)car.transform;
                if (rect.IsChildOf(ferry.transform)) parked++;
                else
                {
                    board++;
                    var p = rect.anchoredPosition;
                    int index = yard.Index(new Vector2(p.x, -p.y));
                    Check(index >= 0 && puzzle[index] != '.' && puzzle[index] != '#', "Car outside hit grid.");
                }
                Vector2 actual = Vector2.Scale(rect.rect.size, rect.lossyScale);
                Check(Vector2.Distance(actual, size) < .01f, $"Level {level.id} expected {size}, found {actual}.");
            }
            Check(parked == puzzle.Tray.Length && board == puzzle.Remaining && parked > 0 && board > 0,
                $"Level {level.id} must compare both parked and waiting cars.");
        }

        static void CheckHeading(Vector2[] points)
        {
            var path = new DeckPath(points, 44);
            for (int i = 0; i <= 100; i++)
            {
                float d = path.Length * i / 100;
                // Derive motion from positions independently of the rotation calculation.
                Vector2 delta = path.Sample(d + .5f, out _) - path.Sample(d - .5f, out _);
                Vector3 forward = new Vector3(delta.x, -delta.y, 0).normalized;
                Vector3 nose = path.RotationAt(d) * Vector3.up;
                Check(Vector3.Dot(nose, forward) > .99f, $"At {d} nose {nose} disagrees with motion {forward}.");
            }
        }
    }
}
