using KillChord.Runtime.Adaptor.Persistent.Achievement;
using KillChord.Runtime.View.OutGame.Achievement;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Screen
{
    /// <summary>
    ///     実績画面 View。達成状況と、分類で絞り込める実績の一覧を表示します。
    /// </summary>
    public sealed class AchievementScreenView : ScreenViewBase
    {
        /// <summary>
        ///     View を初期化します。
        /// </summary>
        /// <param name="rootElement"> 実績画面のルート要素です。 </param>
        /// <param name="outGameUIEvent"> アウトゲームのUIイベントです。 </param>
        /// <param name="viewModel"> 表示する内容を持つViewModelです。 </param>
        /// <exception cref="ArgumentNullException"> ViewModelがnullの場合に発生します。 </exception>
        /// <exception cref="InvalidOperationException"> 必要な要素が見つからない場合に発生します。 </exception>
        public AchievementScreenView(
            VisualElement rootElement,
            OutGameUIEvent outGameUIEvent,
            AchievementListViewModel viewModel)
            : base(rootElement, outGameUIEvent)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _backButton = Require<Button>(BACK_BUTTON_NAME);
            _countLabel = Require<Label>(COUNT_LABEL_NAME);
            _rateLabel = Require<Label>(RATE_LABEL_NAME);
            _rateBarFill = Require<VisualElement>(RATE_BAR_FILL_NAME);
            _listView = Require<ScrollView>(LIST_NAME);
            Label title = Require<Label>(TITLE_NAME);
            _localizedTexts.Add(new LocalizedElementText(
                UI_COMMON_TABLE, "ui.achievement.title", text => title.text = text, "実績"));

            _backButton.ExcludeFromNavigation();
            _activations.Add(_backButton.RegisterActivation(HandleBackActivated));
            AddFilterTab("FilterAll", AchievementFilterKind.All, "ui.achievement.filter_all", "すべて");
            AddFilterTab("FilterStory", AchievementFilterKind.Story, "ui.achievement.filter_story", "ストーリー・進行");
            AddFilterTab("FilterRank", AchievementFilterKind.Rank, "ui.achievement.filter_rank", "ランク・やり込み");
            AddFilterTab("FilterRhythm", AchievementFilterKind.Rhythm, "ui.achievement.filter_rhythm", "リズム戦闘・テクニック");
            AddFilterTab("FilterKillChord", AchievementFilterKind.KillChord, "ui.achievement.filter_kill_chord", "キルコード・研究");

            _viewModel.OnSummaryChanged += HandleSummaryChanged;
            _viewModel.OnItemsChanged += HandleItemsChanged;
            _listView.RegisterCallback<FocusInEvent>(HandleListFocusIn);
        }

        /// <summary> 一覧の内容が必要になったときに発火します。引数は選択中の絞り込みです。 </summary>
        public event Action<AchievementFilterKind> OnItemsRequested;

        /// <summary>
        ///     リソースを解放します。
        /// </summary>
        public override void Dispose()
        {
            base.Dispose();
            _viewModel.OnSummaryChanged -= HandleSummaryChanged;
            _viewModel.OnItemsChanged -= HandleItemsChanged;
            _listView.UnregisterCallback<FocusInEvent>(HandleListFocusIn);
            foreach (IDisposable activation in _activations)
            {
                activation.Dispose();
            }

            foreach (LocalizedElementText localizedText in _localizedTexts)
            {
                localizedText.Dispose();
            }
        }

        private const string TITLE_NAME = "Title";
        private const string BACK_BUTTON_NAME = "BackButton";
        private const string COUNT_LABEL_NAME = "AchievementCountLabel";
        private const string RATE_LABEL_NAME = "AchievementRateLabel";
        private const string RATE_BAR_FILL_NAME = "AchievementRateBarFill";
        private const string LIST_NAME = "AchievementList";
        private const string UI_COMMON_TABLE = "UICommon";
        private const string SELECTED_TAB_CLASS_NAME = "achievement-tab--selected";

        private readonly AchievementListViewModel _viewModel;
        private readonly Button _backButton;
        private readonly Label _countLabel;
        private readonly Label _rateLabel;
        private readonly VisualElement _rateBarFill;
        private readonly ScrollView _listView;
        private readonly List<(Button Button, AchievementFilterKind FilterKind)> _filterTabs = new();
        private readonly List<IDisposable> _activations = new();
        private readonly List<LocalizedElementText> _localizedTexts = new();

        /// <summary>
        ///     戻るボタンが作動したときに、画面を閉じるイベントを発行します。
        /// </summary>
        private void HandleBackActivated()
        {
            OutGameUIEvent.OnScreenClosed?.Invoke();
        }

        /// <summary>
        ///     全体の達成状況を表示へ反映します。
        /// </summary>
        private void HandleSummaryChanged()
        {
            float percent = _viewModel.CompletionRate * 100f;
            _countLabel.text = $"{_viewModel.UnlockedCount} / {_viewModel.TotalCount}";
            _rateLabel.text = $"{percent:0}%";
            _rateBarFill.style.width = Length.Percent(percent);
        }

        /// <summary>
        ///     一覧のカードを作り直します。
        /// </summary>
        private void HandleItemsChanged()
        {
            _listView.Clear();
            for (int i = 0; i < _viewModel.Items.Count; i++)
            {
                _listView.Add(new AchievementCardElement(_viewModel.Items[i]));
            }

            _listView.verticalScroller.value = 0f;
        }

        /// <summary>
        ///     フォーカスが移ったカードが見える位置までスクロールします。
        /// </summary>
        /// <param name="focusEvent"> フォーカス取得イベントです。 </param>
        private void HandleListFocusIn(FocusInEvent focusEvent)
        {
            if (focusEvent.target is AchievementCardElement card)
            {
                _listView.ScrollTo(card);
            }
        }

        /// <inheritdoc />
        protected override VisualElement InitialFocusElement => _filterTabs[0].Button;

        /// <inheritdoc />
        protected override VisualElement CancelTargetElement => _backButton;

        /// <summary>
        ///     表示のたびに、すべての実績を表示する状態へ戻します。
        /// </summary>
        protected override void OnShowStarted()
        {
            SelectFilter(AchievementFilterKind.All);
        }

        /// <summary>
        ///     絞り込みのタブを登録します。
        /// </summary>
        /// <param name="buttonName"> タブの要素名です。 </param>
        /// <param name="filterKind"> タブが表す絞り込みです。 </param>
        /// <param name="entry"> 文言のUICommonキーです。 </param>
        /// <param name="fallback"> 文言を取得できないときの日本語です。 </param>
        private void AddFilterTab(string buttonName, AchievementFilterKind filterKind, string entry, string fallback)
        {
            Button button = Require<Button>(buttonName);
            button.MakeNavigable();
            _filterTabs.Add((button, filterKind));
            _activations.Add(button.RegisterActivation(() => SelectFilter(filterKind)));
            _localizedTexts.Add(new LocalizedElementText(
                UI_COMMON_TABLE, entry, text => button.text = text, fallback));
        }

        /// <summary>
        ///     絞り込みを切り替え、一覧の内容を求めます。
        /// </summary>
        /// <param name="filterKind"> 絞り込みの種類です。 </param>
        private void SelectFilter(AchievementFilterKind filterKind)
        {
            foreach ((Button button, AchievementFilterKind tabFilterKind) in _filterTabs)
            {
                button.EnableInClassList(SELECTED_TAB_CLASS_NAME, tabFilterKind == filterKind);
            }

            OnItemsRequested?.Invoke(filterKind);
        }

        /// <summary>
        ///     必須の要素を名前で取得します。
        /// </summary>
        /// <typeparam name="T"> 要素の型です。 </typeparam>
        /// <param name="elementName"> 要素の名前です。 </param>
        /// <returns> 見つかった要素です。 </returns>
        /// <exception cref="InvalidOperationException"> 要素が見つからない場合に発生します。 </exception>
        private T Require<T>(string elementName) where T : VisualElement
        {
            return RootElement.Q<T>(elementName)
                ?? throw new InvalidOperationException($"{elementName} が見つかりません。");
        }
    }
}
