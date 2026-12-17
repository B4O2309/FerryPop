using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FerryPop.Editor
{
    // SessionState survives the domain reload at Play entry. Editing the start scene
    // temporarily leaves any currently open, dirty scene untouched.
    [InitializeOnLoad]
    internal static class LevelPlayTest
    {
        internal const string JsonKey = "FerryPop.LevelDesign.PlayTestJson";
        private const string SceneKey = "FerryPop.LevelDesign.PreviousScene";
        private const string FullKey = "FerryPop.LevelDesign.Maximized";

        static LevelPlayTest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) Restore();
                if (state == PlayModeStateChange.EnteredPlayMode &&
                    !string.IsNullOrEmpty(SessionState.GetString(JsonKey, "")))
                    EditorApplication.delayCall += ShowGame;
            };
            EditorApplication.delayCall += RestoreIfCancelled;
        }

        private static EditorWindow GameView() =>
            Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w => w.GetType().Name == "GameView");

        private static void ShowGame()
        {
            if (!EditorApplication.isPlaying) return;
            if (!GameView()) EditorApplication.ExecuteMenuItem("Window/General/Game");
            var game = GameView();
            if (!game) return;
            game.Focus();
            if (SessionState.GetBool(FullKey, false) && game.docked) game.maximized = true;
        }

        internal static void Launch(LevelData data, LevelEditorWindow owner)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Chờ Unity biên dịch xong và dừng Play trước khi thử màn.");
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Harbor.unity");
            if (scene == null) throw new InvalidOperationException("Không tìm thấy scene Harbor.");
            SessionState.SetString(SceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
            SessionState.SetString(JsonKey, JsonUtility.ToJson(data));
            SessionState.SetBool(FullKey, owner.maximized);
            try
            {
                if (owner.maximized) owner.maximized = false;
                EditorSceneManager.playModeStartScene = scene;
                EditorApplication.EnterPlaymode();
                EditorApplication.delayCall += RestoreIfCancelled;
            }
            catch
            {
                Restore();
                throw;
            }
        }

        private static void RestoreIfCancelled()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore();
        }

        private static void Restore()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(JsonKey, ""))) return;
            string saved = SessionState.GetString(SceneKey, "");
            bool full = SessionState.GetBool(FullKey, false);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(saved)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(saved);
            SessionState.EraseString(SceneKey);
            SessionState.EraseString(JsonKey);
            SessionState.EraseBool(FullKey);
            EditorApplication.delayCall += () =>
            {
                var window = Resources.FindObjectsOfTypeAll<LevelEditorWindow>().FirstOrDefault();
                if (!window || EditorApplication.isPlayingOrWillChangePlaymode) return;
                var game = GameView();
                if (full && game && game.maximized) game.maximized = false;
                window.Focus();
                if (full && window.docked) window.maximized = true;
            };
        }
    }
}
