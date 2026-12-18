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
            CheckProgressKeys();
            TrafficTests.Run();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameplayHUD.prefab");
            var hud = prefab.GetComponent<HarborHud>();
            var levels = Catalog.Load();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                CheckReserve(hud,scene);
                CheckMagnetSlots();
                foreach (var level in levels)
                {
                    if (level.border != null && level.border.Active) CheckPerimeter(hud, level, scene);
                    var sample = Catalog.FromJson(JsonUtility.ToJson(level));
                    for (int n = LevelData.MinCapacity; n <= LevelData.MaxCapacity; n++)
                    {
                        sample.trayCapacity = n;
                        CheckSizes(hud, sample, scene);
                    }
                }
                foreach (string name in new[] { "06", "07" })
                {
                    var asset = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Editor/BorderExamples/{name}.json");
                    Check(asset, "Missing perimeter example " + name);
                    var level = Catalog.FromJson(asset.text);
                    CheckSizes(hud, level, scene);
                    CheckPerimeter(hud, level, scene);
                }
                var limits = new LevelData { id = 8, title = "Insets", rows = new[] { "R..", ".R.", "..R" },
                    border = new MapBorder { left = 50, bottom = 50, thickness = 50 } };
                CheckPerimeter(hud, limits, scene);
                limits.border = new MapBorder { right = 37, top = 21 };
                CheckPerimeter(hud, limits, scene);
                Debug.Log("[Fleet] PASS asymmetric and maximum insets, painted walls, hit tests and curved paths.");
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

        static void CheckProgressKeys()
        {
            var level = new LevelData { id = 1, rows = new[] { "...", "RRR" },
                trayCapacity = 5, border = new MapBorder { mask = new[] { "X.X", "..." } } };
            string first = HarborGame.WinKey(level);
            level.tip = "Try the middle gate";
            level.border.left = 5;
            Check(first == HarborGame.WinKey(level), "Cosmetic edits should keep completion.");
            level.border.mask[0] = ".XX";
            Check(first != HarborGame.WinKey(level), "Changing a gate should reset completion.");
            level.border.mask[0] = "X.X";
            level.trayCapacity = 4;
            Check(first != HarborGame.WinKey(level), "Changing capacity should reset completion.");
            level.trayCapacity = 5;
            level.rows[1] = "BBB";
            Check(first != HarborGame.WinKey(level), "Replacing the cars should reset completion.");
        }

        static void CheckMagnetSlots()
        {
            int cases=0;
            for (int n=LevelData.MinCapacity;n<=LevelData.MaxCapacity;n++)
            for (int occupied=1;occupied<=n;occupied++)
            for (int waiting=1;waiting<=Math.Min(occupied,2);waiting++)
            {
                int start=Yard.MagnetStart(occupied,3-waiting,n);
                Check(start>=0 && start+2<n,"Magnet exceeds the ferry.");
                Check(start<=occupied-waiting && start+3>=occupied,"Magnet moved the target.");
                Check(occupied-waiting-start==Math.Max(0,occupied+3-waiting-n),
                    "Magnet unnecessarily obscured an unrelated car.");
                cases++;
            }
            Debug.Log($"[Fleet] PASS magnet alignment for {cases} single/pair and full ferry states.");
        }

        static void CheckReserve(HarborHud hud, Scene scene)
        {
            // Full top row exercises the tightest clearance on a custom map.
            for (int n=3;n<=7;n++)
            {
                var sample=new LevelData { id=1, title="Reserve", trayCapacity=n,
                    rows=new[] { "RRRBB", "..B..", ".....", "....." } };
                var model=new Puzzle(sample);
                Check(model.TryMove(0,out _) && model.TryReserve(out _),"Cannot prepare reserve.");
                var root=new GameObject("Reserve test",typeof(RectTransform));
                SceneManager.MoveGameObjectToScene(root,scene);
                using var rim=new DeckRim();
                var yard=new Yard(hud,model,(RectTransform)root.transform,null,null,rim);
                var shelf=root.transform.Find("Reserve");
                var dock=root.GetComponentInChildren<DockView>();
                var ferry=root.GetComponentInChildren<FerryView>();
                float top=-((RectTransform)dock.transform).anchoredPosition.y-dock.grid.anchoredPosition.y-dock.grid.sizeDelta.y*.5f;
                Check(shelf && shelf.GetComponentsInChildren<CarView>().Length==1,"Missing spare car.");
                for (int i=0;i<n;i++)
                {
                    var bay=(RectTransform)shelf.Find("Reserve "+(i+1));
                    var point=new Vector2(bay.anchoredPosition.x,-bay.anchoredPosition.y);
                    float expected=((RectTransform)ferry.transform).anchoredPosition.x+ferry.LocalBay(i).x;
                    Check(Mathf.Abs(point.x-expected)<.01f && point.y+bay.sizeDelta.y*.5f<=top,"Misaligned reserve bay.");
                    Check(yard.SpareAt(point)==(i==0 ? 0 : -1),"Reserve selected wrong slot.");
                }
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("[Fleet] PASS 3–7 reserve seats, hits, alignment and top row clearance.");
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
            using var rim = new DeckRim();
            var yard = new Yard(hud, puzzle, (RectTransform)root.transform, null, null, rim);
            var ferry = root.GetComponentInChildren<FerryView>();
            var dock = root.GetComponentInChildren<DockView>();
            Vector2 cell = Vector2.Min(dock.maxCell,
                new Vector2(dock.grid.sizeDelta.x / puzzle.Width, dock.grid.sizeDelta.y / puzzle.Height));
            Vector2 size = hud.car.SizeFor(cell, ferry);
            Check(ferry.hull.texture == hud.ferry.hull.texture && ferry.hull.texture.name == "Airship",
                $"Level {level.id} changed the shared hull.");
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

        static void CheckPerimeter(HarborHud hud, LevelData level, Scene scene)
        {
            var root = new GameObject("Bounds test", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, scene);
            var puzzle = new Puzzle(level);
            using var rim = new DeckRim();
            var yard = new Yard(hud, puzzle, (RectTransform)root.transform, null, null, rim);
            var dock = root.GetComponentInChildren<DockView>();
            var hull = root.GetComponentInChildren<FerryView>().hull;
            Check(!root.transform.Find("Deck perimeter") && !hull.raycastTarget,
                "The contour belongs to the hull and must not capture input.");
            Check(hull.material.shader.name == "FerryPop/Cloud Hull" && hull.material.GetTexture("_Face"),
                "Missing integrated contour on the airship.");
            Check(!ShaderUtil.ShaderHasError(hull.material.shader), "Hull shader failed to compile.");
            var cell = new Vector2(dock.grid.rect.width / puzzle.Width, dock.grid.rect.height / puzzle.Height);
            var center = ((RectTransform)dock.transform).anchoredPosition + dock.grid.anchoredPosition;
            center.y *= -1;
            var start = center - dock.grid.rect.size * .5f;
            var edge = level.border;
            Check(Mathf.Abs((center.x-450)/cell.x - (edge.left-edge.right)*.005f) < .001f,
                "Left and right margins shifted the board incorrectly.");
            var initial = hud.dock.grid;
            float y0 = -((RectTransform)hud.dock.transform).anchoredPosition.y - initial.anchoredPosition.y;
            // Measure from the bottom of the real, resized berth. Boards with
            // a selectable first row must leave room for one more row below it.
            float allowedHeight=initial.sizeDelta.y;
            if (level.rows[0].IndexOfAny(LevelData.Colors.ToCharArray())>=0)
            {
                var ferry=root.GetComponentInChildren<FerryView>();
                var first=ferry.berths[0];
                float lowerBayBottom=-((RectTransform)ferry.transform).anchoredPosition.y-
                    first.anchoredPosition.y+first.rect.height*1.5f;
                float taken=Mathf.Max(0,lowerBayBottom+12-(y0-allowedHeight*.5f));
                y0+=taken*.5f;
                allowedHeight-=taken;
            }
            Check(Mathf.Abs((center.y-y0)/cell.y - (edge.top-edge.bottom)*.005f) < .001f,
                "Top and bottom margins shifted the board incorrectly.");
            var extent = Vector2.Scale(cell, new Vector2(
                puzzle.Width + (2*edge.thickness + edge.left + edge.right)*.01f,
                puzzle.Height + (2*edge.thickness + edge.top + edge.bottom)*.01f));
            var envelope = Vector2.Min(new Vector2(initial.sizeDelta.x,allowedHeight), Vector2.Scale(hud.dock.maxCell,
                new Vector2(puzzle.Width, puzzle.Height)));
            Check(Vector2.Distance(extent, envelope) < .01f, "Insets changed the outer deck dimensions.");
            for (int i = 0; i < level.rows.Length*puzzle.Width; i++)
            {
                int x = i % puzzle.Width, y = i / puzzle.Width;
                var point = start + Vector2.Scale(cell,new Vector2(x+.5f,y+.5f));
                Check(yard.Index(point) == (edge.Contains(x,y) ? -1 : i), "Wrong hit at " + i);
            }
            Check(yard.Index(start - Vector2.one) == -1 && yard.Index(start + dock.grid.rect.size + Vector2.one) == -1,
                "Hit outside the inner rectangle.");
            var solution = Solver.Solve(puzzle);
            Check(solution.Moves != null, "Missing perimeter solution.");
            foreach (int index in solution.Moves)
            {
                Check(puzzle.TryMove(index,out var move), "Illegal example move.");
                var path = yard.Route(move, true);
                for (float distance=0; distance<path.Length; distance+=2)
                {
                    Vector2 p = path.Sample(distance, out _);
                    if (p.y < start.y) continue; // Ferry and transverse lane
                    int hit = yard.Index(p);
                    Check(hit >= 0 && puzzle[hit] != '#', "Curve crosses a wall on move " + index);
                }
            }
            Check(puzzle.Status == GameStatus.Won, "Incomplete perimeter solution.");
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
