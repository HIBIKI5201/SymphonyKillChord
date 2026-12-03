using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     成立した攻撃を現在の色指定課題と比較し、表示結果だけをViewへ通知します。
    /// </summary>
    public sealed class TutorialAttackFeedbackPresenter : IDisposable
    {
        /// <summary>
        ///     現在のミッションを取得する窓口と表示先を受け取り、攻撃成立通知を購読します。
        /// </summary>
        /// <param name="attackSignal"> ミッション進行前に通知される攻撃成立Signalです。 </param>
        /// <param name="missionRuntimeServiceProvider"> 現在有効なミッションを取得します。 </param>
        /// <param name="selectedBattleStageState"> チュートリアル判定に使う選択中ステージです。 </param>
        /// <param name="view"> 成功・失敗の表示先です。 </param>
        /// <param name="attackActionClassifier">
        ///     1回の攻撃を、拍子の攻撃とJust攻撃の行動に分ける処理です。ミッションの記録と同じものを渡します。
        ///     nullの場合は通常の間隔の判定を使います。
        /// </param>
        public TutorialAttackFeedbackPresenter(
            IPlayerAttackSignal attackSignal,
            Func<MissionRuntimeService> missionRuntimeServiceProvider,
            SelectedBattleStageState selectedBattleStageState,
            ITutorialAttackFeedbackView view,
            IAttackActionClassifier attackActionClassifier = null)
        {
            _attackActionClassifier = attackActionClassifier ?? new IntervalAttackActionClassifier();
            _attackSignal = attackSignal ?? throw new ArgumentNullException(nameof(attackSignal));
            _missionRuntimeServiceProvider = missionRuntimeServiceProvider
                ?? throw new ArgumentNullException(nameof(missionRuntimeServiceProvider));
            _selectedBattleStageState = selectedBattleStageState
                ?? throw new ArgumentNullException(nameof(selectedBattleStageState));
            _view = view ?? throw new ArgumentNullException(nameof(view));

            _attackSignal.OnAttackExecuted += HandleAttackExecutedHandler;
        }

        /// <summary>
        ///     攻撃成立通知の購読を解除します。複数回呼び出しても安全です。
        /// </summary>
        public void Dispose()
        {
            if (_attackSignal == null)
            {
                return;
            }

            _attackSignal.OnAttackExecuted -= HandleAttackExecutedHandler;
            _attackSignal = null;
        }

        private readonly Func<MissionRuntimeService> _missionRuntimeServiceProvider;
        private readonly SelectedBattleStageState _selectedBattleStageState;
        private readonly ITutorialAttackFeedbackView _view;
        private readonly IAttackActionClassifier _attackActionClassifier;
        private readonly List<MissionActionKind> _actionBuffer = new();
        private IPlayerAttackSignal _attackSignal;

        /// <summary>
        ///     ミッション進行前の色指定と攻撃拍種を比較し、攻撃1回につき1回だけ表示します。
        /// </summary>
        /// <param name="beatCount"> 成立した攻撃の拍種です。 </param>
        /// <param name="isJustHit"> 指定色でのジャスト成功をPerfectとして表示します。 </param>
        private void HandleAttackExecutedHandler(int beatCount, bool isJustHit)
        {
            int? targetBeatCount = TutorialAttackTargetQuery.GetTargetBeatCount(
                _selectedBattleStageState, _missionRuntimeServiceProvider.Invoke());
            if (!targetBeatCount.HasValue)
            {
                return;
            }

            // 後続のミッション記録で最終成功が次ステップへ進む前に、ミッションの記録と同じ判定で結果を確定する。
            _actionBuffer.Clear();
            _attackActionClassifier.Classify((BeatType)beatCount, isJustHit, _actionBuffer);
            bool isSuccess = _actionBuffer.Contains(
                MissionAttackActionKinds.FromBeatType((BeatType)targetBeatCount.Value));
            if (isSuccess && _actionBuffer.Contains(MissionActionKind.JustAttack))
            {
                _view.ShowPerfectFeedback();
                return;
            }

            _view.ShowFeedback(isSuccess);
        }
    }
}
