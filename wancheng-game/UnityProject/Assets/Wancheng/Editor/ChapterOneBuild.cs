using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wancheng.Editor
{
    public static class ChapterOneBuild
    {
        private const string ScenePath = "Assets/Wancheng/Scenes/ChapterOne.unity";
        private const string TrackScenePath = "Assets/Wancheng/Scenes/BrokenTrackPreview.unity";
        private const string SecondScenePath = "Assets/Wancheng/Scenes/ChapterTwo.unity";
        private const string ThirdScenePath = "Assets/Wancheng/Scenes/ChapterThree.unity";
        private const string FourthScenePath = "Assets/Wancheng/Scenes/ChapterFour.unity";
        private const string FifthScenePath = "Assets/Wancheng/Scenes/ChapterFive.unity";

        [MenuItem("Wancheng/Prepare Chapter One")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            var controller = Type.GetType("Wancheng.ChapterOneGame, Assembly-CSharp", true);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Chapter One").AddComponent(controller);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the Chapter One scene.");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Wancheng";
            PlayerSettings.productName = "皖城之战 第一章 陈安";
            PlayerSettings.bundleVersion = "0.5.0";
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 810;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.wancheng.chapterone");
            KeepRuntimeShader("Standard");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Wancheng/Build macOS Chapter One")]
        public static void BuildMac()
        {
            Prepare();
            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, (int)OSArchitecture.x64ARM64);
            BuildStandalone(BuildTarget.StandaloneOSX, "macOS", "Wancheng-Chapter1.app");
        }

        [MenuItem("Wancheng/Build Broken Track Preview (macOS)")]
        public static void BuildBrokenTrackPreviewMac()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TrackScenePath));
            AssetDatabase.Refresh();
            var controller = Type.GetType("Wancheng.BrokenTrackPreview, Assembly-CSharp", true);
            bool openAdditively = !Application.isBatchMode && !string.IsNullOrEmpty(SceneManager.GetActiveScene().path);
            if (!openAdditively && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                openAdditively ? NewSceneMode.Additive : NewSceneMode.Single);
            try
            {
                var root = new GameObject("断车道 · 第一人称灰盒");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.AddComponent(controller);
                if (!EditorSceneManager.SaveScene(scene, TrackScenePath))
                    throw new InvalidOperationException("Could not save the Broken Track preview scene.");
            }
            finally
            {
                if (openAdditively)
                    EditorSceneManager.CloseScene(scene, true);
            }

            string product = PlayerSettings.productName;
            string version = PlayerSettings.bundleVersion;
            string identifier = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Standalone);
            int architecture = PlayerSettings.GetArchitecture(NamedBuildTarget.Standalone);
            try
            {
                PlayerSettings.productName = "皖城之战 断车道灰盒";
                PlayerSettings.bundleVersion = "0.1.0";
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.wancheng.brokentrackpreview");
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, (int)OSArchitecture.x64ARM64);
                KeepRuntimeShader("Standard");
                BuildStandalone(BuildTarget.StandaloneOSX, "Broken-Track-Preview", "Wancheng-BrokenTrack.app", new[] { TrackScenePath });
            }
            finally
            {
                PlayerSettings.productName = product;
                PlayerSettings.bundleVersion = version;
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, identifier);
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, architecture);
            }
        }

        [MenuItem("Wancheng/Build Windows x64 Chapter One")]
        public static void BuildWindows()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Install Windows Build Support (Mono) for this Unity editor version.");

            Prepare();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            BuildStandalone(target, "Windows", "Wancheng-Chapter1.exe");
        }

        [MenuItem("Wancheng/Build Campaign (macOS)")]
        public static void BuildCampaignMac()
        {
            string[] scenes = PrepareCampaign();
            PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, (int)OSArchitecture.x64ARM64);
            BuildStandalone(BuildTarget.StandaloneOSX, "Campaign/macOS", "Wancheng-Campaign.app", scenes);
        }

        [MenuItem("Wancheng/Build Campaign (Windows x64)")]
        public static void BuildCampaignWindows()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Install Windows Build Support (Mono) for this Unity editor version.");
            string[] scenes = PrepareCampaign();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            BuildStandalone(target, "Campaign/Windows", "Wancheng-Campaign.exe", scenes);
        }

        private static string[] PrepareCampaign()
        {
            Prepare();
            SaveCampaignScene(SecondScenePath, "Wancheng.CampaignChapterTwo", "第二章 · 车轮");
            SaveCampaignScene(ThirdScenePath, "Wancheng.CampaignChapterThree", "第三章 · 送过去");
            SaveCampaignScene(FourthScenePath, "Wancheng.CampaignChapterFour", "第四章 · 城下接力");
            SaveCampaignScene(FifthScenePath, "Wancheng.CampaignChapterFive", "第五章 · 先登");
            EditorSceneManager.OpenScene(ScenePath);
            string[] scenes = { ScenePath, SecondScenePath, ThirdScenePath, FourthScenePath, FifthScenePath };
            EditorBuildSettings.scenes = Array.ConvertAll(scenes, path => new EditorBuildSettingsScene(path, true));
            PlayerSettings.productName = "皖城之战";
            PlayerSettings.bundleVersion = "0.8.3";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.wancheng.campaign");
            AssetDatabase.SaveAssets();
            return scenes;
        }

        private static void SaveCampaignScene(string path, string type, string title)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(title).AddComponent(Type.GetType(type + ", Assembly-CSharp", true));
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException($"Could not save scene {path}.");
        }

        private static void BuildStandalone(BuildTarget target, string platform, string executable, string[] scenes = null)
        {
            var project = Directory.GetParent(Application.dataPath).FullName;
            string[] arguments = Environment.GetCommandLineArgs();
            int output = Array.IndexOf(arguments, "-wancheng-build-output");
            string path = output >= 0 && output + 1 < arguments.Length
                ? Path.GetFullPath(arguments[output + 1])
                : Path.GetFullPath(Path.Combine(project, "..", "Builds", platform, executable));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(scenes ?? new[] { ScenePath }, path, target, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Wancheng build failed: {report.summary.result}");
            Debug.Log($"WANCHENG_BUILD_OK {path} ({report.summary.totalSize} bytes)");
        }

        private static void KeepRuntimeShader(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (shader == null || assets.Length == 0)
                return;

            var settings = new SerializedObject(assets[0]);
            var shaders = settings.FindProperty("m_AlwaysIncludedShaders");
            if (shaders == null)
                return;
            for (int index = 0; index < shaders.arraySize; index++)
            {
                if (shaders.GetArrayElementAtIndex(index).objectReferenceValue == shader)
                    return;
            }

            int next = shaders.arraySize;
            shaders.InsertArrayElementAtIndex(next);
            shaders.GetArrayElementAtIndex(next).objectReferenceValue = shader;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
