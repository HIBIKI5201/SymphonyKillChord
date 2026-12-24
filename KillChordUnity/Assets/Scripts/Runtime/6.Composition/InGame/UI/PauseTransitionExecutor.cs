using KillChord.Runtime.Adaptor.InGame.Sequence;
using KillChord.Runtime.View.InGame.UI;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     ポーズ画面からのシーン遷移を、ポーズを解除したうえで1つずつ実行する。
    /// </summary>
    public sealed class PauseTransitionExecutor
    {
        /// <summary>
        ///     操作対象を受け取る。
        /// </summary>
        /// <param name="windowView"> ポーズ画面のViewです。 </param>
        /// <param name="battlePauseController"> 戦闘ポーズの操作先です。 </param>
        /// <param name="logContext"> ログに結びつけるオブジェクトです。 </param>
        public PauseTransitionExecutor(
            PauseWindowView windowView,
            BattlePauseController battlePauseController,
            UnityEngine.Object logContext)
        {
            _windowView = windowView;
            _battlePauseController = battlePauseController;
            _logContext = logContext;
        }

        /// <summary> シーン遷移中かどうかです。 </summary>
        public bool IsTransitioning { get; private set; }

        /// <summary>
        ///     ポーズを解除してからシーン遷移を実行する。
        ///     <para>
        ///         ポーズ中は<see cref="Time.timeScale"/>が0でBGMも停止しているため、
        ///         遷移前に必ずポーズを解除して通常状態へ戻す。
        ///     </para>
        /// </summary>
        /// <param name="transition"> 実行するシーン遷移です。 </param>
        /// <param name="operationName"> 失敗時のログに使用する処理名です。 </param>
        /// <returns> 遷移の完了を待つタスクです。 </returns>
        public async Task ExecuteAsync(Func<Task<bool>> transition, string operationName)
        {
            if (IsTransitioning)
            {
                return;
            }

            IsTransitioning = true;
            _windowView.SetInteractionEnabled(false);

            try
            {
                _battlePauseController.Resume();

                bool isSucceeded = await transition();

                if (!isSucceeded)
                {
                    Debug.LogError($"[{nameof(PauseTransitionExecutor)}] {operationName}に失敗しました。", _logContext);
                    RestorePause();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, _logContext);
                RestorePause();
            }
        }

        private readonly PauseWindowView _windowView;
        private readonly BattlePauseController _battlePauseController;
        private readonly UnityEngine.Object _logContext;

        /// <summary>
        ///     シーン遷移に失敗した場合に、ポーズ状態とウィンドウ操作を復帰する。
        /// </summary>
        private void RestorePause()
        {
            IsTransitioning = false;

            // Resume()でウィンドウを閉じているため、ポーズし直して再表示する。
            if (!_battlePauseController.Pause())
            {
                _windowView.Show();
            }

            _windowView.RestoreInteraction();
        }
    }
}
