using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.View.InGame.UI;
using System;
using System.Threading;
using UnityEngine.InputSystem.UI;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     ポーズ画面のあきらめるボタンと、確認ダイアログ・戻り先への遷移を結びつける。
    /// </summary>
    public sealed class PauseGiveUpAssembler : IDisposable
    {
        /// <summary>
        ///     結びつける対象を受け取る。
        /// </summary>
        /// <param name="dialogView"> 確認ダイアログのViewです。nullの場合は確認せずにあきらめます。 </param>
        /// <param name="windowView"> ポーズ画面のViewです。 </param>
        /// <param name="battlePauseController"> 戦闘ポーズの操作先です。 </param>
        /// <param name="transitionExecutor"> シーン遷移中かどうかの参照先です。 </param>
        /// <param name="executeGiveUp"> あきらめることが決まったときに実行する処理です。 </param>
        public PauseGiveUpAssembler(
            PauseGiveUpConfirmDialogView dialogView,
            PauseWindowView windowView,
            BattlePauseController battlePauseController,
            PauseTransitionExecutor transitionExecutor,
            Action executeGiveUp)
        {
            _dialogView = dialogView;
            _windowView = windowView;
            _battlePauseController = battlePauseController;
            _transitionExecutor = transitionExecutor;
            _executeGiveUp = executeGiveUp;
        }

        /// <summary>
        ///     あきらめたときの遷移を、選択中のステージに応じて1つだけ作る。
        ///     <para>
        ///         チュートリアルバトルではタイトルへ、それ以降のステージではホームへ戻る。
        ///         ステージが選択されていない場合(エディターでの直起動など)は、戻るホームが分からないためタイトルへ戻る。
        ///         戻り先の違いはここで注入する実装だけで表し、ポーズ画面の処理には分岐を持たせない。
        ///     </para>
        /// </summary>
        /// <param name="sceneTransitionUsecase"> シーン遷移の処理です。 </param>
        /// <param name="selectedBattleStageState"> 選択中のステージです。 </param>
        /// <param name="selectedMissionState"> 選択中のミッションです。無い場合はnullです。 </param>
        /// <param name="transitionLifetimeToken"> 遷移の寿命を表すトークンです。 </param>
        /// <returns> あきらめたときの遷移です。 </returns>
        public static IStageGiveUpTransition CreateTransition(
            SceneTransitionUseCase sceneTransitionUsecase,
            SelectedBattleStageState selectedBattleStageState,
            SelectedMissionState selectedMissionState,
            CancellationToken transitionLifetimeToken)
        {
            bool returnsToTitle = !selectedBattleStageState.HasSelectedBattleStage
                || selectedBattleStageState.CurrentStageDefinition.IsTutorial;
            if (returnsToTitle)
            {
                return new ReturnToTitleController(
                    sceneTransitionUsecase,
                    selectedBattleStageState,
                    selectedMissionState,
                    TITLE_SCENE_NAME,
                    transitionLifetimeToken);
            }

            return new ReturnToHomeController(
                sceneTransitionUsecase,
                selectedBattleStageState,
                selectedMissionState,
                transitionLifetimeToken);
        }

        /// <summary>
        ///     確認ダイアログを文言のViewModelへ結びつけ、ボタンの通知を受け取り始める。
        /// </summary>
        /// <param name="viewModel"> ポーズ画面の文言のViewModelです。 </param>
        public void Build(PauseWindowViewModel viewModel)
        {
            _windowView.OnGiveUpRequested += HandleRequested;
            if (_dialogView == null)
            {
                return;
            }

            _dialogView.Bind(viewModel);
            _dialogView.CloseWithoutNotify();
            _dialogView.OnConfirmed += HandleConfirmed;
            _dialogView.OnCancelled += HandleCancelled;
        }

        /// <summary>
        ///     UI取消入力を確認ダイアログへ結びつける。
        /// </summary>
        /// <param name="inputModule"> UI入力のモジュールです。取得できない場合はnullです。 </param>
        public void BindCancelInput(InputSystemUIInputModule inputModule)
        {
            if (_dialogView != null)
            {
                _dialogView.BindCancelInput(inputModule);
            }
        }

        /// <summary>
        ///     開いている確認ダイアログを、通知を出さずに閉じる。
        /// </summary>
        public void Close()
        {
            if (_dialogView != null && _dialogView.IsOpen)
            {
                _dialogView.CloseWithoutNotify();
            }
        }

        /// <summary>
        ///     結びつけを解除する。
        /// </summary>
        public void Dispose()
        {
            // シーンの破棄順によっては、Viewが先に破棄されている。
            if (_windowView != null)
            {
                _windowView.OnGiveUpRequested -= HandleRequested;
            }

            if (_dialogView != null)
            {
                _dialogView.OnConfirmed -= HandleConfirmed;
                _dialogView.OnCancelled -= HandleCancelled;
                _dialogView.UnbindCancelInput();
                _dialogView.Unbind();
            }
        }

        /// <summary> 復帰先となるタイトルシーンの名前。 </summary>
        private const string TITLE_SCENE_NAME = "Title";

        private readonly PauseGiveUpConfirmDialogView _dialogView;
        private readonly PauseWindowView _windowView;
        private readonly BattlePauseController _battlePauseController;
        private readonly PauseTransitionExecutor _transitionExecutor;
        private readonly Action _executeGiveUp;

        /// <summary>
        ///     あきらめるボタンで確認ダイアログを開き、閉じるまでポーズ操作による解除を止める。
        /// </summary>
        private void HandleRequested()
        {
            if (_transitionExecutor.IsTransitioning || !_battlePauseController.IsPaused)
            {
                return;
            }

            // ダイアログが配置されていない場合は、確認せずにあきらめる。
            if (_dialogView == null)
            {
                _executeGiveUp();
                return;
            }

            _battlePauseController.SetResumeLocked(true);
            _windowView.SetInteractionEnabled(false);
            _dialogView.Open();
        }

        /// <summary>
        ///     確認ダイアログで決定されたら、戻り先へ遷移する。
        /// </summary>
        private void HandleConfirmed()
        {
            _battlePauseController.SetResumeLocked(false);
            _executeGiveUp();
        }

        /// <summary>
        ///     確認ダイアログが取り消されたら、ポーズ画面の操作へ戻す。
        /// </summary>
        private void HandleCancelled()
        {
            _battlePauseController.SetResumeLocked(false);
            if (_battlePauseController.IsPaused && !_battlePauseController.IsResumeCountingDown && !_transitionExecutor.IsTransitioning)
            {
                _windowView.SetInteractionEnabled(true);
                _windowView.SelectGiveUpButton();
            }
        }
    }
}
