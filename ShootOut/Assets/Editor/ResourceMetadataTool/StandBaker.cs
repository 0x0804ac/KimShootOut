using System;
using System.IO;
using ShootOut.Core.Resources;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShootOut.Editor.ResourceMetadataTool
{
    [InitializeOnLoad]
    internal static class StandBaker
    {
        private const string DirtyKey = "ShootOut.StandBaker.Unsaved";
        private const string ReportPath = "Library/ShootOut/Test-stands.txt";

        static StandBaker()
        {
            EditorSceneManager.sceneSaved += onSaved;
            EditorApplication.playModeStateChanged += onPlayState;
            SceneManager.sceneLoaded += onLoaded;
        }

        private static bool isTest(Scene scene)
        {
            return scene.IsValid() && scene.isLoaded && scene.path == AssetDatabase.GUIDToAssetPath(StandBakePlan.SceneGuid);
        }

        private static void onPlayState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                Scene test = SceneManager.GetSceneByPath(AssetDatabase.GUIDToAssetPath(StandBakePlan.SceneGuid));
                SessionState.SetBool(DirtyKey, test.IsValid() && test.isDirty);
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(DirtyKey);
            }
        }

        private static void onSaved(Scene scene)
        {
            if (!isTest(scene) || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            {
                return;
            }
            try
            {
                record(StandBakePlan.Analyze(scene));
            }
            catch (Exception exception)
            {
                Debug.LogError("[StandBaker] " + exception.Message);
            }
        }

        private static void onLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isPlaying || !isTest(scene) || BuildPipeline.isBuildingPlayer)
            {
                return;
            }
            if (SessionState.GetBool(DirtyKey, false))
            {
                Debug.Log("[StandBaker] Unsaved Test scene. Using the authoring meshes.");
                return;
            }
            try
            {
                bake(scene);
            }
            catch (Exception exception)
            {
                Debug.LogError("[StandBaker] " + exception.Message);
            }
        }

        // Unity가 빌드 중인 씬 사본에만 직렬화한다. 원본과 빌드 목록은 저장하지 않는다.
        [PostProcessScene(10)]
        private static void onBuildScene()
        {
            if (!BuildPipeline.isBuildingPlayer)
            {
                return;
            }
            Scene scene = SceneManager.GetActiveScene();
            if (isTest(scene))
            {
                try
                {
                    bake(scene);
                }
                catch (Exception exception)
                {
                    throw new BuildFailedException($"[StandBaker] {scene.path}: {exception.Message}");
                }
            }
        }

        private static void bake(Scene scene)
        {
            // 저장 이후 변경된 프리팹과 카메라도 반영하기 위해 현재 사본으로 재판정한다.
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<WorldStreaming>(true) != null)
                {
                    return;
                }
            }
            var plan = StandBakePlan.Analyze(scene);
            record(plan);
            plan.Apply();
            Debug.Log("[StandBaker] " + plan.GetReport());
        }

        private static void record(StandBakePlan plan)
        {
            string report = plan.GetReport();
            if (!File.Exists(ReportPath) || File.ReadAllText(ReportPath) != report)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllText(ReportPath, report);
            }
        }

        internal static string GetReport()
        {
            return File.Exists(ReportPath) ? File.ReadAllText(ReportPath) : "Test — no bake report yet.";
        }
    }
}
