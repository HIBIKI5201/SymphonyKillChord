using KillChord.Runtime.Adaptor.Persistent.Localization;
using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     実績の進み具合を、画面に出す文と数へ変換する。
    /// </summary>
    public sealed class AchievementPresenter
    {
        /// <summary>
        ///     表示に使う取得元を受け取って初期化する。
        /// </summary>
        /// <param name="progressService"> 実績の進み具合のサービス。 </param>
        /// <param name="masterTextProvider"> 実績名と条件の訳文の取得元。nullの場合は日本語で表示する。 </param>
        /// <param name="uiTextProvider"> 決まった文言の取得元。nullの場合は日本語で表示する。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="progressService"/> がnullの場合。 </exception>
        public AchievementPresenter(
            AchievementProgressService progressService,
            IMasterTextProvider masterTextProvider,
            IUiTextProvider uiTextProvider)
        {
            _progressService = progressService ?? throw new ArgumentNullException(nameof(progressService));
            _masterTextProvider = masterTextProvider;
            _uiTextProvider = uiTextProvider;
        }

        /// <summary>
        ///     全体の達成状況を表示先へ渡す。
        /// </summary>
        /// <param name="viewModel"> 表示先。 </param>
        public void PresentSummary(IAchievementListViewModel viewModel)
        {
            int unlockedCount = _progressService.UnlockedCount;
            int totalCount = _progressService.Progresses.Count;
            AchievementSummaryDto summary = new(
                unlockedCount,
                totalCount,
                AchievementProgressCalculator.CalculateCompletionRate(unlockedCount, totalCount));
            viewModel.ApplySummary(in summary);
        }

        /// <summary>
        ///     絞り込んだ一覧を表示先へ渡す。
        /// </summary>
        /// <param name="viewModel"> 表示先。 </param>
        /// <param name="filterKind"> 絞り込みの種類。 </param>
        public void PresentItems(IAchievementListViewModel viewModel, AchievementFilterKind filterKind)
        {
            List<AchievementItemDto> items = new();
            IReadOnlyList<AchievementProgressEntity> progresses = _progressService.Progresses;
            for (int i = 0; i < progresses.Count; i++)
            {
                if (IsMatched(filterKind, progresses[i].Definition.Category))
                {
                    items.Add(CreateItem(progresses[i]));
                }
            }

            viewModel.ApplyItems(items);
        }

        /// <summary>
        ///     解除した実績のバナーの表示内容を作る。
        /// </summary>
        /// <param name="progress"> 解除した実績。 </param>
        /// <returns> バナーの表示内容。 </returns>
        public AchievementBannerDto CreateBanner(AchievementProgressEntity progress)
        {
            return new AchievementBannerDto(
                UiText.Get(_uiTextProvider, BANNER_HEADING_KEY, "実績を解除しました"),
                GetMasterText(progress.Definition.DisplayName));
        }

        private const string BANNER_HEADING_KEY = "ui.achievement.banner_heading";
        private const string HIDDEN_NAME_KEY = "ui.achievement.hidden_name";
        private const string HIDDEN_CONDITION_KEY = "ui.achievement.hidden_condition";
        private const string UNLOCKED_KEY = "ui.achievement.unlocked";

        private readonly AchievementProgressService _progressService;
        private readonly IMasterTextProvider _masterTextProvider;
        private readonly IUiTextProvider _uiTextProvider;

        /// <summary>
        ///     分類が絞り込みの対象に含まれるかを判定する。
        /// </summary>
        /// <param name="filterKind"> 絞り込みの種類。 </param>
        /// <param name="category"> 実績の分類。 </param>
        /// <returns> 対象に含まれる場合はtrue。 </returns>
        private static bool IsMatched(AchievementFilterKind filterKind, AchievementCategory category)
        {
            return filterKind switch
            {
                AchievementFilterKind.All => true,
                AchievementFilterKind.Story => category == AchievementCategory.Story,
                AchievementFilterKind.Rank => category == AchievementCategory.Rank,
                AchievementFilterKind.Rhythm => category == AchievementCategory.Rhythm,
                AchievementFilterKind.KillChord => category == AchievementCategory.KillChord,
                _ => throw new ArgumentOutOfRangeException(nameof(filterKind), filterKind, null),
            };
        }

        /// <summary>
        ///     カード1枚分の表示内容を作る。隠し実績は、解除するまで名前と条件を伏せる。
        /// </summary>
        /// <param name="progress"> 実績の進み具合。 </param>
        /// <returns> カードの表示内容。 </returns>
        private AchievementItemDto CreateItem(AchievementProgressEntity progress)
        {
            AchievementDefinition definition = progress.Definition;
            bool isMasked = definition.IsHidden && !progress.IsUnlocked;
            return new AchievementItemDto(
                isMasked
                    ? UiText.Get(_uiTextProvider, HIDDEN_NAME_KEY, "？？？")
                    : GetMasterText(definition.DisplayName),
                isMasked
                    ? UiText.Get(_uiTextProvider, HIDDEN_CONDITION_KEY, "条件非公開")
                    : GetMasterText(definition.ConditionText),
                progress.IsUnlocked ? UiText.Get(_uiTextProvider, UNLOCKED_KEY, "解除済み") : string.Empty,
                progress.CurrentCount,
                definition.TargetCount,
                definition.IsIncremental && !isMasked,
                progress.IsUnlocked);
        }

        /// <summary>
        ///     マスターデータの文を、選択中の言語で取得する。
        /// </summary>
        /// <param name="source"> 日本語の文。 </param>
        /// <returns> 選択中の言語の文。 </returns>
        private string GetMasterText(string source)
        {
            return _masterTextProvider != null ? _masterTextProvider.GetText(source) : source;
        }
    }
}
