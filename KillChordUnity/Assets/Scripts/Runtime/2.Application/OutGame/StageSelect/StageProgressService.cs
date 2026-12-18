using KillChord.Runtime.Domain.OutGame.StageSelect;

namespace KillChord.Runtime.Application.OutGame.StageSelect
{
    /// <summary>
    ///     ステージの進行（クリア・解放）に関するユースケースを処理するサービス。
    /// </summary>
    public sealed class StageProgressService
    {
        /// <summary>
        ///     StageProgressService を初期化します。
        /// </summary>
        /// <param name="stageTree"> 操作対象のステージツリー。</param>
        /// <param name="lockPolicy"> 範囲制限ポリシー。不要な場合はnull。</param>
        public StageProgressService(StageTree stageTree, IStageLockPolicy lockPolicy = null)
        {
            _stageTree = stageTree ?? throw new System.ArgumentNullException(nameof(stageTree));
            _lockPolicy = lockPolicy;
        }

        /// <summary>
        ///     指定ステージをクリア済みにし、解放できる後続ノードを解放します。
        ///     バトル→シナリオ、またはシナリオ→バトルの遷移でも、
        ///     前ノードのクリアが確認できた場合のみ後続を解放します。
        /// </summary>
        /// <param name="clearedId"> クリアしたステージのID。</param>
        public void CompleteStage(StageId clearedId)
        {
            if (!_stageTree.TryGetNode(clearedId, out var clearedNode)) { return; }

            // ステージをクリア済みにする
            clearedNode.MarkAsCleared();

            // 後続ノードの解放可否を判定して解放する（ロック中間ノードは通過してその先を評価する）。
            var nextIds = _stageTree.GetEffectiveNextIds(clearedId, _lockPolicy);
            for (var i = 0; i < nextIds.Count; i++)
            {
                if (!_stageTree.TryGetNode(nextIds[i], out var nextNode)) { continue; }

                if (_stageTree.CanUnlock(nextIds[i], _lockPolicy))
                {
                    nextNode.Unlock();
                }
            }
        }

        private readonly StageTree _stageTree;
        private readonly IStageLockPolicy _lockPolicy;
    }
}
