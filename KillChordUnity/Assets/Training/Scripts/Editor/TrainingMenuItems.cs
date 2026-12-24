using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KillChord.Training.Editor
{
    /// <summary>
    ///     研修シーンの即起動と、研修領域の自己診断を行うメニューを提供します。
    /// </summary>
    public static class TrainingMenuItems
    {
        private const string MENU_ROOT = "KillChord/Training/";
        private const string SANDBOX_SCENE_PATH = "Assets/Training/Scenes/TrainingSandbox.unity";
        private const string BASICS_SCENES_DIR = "Assets/Training/Scenes/Basics/";
        private const string CAPSTONE_SCENE_PATH = "Assets/Training/Scenes/Capstone/TowerDefenseCapstone.unity";

        /// <summary>
        ///     研修サンドボックスシーンを開く。
        /// </summary>
        [MenuItem(MENU_ROOT + "Open TrainingSandbox Scene")]
        private static void OpenTrainingSandboxScene()
        {
            OpenTrainingScene(SANDBOX_SCENE_PATH);
        }

        /// <summary>
        ///     最終実践課題（タワーディフェンス）のスターターのシーンを開く。
        /// </summary>
        [MenuItem(MENU_ROOT + "Open Capstone Scene")]
        private static void OpenCapstoneScene()
        {
            OpenTrainingScene(CAPSTONE_SCENE_PATH);
        }

        [MenuItem(MENU_ROOT + "Basics/Open Ch01 MonoBehaviour Scene")]
        private static void OpenCh01Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch01_MonoBehaviour.unity");

        [MenuItem(MENU_ROOT + "Basics/Open Ch02 PureClass Scene")]
        private static void OpenCh02Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch02_PureClass.unity");

        [MenuItem(MENU_ROOT + "Basics/Open Ch03 GodObjectAntiPattern Scene")]
        private static void OpenCh03Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch03_GodObjectAntiPattern.unity");

        [MenuItem(MENU_ROOT + "Basics/Open Ch04 AbstractionAndDI Scene")]
        private static void OpenCh04Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch04_AbstractionAndDI.unity");

        [MenuItem(MENU_ROOT + "Basics/Open Ch05 AsyncAndAwaiter Scene")]
        private static void OpenCh05Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch05_AsyncAndAwaiter.unity");

        [MenuItem(MENU_ROOT + "Basics/Open Ch06 EventDriven Scene")]
        private static void OpenCh06Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch06_EventDriven.unity");

        [MenuItem(MENU_ROOT + "Basics/Open Ch07 PerformanceNonAlloc Scene")]
        private static void OpenCh07Scene() => OpenTrainingScene(BASICS_SCENES_DIR + "Ch07_PerformanceNonAlloc.unity");

        /// <summary>
        ///     指定した研修シーンを、未保存の変更確認を行ったうえで開く。
        /// </summary>
        /// <param name="scenePath"> 開くシーンの Assets 相対パスです。 </param>
        private static void OpenTrainingScene(string scenePath)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogError($"[{nameof(TrainingMenuItems)}] シーンが見つかりません。Path: {scenePath}");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(scenePath);
        }

        /// <summary>
        ///     研修領域の隔離違反（研修シーンの Build Settings 登録・Resources フォルダ・本番からの参照）を自己診断する。
        /// </summary>
        [MenuItem(MENU_ROOT + "Self Diagnose")]
        private static void SelfDiagnose()
        {
            List<string> errors = TrainingBuildGuard.CollectErrors();
            if (errors.Count == 0)
            {
                Debug.Log($"[{nameof(TrainingMenuItems)}] 研修領域の隔離違反は見つかりませんでした。");
                EditorUtility.DisplayDialog("Training Self Diagnose", "研修領域の隔離違反は見つかりませんでした。", "OK");
                return;
            }

            string errorMessage = TrainingBuildGuard.CreateErrorMessage(errors);
            Debug.LogError(errorMessage);
            EditorUtility.DisplayDialog("Training Self Diagnose", errorMessage, "OK");
        }
    }
}
