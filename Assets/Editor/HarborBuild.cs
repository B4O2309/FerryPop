using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FerryPop.Editor
{
    public static class HarborBuild
    {
        const string Scene = "Assets/Scenes/Harbor.unity";

        [MenuItem("Ferry Pop/Check all levels")]
        public static void Check()
        {
            foreach (var level in Catalog.Load())
            {
                var puzzle = new Puzzle(level);
                var solution = Solver.Solve(puzzle, 300000);
                if (solution.Moves == null)
                    throw new InvalidDataException($"Level {level.id}: " +
                        (solution.Exhausted ? "search budget reached" : "no solution"));
                foreach (int index in solution.Moves)
                    if (!puzzle.TryMove(index, out _)) throw new Exception("Illegal solver move");
                if (puzzle.Status != GameStatus.Won) throw new Exception("Incomplete solution");
                Debug.Log($"[Ferry Pop] {level.id} {level.title} • {puzzle.Turns} taps • " +
                    $"{solution.Visited} states • cells (zero-based): {string.Join(",", solution.Moves)}");
            }
        }

        public static void Setup()
        {
            // UI is spawned after scene load. The WebGL stripper cannot infer the shaders.
            var asset = AssetDatabase.LoadMainAssetAtPath("ProjectSettings/GraphicsSettings.asset");
            var settings = new SerializedObject(asset);
            var included = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in new[] { "UI/Default", "UI/Default Font" })
            {
                Shader shader = Shader.Find(name);
                if (!shader && name=="UI/Default") throw new BuildFailedException("UI/Default missing");
                if (!shader) continue;
                bool found=false;
                for (int i=0;i<included.arraySize;i++)
                    if (included.GetArrayElementAtIndex(i).objectReferenceValue==shader) found=true;
                if (!found)
                {
                    int index=included.arraySize++;
                    included.GetArrayElementAtIndex(index).objectReferenceValue=shader;
                }
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            settings.Dispose();
            if (!File.Exists(Scene))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(12, 69, 112, 255);
                camera.tag = "MainCamera";
                camera.orthographic = true;
                new GameObject("Ferry Pop", typeof(HarborGame));
                if (!EditorSceneManager.SaveScene(scene, Scene)) throw new IOException(Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            PlayerSettings.productName = "Ferry Pop";
            PlayerSettings.companyName = "Sunny Wharf";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.WebGL, "com.sunnywharf.ferrypop");
            PlayerSettings.defaultWebScreenWidth = 900;
            PlayerSettings.defaultWebScreenHeight = 1600;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.WebGL.template = "PROJECT:Wharf";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Ferry Pop/Build WebGL")]
        public static void BuildWeb()
        {
            Setup();
            Check();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene },
                locationPathName = "Build/Web",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("WebGL failed: " + report.summary.result);
            Debug.Log("[Ferry Pop] WebGL ready in Build/Web");
        }
    }
}
