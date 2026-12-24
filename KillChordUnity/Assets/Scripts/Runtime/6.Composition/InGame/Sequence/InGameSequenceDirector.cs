using KillChord.Runtime.Adaptor.InGame.Result;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.View.InGame.Result;
using KillChord.Runtime.View.InGame.Sequence;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Sequence
{
    /// <summary>
    ///     ゲームプレイの開始と終了の演出を制御するクラス。
    /// </summary>
    public class InGameSequenceDirector
    {
        /// <summary>
        ///    コンストラクタ。
        /// </summary>
        /// <param name="stageSequenceView"> ステージのシーケンスを表示するビュー。 </param>
        /// <param name="stageSequenceVoiceView"> ステージシーケンスのVoiceを再生するビュー。 </param>
        /// <param name="stageSequenceMessageView"> ステージの結果を表示するビュー。 </param>
        /// <param name="stageStartFadeView"> ステージ開始時のフェードを表示するビュー。 </param>
        /// <param name="resultView"> ステージリザルトを表示するビュー。 </param>
        /// <param name="resultPresenter"> ステージリザルトのPresenter。 </param>
        /// <param name="stageStartConstraintView"> ステージ開始時の制約を表示するビュー。 </param>
        /// <param name="gameplayControllable"> ゲームプレイの開始と終了を制御するオブジェクト。 </param>
        /// <param name="ambienceSoundView"> ステージ開始演出中の環境音を再生するビュー。 </param>
        public InGameSequenceDirector(
            StageSequenceView stageSequenceView,
            StageSequenceVoiceView stageSequenceVoiceView,
            StageSequenceMessageView stageSequenceMessageView,
            StageStartFadeView stageStartFadeView,
            StageResultView resultView,
            StageStartConstraintView stageStartConstraintView,
            StageResultPresenter resultPresenter,
            InGameHudVisibilityView hudVisibilityView,
            IGameplayControllable gameplayControllable,
            AmbienceSoundView ambienceSoundView)
        {
            _stageSequenceView = stageSequenceView ?? throw new ArgumentNullException(nameof(stageSequenceView));
            _stageSequenceVoiceView = stageSequenceVoiceView ?? throw new ArgumentNullException(nameof(stageSequenceVoiceView));
            _stageSequenceMessageView = stageSequenceMessageView ?? throw new ArgumentNullException(nameof(stageSequenceMessageView));
            _stageStartFadeView = stageStartFadeView ?? throw new ArgumentNullException(nameof(stageStartFadeView));
            _stageStartConstraintView = stageStartConstraintView ?? throw new ArgumentNullException(nameof(stageStartConstraintView));
            _stageResultView = resultView ?? throw new ArgumentNullException(nameof(resultView));
            _stageResultPresenter = resultPresenter ?? throw new ArgumentNullException(nameof(resultPresenter));
            _gameplayControllable = gameplayControllable ?? throw new ArgumentNullException(nameof(gameplayControllable));
            _gameHudVisibilityView = hudVisibilityView ?? throw new ArgumentNullException(nameof(hudVisibilityView));
            // 環境音はオプション要素のため、未設定(null)でも許容する。
            _ambienceSoundView = ambienceSoundView;
        }

        /// <summary> 開始演出の再生中かどうか。 </summary>
        public bool IsStartSequencePlaying => _isStartPlaying;
        /// <summary> 結果表示中かどうか。 </summary>
        public bool IsResultActive => _isResultActive;
        /// <summary>
        ///    ゲームプレイの開始演出を開始する。
        /// </summary>
        public void Start()
        {
            if (_isStartPlaying)
            {
                return;
            }

            _isStartPlaying = true;
            _isTimelineCompleted = false;

            _gameplayControllable.StopGameplay();
            _stageResultView.Hide();
            _stageSequenceMessageView?.Hide();
            _stageSequenceMessageView?.SetStageStartMessage();
            _stageStartFadeView.ShowBlackImmediate();


            // PlayStageStartが完了コールバックを同期的に呼ぶ場合があるため、再生前にHUDを非表示にする。
            _gameHudVisibilityView.Hide();

            _ambienceSoundView?.PlayAmbience();

            _stageSequenceView.PlayStageStart(HandleTimelineCompleted);
            _stageStartFadeView.PlayFadeOut();
        }

        /// <summary>
        ///     ゲームプレイの開始演出をキャンセルする。
        /// </summary>
        public void Cancel()
        {
            if (!_isStartPlaying)
            {
                return;
            }

            _isStartPlaying = false;

            _stageStartFadeView.HideImmediate();
            _stageSequenceView.CancelStageStart();
            _stageSequenceMessageView?.Hide();

            // 開始演出を中断した場合、環境音が鳴りっぱなしにならないよう停止する。
            _ambienceSoundView?.StopAmbience();

            // SourceのAddはModule(Ready)で行う。開始演出を中断したのでここで解放する。
            _stageStartConstraintView.RemoveSource();
        }

        /// <summary>
        ///     ゲームプレイのクリア演出を開始する。
        /// </summary>
        /// <param name="evaluationResult"> 確定済みのミッション評価結果です。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 非同期操作の完了を表すUniTask。 </returns>
        public async UniTask ClearAsync(
            MissionEvaluationResult evaluationResult,
            CancellationToken cancellationToken)
        {
            Cancel();
            _isResultActive = true;

            _gameplayControllable.StopGameplay();
            _stageSequenceMessageView?.ShowClear();

            if (_stageSequenceView != null)
            {
                await _stageSequenceView.PlayStageClearAsync(cancellationToken);
            }

            _stageSequenceVoiceView.PlayStageClearVoice(
                evaluationResult.AchievedCount,
                evaluationResult.TotalCount);
            _stageSequenceMessageView?.Hide();
            _stageResultPresenter.PresentVictory(evaluationResult);
            _stageResultView?.Show();
        }
        /// <summary>
        ///     ゲームプレイのゲームオーバー演出を開始する。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 非同期操作の完了を表すUniTask。 </returns>
        public async UniTask GameOverAsync(CancellationToken cancellationToken)
        {
            Cancel();
            _isResultActive = true;

            _gameplayControllable.StopGameplay();
            _stageSequenceMessageView?.ShowGameOver();

            if (_stageSequenceView != null)
            {
                await _stageSequenceView.PlayGameOverAsync(cancellationToken);
            }

            _stageSequenceMessageView?.Hide();
            _stageResultPresenter.PresentDefeat();
            _stageResultView?.Show();
        }

        private readonly StageSequenceView _stageSequenceView;
        /// <summary> ステージシーケンスのVoiceを再生するビュー。 </summary>
        private readonly StageSequenceVoiceView _stageSequenceVoiceView;
        private readonly StageSequenceMessageView _stageSequenceMessageView;
        private readonly StageStartFadeView _stageStartFadeView;
        private readonly StageResultView _stageResultView;
        private readonly StageResultPresenter _stageResultPresenter;
        private readonly StageStartConstraintView _stageStartConstraintView;
        private readonly IGameplayControllable _gameplayControllable;
        private readonly InGameHudVisibilityView _gameHudVisibilityView;
        private readonly AmbienceSoundView _ambienceSoundView;

        private bool _isStartPlaying;
        private bool _isTimelineCompleted;
        private bool _isResultActive;

        /// <summary>
        ///     ゲームプレイ開始演出の完了条件を確認し、すべての条件が満たされていればゲームプレイを開始します。
        /// </summary>
        private void TryCompleteStart()
        {
            if (!_isStartPlaying
                || !_isTimelineCompleted)
            {
                return;
            }

            _isStartPlaying = false;

            _stageStartFadeView.HideImmediate();
            _stageSequenceMessageView.Hide();

            // インゲームBGMの再生開始と同時に環境音を止める。
            _ambienceSoundView?.StopAmbience();
            _gameplayControllable.StartGameplay();

            // SourceのAddはModule(Ready)で行う。開始演出が完了したのでここで解放する。
            _stageStartConstraintView.RemoveSource();
            _gameHudVisibilityView.Show();
        }

        /// <summary>
        ///    ゲームプレイ開始演出のタイムラインの完了を記録します。
        /// </summary>
        private void HandleTimelineCompleted()
        {
            if (!_isStartPlaying)
            {
                return;
            }

            _isTimelineCompleted = true;
            TryCompleteStart();

        }
    }
}
