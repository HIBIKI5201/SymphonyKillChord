using System;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Editor.SourceDataProvider.Core
{
    /// <summary>
    ///     Core側のPropertyDrawer/Menuから、Wiki側のPlanner Master Data windowへジャンプするための間接層です。
    ///     CoreはWikiの型を直接知らず、このHubへ委譲することでCore→Wikiの一方向依存を保ちます。
    ///     実体（Planner Master Data windowを開いて実際にナビゲートする処理）はWiki側が起動時に登録します。
    /// </summary>
    [NoAutoStaticsCleanup]
    internal static partial class PlannerNavigationHub
    {
        /// <summary>
        ///     指定DataAssetへジャンプする処理です。Wiki側が登録します。
        ///     戻り値はジャンプに成功したかどうかです。
        /// </summary>
        internal static Func<string, bool> NavigateToDataAsset { get; set; }

        /// <summary>
        ///     登録済みの場合は指定DataAssetへジャンプします。未登録(Wiki側が未ロード等)の場合は何もしません。
        /// </summary>
        /// <param name="addressableKey"> 移動先DataAssetのAddressableキーです。 </param>
        /// <returns> ジャンプ処理を実行できた場合はtrueです。 </returns>
        public static bool TryNavigateToDataAsset(string addressableKey)
        {
            return NavigateToDataAsset?.Invoke(addressableKey) ?? false;
        }
    }
}
