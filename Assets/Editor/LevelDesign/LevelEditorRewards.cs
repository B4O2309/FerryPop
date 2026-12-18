using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    public sealed partial class LevelEditorWindow
    {
        private enum BoosterTab { FirstClear, Stock, Assistance }
        private static readonly string[] BoosterTabs = { "Thưởng lần đầu", "Kho chung", "Hỗ trợ khi thua" };
        private static readonly string[] BoosterNames = { "Hoàn tác", "Tráo xe", "Dự bị", "Nam châm" };
        [SerializeField] private BoosterTab boosterTab;

        // In the narrow layout the shared save controls get their own row.
        private float BoosterHeight(bool narrow)
        {
            if (boosterTab == BoosterTab.FirstClear) return 118;
            return (boosterTab == BoosterTab.Stock ? 126 : 235) + (narrow ? 36 : 0);
        }

        private void BoosterPanel(Rect r, bool narrow)
        {
            Fill(r, Panel);
            float x = r.x + 12, y = r.y, w = r.width - 24;
            float tabs = narrow ? w : 386;
            float pitch = (tabs + 6) / 3;
            for (int i = 0; i < BoosterTabs.Length; i++)
            {
                var tab = (BoosterTab)i;
                if (!Press(new Rect(x+i*pitch, y+8, pitch-6, 26), BoosterTabs[i], accent: tab == boosterTab))
                    continue;
                boosterTab = tab;
                Repaint();
                return;
            }

            if (boosterTab == BoosterTab.FirstClear)
            {
                if (!narrow)
                    Text(new Rect(x+tabs+10, y+8, w-tabs-10, 26),
                        stockDirty ? "Kho chung chưa lưu" : "Chỉ nhận một lần khi thắng màn này",
                        stockDirty ? Gold : Muted, center, 11);
                var reward = draft.firstClearRewards;
                Amounts(x, y+41, w, ref reward.undo, ref reward.shuffle, ref reward.reserve, ref reward.magnet,
                    forLevel: true);
                Text(new Rect(x, y+91, w, 20), $"Màn {draft.id}   ·   0–99 mỗi loại   ·   Lưu cùng màn bằng Lưu JSON",
                    Gold, label, 11);
                return;
            }

            float right = x + w - 157, buttonsY = narrow ? r.yMax - 34 : y + 9;
            float statusX = narrow ? x : x + tabs + 6;
            Text(new Rect(statusX, buttonsY, right-statusX-6, 24),
                stockError != null ? "Lỗi đọc kho" : stockDirty ? "Kho chưa lưu" : "Mọi màn",
                stockError != null ? Coral : stockDirty ? Gold : Muted, center, 11);
            if (Press(new Rect(right, buttonsY, 72, 24), "Tải lại", tooltip: "Nạp kho và hỗ trợ từ BoosterStock.json"))
            {
                if (!stockDirty || EditorUtility.DisplayDialog("Tải lại kho",
                    "Bỏ thay đổi chưa lưu của kho chung và hỗ trợ khi thua?", "Tải lại", "Giữ bản nháp"))
                    ReloadStock();
            }
            if (Press(new Rect(right+78, buttonsY, 79, 24), "Lưu kho", stockDirty, true,
                "Lưu cả kho ban đầu và thiết lập hỗ trợ khi thua cho mọi màn")) SaveStock();
            if (stock == null) return;

            if (boosterTab == BoosterTab.Stock)
            {
                Amounts(x, y+41, w, ref stock.undo, ref stock.shuffle, ref stock.reserve, ref stock.magnet);
                Text(new Rect(x, y+93, w-150, 24), narrow ? "Kho ban đầu   ·   0–99 mỗi loại" :
                    "Kho ban đầu dùng chung cho mọi màn. Mỗi loại từ 0 đến 99 lượt.", Muted, label, 11);
                if (Press(new Rect(x+w-142, y+93, 142, 24), "Đặt lại tiến độ",
                    tooltip: "Chỉ đặt lại tiến độ người chơi trong Unity Editor")) ResetProgress();
            }
            else AssistancePanel(x, y, w, narrow);
        }

        private void SharedChanged()
        {
            field = -1;
            MarkDirty();
            Notify(stockDirty ? "Bấm Lưu kho để áp dụng kho chung và hỗ trợ khi thua cho mọi màn." : null);
        }

        private int Stepper(Rect box, int value, int minimum)
        {
            float button = Mathf.Min(25, box.width * .24f);
            bool less = Press(new Rect(box.x, box.y, button, 24), "−", value > minimum);
            int next = EditorGUI.IntField(new Rect(box.x+button+3, box.y+1, box.width-2*button-6, 22), value);
            bool more = Press(new Rect(box.xMax-button, box.y, button, 24), "+", value < BoosterStock.MaxUses);
            if (less || more)
                next = Mathf.Clamp(value + (more ? 1 : -1), minimum, BoosterStock.MaxUses);
            return next;
        }

        private void Amounts(float x, float y, float width, ref int undo, ref int shuffle, ref int reserve,
            ref int magnet, bool forLevel = false, bool labels = true)
        {
            float pitch = (width + 6) / 4;
            void Counter(int index, ref int value)
            {
                float start = x + index*pitch;
                bool invalid = value < 0 || value > BoosterStock.MaxUses;
                if (labels)
                    Text(new Rect(start, y, pitch-6, 18), BoosterNames[index], invalid ? Coral : value == 0 ? Muted : Ink, center, 11);
                var input = new Rect(start, labels ? y+21 : y, pitch-6, 24);
                if (invalid) Fill(Pad(input, -2), Coral);
                int next = Stepper(input, value, 0);
                if (value == next) return;
                // History 0–2 belongs to metadata and 3–7 to the border sliders.
                if (forLevel) Remember(8 + index);
                value = next;
                if (forLevel) Changed(true);
                else SharedChanged();
            }
            Counter(0, ref undo);
            Counter(1, ref shuffle);
            Counter(2, ref reserve);
            Counter(3, ref magnet);
        }

        private void AssistancePanel(float x, float y, float w, bool narrow)
        {
            var rule = stock.assistance;
            if (Press(new Rect(x, y+42, 94, 25), rule.enabled ? "Đang bật" : "Đang tắt", accent: rule.enabled,
                tooltip: "Bật hoặc tắt hỗ trợ khi người chơi hết cả bốn loại booster"))
            {
                rule.enabled = !rule.enabled;
                SharedChanged();
            }
            Text(new Rect(x+104, y+42, w-104, 25), narrow ? "Chỉ hỗ trợ khi hết cả 4 loại booster." :
                "Khi hết cả 4 loại booster, tính số lần thua liên tiếp trong cùng một màn.", Muted, label, 11);
            bool ordered = rule.hintAt >= 1 && rule.hintAt < rule.firstAt && rule.firstAt < rule.secondAt &&
                rule.secondAt <= BoosterStock.MaxUses;
            float pitch = (w + 8) / 3;
            void Threshold(string name, int i, ref int value)
            {
                float start = x + pitch*i;
                Text(new Rect(start, y+72, pitch-8, 19), name, ordered ? Ink : Coral, center, 11);
                int next = Stepper(new Rect(start, y+93, pitch-8, 24), value, 1);
                if (next == value) return;
                value = next;
                SharedChanged();
            }
            Threshold("Gợi ý sau", 0, ref rule.hintAt);
            Threshold("Quà 1 sau", 1, ref rule.firstAt);
            Threshold("Quà 2 sau", 2, ref rule.secondAt);
            Fill(new Rect(x, y+125, w, 1), Well, 0);
            void Prize(string title, float top, BoosterReward reward, bool labels)
            {
                Text(new Rect(x, top, 53, 24), title, Gold, bold, 11);
                Amounts(x+56, labels ? top-21 : top, w-56,
                    ref reward.undo, ref reward.shuffle, ref reward.reserve, ref reward.magnet, labels: labels);
            }
            Prize("Quà 1", y+150, rule.firstReward, true);
            Prize("Quà 2", y+179, rule.secondReward, false);
            Text(new Rect(x, y+208, w, 20), ordered ? "Số lần thua liên tiếp   ·   Mỗi quà chỉ nhận một lần mỗi màn" :
                "Mốc thua phải tăng dần từ 1 đến 99. Gợi ý < Quà 1 < Quà 2.", ordered ? Muted : Coral, label, 11);
        }
    }
}
