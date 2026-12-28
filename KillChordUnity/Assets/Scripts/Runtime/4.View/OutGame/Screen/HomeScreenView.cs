using KillChord.Runtime.View.OutGame.Achievement;
using KillChord.Runtime.View.OutGame.Common;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Screen
{
    /// <summary>
    ///     ホーム画面 View。
    /// </summary>
    public sealed class HomeScreenView : ScreenViewBase
    {

        /// <summary>
        ///     View を初期化します。
        /// </summary>
        public HomeScreenView(VisualElement rootElement, OutGameUIEvent outGameUIEvent)
            : base(rootElement, outGameUIEvent)
        {
            // 画面の各ボタンとラベルを取得する。見つからない場合は例外を投げる。
            _stageSelectButton = RootElement.Q<Button>(STAGE_SELECT_BUTTON_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{STAGE_SELECT_BUTTON_NAME} が見つかりません。");

            _skillTreeButton = RootElement.Q<Button>(SKILL_TREE_BUTTON_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{SKILL_TREE_BUTTON_NAME} が見つかりません。");

            _skillBuildButton = RootElement.Q<Button>(SKILL_BUILD_BUTTON_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{SKILL_BUILD_BUTTON_NAME} が見つかりません。");

            _settingButton = RootElement.Q<Button>(SETTING_BUTTON_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{SETTING_BUTTON_NAME} が見つかりません。");

            _rebuildPointsLabel = RootElement.Q<Label>(REBUILD_POINTS_LABEL_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{REBUILD_POINTS_LABEL_NAME} が見つかりません。");

            _unlockPointsLabel = RootElement.Q<Label>(UNLOCK_POINTS_LABEL_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{UNLOCK_POINTS_LABEL_NAME} が見つかりません。");

            _characterImage = RootElement.Q<Image>(CHARACTER_IMAGE_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{CHARACTER_IMAGE_NAME} が見つかりません。");

            _achievementButton = RootElement.Q<Button>(ACHIEVEMENT_BUTTON_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{ACHIEVEMENT_BUTTON_NAME} が見つかりません。");

            _achievementCountLabel = RootElement.Q<Label>(ACHIEVEMENT_COUNT_LABEL_NAME)
                ?? throw new System.InvalidOperationException(
                    $"{ACHIEVEMENT_COUNT_LABEL_NAME} が見つかりません。");
            _achievementButton.Insert(0, new TrophyIconElement());

            // ポイント名と実績ボタンのローカライズを登録する。
            Label achievementName = RootElement.Q<Label>("AchievementNameLabel");
            Label rebuildPointsName = RootElement.Q<Label>("RebuildPointsNameLabel");
            Label unlockPointsName = RootElement.Q<Label>("UnlockPointsNameLabel");
            _localizedTexts = new[]
            {
                new LocalizedElementText(
                    UI_COMMON_TABLE, "ui.home.mod_points", text => rebuildPointsName.text = text, "改造ポイント"),
                new LocalizedElementText(
                    UI_COMMON_TABLE, "ui.home.unlock_points", text => unlockPointsName.text = text, "解放ポイント"),
                new LocalizedElementText(
                    UI_COMMON_TABLE, "ui.achievement.title", text => achievementName.text = text, "実績"),
            };
            // ボタンの操作を登録する。
            RegisterButtonCallbacks();
        }

        /// <summary> 画面の表示状態が変わったときに発火します。表示開始時はtrue、非表示完了時はfalseです。 </summary>
        public event Action<bool> OnVisibilityChanged;

        /// <summary> 画面が表示中(表示開始から非表示完了まで)かどうかです。 </summary>
        public bool IsVisible { get; private set; }

        /// <summary>
        ///     トップバーに表示するポイントを更新します。
        /// </summary>
        /// <param name="rebuildPoints"> 改造ポイント。 </param>
        /// <param name="unlockPoints"> 解放ポイント。 </param>
        public void SetPoints(int rebuildPoints, int unlockPoints)
        {
            _rebuildPointsLabel.text = rebuildPoints.ToString();
            _unlockPointsLabel.text = unlockPoints.ToString();
        }

        /// <summary>
        ///     実績ボタンを表示するかどうかを設定します。
        /// </summary>
        /// <param name="isVisible"> 表示する場合はtrueです。 </param>
        public void SetAchievementButtonVisible(bool isVisible)
        {
            _achievementButton.parent.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        ///     実績ボタンに表示する解除数を更新します。
        /// </summary>
        /// <param name="unlockedCount"> 解除した実績の数です。 </param>
        /// <param name="totalCount"> 実績の総数です。 </param>
        public void SetAchievementCount(int unlockedCount, int totalCount)
        {
            _achievementCountLabel.text = $"{unlockedCount} / {totalCount}";
        }

        /// <summary>
        ///     キャラクター表示領域に描画するテクスチャを設定します。
        /// </summary>
        /// <param name="texture"> 3Dキャラクターをレンダリングしたテクスチャ。 </param>
        public void SetCharacterTexture(RenderTexture texture)
        {
            _characterImage.style.backgroundImage = Background.FromRenderTexture(texture);
        }

        /// <summary>
        ///     リソースを解放します。
        /// </summary>
        public override void Dispose()
        {
            base.Dispose();
            UnregisterButtonCallbacks();
            foreach (LocalizedElementText localizedText in _localizedTexts)
            {
                localizedText.Dispose();
            }
        }

        /// <summary>
        ///     各ボタンのコールバックを登録します。
        /// </summary>
        private void RegisterButtonCallbacks()
        {
            _stageSelectButton.MakeNavigable();
            _skillTreeButton.MakeNavigable();
            _skillBuildButton.MakeNavigable();
            _settingButton.MakeNavigable();
            _achievementButton.MakeNavigable();

            RootElement.RegisterCallback<NavigationMoveEvent>(
                HandleNavigationMoveHandler, TrickleDown.TrickleDown);

            _stageSelectActivation = _stageSelectButton.RegisterActivation(HandleStageSelectActivationHandler);
            _skillTreeActivation = _skillTreeButton.RegisterActivation(HandleSkillTreeActivationHandler);
            _skillBuildActivation = _skillBuildButton.RegisterActivation(HandleSkillBuildActivationHandler);
            _settingActivation = _settingButton.RegisterActivation(HandleSettingActivationHandler);
            _achievementActivation = _achievementButton.RegisterActivation(HandleAchievementActivationHandler);

            // マウスホバーと同じ見た目(白パネルのon画像)をコントローラー選択時にも反映する。
            _stageSelectFocusSync = _stageSelectButton.SyncFocusClassToParent(FOCUSED_CLASS_NAME);
            _skillTreeFocusSync = _skillTreeButton.SyncFocusClassToParent(FOCUSED_CLASS_NAME);
            _skillBuildFocusSync = _skillBuildButton.SyncFocusClassToParent(FOCUSED_CLASS_NAME);
            _achievementFocusSync = _achievementButton.SyncFocusClassToParent(FOCUSED_CLASS_NAME);

            // hover/focus中のスケール演出は .btn-scale-feedback (Button.uss) + パルスManipulatorで行う。
            // ボタン単体ではなく、背景パネルも含むラッパー(親要素)に付与し、両方をまとめて拡縮させる。
            _stageSelectPulse = _stageSelectButton.parent.EnableButtonPulseAnimation();
            _skillTreePulse = _skillTreeButton.parent.EnableButtonPulseAnimation();
            _skillBuildPulse = _skillBuildButton.parent.EnableButtonPulseAnimation();
            _achievementPulse = _achievementButton.parent.EnableButtonPulseAnimation();
        }

        /// <summary>
        ///     各ボタンのコールバックを登録解除します。
        /// </summary>
        private void UnregisterButtonCallbacks()
        {
            RootElement.UnregisterCallback<NavigationMoveEvent>(
                HandleNavigationMoveHandler, TrickleDown.TrickleDown);

            _stageSelectActivation?.Dispose();
            _skillTreeActivation?.Dispose();
            _skillBuildActivation?.Dispose();
            _settingActivation?.Dispose();
            _achievementActivation?.Dispose();

            _stageSelectFocusSync?.Dispose();
            _skillTreeFocusSync?.Dispose();
            _skillBuildFocusSync?.Dispose();
            _achievementFocusSync?.Dispose();

            if (_stageSelectPulse != null)
            {
                _stageSelectButton.parent.RemoveManipulator(_stageSelectPulse);
            }

            if (_skillTreePulse != null)
            {
                _skillTreeButton.parent.RemoveManipulator(_skillTreePulse);
            }

            if (_skillBuildPulse != null)
            {
                _skillBuildButton.parent.RemoveManipulator(_skillBuildPulse);
            }

            if (_achievementPulse != null)
            {
                _achievementButton.parent.RemoveManipulator(_achievementPulse);
            }
        }

        /// <summary>
        ///     ホームのボタン配置に合わせて左右入力で移動します。
        /// </summary>
        private void HandleNavigationMoveHandler(NavigationMoveEvent navigationEvent)
        {
            VisualElement source = navigationEvent.target as VisualElement;
            if (!IsNavigationTargetAvailable(source))
            {
                return;
            }

            VisualElement destination;
            if (navigationEvent.direction == NavigationMoveEvent.Direction.Left
                && (source == _stageSelectButton || source == _skillTreeButton || source == _skillBuildButton
                    || source == _achievementButton))
            {
                destination = source == _skillTreeButton ? _skillBuildButton : _settingButton;
            }
            else if (navigationEvent.direction == NavigationMoveEvent.Direction.Right && source == _settingButton)
            {
                destination = _stageSelectButton;
            }
            else
            {
                return;
            }

            // 明示した経路では標準の位置ベースの移動を抑え、二重のフォーカス移動を防ぐ。
            navigationEvent.StopPropagation();
            source.panel.focusController?.IgnoreEvent(navigationEvent);

            if (IsNavigationTargetAvailable(destination))
            {
                destination.Focus();
            }
        }

        /// <summary>
        ///     モーダルや入力制限を尊重し、表示中のホーム内で移動可能な要素か判定します。
        /// </summary>
        private bool IsNavigationTargetAvailable(VisualElement element)
        {
            if (element == null || RootElement.panel == null || element.panel != RootElement.panel
                || !RootElement.Contains(element) || !element.focusable || !element.enabledInHierarchy)
            {
                return false;
            }

            for (VisualElement ancestor = element; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.resolvedStyle.display == DisplayStyle.None
                    || ancestor.resolvedStyle.visibility != Visibility.Visible)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        ///     作戦ボタンが作動したときのコールバックです。
        ///     作戦画面を表示するイベントを発行します。
        /// </summary>
        private void HandleStageSelectActivationHandler()
        {
            OutGameUIEvent.OnShownStageSelectionScreen?.Invoke();
        }

        /// <summary>
        ///     研究ボタンが作動したときのコールバックです。
        ///     研究画面を表示するイベントを発行します。
        /// </summary>
        private void HandleSkillTreeActivationHandler()
        {
            OutGameUIEvent.OnShownSkillTreeScreen?.Invoke();
        }

        /// <summary>
        ///     改造ボタンが作動したときのコールバックです。
        ///     改造画面を表示するイベントを発行します。
        /// </summary>
        private void HandleSkillBuildActivationHandler()
        {
            OutGameUIEvent.OnShownSkillBuildScreen?.Invoke();
        }

        /// <summary>
        ///     設定ボタンが作動したときのコールバックです。
        ///     設定画面を表示するイベントを発行します。
        /// </summary>
        private void HandleSettingActivationHandler()
        {
            OutGameUIEvent.OnShownSettingScreen?.Invoke();
        }

        /// <summary>
        ///     実績ボタンが作動したときのコールバックです。
        ///     実績画面を表示するイベントを発行します。
        /// </summary>
        private void HandleAchievementActivationHandler()
        {
            OutGameUIEvent.OnShownAchievementScreen?.Invoke();
        }

        /// <inheritdoc />
        protected override VisualElement InitialFocusElement => _stageSelectButton;

        /// <summary>
        ///     表示開始を通知します。
        /// </summary>
        protected override void OnShowStarted()
        {
            IsVisible = true;
            OnVisibilityChanged?.Invoke(true);
        }

        /// <summary>
        ///     非表示完了を通知します。
        /// </summary>
        protected override void OnHidden()
        {
            IsVisible = false;
            OnVisibilityChanged?.Invoke(false);
        }

        private const string STAGE_SELECT_BUTTON_NAME = "StageSelect";
        private const string SKILL_TREE_BUTTON_NAME = "SkillTree";
        private const string SKILL_BUILD_BUTTON_NAME = "SkillBuild";
        private const string SETTING_BUTTON_NAME = "OptionIcon";
        private const string ACHIEVEMENT_BUTTON_NAME = "Achievement";
        private const string ACHIEVEMENT_COUNT_LABEL_NAME = "AchievementCountLabel";
        private const string REBUILD_POINTS_LABEL_NAME = "RebuildPointsValueLabel";
        private const string UNLOCK_POINTS_LABEL_NAME = "UnlockPointsValueLabel";
        private const string CHARACTER_IMAGE_NAME = "CharacterImage";
        private const string FOCUSED_CLASS_NAME = "is-focused";
        private const string UI_COMMON_TABLE = "UICommon";

        private readonly LocalizedElementText[] _localizedTexts;
        private readonly Button _stageSelectButton;
        private readonly Button _skillTreeButton;
        private readonly Button _skillBuildButton;
        private readonly Button _settingButton;
        private readonly Button _achievementButton;
        private readonly Label _achievementCountLabel;
        private readonly Label _rebuildPointsLabel;
        private readonly Label _unlockPointsLabel;
        private readonly Image _characterImage;
        private IDisposable _stageSelectActivation;
        private IDisposable _skillTreeActivation;
        private IDisposable _skillBuildActivation;
        private IDisposable _settingActivation;
        private IDisposable _achievementActivation;
        private IDisposable _stageSelectFocusSync;
        private IDisposable _skillTreeFocusSync;
        private IDisposable _skillBuildFocusSync;
        private IDisposable _achievementFocusSync;
        private IManipulator _stageSelectPulse;
        private IManipulator _skillTreePulse;
        private IManipulator _skillBuildPulse;
        private IManipulator _achievementPulse;
    }
}
