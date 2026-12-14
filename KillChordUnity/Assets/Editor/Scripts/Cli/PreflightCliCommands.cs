using System.Collections.Generic;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace KillChord.Editor.Cli
{
    /// <summary>
    ///     Unity の検証（recompile・テスト・Play）の前に、人の作業を壊さないかを確かめるためのコマンドです。
    ///     KillChordConductor/Tools/harness/unity-preflight.mjs が呼びます。
    /// </summary>
    internal static class PreflightCliCommands
    {
        /// <summary> シーンにパスが無いとき（未保存の新規シーン）に返す名前です。 </summary>
        private const string UNTITLED_SCENE = "(Untitled)";

        /// <summary>
        ///     Play 中か、コンパイル中か、未保存のシーン・Prefab があるか、自動ビルド中かを返します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand("skc_preflight_status", "Report Play Mode, compiling, unsaved scenes and prefab stage, and AutoBuilder state.",
            Effect = CommandEffect.ReadOnly)]
        internal static ExitCode GetPreflightStatus(CommandContext cmd)
        {
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            bool isPrefabStageDirty = stage != null && stage.scene.isDirty;

            cmd.Result.Write(new
            {
                isPlaying = EditorApplication.isPlaying,
                isPlayingOrWillChangePlaymode = EditorApplication.isPlayingOrWillChangePlaymode,
                isCompiling = EditorApplication.isCompiling,
                isUpdating = EditorApplication.isUpdating,
                dirtyScenes = CollectDirtyScenePaths(),
                dirtyPrefabStage = isPrefabStageDirty,
                prefabStagePath = isPrefabStageDirty ? stage.assetPath : null,
                isAutoBuildRunning = AutoBuilder.AutoBuildExecuter.IsRunning,
            });
            return ExitCode.Success;
        }

        /// <summary>
        ///     開いているシーンのうち、未保存の変更があるもののパスを集めます。
        /// </summary>
        /// <returns> 未保存のシーンのパスです。パスの無い新規シーンは (Untitled) です。 </returns>
        private static string[] CollectDirtyScenePaths()
        {
            List<string> paths = new();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                {
                    paths.Add(string.IsNullOrEmpty(scene.path) ? UNTITLED_SCENE : scene.path);
                }
            }

            return paths.ToArray();
        }
    }
}
