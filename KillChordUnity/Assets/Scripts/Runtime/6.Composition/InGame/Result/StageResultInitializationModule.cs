using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Result;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Result;
using KillChord.Runtime.View.Persistent.Localization;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Result
{
    /// <summary>
    ///     リザルト表示を初期化して公開するモジュールです。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Result/StageResultInitializationModule")]
    public sealed class StageResultInitializationModule : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(StageResultInitializationModule);

        /// <summary> 実行順です。 </summary>
        public override int Order => 400;

        /// <summary>
        ///     リザルトViewを解決してContainerを登録します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            StageResultView view = FindAnyObjectByType<StageResultView>();
            if (view == null)
            {
                Debug.LogError($"[{nameof(StageResultInitializationModule)}] {nameof(StageResultView)} が見つかりません。", this);
                return false;
            }

            _container = new StageResultModuleContainer(view);
            Partitura.Register(_container, LifetimeEnum.Persistent);
            _isRegistered = true;
            return true;
        }

        /// <summary>
        ///     ミッションとシーン遷移に結合してリザルト表示を構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            // 依存するコンテナと状態を取得する。
            MissionModuleContainer missionContainer = ServiceLookup.GetOrNull<MissionModuleContainer>();
            if (missionContainer == null)
            {
                Debug.LogError($"[{nameof(StageResultInitializationModule)}] {nameof(MissionModuleContainer)} が見つかりません。", this);
                return false;
            }

            SelectedBattleStageState selectedBattleStageState = ServiceLookup.GetOrNull<SelectedBattleStageState>();
            if (selectedBattleStageState == null)
            {
                Debug.LogError($"[{nameof(StageResultInitializationModule)}] {nameof(SelectedBattleStageState)} が見つかりません。", this);
                return false;
            }

            SelectedMissionState selectedMissionState = ServiceLookup.GetOrNull<SelectedMissionState>();
            if (selectedMissionState == null)
            {
                Debug.LogError($"[{nameof(StageResultInitializationModule)}] {nameof(SelectedMissionState)} が見つかりません。", this);
                return false;
            }

            SceneTransitionUseCase sceneTransitionUsecase = ServiceLookup.GetOrNull<SceneTransitionUseCase>();
            if (sceneTransitionUsecase == null)
            {
                Debug.LogError($"[{nameof(StageResultInitializationModule)}] {nameof(SceneTransitionUseCase)} が見つかりません。", this);
                return false;
            }

            // 遷移はInGameシーン自身を閉じるため、InGameの破棄では取り消されない常駐シーンの寿命で動かす。
            CancellationToken transitionLifetimeToken =
                Partitura.TryGet(out SceneTransitionController sceneTransitionController)
                    ? sceneTransitionController.PersistentLifetimeToken
                    : default;

            // リザルトのプレゼンター・コントローラーを作り、ビューを初期化する。
            StageResultViewModel viewModel = new();
            _container.SetPresenter(new StageResultPresenter(
                missionContainer.MissionRuntimeService,
                selectedBattleStageState,
                viewModel,
                new MasterTextProvider()));
            _container.SetController(new StageResultController(
                sceneTransitionUsecase,
                selectedBattleStageState,
                selectedMissionState,
                Partitura.TryGet(out IStageResultExitPolicy exitPolicy)
                    ? exitPolicy
                    : null,
                transitionLifetimeToken));
            _container.View.Initialize(viewModel, _container.Controller);
            return true;
        }

        /// <summary>
        ///     登録済みContainerを解除します。
        /// </summary>
        public override void Shutdown()
        {
            if (!_isRegistered)
            {
                return;
            }

            Partitura.Unregister<StageResultModuleContainer>();
            _container = null;
            _isRegistered = false;
        }

        private StageResultModuleContainer _container;
        private bool _isRegistered;
    }
}
