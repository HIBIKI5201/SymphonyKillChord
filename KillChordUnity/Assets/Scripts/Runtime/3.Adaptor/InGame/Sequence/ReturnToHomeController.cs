using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Adaptor.InGame.Sequence
{
    /// <summary>
    ///     インゲームからホーム(戦闘終了後に戻るOutGameシーン)へ戻る制御を行うクラス。
    ///     戦闘の結果は記録せず、選択中のステージとミッションの状態を解除する。
    /// </summary>
    public sealed class ReturnToHomeController : IStageGiveUpTransition
    {
        /// <summary>
        ///     必要な依存関係を指定して生成する。
        /// </summary>
        /// <param name="usecase"> シーン遷移Usecase。 </param>
        /// <param name="selectedBattleStageState"> 選択中バトルステージの状態。 </param>
        /// <param name="selectedMissionState"> 選択中ミッションの状態。省略可。 </param>
        /// <param name="transitionLifetimeToken">
        ///     遷移の寿命。遷移はInGameシーン自身を閉じるため、InGameのオブジェクトの破棄では取り消されない常駐シーンの寿命を渡す。
        /// </param>
        public ReturnToHomeController(
            SceneTransitionUseCase usecase,
            SelectedBattleStageState selectedBattleStageState,
            SelectedMissionState selectedMissionState,
            CancellationToken transitionLifetimeToken = default)
        {
            _usecase = usecase
                ?? throw new ArgumentNullException(nameof(usecase));
            _selectedBattleStageState = selectedBattleStageState
                ?? throw new ArgumentNullException(nameof(selectedBattleStageState));
            _selectedMissionState = selectedMissionState;
            _transitionLifetimeToken = transitionLifetimeToken;
        }

        /// <summary>
        ///     バトルシーンを閉じて、戦闘終了後に戻るOutGameシーンへ遷移する。
        /// </summary>
        /// <param name="fallbackFromSceneName"> 使用しない。ホームへ戻るにはステージの選択が必要なため。 </param>
        /// <returns> 遷移に成功した場合はtrue。 </returns>
        public async Task<bool> GiveUpAsync(string fallbackFromSceneName)
        {
            bool success = await _usecase.UnloadThenChangeSceneAsync(
                _selectedBattleStageState.BattleSceneName,
                _selectedBattleStageState.InGameSceneName,
                _selectedBattleStageState.ReturnSceneName,
                _transitionLifetimeToken);

            if (!success)
            {
                return false;
            }

            _selectedBattleStageState.Clear();
            _selectedMissionState?.Clear();
            return true;
        }

        private readonly SceneTransitionUseCase _usecase;
        private readonly SelectedBattleStageState _selectedBattleStageState;
        private readonly SelectedMissionState _selectedMissionState;
        private readonly CancellationToken _transitionLifetimeToken;
    }
}
