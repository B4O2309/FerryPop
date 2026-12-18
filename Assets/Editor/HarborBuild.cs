using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FerryPop.Editor
{
    public static class HarborBuild
    {
        const string Scene = "Assets/Scenes/Harbor.unity";
        const string Splash = "Assets/Scenes/Splash.unity";

        [UnityEditor.Callbacks.PostProcessBuild(1000)]
        public static void EmbedLaunchArt(BuildTarget target,string folder)
        {
            if(target!=BuildTarget.WebGL || PlayerSettings.WebGL.template!="PROJECT:Wharf") return;
            string path=Path.Combine(folder,"index.html");
            var page=File.ReadAllText(path);
            foreach(string name in new[]{"Sky","CloudBar","Wordmark","SignalBanner","Skyship"})
            {
                var bytes=File.ReadAllBytes($"ArtSource/Launch/{name}.webp");
                page=page.Replace("__PREVIEW_"+name+"__",Convert.ToBase64String(bytes));
            }
            if(page.Contains("__PREVIEW_")) throw new BuildFailedException("Loading illustration missing");
            File.WriteAllText(path,page,new System.Text.UTF8Encoding(false));
        }

        [MenuItem("Ferry Pop/Check all levels")]
        public static void Check()
        {
            Catalog.LoadBoosters();
            foreach (var level in Catalog.Load())
            {
                var puzzle = new Puzzle(level);
                if(level.id==1 || level.id==2)
                {
                    var route=FirstVoyage.Route(level,puzzle);
                    Debug.Log(route==null ? $"[Guide] {level.id} skipped for this layout" :
                        $"[Guide] PASS {level.id} has a solution after {string.Join(",",route)}");
                }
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
            // Preserve shaders used by dynamically instantiated UI prefabs.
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
            if (!File.Exists(Scene)) throw new BuildFailedException("Missing playable scene " + Scene);
            PrefabChecks.Run();
            if(!File.Exists(Splash)) throw new BuildFailedException("Missing splash scene");
            foreach(var name in new[]{"SkyshipHull","SkyshipFan","Wordmark","GuideHand","CloudBar"})
                if(!Resources.Load<Texture2D>("Art/Harbor/"+name))
                    throw new BuildFailedException("Missing launch art "+name);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Splash,true),
                new EditorBuildSettingsScene(Scene, true) };
            PlayerSettings.productName = "Ferry Pop";
            PlayerSettings.companyName = "Sunny Wharf";
            PlayerSettings.bundleVersion = "7.0.0";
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
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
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
