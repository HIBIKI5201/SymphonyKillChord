using KillChord.Runtime.Application.OutGame.StageSelect;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Adaptor.OutGame.StageSelect
{
    /// <summary>
    ///     ステージのクリアを進行へ反映し、後続ノードの解放演出が終わるまで待つクラス。
    /// </summary>
    public sealed class StageNodeUnlockFlow
    {
        /// <summary>
        ///     解放の流れに必要な依存を受け取ります。
        /// </summary>
        /// <param name="stageTree"> ステージツリーです。 </param>
        /// <param name="progressService"> ステージ進行を更新するサービスです。 </param>
        /// <param name="openUseCase"> 新しくクリアしたステージを見つけるユースケースです。 </param>
        /// <param name="nodePresenters"> ステージID別のノードPresenterです。 </param>
        /// <param name="onUnlockCompleted"> 解放演出が終わった後に呼ぶ処理です。初期フォーカスの更新に使います。 </param>
        /// <param name="lockPolicy"> 範囲制限ポリシーです。不要な場合はnullです。 </param>
        public StageNodeUnlockFlow(
            StageTree stageTree,
            StageProgressService progressService,
            StageSelectOpenUseCase openUseCase,
            IReadOnlyDictionary<StageId, StageNodePresenter> nodePresenters,
            Action onUnlockCompleted,
            IStageLockPolicy lockPolicy = null)
        {
            _stageTree = stageTree ?? throw new ArgumentNullException(nameof(stageTree));
            _progressService = progressService ?? throw new ArgumentNullException(nameof(progressService));
            _openUseCase = openUseCase ?? throw new ArgumentNullException(nameof(openUseCase));
            _nodePresenters = nodePresenters ?? throw new ArgumentNullException(nameof(nodePresenters));
            _onUnlockCompleted = onUnlockCompleted;
            _lockPolicy = lockPolicy;
        }

        /// <summary>
        ///     ステージの進行を完了として記録し、後続ノードの接続線アニメーションが終わるまで待ちます。
        /// </summary>
        /// <param name="clearedId"> クリアしたステージのIDです。 </param>
        public async Task CompleteAndAnimateAsync(StageId clearedId)
        {
            _progressService.CompleteStage(clearedId);
            IReadOnlyList<StageId> nextIds = _stageTree.GetEffectiveNextIds(clearedId, _lockPolicy);
            for (int i = 0; i < nextIds.Count; i++)
            {
                if (!_nodePresenters.TryGetValue(nextIds[i], out StageNodePresenter presenter)) { continue; }
                await presenter.TransitionTask;
            }

            _onUnlockCompleted?.Invoke();
        }

        /// <summary>
        ///     新しくクリアしたステージを見つけ、後続ノードの解放演出を順に再生します。
        ///     新しいクリアが無ければ何もしません。
        /// </summary>
        /// <param name="cancellationToken"> 画面の終了で止めるトークンです。 </param>
        public async Task ApplyNewlyClearedStagesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<StageId> newlyClearedIds = _openUseCase.GetNewlyClearedIds();
            for (int i = 0; i < newlyClearedIds.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested) { return; }
                await CompleteAndAnimateAsync(newlyClearedIds[i]);
            }
        }

        private readonly StageTree _stageTree;
        private readonly StageProgressService _progressService;
        private readonly StageSelectOpenUseCase _openUseCase;
        private readonly IReadOnlyDictionary<StageId, StageNodePresenter> _nodePresenters;
        private readonly Action _onUnlockCompleted;
        private readonly IStageLockPolicy _lockPolicy;
    }
}
