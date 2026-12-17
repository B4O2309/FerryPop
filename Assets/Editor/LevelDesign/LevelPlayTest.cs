using System;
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

        static LevelPlayTest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) Restore();
            };
            EditorApplication.delayCall += RestoreIfCancelled;
        }

        internal static void Launch(LevelData data)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Chờ Unity biên dịch xong và dừng Play trước khi thử màn.");
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Harbor.unity");
            if (scene == null) throw new InvalidOperationException("Không tìm thấy scene Harbor.");
            SessionState.SetString(SceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
            SessionState.SetString(JsonKey, JsonUtility.ToJson(data));
            try
            {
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
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(saved)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(saved);
            SessionState.EraseString(SceneKey);
            SessionState.EraseString(JsonKey);
        }
    }
}
