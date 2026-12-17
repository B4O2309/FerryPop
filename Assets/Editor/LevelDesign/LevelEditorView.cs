using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    public sealed partial class LevelEditorWindow
    {
        private const string Tiles = LevelData.Colors + "#.";
        private static readonly string[] Palette = { "Đỏ", "Lam", "Vàng", "Lục", "Tím", "Cam", "Thùng", "Tẩy" };
        private static readonly Color Base = new Color32(10, 32, 37, 255);
        private static readonly Color Panel = new Color32(18, 54, 60, 255);
        private static readonly Color Well = new Color32(29, 77, 81, 255);
        private static readonly Color Ink = new Color32(255, 243, 209, 255);
        private static readonly Color Muted = new Color32(180, 208, 196, 255);
        private static readonly Color Mint = new Color32(255, 196, 93, 255);
        private static readonly Color Gold = new Color32(255, 213, 102, 255);
        private static readonly Color Coral = new Color32(255, 149, 130, 255);
        private CarView car;
        private Texture fleet, crate;
        private GUIStyle label, bold, center, wrap;
        private int previousCell = -1;
        private bool beganStroke;
        private char tool;

        private void Prepare()
        {
            if (label == null)
            {
                label = new GUIStyle(EditorStyles.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
                bold = new GUIStyle(label) { fontStyle = FontStyle.Bold };
                center = new GUIStyle(bold) { alignment = TextAnchor.MiddleCenter };
                wrap = new GUIStyle(label) { wordWrap = true };
            }
            if (car && fleet && crate) return;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Car.prefab");
            car = asset ? asset.GetComponent<CarView>() : null;
            fleet = car ? car.GetComponent<UnityEngine.UI.RawImage>().texture : null;
            crate = Resources.Load<Texture2D>("Art/Harbor/Crate");
        }

        private void OnProjectChange()
        {
            car = null;
            Repaint();
        }

        private static void Fill(Rect rect, Color color, float radius = 6)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        private static Rect Pad(Rect rect, float border) =>
            new Rect(rect.x + border, rect.y + border, rect.width - border * 2, rect.height - border * 2);

        private void Text(Rect r, string value, Color color, GUIStyle style = null, int size = 12)
        {
            GUIStyle font = style ?? label;
            font.normal.textColor = color;
            font.fontSize = size;
            GUI.Label(r, value, font);
        }

        private bool Press(Rect r, string text, bool enabled = true, bool accent = false, string tooltip = "")
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Color fill = enabled ? (accent ? Mint : Well) : Base;
            Fill(r, hover ? Color.Lerp(fill, Color.white, .13f) : fill);
            Text(r, text, enabled ? (accent ? Base : Ink) : Muted * .74f, center, 12);
            using (new EditorGUI.DisabledScope(!enabled))
            {
                if (!GUI.Button(r, new GUIContent("", tooltip), GUIStyle.none)) return false;
            }
            GUI.FocusControl(null);
            field = -1;
            return true;
        }

        private void Tile(Rect r, char token)
        {
            int i = Tiles.IndexOf(token);
            if (token == '.') return;
            if (token == '#' && crate)
                GUI.DrawTexture(r, crate, ScaleMode.ScaleToFit, true);
            else if (car && fleet && i >= 0 && i < (car.frames?.Length ?? 0))
            {
                float w = Mathf.Min(r.width, r.height / car.heightRatio);
                var size = new Vector2(w, w * car.heightRatio);
                GUI.DrawTextureWithTexCoords(new Rect(r.center - size * .5f, size), fleet, car.frames[i], true);
            }
            else Text(r, token.ToString(), i < 0 ? Coral : Ink, center, 16);
        }

        private void OnGUI()
        {
            Prepare();
            EditorGUI.DrawRect(new Rect(Vector2.zero, position.size), Base);
            bool locked = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling;
            if (!locked) Shortcuts();
            float full = Mathf.Max(392, position.width - 18);
            float content = full - 24;
            bool narrow = content < 722;
            float side = narrow ? content : Mathf.Clamp(content * .42f, 330, 440);
            float left = narrow ? content : content - side - 10;
            float metadata = narrow ? 105 : 63;
            float boardHeight = narrow ? Mathf.Min(515, left + 118) :
                Mathf.Max(492, Mathf.Min(704, position.height - metadata - 198));
            float mainTop = metadata + 9;
            float rightTop = narrow ? mainTop + boardHeight + 9 : mainTop;
            float rightHeight = narrow ? 485 : boardHeight;
            float total = rightTop + rightHeight + 12;
            using (new EditorGUI.DisabledScope(locked))
            {
                Header(content);
                scroll = GUI.BeginScrollView(new Rect(0, 157, position.width, position.height - 157), scroll,
                    new Rect(0, 0, full, total));
                Metadata(new Rect(12, 0, content, metadata), narrow);
                Board(new Rect(12, mainTop, left, boardHeight));
                float right = narrow ? 12 : 22 + left;
                PalettePanel(new Rect(right, rightTop, side, 213));
                SolverPanel(new Rect(right, rightTop + 222, side, rightHeight - 222));
                GUI.EndScrollView();
            }
        }

        private void Header(float w)
        {
            float x = 12;
            Text(new Rect(x, 5, 245, 22), "FERRY POP    /    LEVEL EDITOR", Mint, bold, 12);
            Text(new Rect(x+w-124, 5, 124, 22), hasUnsavedChanges ? "Chưa lưu" : IsNew ? "Bản nháp" : "Đã lưu",
                hasUnsavedChanges ? Gold : Muted, center, 11);
            Rect pick = new Rect(x, 33, w - 184, 29);
            string name = IsNew ? $"Màn {draft.id:D2}" : Path.GetFileName(source);
            if (Press(pick, name + "   ·   " + draft.title, tooltip: "Mở hoặc tải lại màn từ JSON")) PickLevel(pick);
            if (Press(new Rect(x+w-176, 33, 66, 29), "+ Mới")) Begin(false);
            if (Press(new Rect(x+w-103, 33, 103, 29), "Nhân bản")) Begin(true);
            float d = (w + 6) / 4;
            if (Press(new Rect(x, 70, d-6, 32), "Kiểm tra", tooltip: "Kiểm tra dữ liệu, ID và lời giải"))
                ValidateLevel();
            if (Press(new Rect(x+d, 70, d-6, 32), "Lời giải", tooltip: "Xem từng lượt của một đường thắng"))
            {
                if (ValidateLevel()) ShowStep(0, false);
            }
            if (Press(new Rect(x+2*d, 70, d-6, 32), "Chơi thử", tooltip: "Play bằng bản nháp, không ghi tệp"))
                PlayTest();
            if (Press(new Rect(x+3*d, 70, d-6, 32), "Lưu JSON", accent: true))
                SaveLevel();
            string problem = LevelFiles.CheckShapeAndColors(draft);
            string status = notice ?? problem ?? "Bấm Kiểm tra để đo số chỗ cần dùng hoặc Lời giải để xem đường đi.";
            Color tone = error || notice == null && problem != null ? Coral : Muted;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                status = "Đang chạy Play. Dừng Play để tiếp tục chỉnh màn.";
                tone = Gold;
            }
            Text(new Rect(x, 104, w, 48), status, tone, wrap);
        }

        private void Metadata(Rect r, bool narrow)
        {
            Fill(r, Panel);
            float x = r.x + 12, w = r.width - 24;
            float titleW = narrow ? w - 70 : Mathf.Min(260, w * .3f);
            Text(new Rect(x, r.y+5, 60, 19), "ID", Muted, bold, 11);
            Text(new Rect(x+70, r.y+5, titleW, 19), "Tên bến", Muted, bold, 11);
            int id = EditorGUI.IntField(new Rect(x, r.y+26, 60, 22), draft.id);
            string title = EditorGUI.TextField(new Rect(x+70, r.y+26, titleW, 22), draft.title ?? "");
            float tipX = narrow ? x : x + titleW + 82;
            float tipY = r.y + (narrow ? 49 : 5);
            float tipW = narrow ? w : w - titleW - 82;
            Text(new Rect(tipX, tipY, tipW, 19), "Hướng dẫn đầu màn", Muted, bold, 11);
            string tip = EditorGUI.TextField(new Rect(tipX, tipY+21, tipW, 22), draft.tip ?? "");
            if (id == draft.id && title == (draft.title ?? "") && tip == (draft.tip ?? "")) return;
            Remember(id != draft.id ? 0 : title != draft.title ? 1 : 2);
            draft.id = id;
            draft.title = title;
            draft.tip = tip;
            Changed(true);
        }

        private void PalettePanel(Rect r)
        {
            Fill(r, Panel);
            var counts = LevelFiles.Counts(draft);
            Text(new Rect(r.x+12, r.y+7, r.width-24, 22), $"Bảng vẽ    /    {counts.Sum()} xe", Ink, bold, 14);
            float dx = (r.width - 18) / 4;
            for (int i = 0; i < Tiles.Length; i++)
            {
                Rect box = new Rect(r.x+12+(i%4)*dx, r.y+35+(i/4)*74, dx-6, 68);
                bool selected = i == brush;
                Fill(box, selected ? Mint : Well);
                if (selected) Fill(Pad(box, 2), Base);
                if (i == 7) Text(new Rect(box.x, box.y+1, box.width, 45), "×", Ink, center, 28);
                else Tile(new Rect(box.center.x-20, box.y+3, 40, 42), Tiles[i]);
                bool invalid = i < counts.Length && counts[i] % 3 != 0;
                string name = Palette[i] + (i < counts.Length ? " " + counts[i] : "");
                Text(new Rect(box.x, box.y+44, box.width, 21), name, invalid ? Coral : selected ? Mint : Ink, center, 11);
                if (!GUI.Button(box, new GUIContent("", $"{i+1}   {Palette[i]}   [{Tiles[i]}]"), GUIStyle.none)) continue;
                GUI.FocusControl(null);
                brush = i;
                StopPreview();
                field = -1;
            }
            Text(new Rect(r.x+12, r.yMax-30, r.width-24, 25),
                "Phím 1–8 đổi cọ. Số đỏ chưa đủ bộ ba.", Muted, label, 11);
        }

        private void Board(Rect r)
        {
            Fill(r, Panel);
            float x = r.x+12, y = r.y+10, w = r.width-24;
            float half = (w-6)/2;
            SizeControl(new Rect(x, y, half, 25), "Cột", Width, true);
            SizeControl(new Rect(x+half+6, y, half, 25), "Hàng", Height, false);
            Text(new Rect(x, y+31, w, 21), "LỐI LÊN PHÀ", Mint, center, 11);
            Rect body = new Rect(x, y+57, w, r.height-136);
            float cell = Mathf.Min(96, body.width / Width, body.height / Height);
            Rect grid = new Rect(body.center.x-cell*Width/2, body.y, cell*Width, cell*Height);
            Fill(new Rect(grid.x+2, grid.y-4, grid.width-4, 3), Mint, 1);
            if (GUI.enabled && preview == null) Paint(grid, cell);
            for (int i = 0; i < Height*Width; i++)
            {
                int col = i%Width, row = i/Width;
                var tile = new Rect(grid.x+col*cell, grid.y+row*cell, cell, cell);
                char c = preview == null ? draft.rows[row][col] : preview[i];
                bool next = nextMove != null && i == nextMove.Index;
                bool route = nextMove != null && Array.IndexOf(nextMove.Path, i) >= 0;
                bool hover = preview == null && tile.Contains(Event.current.mousePosition);
                Color border = next ? Gold : route || hover ? Mint : Well;
                Fill(Pad(tile, 2), border);
                if (next || hover || route) Fill(Pad(tile, 4), Well);
                if (route && c == '.') Fill(new Rect(tile.center.x-3, tile.center.y-3, 6, 6), Mint, 3);
                Tile(Pad(tile, 5), c);
            }
            float dy = r.yMax-39;
            float unit = (w+6)/3;
            if (Press(new Rect(x,dy,unit-6,27), "Hoàn tác", past.Count>0)) Restore(past, future);
            if (Press(new Rect(x+unit,dy,unit-6,27), "Làm lại", future.Count>0)) Restore(future, past);
            if (Press(new Rect(x+unit*2,dy,unit-6,27), "Xóa lưới", preview == null)) ClearBoard();
            Text(new Rect(x,dy-29,w,21), preview == null ? "Kéo để tô. Chuột phải để xóa. Ctrl+Z để lùi." :
                "Viền vàng là xe tiếp theo. Nhấn Esc để vẽ.", Muted, center, 11);
        }

        private void SizeControl(Rect r, string title, int value, bool horizontal)
        {
            Text(new Rect(r.x, r.y, r.width-82, r.height), title + "   " + value, Ink, bold);
            int delta = 0;
            if (Press(new Rect(r.xMax-72,r.y,33,r.height), "−", value>1 && preview==null)) delta = -1;
            if (Press(new Rect(r.xMax-33,r.y,33,r.height), "+", value<LevelData.MaxSide && preview==null)) delta = 1;
            if (delta != 0) ResizeBoard(horizontal ? Width+delta : Width, horizontal ? Height : Height+delta);
        }

        private void Paint(Rect area, float cell)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            bool inside = area.Contains(e.mousePosition);
            EditorGUIUtility.AddCursorRect(area, MouseCursor.ArrowPlus);
            if (e.type == EventType.MouseDown && inside && (e.button == 0 || e.button == 1))
            {
                GUI.FocusControl(null);
                GUIUtility.hotControl = id;
                tool = e.button == 1 ? '.' : Tiles[brush];
                beganStroke = false;
                previousCell = -1;
            }
            if (GUIUtility.hotControl != id) return;
            bool end = e.type == EventType.MouseUp || e.rawType == EventType.MouseUp;
            if (!end && e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return;
            if (inside)
            {
                int col = Mathf.Clamp((int)((e.mousePosition.x-area.x)/cell), 0, Width-1);
                int row = Mathf.Clamp((int)((e.mousePosition.y-area.y)/cell), 0, Height-1);
                int startX = previousCell < 0 ? col : previousCell%Width;
                int startY = previousCell < 0 ? row : previousCell/Width;
                int steps = Mathf.Max(1, Mathf.Abs(col-startX), Mathf.Abs(row-startY));
                // Interpolate across skipped events during quick drags.
                for (int k = 1; k <= steps; k++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(startX, col, (float)k/steps));
                    int y = Mathf.RoundToInt(Mathf.Lerp(startY, row, (float)k/steps));
                    if (draft.rows[y][x] == tool) continue;
                    if (!beganStroke) { Remember(); beganStroke = true; }
                    var rowData = draft.rows[y].ToCharArray();
                    rowData[x] = tool;
                    draft.rows[y] = new string(rowData);
                    Changed();
                }
                previousCell = row * Width + col;
            }
            else previousCell = -1;
            if (end) GUIUtility.hotControl = 0;
            e.Use();
            Repaint();
        }

        private void SolverPanel(Rect r)
        {
            Fill(r, Panel);
            float x = r.x+12, y = r.y+9, w = r.width-24;
            string status = analysis == null ? "Chưa kiểm tra" : HasRoute ? "Có lời giải" :
                analysis.Status == LevelAnalysis.Outcome.Unknown ? "Chưa kết luận" : "Vô nghiệm";
            Text(new Rect(x,y,w,24), "Bộ giải    /    " + status, HasRoute ? Mint : Ink, bold, 14);
            string peak = analysis != null && analysis.Peak > 0 ? analysis.Peak.ToString() : "—";
            string metric = HasRoute ? $"{analysis.Route.Length} lượt   •   Chờ tối thiểu lúc đông nhất   {peak} / 7" :
                "Kiểm tra đường đi và sức chứa của phà.";
            Text(new Rect(x,y+28,w,21), metric, Muted, label, 12);
            float dx = (w+4)/Puzzle.Capacity;
            string tray = preview?.Tray ?? "";
            for (int i = 0; i < Puzzle.Capacity; i++)
            {
                var slot = new Rect(x+i*dx,y+56,dx-4,53);
                Fill(slot, Base);
                if (i < tray.Length) Tile(Pad(slot, 2), tray[i]);
                else Text(slot, (i+1).ToString(), Well, center, 14);
            }
            string hint = nextMove != null ? $"Chọn hàng {nextMove.Index/Width+1}, cột {nextMove.Index%Width+1}" :
                preview != null ? "Đã dọn hết xe" : "Nhấn Lời giải để bắt đầu";
            Text(new Rect(x,y+117,w,24), $"Lượt {Step} / {analysis?.Route?.Length ?? 0}    ·    {hint}", Ink, bold, 12);
            if (HasRoute)
            {
                int step = EditorGUI.IntSlider(new Rect(x,y+146,w,20), Step, 0, analysis.Route.Length);
                if (step != Step) ShowStep(step, false);
            }
            else Fill(new Rect(x,y+152,w,6), Well, 3);
            float part = (w+6)/4;
            if (Press(new Rect(x,y+175,part-6,30), "Trước", Step > 0)) ShowStep(Step-1, false);
            if (Press(new Rect(x+part,y+175,part-6,30), playing ? "Dừng" : "Chạy", HasRoute, true))
                ShowStep(Step == analysis.Route.Length ? 0 : Step, !playing);
            if (Press(new Rect(x+2*part,y+175,part-6,30), "Sau", HasRoute && Step < analysis.Route.Length))
                ShowStep(Step+1, false);
            if (Press(new Rect(x+3*part,y+175,part-6,30), "Vẽ tiếp", preview != null)) StopPreview();
            Text(new Rect(x,y+208,w,34), HasRoute && analysis.Peak == 0
                ? "Đã có lời giải. Chưa chứng minh được mức chờ thấp nhất."
                : "Đếm xe chờ sau khi xóa bộ ba. Chơi thử không ghi tệp.", Muted, wrap, 11);
        }
    }
}
