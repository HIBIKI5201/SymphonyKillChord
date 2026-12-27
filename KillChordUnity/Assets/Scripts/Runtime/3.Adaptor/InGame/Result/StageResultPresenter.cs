using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Localization;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Result
{
    /// <summary>
    ///    ステージ結果画面の表示を行うプレゼンター。
    /// </summary>
    public class StageResultPresenter
    {
        /// <summary>
        ///    ステージ結果画面の表示を行うプレゼンターを初期化する。
        /// </summary>
        /// <param name="missionRuntimeService"> ミッションのランタイムサービス。 </param>
        /// <param name="selectedBattleStageState">選択されたバトルステージの状態。 </param>
        /// <param name="viewModel">ステージ結果のViewModel。 </param>
        /// <param name="masterTextProvider"> ステージ名の訳文の取得元。null の場合は日本語で表示する。 </param>
        /// <exception cref="ArgumentNullException"></exception>
        public StageResultPresenter(
            MissionRuntimeService missionRuntimeService,
            SelectedBattleStageState selectedBattleStageState,
            IStageResultViewModel viewModel,
            IMasterTextProvider masterTextProvider = null)
        {
            _missionRuntimeService = missionRuntimeService
                ?? throw new ArgumentNullException(
                    nameof(missionRuntimeService));

            _selectedBattleStageState = selectedBattleStageState
                ?? throw new ArgumentNullException(
                    nameof(selectedBattleStageState));

            _stageResultViewModel = viewModel
                ?? throw new ArgumentNullException(
                    nameof(viewModel));

            _masterTextProvider = masterTextProvider;
        }

        /// <summary>
        ///   ステージクリアの結果を表示する。
        /// </summary>
        /// <param name="evaluationResult"> 確定済みのミッション評価結果です。 </param>
        public void PresentVictory(MissionEvaluationResult evaluationResult)
        {
            if (evaluationResult == null)
            {
                throw new ArgumentNullException(nameof(evaluationResult));
            }

            StageResultMissionItemDTO[] subMissionItems = BuildSubMissionItems(evaluationResult);
            StageRank stageRank = StageRankCalculator.Calculate(evaluationResult.AchievedCount);

            StageResultDTO dto = new(
                StageResultType.Victory,
                GetStageName(),
                _missionRuntimeService.MissionDefinition.MainMissionText,
                subMissionItems,
                _missionRuntimeService.MissionProgress.ElapsedTime.Value,
                _missionRuntimeService.MissionProgress.MaxCombo.Value,
                stageRank.ToString(),
                string.Empty);

            _stageResultViewModel.Apply(dto);
        }

        /// <summary>
        ///   ステージ敗北の結果を表示する。
        /// </summary>
        public void PresentDefeat()
        {
            StageResultDTO dto = new(
                StageResultType.Defeat,
                GetStageName(),
                _missionRuntimeService.MissionDefinition.MainMissionText,
                Array.Empty<StageResultMissionItemDTO>(),
                _missionRuntimeService.MissionProgress.ElapsedTime.Value,
                _missionRuntimeService.MissionProgress.MaxCombo.Value,
                string.Empty,
                SelectDefeatTip(_missionRuntimeService.MissionDefinition.DefeatTips));

            _stageResultViewModel.Apply(dto);
        }

        private readonly MissionRuntimeService _missionRuntimeService;
        private readonly SelectedBattleStageState _selectedBattleStageState;
        private readonly IStageResultViewModel _stageResultViewModel;
        private readonly IMasterTextProvider _masterTextProvider;

        /// <summary>
        ///     選択中の言語のステージ名を取得する。
        /// </summary>
        /// <returns> 選択中の言語のステージ名。取得元が無い場合は日本語のステージ名。 </returns>
        private string GetStageName()
        {
            string stageName = _selectedBattleStageState.StageName;
            return _masterTextProvider != null ? _masterTextProvider.GetText(stageName) : stageName;
        }

        /// <summary>
        ///     サブミッションの結果をDTOに変換する。
        /// </summary>
        /// <param name="evaluationResult">ミッション評価の結果。</param>
        /// <returns>サブミッションのDTO配列。</returns>
        private static StageResultMissionItemDTO[] BuildSubMissionItems(
            MissionEvaluationResult evaluationResult)
        {
            MissionEvaluationProgress[] progresses = evaluationResult.Progresses;

            StageResultMissionItemDTO[] items = new StageResultMissionItemDTO[progresses.Length];

            for (int i = 0; i < progresses.Length; i++)
            {
                items[i] = new StageResultMissionItemDTO(
                    progresses[i].Description,
                    progresses[i].IsSucceeded);
            }

            return items;
        }

        /// <summary>
        ///     敗北時のヒントをランダムに選択する。
        /// </summary>
        /// <param name="defeatTips">敗北時のヒントのリスト。</param>
        /// <returns> 選んだヒント。ヒントが無い場合は空文字列で、View が既定のヒントを表示する。 </returns>
        private string SelectDefeatTip(
            IReadOnlyList<string> defeatTips)
        {
            if (defeatTips == null || defeatTips.Count == 0)
            {
                return string.Empty;
            }

            int selectedIndex = UnityEngine.Random.Range(0, defeatTips.Count);

            return defeatTips[selectedIndex];
        }
    }
}
