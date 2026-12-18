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
        private static readonly string[] Palette = { "Đỏ", "Lam", "Vàng", "Lục", "Tím", "Cam", "Vật cản", "Tẩy" };
        private static readonly string[] Shapes = { "1 ô", "Thanh", "Đảo", "Chữ L", "Chữ U" };
        private static readonly Color Base = new Color32(24, 32, 68, 255);
        private static readonly Color Panel = new Color32(41, 53, 96, 255);
        private static readonly Color Well = new Color32(58, 76, 136, 255);
        private static readonly Color Ink = new Color32(249, 250, 255, 255);
        private static readonly Color Muted = new Color32(192, 213, 255, 255);
        private static readonly Color Mint = new Color32(94, 243, 250, 255);
        private static readonly Color Gold = new Color32(255, 213, 102, 255);
        private static readonly Color Coral = new Color32(255, 149, 130, 255);
        private CarView car;
        private Texture fleet;
        private GUIStyle label, bold, center, wrap;
        private int previousCell = -1;
        private bool beganStroke;
        private char tool;
        private ObstacleStamp stroke;

        private void Prepare()
        {
            if (label == null)
            {
                label = new GUIStyle(EditorStyles.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
                bold = new GUIStyle(label) { fontStyle = FontStyle.Bold };
                center = new GUIStyle(bold) { alignment = TextAnchor.MiddleCenter };
                wrap = new GUIStyle(label) { wordWrap = true };
            }
            if (car && fleet) return;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Car.prefab");
            car = asset ? asset.GetComponent<CarView>() : null;
            fleet = car ? car.GetComponent<UnityEngine.UI.RawImage>().texture : null;
        }

        private void OnProjectChange()
        {
            car = null;
            if (!stockDirty) ReloadStock();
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

        private void Tile(Rect r, char token, Vector2? previewSize = null)
        {
            int i = Tiles.IndexOf(token);
            if (token == '.') return;
            if (token == '#')
                BlockArt(r, new RectInt(0, 0, 1, 1));
            else if (car && fleet && i >= 0 && i < (car.frames?.Length ?? 0))
            {
                var size = previewSize ?? car.Fit(r.size);
                GUI.DrawTextureWithTexCoords(new Rect(r.center - size * .5f, size), fleet, car.frames[i], true);
            }
            else Text(r, token.ToString(), i < 0 ? Coral : Ink, center, 16);
        }

        private void BlockArt(Rect r, RectInt block)
        {
            var texture = DeckBlocks.Texture(block);
            if (texture) GUI.DrawTextureWithTexCoords(r, texture, DeckBlocks.UV(block), true);
            else
            {
                Fill(r, Coral);
                Text(r, "#", Base, center, 16);
            }
        }

        private void OnGUI()
        {
            Prepare();
            if (Event.current.type == EventType.MouseMove) Repaint();
            EditorGUI.DrawRect(new Rect(Vector2.zero, position.size), Base);
            bool locked = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling;
            if (!locked) Shortcuts();
            float full = Mathf.Max(392, position.width - 18);
            float content = full - 24;
            bool narrow = content < 722;
            float side = narrow ? content : Mathf.Clamp(content * .42f, 330, 440);
            float left = narrow ? content : content - side - 10;
            float detailsHeight = narrow ? 105 : 63;
            float boostersHeight = narrow ? 117 : 63;
            float metadata = detailsHeight + 9 + boostersHeight;
            const float paletteHeight = 344;
            const float solverOffset = paletteHeight + 9;
            const float minimumHeight = solverOffset + 260;
            float boardHeight = narrow ? Mathf.Min(515, left + 118) :
                Mathf.Max(minimumHeight, Mathf.Min(704, position.height - metadata - 198));
            float mainTop = metadata + 9;
            float rightTop = narrow ? mainTop + boardHeight + 9 : mainTop;
            float rightHeight = narrow ? minimumHeight : boardHeight;
            float total = rightTop + rightHeight + 12;
            using (new EditorGUI.DisabledScope(locked))
            {
                Header(content);
                scroll = GUI.BeginScrollView(new Rect(0, 157, position.width, position.height - 157), scroll,
                    new Rect(0, 0, full, total));
                Metadata(new Rect(12, 0, content, detailsHeight), narrow);
                BoosterPanel(new Rect(12, detailsHeight + 9, content, boostersHeight), narrow);
                var previewSize = Board(new Rect(12, mainTop, left, boardHeight), side);
                float right = narrow ? 12 : 22 + left;
                PalettePanel(new Rect(right, rightTop, side, paletteHeight));
                SolverPanel(new Rect(right, rightTop + solverOffset, side, rightHeight - solverOffset), previewSize);
                GUI.EndScrollView();
            }
        }

        private void Header(float w)
        {
            float x = 12;
            Text(new Rect(x, 5, 245, 22), "FERRY POP    /    LEVEL EDITOR", Mint, bold, 12);
            Text(new Rect(x+w-124, 5, 124, 22), levelDirty ? "Màn chưa lưu" : IsNew ? "Bản nháp" : "Màn đã lưu",
                levelDirty ? Gold : Muted, center, 11);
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
            if (Press(new Rect(x+3*d, 70, d-6, 32), "Lưu JSON", accent: true, tooltip: "Chỉ lưu thiết kế màn (Ctrl+S)"))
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
            const float capacityW = 156;
            float fieldsW = w - capacityW - 12;
            float titleW = narrow ? fieldsW - 70 : Mathf.Min(260, fieldsW * .3f);
            Text(new Rect(x, r.y+5, 60, 19), "ID", Muted, bold, 11);
            Text(new Rect(x+70, r.y+5, titleW, 19), "Tên bến", Muted, bold, 11);
            int id = EditorGUI.IntField(new Rect(x, r.y+26, 60, 22), draft.id);
            string title = EditorGUI.TextField(new Rect(x+70, r.y+26, titleW, 22), draft.title ?? "");
            float tipX = narrow ? x : x + titleW + 82;
            float tipY = r.y + (narrow ? 49 : 5);
            float tipW = narrow ? w : fieldsW - titleW - 82;
            Text(new Rect(tipX, tipY, tipW, 19), "Hướng dẫn đầu màn", Muted, bold, 11);
            string tip = EditorGUI.TextField(new Rect(tipX, tipY+21, tipW, 22), draft.tip ?? "");
            float start = x + w - capacityW;
            Text(new Rect(start, r.y+5, capacityW, 19), "Số chỗ trên phà", Muted, bold, 11);
            const float step = (capacityW + 4) / (LevelData.MaxCapacity - LevelData.MinCapacity + 1);
            for (int n = LevelData.MinCapacity; n <= LevelData.MaxCapacity; n++)
            {
                var button = new Rect(start + (n - LevelData.MinCapacity) * step, r.y+25, step-4, 24);
                if (Press(button, n.ToString(), accent: draft.trayCapacity == n, tooltip: $"Phà có {n} chỗ"))
                    SetCapacity(n);
            }
            if (id == draft.id && title == (draft.title ?? "") && tip == (draft.tip ?? "")) return;
            Remember(id != draft.id ? 0 : title != draft.title ? 1 : 2);
            draft.id = id;
            draft.title = title;
            draft.tip = tip;
            Changed(true);
        }

        private void BoosterPanel(Rect r, bool narrow)
        {
            Fill(r, Panel);
            float x = r.x + 12, w = r.width - 24;
            Text(new Rect(x, r.y + (narrow ? 5 : 10), 164, 20), "Kho booster chung", Mint, bold);
            Text(new Rect(narrow ? x+w-158 : x, r.y + (narrow ? 5 : 32), 158, 20),
                $"0 để tắt   ·   Tối đa {BoosterStock.MaxUses} lượt", Muted, label, 11);

            float actions = x + w - 157, buttonY = r.y + (narrow ? 83 : 27);
            string state = stockError != null ? "Lỗi đọc kho" : stockDirty ? "Kho chưa lưu" : "Dùng cho tất cả các màn";
            Text(new Rect(narrow ? x : actions, narrow ? buttonY : r.y+6, 157, 21), state,
                stockError != null ? Coral : stockDirty ? Gold : Muted, center, 11);
            if (Press(new Rect(actions, buttonY, 72, 24), "Tải lại", tooltip: "Đọc lại BoosterStock.json"))
            {
                if (!stockDirty || EditorUtility.DisplayDialog("Tải lại kho", "Bỏ thay đổi chưa lưu của kho booster?",
                    "Tải lại", "Giữ bản nháp")) ReloadStock();
            }
            if (Press(new Rect(actions+78, buttonY, 79, 24), "Lưu kho", stockDirty, true,
                "Chỉ lưu số lượt ban đầu dùng chung cho tất cả các màn")) SaveStock();
            if (stock == null) return;

            float left = narrow ? x : x + 164;
            float top = r.y + (narrow ? 29 : 6);
            float step = ((narrow ? x+w : actions-14) - left + 8) / 4;
            void Counter(string name, int index, ref int uses)
            {
                float start = left + index * step, width = step - 8;
                bool invalid = uses < 0 || uses > BoosterStock.MaxUses;
                Text(new Rect(start, top, width, 19), name, invalid ? Coral : uses == 0 ? Muted : Ink, center, 11);
                float y = top + 21;
                float button = Mathf.Min(25, width * .25f);
                bool less = Press(new Rect(start, y, button, 24), "−", uses > 0);
                int next = EditorGUI.IntField(new Rect(start+button+3, y+1, width-2*button-6, 22), uses);
                bool more = Press(new Rect(start+width-button, y, button, 24), "+", uses < BoosterStock.MaxUses);
                if (less || more)
                    next = Mathf.Clamp(uses + (more ? 1 : -1), 0, BoosterStock.MaxUses);
                if (next == uses) return;
                uses = next;
                field = -1;
                MarkDirty();
                Notify("Lưu kho để áp dụng số lượt ban đầu cho mọi màn. Lưu JSON chỉ ghi thiết kế màn.");
            }
            Counter("Hoàn tác", 0, ref stock.undo);
            Counter("Tráo xe", 1, ref stock.shuffle);
            Counter("Dự bị", 2, ref stock.reserve);
            Counter("Nam châm", 3, ref stock.magnet);
        }

        private void PalettePanel(Rect r)
        {
            Fill(r, Panel);
            float half = (r.width-30)/2;
            if (Press(new Rect(r.x+12, r.y+9, half, 28), "Xe và vật cản", accent: !editingBorder))
                SelectPalette(false);
            if (Press(new Rect(r.x+half+18, r.y+9, half, 28), "Viền bản đồ  (V)", accent: editingBorder))
                SelectPalette(true);
            if (editingBorder)
            {
                BorderTools(new Rect(r.x+12, r.y+45, r.width-24, r.height-55));
                return;
            }
            r.y += 38;
            var counts = LevelFiles.Counts(draft);
            int obstacles = draft.rows.Sum(row => row.Count(c => c == '#'));
            Text(new Rect(r.x+12, r.y+7, r.width-24, 22),
                $"Bảng vẽ    /    {counts.Sum()} xe    ·    {obstacles} ô chắn", Ink, bold, 14);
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
            BlockTools(new Rect(r.x+12, r.y+184, r.width-24, 112));
        }

        private void BlockTools(Rect r)
        {
            var stamp = Stamp;
            bool active = Tiles[brush] == '#' && preview == null;
            string size = active ? $"   ·   {stamp.Width} × {stamp.Height} ô" : "";
            Text(new Rect(r.x,r.y,r.width-113,24), "Vật cản" + size, Ink, bold);
            if (Press(new Rect(r.xMax-106,r.y,106,24), "Xoay 90°  (R)", active && blockShape != StampShape.Cell))
                turns = (turns + 1) % 4;

            float step = (r.width+5)/Shapes.Length;
            for (int i=0; i<Shapes.Length; i++)
            {
                var shape = (StampShape)i;
                bool chosen = active && blockShape == shape;
                Rect button = new Rect(r.x+i*step, r.y+30, step-5, 46);
                Fill(button, chosen ? Mint : Well);
                if (chosen) Fill(Pad(button,2),Base);
                var icon = chosen ? stamp : new ObstacleStamp(shape,3,3);
                float d = Mathf.Min(20f/icon.Height, (button.width-10)/icon.Width, 11f);
                for (int y=0; y<icon.Height; y++)
                    for (int x=0; x<icon.Width; x++)
                        if (icon.Covers(x,y))
                            Fill(new Rect(button.center.x+(x-icon.Width*.5f)*d, button.y+14+(y-icon.Height*.5f)*d,
                                d-.5f,d-.5f),chosen ? Mint : Muted,1);
                Text(new Rect(button.x,button.y+25,button.width,18), Shapes[i],chosen ? Mint : Ink,center,11);
                if (!GUI.Button(button,new GUIContent("", "Đặt vật cản   ·   "+Shapes[i]),GUIStyle.none)) continue;
                GUI.FocusControl(null);
                field = -1;
                brush = Tiles.IndexOf('#');
                if (blockShape != shape) turns = 0;
                blockShape = shape;
                StopPreview();
            }
            stamp = Stamp;
            if (!active || blockShape == StampShape.Cell)
            {
                Text(new Rect(r.x,r.y+82,r.width,27), active
                    ? "Kéo để ghép khối. Nhấn chuột phải để tẩy từng ô."
                    : "Phím 1–8 đổi cọ. Số đỏ chưa đủ bộ ba.", Muted,label,11);
                return;
            }
            float half = (r.width-8)/2;
            span = Dimension(new Rect(r.x,r.y+83,half,25), "Dài", stamp.Span, stamp.MinSpan);
            if (blockShape == StampShape.Bar)
                Text(new Rect(r.x+half+8,r.y+83,half,25), turns%2 == 0 ? "Nằm ngang" : "Thẳng đứng", Muted,center);
            else depth = Dimension(new Rect(r.xMax-half,r.y+83,half,25), "Sâu", stamp.Depth,2);
        }

        private int Dimension(Rect r, string title, int value, int min)
        {
            Text(new Rect(r.x,r.y,r.width-78,r.height), title+"   "+value, Ink,bold);
            if (Press(new Rect(r.xMax-70,r.y,32,r.height),"−", value>min)) return value-1;
            if (Press(new Rect(r.xMax-32,r.y,32,r.height),"+", value<LevelData.MaxSide)) return value+1;
            return value;
        }

        private Vector2? Board(Rect r, float solverWidth)
        {
            Fill(r, Panel);
            float x = r.x+12, y = r.y+10, w = r.width-24;
            float half = (w-6)/2;
            SizeControl(new Rect(x, y, half, 25), "Cột", Width, true);
            SizeControl(new Rect(x+half+6, y, half, 25), "Hàng", Height, false);
            Text(new Rect(x, y+31, w, 21), "LỐI LÊN PHÀ", Mint, center, 11);
            Rect body = new Rect(x, y+57, w, r.height-136);
            Rect grid = FitGrid(body, Width, Height, draft.border, out var outer, out float cell);
            // The grid and occupied berths use one common sprite size throughout a replay.
            Vector2? previewSize = null;
            if (preview != null && car)
            {
                var space = new Vector2(BerthStep(solverWidth, preview.Capacity)-8, 49);
                previewSize = car.Fit(Vector2.Min(space, Vector2.one * (cell-10)));
            }
            var mouse = Event.current.mousePosition;
            bool canDraw = GUI.enabled && preview == null;
            bool erasing = canDraw && Paint(grid, cell);
            DrawRim(outer, grid, cell);
            bool hovering = canDraw && grid.Contains(mouse);
            int anchorX = Mathf.FloorToInt((mouse.x-grid.x)/cell);
            int anchorY = Mathf.FloorToInt((mouse.y-grid.y)/cell);
            bool stamping = !editingBorder && Tiles[brush] == '#' && !erasing;
            var footprint = stamping ? Stamp : ObstacleStamp.Single;
            string problem = null;
            if (hovering && editingBorder)
                BorderBrush.Paint(draft.border, draft.rows, anchorX, anchorY, eraseBorder || erasing, out problem);
            else if (hovering && !footprint.Fits(draft.rows,anchorX,anchorY,draft.border))
                problem = footprint.Fits(draft.rows,anchorX,anchorY) ?
                    "Vướng viền. Mở Viền bản đồ (V) để tẩy." : "Mẫu vượt lưới. Dời hoặc thu nhỏ mẫu.";
            bool fits = problem == null;
            int replaced = 0;
            for (int i = 0; i < Height*Width; i++)
            {
                int col = i%Width, row = i/Width;
                var tile = new Rect(grid.x+col*cell, grid.y+row*cell, cell, cell);
                char c = preview == null ? draft.rows[row][col] : preview[i];
                bool next = nextMove != null && i == nextMove.Index;
                bool route = nextMove != null && Array.IndexOf(nextMove.Path, i) >= 0;
                bool hover = hovering && footprint.Covers(col-anchorX,row-anchorY);
                if (draft.border.Contains(col, row))
                {
                    // Preserve visibility of any conflict in malformed imported data.
                    if (c != '.' && c != '#') Tile(Pad(tile, 5), c);
                    if ((hover || c != '.') && Event.current.type == EventType.Repaint)
                        GUI.DrawTexture(Pad(tile, 2), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                            true, 0, fits && c == '.' ? Base : Coral, 2, 5);
                    continue;
                }
                bool replace = hover && stamping && LevelData.Colors.IndexOf(c)>=0;
                if (replace) replaced++;
                Color border = next ? Gold : hover && !fits ? Coral : replace ? Gold :
                    route || hover ? Mint : Well;
                Fill(Pad(tile, 2), border);
                if (next || hover || route) Fill(Pad(tile, 4), Well);
                if (route && c == '.') Fill(new Rect(tile.center.x-3, tile.center.y-3, 6, 6), Mint, 3);
                if (c != '#') Tile(Pad(tile, 5), c, previewSize);
            }
            // The same groups and images as Play mode. Let the thin cursor
            // outline show the individual cells that will be changed or erased.
            if (Event.current.type == EventType.Repaint)
            {
                foreach (var block in DeckBlocks.Group(draft.rows))
                {
                    var rect = new Rect(grid.x + block.x*cell, grid.y + block.y*cell,
                        block.width*cell, block.height*cell);
                    BlockArt(Pad(rect, 5), block);
                    if (!hovering) continue;
                    foreach (var pos in block.allPositionsWithin)
                    {
                        if (!footprint.Covers(pos.x-anchorX,pos.y-anchorY)) continue;
                        var tile = new Rect(grid.x+pos.x*cell,grid.y+pos.y*cell,cell,cell);
                        GUI.DrawTexture(Pad(tile,2), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                            true, 0, fits ? Mint : Coral, 2, 5);
                    }
                }
            }
            float dy = r.yMax-39;
            float unit = (w+6)/3;
            if (Press(new Rect(x,dy,unit-6,27), "Hoàn tác", past.Count>0)) Restore(past, future);
            if (Press(new Rect(x+unit,dy,unit-6,27), "Làm lại", future.Count>0)) Restore(future, past);
            if (editingBorder)
            {
                if (Press(new Rect(x+unit*2,dy,unit-6,27), eraseBorder ? "Tô viền" : "Tẩy viền", preview == null))
                    eraseBorder = !eraseBorder;
            }
            else if (Press(new Rect(x+unit*2,dy,unit-6,27), "Xóa lưới", preview == null)) ClearBoard();
            string hint = preview != null ? "Viền vàng là xe tiếp theo. Nhấn Esc để vẽ." :
                problem != null ? problem :
                editingBorder ? "Ô màu kem là viền. Xe chỉ đi trong vùng xanh." :
                replaced > 0 ? $"Đặt mẫu sẽ thay {replaced} xe. Ctrl+Z để lùi." :
                stamping ? "Đặt từ góc trên trái. R xoay mẫu. Chuột phải để tẩy." :
                "Kéo để tô. Chuột phải để xóa. Ctrl+Z để lùi.";
            Text(new Rect(x,dy-29,w,21), hint, hovering && !fits ? Coral : replaced > 0 ? Gold : Muted, center, 11);
            return previewSize;
        }

        private void SizeControl(Rect r, string title, int value, bool horizontal)
        {
            Text(new Rect(r.x, r.y, r.width-82, r.height), title + "   " + value, Ink, bold);
            int delta = 0;
            if (Press(new Rect(r.xMax-72,r.y,33,r.height), "−", value>1 && preview==null)) delta = -1;
            if (Press(new Rect(r.xMax-33,r.y,33,r.height), "+", value<LevelData.MaxSide && preview==null)) delta = 1;
            if (delta != 0) ResizeBoard(horizontal ? Width+delta : Width, horizontal ? Height : Height+delta);
        }

        private bool Paint(Rect area, float cell)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            bool inside = area.Contains(e.mousePosition);
            EditorGUIUtility.AddCursorRect(area, MouseCursor.ArrowPlus);
            if (e.type == EventType.MouseDown && inside && (e.button == 0 || e.button == 1))
            {
                GUI.FocusControl(null);
                GUIUtility.hotControl = id;
                tool = e.button == 1 || editingBorder && eraseBorder ? '.' : editingBorder ? 'X' : Tiles[brush];
                stroke = tool == '#' ? Stamp : ObstacleStamp.Single;
                beganStroke = false;
                previousCell = -1;
            }
            if (GUIUtility.hotControl != id) return false;
            bool end = e.type == EventType.MouseUp || e.rawType == EventType.MouseUp;
            if (!end && e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return tool == '.';
            if (inside)
            {
                int col = Mathf.Clamp((int)((e.mousePosition.x-area.x)/cell), 0, Width-1);
                int row = Mathf.Clamp((int)((e.mousePosition.y-area.y)/cell), 0, Height-1);
                int startX = previousCell < 0 ? col : previousCell%Width;
                int startY = previousCell < 0 ? row : previousCell/Width;
                int steps = Mathf.Max(1, Mathf.Abs(col-startX), Mathf.Abs(row-startY));
                // Interpolate across skipped events during quick drags.
                var rows = draft.rows;
                var border = draft.border;
                int previousX = startX, previousY = startY;
                for (int k = 1; k <= steps; k++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(startX, col, (float)k/steps));
                    int y = Mathf.RoundToInt(Mathf.Lerp(startY, row, (float)k/steps));
                    if (!editingBorder) rows = stroke.Paint(rows, x, y, tool, border);
                    else
                    {
                        // A diagonal stroke must connect through a side, not just a corner.
                        if (tool == 'X' && rows[y][x] == '.' && !border.Contains(x, y) &&
                            x != previousX && y != previousY && border.Contains(previousX, previousY) &&
                            !border.Contains(previousX, y))
                        {
                            border = BorderBrush.Paint(border, rows, x, previousY, false, out _);
                            if (!border.Contains(x, previousY))
                                border = BorderBrush.Paint(border, rows, previousX, y, false, out _);
                        }
                        border = BorderBrush.Paint(border, rows, x, y, tool == '.', out _);
                        previousX = x;
                        previousY = y;
                    }
                }
                if (rows != draft.rows || border != draft.border)
                {
                    if (!beganStroke) { Remember(); beganStroke = true; }
                    draft.rows = rows;
                    draft.border = border;
                    Changed();
                }
                previousCell = row * Width + col;
            }
            else previousCell = -1;
            if (end) GUIUtility.hotControl = 0;
            e.Use();
            Repaint();
            return tool == '.';
        }

        private static float BerthStep(float panelWidth, int capacity) => Mathf.Min(58, (panelWidth-20)/capacity);

        private void SolverPanel(Rect r, Vector2? previewSize)
        {
            Fill(r, Panel);
            float x = r.x+12, y = r.y+9, w = r.width-24;
            string status = analysis == null ? "Chưa kiểm tra" : HasRoute ? "Có lời giải" :
                analysis.Status == LevelAnalysis.Outcome.Unknown ? "Chưa kết luận" : "Vô nghiệm";
            int capacity = draft.trayCapacity;
            string tray = preview?.Tray ?? "";
            bool valid = capacity >= LevelData.MinCapacity && capacity <= LevelData.MaxCapacity;
            Text(new Rect(x,y,w-94,24), "Bộ giải   /   " + status, HasRoute ? Mint : Ink, bold, 14);
            Text(new Rect(r.xMax-106,y,94,24), valid ? $"Trên phà   {tray.Length} / {capacity}" : "Chưa rõ số chỗ",
                valid ? (tray.Length == capacity-1 ? Gold : Muted) : Coral, center, 11);
            string minimum = analysis?.MinimumCapacity?.ToString() ?? "—";
            string metric = HasRoute ? $"{analysis.Route.Length} lượt   •   Cần ít nhất {minimum} chỗ trên phà" :
                "Kiểm tra đường đi và sức chứa của phà.";
            Text(new Rect(x,y+28,w,21), metric, Muted, label, 12);
            // Invalid imported capacities remain editable, but never become loop bounds.
            if (valid)
            {
                float dx = BerthStep(r.width, capacity);
                float start = r.center.x - (capacity * dx - 4) / 2;
                for (int i = 0; i < capacity; i++)
                {
                    var slot = new Rect(start+i*dx,y+56,dx-4,53);
                    Fill(slot, Base);
                    if (i < tray.Length) Tile(Pad(slot, 2), tray[i], previewSize);
                    else Text(slot, (i+1).ToString(), Well, center, 14);
                }
            }
            else Text(new Rect(x,y+56,w,53), "Chọn số chỗ ở đầu màn.", Coral, center);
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
                ? "Đã có lời giải. Chưa xác định được số chỗ tối thiểu."
                : "Số chỗ tối thiểu tính cả xe vừa lên phà trước khi xóa bộ ba.", Muted, wrap, 11);
        }
    }
}
