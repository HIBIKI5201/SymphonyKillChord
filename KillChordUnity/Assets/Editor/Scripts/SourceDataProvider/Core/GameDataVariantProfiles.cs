using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace KillChord.Editor.SourceDataProvider.Core
{
    /// <summary>
    ///     Build Profileに設定されたシンボルからゲームデータ種別を判定し、体験版専用シーンの登録を同期します。
    ///     ゲームデータ種別の正本はBuild Profileであり、ユーザーごとのEditor状態には依存しません。
    /// </summary>
    internal static class GameDataVariantProfiles
    {
        /// <summary> 体験版Build Profileだけに設定するコンパイルシンボルです。 </summary>
        public const string DEMO_DEFINE = "KILLCHORD_DEMO";

        /// <summary> 体験版Build Profileだけに含める終了シーンのパスです。 </summary>
        public const string DEMO_END_SCENE_PATH = "Assets/Level/Scenes/Demo/DemoEnd.unity";

        /// <summary> グローバルのシーン一覧を持つ設定ファイルのパスです。 </summary>
        private const string EDITOR_BUILD_SETTINGS_PATH = "ProjectSettings/EditorBuildSettings.asset";

        /// <summary> 裏世界のシーンを置くフォルダです。開発用のProfileだけが持ちます。 </summary>
        private const string DEBUG_WORLD_SCENE_FOLDER = "Assets/Level/Scenes/Debug/";

        /// <summary>
        ///     Build Profileのゲームデータ種別を取得します。
        /// </summary>
        /// <param name="profile"> 判定するBuild Profileです。nullの場合はReleaseとして扱います。 </param>
        /// <returns> 判定したゲームデータ種別です。 </returns>
        public static GameDataVariant GetVariant(BuildProfile profile)
        {
            if (profile == null || profile.scriptingDefines == null)
            {
                return GameDataVariant.Release;
            }

            return profile.scriptingDefines.Contains(DEMO_DEFINE, StringComparer.Ordinal)
                ? GameDataVariant.Demo
                : GameDataVariant.Release;
        }

        /// <summary>
        ///     アクティブなBuild Profileのゲームデータ種別を取得します。
        /// </summary>
        /// <returns> 判定したゲームデータ種別です。 </returns>
        public static GameDataVariant GetActiveVariant()
        {
            return GetVariant(BuildProfile.GetActiveBuildProfile());
        }

        /// <summary>
        ///     体験版Build Profileのシーン一覧を、グローバルのシーン一覧へ終了シーンを加えた内容に揃えます。
        ///     グローバルのシーン一覧を正本にすることで、Release側へ追加したシーンの反映漏れを防ぎます。
        ///     <para> 裏世界のシーンは、同期するProfileがもともと持っているものだけを残します。 </para>
        /// </summary>
        /// <param name="profile"> 同期するBuild Profileです。 </param>
        /// <returns> シーン一覧を更新した場合はtrueです。 </returns>
        public static bool SynchronizeDemoScenes(BuildProfile profile)
        {
            if (profile == null || GetVariant(profile) != GameDataVariant.Demo)
            {
                return false;
            }

            EditorBuildSettingsScene[] expectedScenes = CreateDemoSceneList(profile.scenes);
            if (expectedScenes == null)
            {
                return false;
            }

            if (profile.overrideGlobalScenes && AreScenesEqual(profile.scenes, expectedScenes))
            {
                return false;
            }

            profile.overrideGlobalScenes = true;
            profile.scenes = expectedScenes;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return true;
        }

        /// <summary>
        ///     アクティブなBuild Profileが体験版の場合、シーン一覧を同期します。
        /// </summary>
        /// <returns> シーン一覧を更新した場合はtrueです。 </returns>
        public static bool SynchronizeActiveProfileScenes()
        {
            return SynchronizeDemoScenes(BuildProfile.GetActiveBuildProfile());
        }

        /// <summary>
        ///     グローバルのシーン一覧をもとに、終了シーンを有効化した体験版用のシーン一覧を作成します。
        ///     <para>
        ///         EditorBuildSettings.scenes は、アクティブなProfileが独自のシーン一覧を持つとその一覧を返す。
        ///         開発用Profileがアクティブなまま製品用Profileを同期すると裏世界のシーンが混ざるため、
        ///         グローバルのシーン一覧は設定ファイルから直接読む。
        ///     </para>
        /// </summary>
        /// <param name="currentScenes"> 同期するProfileが今持っているシーン一覧です。裏世界のシーンを引き継ぐために使います。 </param>
        /// <returns> 体験版用のシーン一覧です。グローバルのシーン一覧を読めない場合はnullです。 </returns>
        private static EditorBuildSettingsScene[] CreateDemoSceneList(
            IReadOnlyList<EditorBuildSettingsScene> currentScenes)
        {
            EditorBuildSettingsScene[] globalScenes = LoadGlobalScenes();
            if (globalScenes == null)
            {
                return null;
            }

            List<EditorBuildSettingsScene> scenes = new();
            bool hasDemoEndScene = false;

            foreach (EditorBuildSettingsScene scene in globalScenes)
            {
                if (IsDebugWorldScene(scene.path))
                {
                    continue;
                }

                bool isDemoEndScene = string.Equals(scene.path, DEMO_END_SCENE_PATH, StringComparison.Ordinal);
                hasDemoEndScene |= isDemoEndScene;
                scenes.Add(new EditorBuildSettingsScene(scene.path, scene.enabled || isDemoEndScene));
            }

            if (!hasDemoEndScene && AssetDatabase.LoadAssetAtPath<SceneAsset>(DEMO_END_SCENE_PATH) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(DEMO_END_SCENE_PATH, true));
            }

            if (currentScenes != null)
            {
                foreach (EditorBuildSettingsScene scene in currentScenes)
                {
                    if (scene != null && IsDebugWorldScene(scene.path))
                    {
                        scenes.Add(new EditorBuildSettingsScene(scene.path, scene.enabled));
                    }
                }
            }

            return scenes.ToArray();
        }

        /// <summary>
        ///     アクティブなProfileに左右されないグローバルのシーン一覧を、設定ファイルから読み込みます。
        /// </summary>
        /// <returns> グローバルのシーン一覧です。読めない場合はnullです。 </returns>
        private static EditorBuildSettingsScene[] LoadGlobalScenes()
        {
            UnityEngine.Object[] settingsObjects = AssetDatabase.LoadAllAssetsAtPath(EDITOR_BUILD_SETTINGS_PATH);
            if (settingsObjects == null || settingsObjects.Length == 0 || settingsObjects[0] == null)
            {
                Debug.LogError(
                    $"[{nameof(GameDataVariantProfiles)}] グローバルのシーン一覧を読めないため、体験版のシーン一覧を同期しません: {EDITOR_BUILD_SETTINGS_PATH}");
                return null;
            }

            SerializedObject settings = new(settingsObjects[0]);
            SerializedProperty sceneArray = settings.FindProperty("m_Scenes");
            if (sceneArray == null || !sceneArray.isArray)
            {
                Debug.LogError(
                    $"[{nameof(GameDataVariantProfiles)}] グローバルのシーン一覧の形式が想定と違うため、体験版のシーン一覧を同期しません。");
                return null;
            }

            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[sceneArray.arraySize];
            for (int i = 0; i < sceneArray.arraySize; i++)
            {
                SerializedProperty element = sceneArray.GetArrayElementAtIndex(i);
                scenes[i] = new EditorBuildSettingsScene(
                    element.FindPropertyRelative("path").stringValue,
                    element.FindPropertyRelative("enabled").boolValue);
            }

            return scenes;
        }

        /// <summary>
        ///     裏世界のシーンかを、置き場所のフォルダで判定します。
        /// </summary>
        /// <param name="scenePath"> シーンのパスです。 </param>
        /// <returns> 裏世界のシーンの場合はtrueです。 </returns>
        private static bool IsDebugWorldScene(string scenePath)
        {
            return scenePath != null
                && scenePath.Replace('\\', '/').StartsWith(DEBUG_WORLD_SCENE_FOLDER, StringComparison.Ordinal);
        }

        /// <summary>
        ///     二つのシーン一覧が、順序・パス・有効状態のすべてで一致するか判定します。
        /// </summary>
        /// <param name="left"> 比較する左側のシーン一覧です。 </param>
        /// <param name="right"> 比較する右側のシーン一覧です。 </param>
        /// <returns> 一致する場合はtrueです。 </returns>
        private static bool AreScenesEqual(
            IReadOnlyList<EditorBuildSettingsScene> left,
            IReadOnlyList<EditorBuildSettingsScene> right)
        {
            if (left == null || right == null || left.Count != right.Count)
            {
                return false;
            }

            for (int i = 0; i < left.Count; i++)
            {
                if (!string.Equals(left[i].path, right[i].path, StringComparison.Ordinal)
                    || left[i].enabled != right[i].enabled)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
