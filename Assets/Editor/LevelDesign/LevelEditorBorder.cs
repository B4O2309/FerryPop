using System;
using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    public sealed partial class LevelEditorWindow
    {
        private static readonly Color Rim = new Color32(245, 190, 137, 255);
        private static readonly Color RimLip = new Color32(255, 232, 191, 255);

        private void SelectPalette(bool border)
        {
            GUI.FocusControl(null);
            editingBorder = border;
            eraseBorder = false;
            field = -1;
            StopPreview();
        }

        private void BorderTools(Rect r)
        {
            var border = draft.border;
            float x = r.x, y = r.y, w = r.width;
            Text(new Rect(x, y, w-90, 24), "Độ dày   /   % cạnh ô", Ink, bold, 13);
            bool hasMask = (border.mask?.Length ?? 0) > 0;
            if (Press(new Rect(r.xMax-84, y, 84, 24), "Đặt lại", border.Active || hasMask,
                tooltip: "Đưa tất cả độ dày về 0 và xóa các ô viền"))
            {
                Remember();
                draft.border = border = new MapBorder();
                Changed();
            }

            void Slider(string name, int index, float top, ref int value)
            {
                Text(new Rect(x, top, 74, 22), name, index == 0 ? Mint : Ink, bold);
                EditorGUI.BeginChangeCheck();
                int next = EditorGUI.IntSlider(new Rect(x+76, top+2, w-76, 19),
                    value, 0, MapBorder.MaxPercent);
                if (!EditorGUI.EndChangeCheck() || value == next) return;
                Remember(3+index);
                value = next;
                Changed(true);
            }
            Slider("Toàn viền", 0, y+30, ref border.thickness);
            Text(new Rect(x, y+56, w, 20), "CỘNG THÊM Ở TỪNG CẠNH", Muted, bold, 10);
            Slider("Trái", 1, y+78, ref border.left);
            Slider("Phải", 2, y+103, ref border.right);
            Slider("Trên", 3, y+128, ref border.top);
            Slider("Dưới", 4, y+153, ref border.bottom);
            // One slider drag is a single history item, just like one stroke.
            if (field >= 3 && field <= 7 && Event.current.rawType == EventType.MouseUp) field = -1;

            Fill(new Rect(x, y+183, w, 1), Well, 0);
            float unit = (w+6)/3;
            if (Press(new Rect(x, y+193, unit-6, 28), "Tô viền", accent: !eraseBorder))
                SelectPalette(true);
            if (Press(new Rect(x+unit, y+193, unit-6, 28), "Tẩy viền", accent: eraseBorder))
            {
                SelectPalette(true);
                eraseBorder = true;
            }
            if (Press(new Rect(x+2*unit, y+193, unit-6, 28), "Xóa nét", hasMask,
                tooltip: "Xóa các ô viền và giữ nguyên độ dày"))
            {
                Remember();
                border.mask = Array.Empty<string>();
                Changed();
            }
            Text(new Rect(x, y+228, w, 49),
                "Kéo từ mép vào ô trống. Chuột phải để tẩy. Vạch xanh trên cùng là cửa cho xe lên phà.",
                Muted, wrap, 11);
        }

        internal static Rect FitGrid(Rect body, int columns, int rows, MapBorder border,
            out Rect outer, out float cell)
        {
            // Even an invalid imported percentage must leave a usable correction surface.
            float Unit(int n) => .01f * Mathf.Clamp(n, 0, MapBorder.MaxPercent);
            float common = Unit(border.thickness);
            float left = common + Unit(border.left), top = common + Unit(border.top);
            float width = columns + left + common + Unit(border.right);
            float height = rows + top + common + Unit(border.bottom);
            cell = Mathf.Min(Mathf.Min(body.width, columns*96) / width,
                             Mathf.Min(body.height, rows*96) / height);
            outer = new Rect(body.center.x - cell*width/2, body.y, cell*width, cell*height);
            return new Rect(outer.x+left*cell, outer.y+top*cell, columns*cell, rows*cell);
        }

        private void DrawRim(Rect outer, Rect grid, float cell)
        {
            if (Event.current.type != EventType.Repaint) return;
            var border = draft.border;
            // Cover the outer lip and the painted edge cells with the same
            // continuous material. The opening above every exit stays clear.
            if (border.Active)
            {
                Fill(outer, Rim, 8);
                Fill(grid, Panel, 0);
                for (int x = 0; x < Width; x++)
                {
                    float left = grid.x + x*cell;
                    if (grid.y > outer.y && !border.Contains(x, 0))
                        Fill(new Rect(left, outer.y, cell, grid.y-outer.y+1), Panel, 0);
                    for (int y = 0; y < Height; y++)
                    {
                        if (!border.Contains(x, y)) continue;
                        var tile = new Rect(left, grid.y+y*cell, cell, cell);
                        Fill(tile, Rim, 0);
                        if (y > 0 && !border.Contains(x, y-1))
                            Fill(new Rect(left, tile.y, cell, 3), RimLip, 0);
                        float d = Mathf.Min(cell * .19f, 10);
                        Fill(new Rect(tile.center.x-d/2, tile.center.y-d/2, d, d), RimLip, d/2);
                    }
                }
            }
            for (int x = 0; x < Width; x++)
            {
                if (border.Contains(x, 0) || draft.rows[0][x] == '#') continue;
                float left = grid.x+x*cell;
                Fill(new Rect(left+2, outer.y-4, cell-4, 3), Mint, 1);
                if (grid.y-outer.y > 12)
                    Text(new Rect(left, outer.y, cell, grid.y-outer.y), "↑", Mint, center, 13);
            }
        }
    }
}
