using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.OutGame.StageSelect;

namespace KillChord.Runtime.Adaptor.OutGame.StageSelect
{
    /// <summary>
    ///     ステージ選択画面の操作を処理するコントローラー。
    ///     ノード選択イベントを受け取り、詳細表示へ橋渡しします。
    /// </summary>
    public sealed class StageSelectController
    {
        /// <summary>
        ///     StageSelectController を初期化します。
        /// </summary>
        /// <param name="stageTree"> 参照するステージツリー。</param>
        /// <param name="detailPresenter"> 詳細表示に使用するプレゼンター。</param>
        /// <param name="detailScreenView"> 詳細画面の View。</param>
        /// <param name="lockPolicy"> 体験版などの範囲制限ポリシー。不要な場合は null。</param>
        public StageSelectController(
            StageTree stageTree,
            StageDetailPresenter detailPresenter,
            IStageDetailScreenShowable detailScreenView,
            IStageLockPolicy lockPolicy = null)
        {
            _stageTree = stageTree ?? throw new System.ArgumentNullException(nameof(stageTree));
            _detailPresenter = detailPresenter ?? throw new System.ArgumentNullException(nameof(detailPresenter));
            _detailScreenView = detailScreenView ?? throw new System.ArgumentNullException(nameof(detailScreenView));
            _lockPolicy = lockPolicy;
        }

        /// <summary>
        ///     ステージノードが選択されたときの処理。
        ///     ID に対応するノードのデータを詳細 Presenter へ渡し、詳細画面を表示します。
        /// </summary>
        /// <param name="stageIdValue"> 選択されたステージ ID の整数値。</param>
        public void OnStageNodeSelected(int stageIdValue)
        {
            var stageId = new StageId(stageIdValue);

            if (!_stageTree.TryGetNode(stageId, out var node))
            {
                _selectedStageId = default;
                _hasSelectedStage = false;
#if UNITY_EDITOR
                UnityEngine.Debug.LogWarning(
                    $"[{nameof(StageSelectController)}] StageId '{stageIdValue}' に対応するノードが見つかりませんでした。");
#endif
                return;
            }

            // 現在選択中のノード ID を保持する
            _selectedStageId = stageId;
            _hasSelectedStage = true;

            _detailPresenter.Push(node);
            _detailScreenView.Show();
        }

        /// <summary>
        ///     現在選択中のステージ定義を取得します。
        /// </summary>
        /// <param name="stageDefinition"> 選択中のステージ定義。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        public bool TryGetSortieInfo(
            out StageDefinition stageDefinition)
        {
            stageDefinition = default;

            if (!_hasSelectedStage)
            {
                return false;
            }

            if (!_stageTree.TryGetNode(_selectedStageId, out var node))
            {
                return false;
            }

            if (node.Status == StageStatus.Locked
                || (_lockPolicy != null && _lockPolicy.IsStageLocked(_selectedStageId)))
            {
                return false;
            }

            stageDefinition = node.Definition;
            return stageDefinition != null;
        }

        private readonly StageTree _stageTree;
        private readonly StageDetailPresenter _detailPresenter;
        private readonly IStageDetailScreenShowable _detailScreenView;
        private readonly IStageLockPolicy _lockPolicy;
        private StageId _selectedStageId;
        private bool _hasSelectedStage;
    }
}