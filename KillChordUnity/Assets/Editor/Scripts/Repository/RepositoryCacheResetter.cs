using KillChord.Runtime.InfraStructure.Repository;
using UnityEditor;
using UnityEngine;

namespace KillChord.Editor.Repository
{
    /// <summary>
    ///     エディタでアセットを編集したあとも、リポジトリが古いキャッシュを返さないようにするクラス。
    ///     ドメインの再読み込みを省いたPlayモードではScriptableObjectのキャッシュが残るため、
    ///     Playモードの開始時とアセットの変更時に、読み込まれている全てのリポジトリのキャッシュを破棄する。
    /// </summary>
    [InitializeOnLoad]
    internal static class RepositoryCacheResetter
    {
        /// <summary>
        ///     エディタの起動時とスクリプトの再読み込み時に、イベントを登録する。
        /// </summary>
        static RepositoryCacheResetter()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.projectChanged -= InvalidateAll;
            EditorApplication.projectChanged += InvalidateAll;
        }

        /// <summary>
        ///     Playモードに入る直前に、全てのリポジトリのキャッシュを破棄する。
        /// </summary>
        /// <param name="state"> Playモードの状態の変化。 </param>
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                InvalidateAll();
            }
        }

        /// <summary>
        ///     読み込まれている全てのリポジトリのキャッシュを破棄する。
        /// </summary>
        private static void InvalidateAll()
        {
            ScriptableObject[] assets = Resources.FindObjectsOfTypeAll<ScriptableObject>();
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is IRepositoryCache cache)
                {
                    cache.InvalidateCache();
                }
            }
        }
    }
}
