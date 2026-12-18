using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    public sealed partial class LevelEditorWindow : EditorWindow
    {
        [SerializeField] private LevelData draft;
        [SerializeField] private string source, original, baseline;
        [SerializeField] private BoosterStock stock;
        [SerializeField] private string stockOriginal, stockBaseline;
        [SerializeField] private bool stockDirty;
        private bool levelDirty;
        private string stockError;
        [SerializeField] private int brush;
        [SerializeField] private bool editingBorder, eraseBorder;
        [SerializeField] private StampShape blockShape;
        [SerializeField] private int span = 3, depth = 2, turns;
        private ObstacleStamp Stamp => new ObstacleStamp(blockShape, span, depth, turns);
        [SerializeField] private List<string> past = new List<string>();
        [SerializeField] private List<string> future = new List<string>();
        [SerializeField] private Vector2 scroll;
        private LevelAnalysis analysis;
        private Puzzle preview;
        private Move nextMove;
        private bool playing;
        private double nextStep;
        private string notice;
        private bool error;
        private int field = -1;
        private int Width => draft.rows[0].Length;
        private int Height => draft.rows.Length;
        private bool IsNew => string.IsNullOrEmpty(source);
        private bool HasRoute => analysis?.Route != null;
        private int Step => preview?.Turns ?? 0;

        [MenuItem("Ferry Pop/Level Editor", priority = 1)]
        public static void Open()
        {
            var window = GetWindow<LevelEditorWindow>(typeof(SceneView));
            window.Show();
            window.Focus();
        }

        [MenuItem("Ferry Pop/Design workspace", priority = 2)]
        public static void Workspace()
        {
            var window = Resources.FindObjectsOfTypeAll<LevelEditorWindow>().FirstOrDefault();
            if (window && !window.docked)
            {
                if (window.hasUnsavedChanges)
                {
                    window.Focus();
                    window.Notify("Hãy lưu bản nháp trước khi chuyển sang cửa sổ lớn.", true);
                    return;
                }
                string sourcePath = window.source;
                window.Close();
                window = CreateWindow<LevelEditorWindow>(typeof(SceneView));
                if (!string.IsNullOrEmpty(sourcePath)) window.TryLoad(sourcePath);
            }
            if (!window) window = CreateWindow<LevelEditorWindow>(typeof(SceneView));
            window.Focus();
            if (window.docked) window.maximized = true;
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("Ferry Pop  /  Level Editor");
            minSize = new Vector2(414, 470);
            wantsMouseMove = true;
            if (!stockDirty) ReloadStock();
            else if (stock != null) EnsureAssistanceFields(stock);
            if (draft?.rows == null || draft.rows.Length == 0)
            {
                string first = LevelFiles.Paths().FirstOrDefault();
                if (first == null) Begin(false);
                else if (!TryLoad(first))
                {
                    string explanation = notice;
                    Begin(false);
                    Notify(explanation, true);
                }
            }
            else
            {
                draft.border ??= new MapBorder();
                draft.firstClearRewards ??= new BoosterReward();
                MarkDirty();
            }
        }

        private void Notify(string message, bool failed = false)
        {
            notice = message;
            error = failed;
            Repaint();
        }

        private void MarkDirty()
        {
            levelDirty = draft?.rows != null && JsonUtility.ToJson(draft) != baseline;
            stockDirty = stock != null && JsonUtility.ToJson(stock) != stockBaseline;
            hasUnsavedChanges = levelDirty || stockDirty;
            saveChangesMessage = levelDirty && stockDirty ? "Lưu cả màn và kho booster chung trước khi đóng?" :
                stockDirty ? "Lưu kho booster chung trước khi đóng?" : "Lưu bản thiết kế màn trước khi đóng?";
        }

        // A malformed import must be editable without breaking the drawing window.
        private static void EnsureAssistanceFields(BoosterStock data)
        {
            data.assistance ??= new LossAssistance();
            data.assistance.firstReward ??= new BoosterReward();
            data.assistance.secondReward ??= new BoosterReward();
        }

        // This draft survives level changes. Level history and Ctrl+S only affect the board.
        private void ReloadStock()
        {
            try
            {
                string raw = File.ReadAllText(LevelFiles.StockPath);
                var read = Catalog.ParseBoosters(raw);
                stock = read;
                stockOriginal = raw;
                stockBaseline = JsonUtility.ToJson(stock);
                EnsureAssistanceFields(stock);
                stockError = null;
                MarkDirty();
            }
            catch (Exception e)
            {
                stockError = "Không đọc được kho booster. " + e.Message;
                Notify(stockError, true);
            }
        }

        private bool SaveStock()
        {
            try
            {
                stockOriginal = LevelFiles.WriteStock(LevelFiles.StockPath, stock, stockOriginal);
                AssetDatabase.ImportAsset(LevelFiles.StockPath, ImportAssetOptions.ForceSynchronousImport);
                stockBaseline = JsonUtility.ToJson(stock);
                stockError = null;
                MarkDirty();
                Notify("Đã lưu kho chung và hỗ trợ khi thua. Chơi thử để kiểm tra.");
                return true;
            }
            catch (Exception e) { Notify(e.Message, true); return false; }
        }

        private void ResetProgress()
        {
            if (!EditorUtility.DisplayDialog("Đặt lại tiến độ người chơi",
                "Xóa tiến độ Ferry Pop trong Unity Editor, gồm các màn đã thắng, thưởng đã nhận và lượt đã dùng? " +
                "Các tệp thiết kế, bản nháp và dữ liệu trên trình duyệt vẫn giữ nguyên.",
                "Đặt lại", "Hủy")) return;
            try
            {
                HarborGame.ResetPlayerProgress();
                Notify("Đã đặt lại tiến độ Ferry Pop trong Unity Editor. Bấm Play để thử từ đầu.");
            }
            catch (Exception e) { Notify(e.Message, true); }
        }

        private void ChangeDocument(LevelData level, string path, string json, bool duplicate)
        {
            draft = level;
            source = path;
            original = json;
            eraseBorder = false;
            baseline = duplicate ? "" : JsonUtility.ToJson(level);
            past.Clear();
            future.Clear();
            Changed();
        }

        private bool CanDiscard() => !levelDirty ||
            EditorUtility.DisplayDialog("Đổi màn", "Các thay đổi chưa lưu sẽ mất. Bỏ bản chỉnh sửa này?",
                "Bỏ thay đổi", "Tiếp tục chỉnh");

        private bool TryLoad(string path)
        {
            try
            {
                string raw = File.ReadAllText(path);
                var level = LevelFiles.Parse(raw);
                ChangeDocument(level, path, raw, false);
                return true;
            }
            catch (Exception e)
            {
                Notify($"Không mở được {Path.GetFileName(path)}. {e.Message}", true);
                return false;
            }
        }

        private void PickLevel(Rect button)
        {
            var menu = new GenericMenu();
            foreach (string path in LevelFiles.Paths())
            {
                string label;
                try
                {
                    var level = LevelFiles.Parse(File.ReadAllText(path));
                    label = $"{level.id:D2}   {level.title}    ·    {level.trayCapacity} chỗ    ·    {Path.GetFileName(path)}";
                }
                catch (Exception) { label = "Lỗi dữ liệu   ·   " + Path.GetFileName(path); }
                menu.AddItem(new GUIContent(label.Replace("/", "–")), path == source, () =>
                {
                    if (CanDiscard()) TryLoad(path);
                });
            }
            if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("Chưa có màn"));
            menu.AddSeparator("");
            AddBorderExample(menu, "06", "Cổng Mây");
            AddBorderExample(menu, "07", "Cánh Buồm Đôi");
            menu.DropDown(button);
        }

        private void AddBorderExample(GenericMenu menu, string file, string title)
        {
            string path = $"Assets/Editor/BorderExamples/{file}.json";
            if (!File.Exists(path)) return;
            menu.AddItem(new GUIContent("Mẫu viền/" + title), false, () =>
            {
                if (!CanDiscard()) return;
                try
                {
                    var level = LevelFiles.Parse(File.ReadAllText(path));
                    level.id = LevelFiles.NextId();
                    ChangeDocument(level, "", "", true);
                    editingBorder = true;
                    Notify("Đã mở bản nháp. Bấm Chơi thử hoặc Lưu JSON để tạo màn mới.");
                }
                catch (Exception e) { Notify($"Không mở được mẫu {title}. {e.Message}", true); }
            });
        }

        private void Begin(bool duplicate)
        {
            if (!CanDiscard()) return;
            var level = duplicate ? LevelFiles.Parse(JsonUtility.ToJson(draft))
                : new LevelData { rows = Array.Empty<string>(), title = "Bến mới", tip = "" };
            level.id = LevelFiles.NextId();
            if (duplicate) level.title += " (bản sao)";
            else
            {
                LevelFiles.Resize(level, 5, 5);
                editingBorder = false;
            }
            ChangeDocument(level, "", "", duplicate);
            Notify(duplicate ? "Đã nhân bản. Lưu JSON để tạo tệp mới." : "Chọn xe hoặc vật cản, rồi tô lên lưới.");
        }

        // History belongs to this level only. A continuous stroke is one transaction,
        // and undo cannot accidentally affect an open scene.
        private void Remember(int textField = -1)
        {
            if (textField < 0 || field != textField)
            {
                if (past.Count == 100) past.RemoveAt(0);
                past.Add(JsonUtility.ToJson(draft));
            }
            field = textField;
            future.Clear();
        }

        private void Restore(List<string> from, List<string> to)
        {
            if (from.Count == 0) return;
            GUI.FocusControl(null);
            to.Add(JsonUtility.ToJson(draft));
            draft = LevelFiles.Parse(from[from.Count - 1]);
            from.RemoveAt(from.Count - 1);
            Changed();
        }

        private void Changed(bool keepField = false)
        {
            if (!keepField) field = -1;
            analysis = null;
            StopPreview();
            MarkDirty();
            Notify(null);
        }

        private void ResizeBoard(int cols, int rows)
        {
            bool cutsPieces = draft.rows.SelectMany((row, y) => row.Skip(y >= rows ? 0 : cols))
                .Any(c => c != '.');
            if (cutsPieces && !EditorUtility.DisplayDialog("Thu lưới",
                "Phần bị cắt có xe hoặc vật cản. Vẫn thu lưới?", "Thu lưới", "Hủy")) return;
            Remember();
            LevelFiles.Resize(draft, cols, rows);
            Changed();
        }

        private void SetCapacity(int capacity)
        {
            if (capacity == draft.trayCapacity) return;
            Remember();
            draft.trayCapacity = capacity;
            Changed();
        }

        private void ClearBoard()
        {
            Remember();
            for (int y = 0; y < Height; y++) draft.rows[y] = new string('.', Width);
            Changed();
        }

        private bool ValidateLevel()
        {
            string problem = LevelFiles.CheckShapeAndColors(draft);
            if (problem != null) { Notify(problem, true); return false; }
            try
            {
                LevelFiles.CheckIds(draft.id, source, LevelFiles.Paths());
                analysis ??= LevelAnalysis.Analyze(draft);
                if (!HasRoute)
                {
                    string reason = analysis.Status == LevelAnalysis.Outcome.Unknown
                        ? "Đã tới giới hạn tìm kiếm. Chưa thể kết luận màn có lời giải."
                        : $"Không có lời giải với {draft.trayCapacity} chỗ. Hãy kiểm tra sức chứa, lối ra và màu xe.";
                    Notify(reason, true);
                    return false;
                }
                string minimum = analysis.MinimumCapacity.HasValue
                    ? $"Cần ít nhất {analysis.MinimumCapacity} chỗ."
                    : "Chưa xác định được số chỗ tối thiểu.";
                Notify($"Có lời giải với {draft.trayCapacity} chỗ. {minimum} Đã xét {analysis.Visited:N0} trạng thái.");
                return true;
            }
            catch (Exception e) { Notify(e.Message, true); return false; }
        }

        private bool SaveLevel()
        {
            if (!ValidateLevel()) return false;
            try
            {
                string path = LevelFiles.Target(draft, source);
                string written = LevelFiles.Write(path, draft, IsNew ? null : original);
                original = written;
                source = path;
                baseline = JsonUtility.ToJson(draft);
                field = -1;
                MarkDirty();
                AssetDatabase.ImportAsset(source, ImportAssetOptions.ForceSynchronousImport);
                Notify("Đã lưu " + Path.GetFileName(path) + ". Mở lại Play để nạp dữ liệu mới.");
                return true;
            }
            catch (Exception e) { Notify(e.Message, true); return false; }
        }

        public override void SaveChanges()
        {
            // Only the window-close prompt offers to save both dirty documents together.
            if ((!levelDirty || SaveLevel()) && (!stockDirty || SaveStock())) base.SaveChanges();
            else EditorUtility.DisplayDialog("Chưa lưu được màn", notice, "Đóng");
        }

        private void PlayTest()
        {
            if (!ValidateLevel()) return;
            if (stockDirty && !EditorUtility.DisplayDialog("Kho booster chưa lưu",
                "Chơi thử sẽ dùng kho đã lưu. Bản nháp kho của bạn vẫn được giữ lại.",
                "Dùng kho đã lưu", "Quay lại")) return;
            try { Catalog.LoadBoosters(); }
            catch (Exception e) { Notify(e.Message, true); return; }
            StopPreview();
            // Change dock layout outside the IMGUI event that owns the Play button.
            EditorApplication.delayCall += () =>
            {
                if (!this) return;
                try { LevelPlayTest.Launch(draft, this); }
                catch (Exception e) { Notify(e.Message, true); }
            };
        }

        private void StopPreview()
        {
            playing = false;
            preview = null;
            nextMove = null;
        }

        private void ShowStep(int index, bool auto)
        {
            if (!HasRoute) return;
            int step = Mathf.Clamp(index, 0, analysis.Route.Length);
            preview = analysis.AtStep(draft, step);
            nextMove = null;
            if (step < analysis.Route.Length)
                preview.Clone().TryMove(analysis.Route[step], out nextMove);
            playing = auto && nextMove != null;
            nextStep = EditorApplication.timeSinceStartup + .72;
            Repaint();
        }

        private void Update()
        {
            if (playing && EditorApplication.timeSinceStartup >= nextStep)
                ShowStep(Step + 1, true);
        }

        private void Shortcuts()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || EditorGUIUtility.editingTextField || GUIUtility.hotControl != 0) return;
            if (e.control || e.command)
            {
                if (e.keyCode == KeyCode.Z && !e.shift) Restore(past, future);
                else if (e.keyCode == KeyCode.Y || e.keyCode == KeyCode.Z && e.shift) Restore(future, past);
                else if (e.keyCode == KeyCode.S) SaveLevel();
                else return;
            }
            else if (e.keyCode == KeyCode.Escape) StopPreview();
            else if (e.keyCode == KeyCode.V) SelectPalette(!editingBorder);
            else if (e.keyCode == KeyCode.R && !editingBorder && Tiles[brush] == '#' && preview == null)
                turns = (turns + 1) % 4;
            else if (e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha8)
            {
                brush = e.keyCode - KeyCode.Alpha1;
                SelectPalette(false);
            }
            else return;
            e.Use();
            Repaint();
        }
    }
}
