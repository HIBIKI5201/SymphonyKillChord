using KillChord.Runtime.Adaptor.Persistent.Achievement;
using KillChord.Runtime.Composition.Persistent.Achievement;
using KillChord.Runtime.View.OutGame.Achievement;
using KillChord.Runtime.View.OutGame.Screen;
using System;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.Achievement
{
    /// <summary>
    ///     実績画面とホームの実績ボタンを、常駐している実績モジュールへつなぐクラスです。
    /// </summary>
    public sealed class AchievementScreenAssembler : IDisposable
    {
        /// <summary>
        ///     実績画面を作り、実績モジュールとつなぎます。
        /// </summary>
        /// <param name="rootElement"> 実績画面のルート要素です。 </param>
        /// <param name="homeScreenView"> 解除数を表示するホーム画面です。 </param>
        /// <param name="outGameUIEvent"> アウトゲームのUIイベントです。 </param>
        /// <param name="container"> 実績モジュールのContainerです。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合に発生します。 </exception>
        public AchievementScreenAssembler(
            VisualElement rootElement,
            HomeScreenView homeScreenView,
            OutGameUIEvent outGameUIEvent,
            AchievementModuleContainer container)
        {
            _homeScreenView = homeScreenView ?? throw new ArgumentNullException(nameof(homeScreenView));
            _container = container ?? throw new ArgumentNullException(nameof(container));
            ScreenView = new AchievementScreenView(rootElement, outGameUIEvent, _viewModel);

            ScreenView.OnItemsRequested += HandleItemsRequested;
            _viewModel.OnSummaryChanged += HandleSummaryChanged;
            _container.Controller.OnUnlocked += HandleUnlocked;
            _container.Presenter.PresentSummary(_viewModel);
        }

        /// <summary> 組み立てた実績画面です。破棄は画面のRegistryが行います。 </summary>
        public AchievementScreenView ScreenView { get; }

        /// <summary>
        ///     ホーム画面が見えたことを伝え、実績の評価と解除バナーの表示を始めます。
        /// </summary>
        public void NotifyHomeShown()
        {
            _container.Presenter.PresentSummary(_viewModel);
            _ = _container.Controller.ResumeNotificationAsync();
        }

        /// <summary>
        ///     購読を解除します。
        /// </summary>
        public void Dispose()
        {
            ScreenView.OnItemsRequested -= HandleItemsRequested;
            _viewModel.OnSummaryChanged -= HandleSummaryChanged;
            _container.Controller.OnUnlocked -= HandleUnlocked;
        }

        private readonly HomeScreenView _homeScreenView;
        private readonly AchievementModuleContainer _container;
        private readonly AchievementListViewModel _viewModel = new();

        /// <summary>
        ///     選ばれた絞り込みで、一覧の内容を渡します。
        /// </summary>
        /// <param name="filterKind"> 絞り込みの種類です。 </param>
        private void HandleItemsRequested(AchievementFilterKind filterKind)
        {
            _container.Presenter.PresentItems(_viewModel, filterKind);
        }

        /// <summary>
        ///     ホームの実績ボタンへ解除数を反映します。
        /// </summary>
        private void HandleSummaryChanged()
        {
            _homeScreenView.SetAchievementCount(_viewModel.UnlockedCount, _viewModel.TotalCount);
        }

        /// <summary>
        ///     新しく解除した実績を、達成状況へ反映します。
        /// </summary>
        private void HandleUnlocked()
        {
            _container.Presenter.PresentSummary(_viewModel);
        }
    }
}
