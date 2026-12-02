using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KillChord.Editor.Build
{
    /// <summary>
    ///     Masterビルド時に、シーンへ配置されたKillChord.Develop所属コンポーネントを前処理で取り除きます。
    ///     EditorおよびDevelopment Buildでは開発補助機能をそのまま維持します。
    /// </summary>
    public sealed class DevelopComponentStripBuildProcessor : IProcessSceneWithReport
    {
        /// <summary> シーン処理の実行順です。 </summary>
        public int callbackOrder => 0;

        /// <summary>
        ///     Masterビルド時のみ、シーン内のDevelopアセンブリ所属コンポーネントを除去します。
        /// </summary>
        /// <param name="scene"> 処理対象のシーンです。 </param>
        /// <param name="report"> ビルドレポートです。 </param>
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) { return; }

            bool isDevelopmentBuild = (report.summary.options & BuildOptions.Development) != 0
                || EditorUserBuildSettings.development;
            if (isDevelopmentBuild) { return; }

            List<Component> targets = new();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (behaviour == null) { continue; }
                    if (string.Equals(
                        behaviour.GetType().Assembly.GetName().Name,
                        DEVELOP_ASSEMBLY_NAME,
                        StringComparison.Ordinal))
                    {
                        targets.Add(behaviour);
                    }
                }
            }

            if (targets.Count == 0) { return; }

            foreach (Component component in targets)
            {
                UnityEngine.Object.DestroyImmediate(component, true);
            }

            Debug.Log($"[{nameof(DevelopComponentStripBuildProcessor)}] Masterビルドのためシーン '{scene.name}' から {DEVELOP_ASSEMBLY_NAME} コンポーネント {targets.Count} 件を除去しました。");
        }

        /// <summary> 除去対象となる開発用アセンブリ名です。 </summary>
        private const string DEVELOP_ASSEMBLY_NAME = "KillChord.Develop";
    }
}
