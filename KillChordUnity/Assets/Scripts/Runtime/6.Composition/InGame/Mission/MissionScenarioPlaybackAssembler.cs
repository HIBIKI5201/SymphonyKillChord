using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Adaptor;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.OutGame.Scenario;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.Persistent.Input;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.Domain.OutGame.Scenario;
using KillChord.Runtime.InfraStructure.OutGame.Scenario;
using KillChord.Runtime.View.InGame.Mission;
using KillChord.Runtime.View.OutGame.Scenario;
using KillChord.Runtime.View.Persistent.Voice;
using System;
using System.Collections.Generic;
using UnityEngine;
using AnimationEventData = KillChord.Runtime.Domain.OutGame.Scenario.AnimationEvent;

namespace KillChord.Runtime.Composition.InGame.Mission
{
    /// <summary> ミッション中の会話・シナリオ再生の構築と表示切り替えを担うクラスです。 </summary>
    internal sealed class MissionScenarioPlaybackAssembler
    {
        /// <summary> 構築済みのシナリオ進行ユースケースです。未構築またはシナリオを再生しないミッションの場合はnullです。 </summary>
        public ScenarioUseCase ScenarioUsecase => _scenarioUsecase;

        private readonly Component _owner;
        private readonly MissionDialogueView _missionDialogueView;
        private readonly VoiceSource _missionVoiceSource;
        private readonly GameObject _scenarioRoot;
        private readonly ScenarioView _scenarioView;
        private readonly ScenarioInputView _scenarioInputView;
        private readonly string _backgroundCatalogKey;
        private readonly string _animationCatalogKey;
        private readonly string _portraitCatalogKey;
        private readonly string _scenarioSettingsKey;

        private MissionDialogueController _dialogueController;
        private MissionDialogueViewModel _dialogueViewModel;
        private MissionScenarioController _scenarioController;
        private ScenarioUseCase _scenarioUsecase;
        private ScenarioInputController _scenarioInputController;
        private ScenarioViewModel _scenarioViewModel;

        /// <summary> 表示・入力参照とAddressablesキーを受け取って構築します。ownerはログのコンテキストと自身のGameObjectとの比較に使用します。 </summary>
        public MissionScenarioPlaybackAssembler(
            Component owner,
            MissionDialogueView missionDialogueView,
            VoiceSource missionVoiceSource,
            GameObject scenarioRoot,
            ScenarioView scenarioView,
            ScenarioInputView scenarioInputView,
            string backgroundCatalogKey,
            string animationCatalogKey,
            string portraitCatalogKey,
            string scenarioSettingsKey)
        {
            _owner = owner;
            _missionDialogueView = missionDialogueView;
            _missionVoiceSource = missionVoiceSource;
            _scenarioRoot = scenarioRoot;
            _scenarioView = scenarioView;
            _scenarioInputView = scenarioInputView;
            _backgroundCatalogKey = backgroundCatalogKey;
            _animationCatalogKey = animationCatalogKey;
            _portraitCatalogKey = portraitCatalogKey;
            _scenarioSettingsKey = scenarioSettingsKey;
        }

        /// <summary> Mission定義にシナリオ再生ステップがあるか確認します。 </summary>
        public bool RequiresScenarioPlayback(MissionDefinition missionDefinition)
        {
            return missionDefinition != null
                && missionDefinition.ClearCondition.HasStepWithCondition<ScenarioPlaybackClearCondition>();
        }

        /// <summary> 会話を使用するMissionに限り、既存のポーズとゲーム開始ライフサイクルへ結合します。 </summary>
        public bool TryInitializeDialogue(
            MissionDefinition missionDefinition,
            MissionModuleContainer moduleContainer,
            List<IMissionStepEntryActionExecutor> executors)
        {
            // いずれかのステップに会話があるかを調べる。無ければ会話の処理は用意しない。
            ObjectiveSequenceClearCondition sequence = missionDefinition.ClearCondition;
            bool hasDialogue = false;
            for (int i = 0; i < sequence.StepCount; i++)
            {
                foreach (IMissionStepEntryAction action in sequence.GetStep(i).EntryActions)
                {
                    hasDialogue |= action is PlayDialogueStepEntryAction;
                }
            }
            if (!hasDialogue)
            {
                return true;
            }
            // 会話に必要なビュー・ボイス・ポーズの参照を確認する。
            InGamePlayDirector playDirector = UnityEngine.Object.FindAnyObjectByType<InGamePlayDirector>();
            SequenceModuleContainer sequenceContainer = ServiceLookup.GetOrNull<SequenceModuleContainer>();
            if (_missionDialogueView == null || _missionVoiceSource == null || playDirector == null
                || sequenceContainer?.BattlePauseController == null)
            {
                Debug.LogError($"[{nameof(MissionScenarioPlaybackAssembler)}] 会話View、VoiceSource、ゲーム開始またはポーズの参照が不足しています。", _owner);
                return false;
            }
            // 会話の ViewModel とコントローラーを作り、ステップ開始時のアクションとして登録する。
            _dialogueViewModel = new MissionDialogueViewModel();
            _dialogueController = new MissionDialogueController(moduleContainer.MissionRuntimeService,
                sequenceContainer.BattlePauseController, _missionVoiceSource, new MissionDialoguePresenter(_dialogueViewModel));
            _missionDialogueView.Initialize(_dialogueViewModel, _dialogueController);
            playDirector.AddGamePlayControllable(_missionDialogueView);
            executors.Add(_dialogueController);
            return true;
        }

        /// <summary> Scenarioモジュールの既存実装を使い、インゲーム用の再生スタックを構築します。 </summary>
        public bool TryBuildScenarioPlayback(
            MissionDefinition missionDefinition,
            BackgroundCatalogAsset backgroundCatalog,
            AnimationCatalogAsset animationCatalog,
            PortraitCatalogAsset portraitCatalog,
            ScenarioSettingsAsset scenarioSettings)
        {
            // シナリオを再生しないミッションでは何もしない。
            if (!RequiresScenarioPlayback(missionDefinition))
            {
                return true;
            }

            if (!ValidateScenarioPlaybackReferences())
            {
                return false;
            }

            // シナリオの読み込み・表示・進行に必要なリポジトリとプレゼンターを作る。
            ScenarioAdvanceGate advanceGate = new();
            _scenarioViewModel = new ScenarioViewModel();
            ScenarioHandlerRepository handlerRepo = new();
            IScenarioRepository scenarioRepository = new ScenarioRepository();
            IBackgroundRepository backgroundRepository = new BackgroundRepository(backgroundCatalog);
            IAnimationRepository animationRepository = new AnimationRepository(animationCatalog);
            IPortraitRepository portraitRepository = new PortraitRepository(portraitCatalog);
            IScenarioSettingsRepository scenarioSettingsRepository = new ScenarioSettingsRepository(scenarioSettings);

            TextPresenter textPresenter = new(_scenarioViewModel);
            FadePresenter fadePresenter = new(_scenarioViewModel);
            BackgroundPresenter backgroundPresenter = new(_scenarioViewModel);
            AnimationPresenter animationPresenter = new(_scenarioViewModel);
            PortraitPresenter portraitPresenter = new(_scenarioViewModel);
            LayerPresenter layerPresenter = new(_scenarioViewModel);
            ScenarioPresenterFacade presenterFacade = new(
                textPresenter,
                fadePresenter,
                backgroundPresenter,
                animationPresenter,
                portraitPresenter,
                layerPresenter,
                _scenarioViewModel,
                _scenarioViewModel);

            // シナリオの進行を管理するユースケースと、入力の制御を作る。
            _scenarioUsecase = new ScenarioUseCase(
                scenarioRepository,
                handlerRepo,
                advanceGate,
                presenterFacade,
                presenterFacade,
                scenarioSettingsRepository);
            TextEventHandler textEventHandler = new(
                presenterFacade,
                _scenarioUsecase,
                _scenarioUsecase,
                scenarioSettingsRepository);
            _scenarioInputController = new ScenarioInputController(
                advanceGate,
                textEventHandler,
                _scenarioUsecase,
                _scenarioUsecase);
            // イベントの種類ごとのハンドラーを登録する。
            FadeEventHandler fadeEventHandler = new(presenterFacade);
            BackgroundEventHandler backgroundEventHandler = new(presenterFacade, backgroundRepository);
            AnimationEventHandler animationEventHandler = new(presenterFacade, animationRepository);
            PortraitEventHandler portraitEventHandler = new(presenterFacade, portraitRepository);
            LayerEventHandler layerEventHandler = new(presenterFacade);
            handlerRepo.Register<TextEvent>(textEventHandler.HandleAsync);
            handlerRepo.Register<FadeEvent>(fadeEventHandler.HandleAsync);
            handlerRepo.Register<BackgroundEvent>(backgroundEventHandler.HandleAsync);
            handlerRepo.Register<AnimationEventData>(animationEventHandler.HandleAsync);
            handlerRepo.Register<PortraitEvent>(portraitEventHandler.HandleAsync);
            handlerRepo.Register<LayerEvent>(layerEventHandler.HandleAsync);

            // 表示レイヤーの並び順を設定し、ビューを初期化する。
            List<string> layerOrder = new(scenarioSettings.LayerBackToFront.Count);
            for (int i = 0; i < scenarioSettings.LayerBackToFront.Count; i++)
            {
                layerOrder.Add(scenarioSettings.LayerBackToFront[i].ToString());
            }

            _scenarioView.Initialize(
                _scenarioViewModel,
                BuildAssetMap<BackgroundCatalogEntry, Sprite>(backgroundCatalog?.Entries, e => e.Id.Id, e => e.Asset, e => e.AssetKey),
                BuildAssetMap<AnimationCatalogEntry, AnimationClip>(animationCatalog?.Entries, e => e.Id.Id, e => e.Asset, e => e.AssetKey),
                BuildAssetMap<PortraitCatalogEntry, Sprite>(portraitCatalog?.Entries, e => e.Id.Id, e => e.Asset, e => e.AssetKey),
                layerOrder);
            SetScenarioDisplayActive(false);
            return true;
        }

        /// <summary> Missionとシナリオ再生を結合します。 </summary>
        public bool TryInitializeMissionScenarioController(MissionModuleContainer moduleContainer)
        {
            // 入力とバトルのポーズの制御を取得する。
            InputComposition inputComposition = ServiceLookup.GetOrNull<InputComposition>();
            SequenceModuleContainer sequenceModuleContainer = ServiceLookup.GetOrNull<SequenceModuleContainer>();
            if (inputComposition == null
                || inputComposition.GetInputView == null
                || inputComposition.GetInputMapController == null
                || sequenceModuleContainer?.BattlePauseController == null)
            {
                Debug.LogError(
                    $"[{nameof(MissionScenarioPlaybackAssembler)}] シナリオ再生に必要な入力または戦闘ポーズのモジュールを取得できませんでした。", _owner);
                return false;
            }

            // シナリオの入力とミッションのシナリオ制御を初期化し、再生の開始・終了を購読する。
            _scenarioInputView.Initialize(
                _scenarioInputController,
                inputComposition.GetInputView,
                _scenarioViewModel);
            _scenarioController = new MissionScenarioController(
                moduleContainer.MissionRuntimeService,
                moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                _scenarioUsecase,
                sequenceModuleContainer.BattlePauseController,
                new InGameScenarioInputModeController(inputComposition.GetInputMapController));
            _scenarioController.OnScenarioPlaybackStarted += HandleScenarioPlaybackStarted;
            _scenarioController.OnScenarioPlaybackEnded += HandleScenarioPlaybackEnded;
            _scenarioController.Start();
            return true;
        }

        /// <summary> 会話関連のコントローラーとビューを破棄します。 </summary>
        public void DisposeDialogue()
        {
            _dialogueController?.Dispose();
            if (_dialogueViewModel == null)
            {
                return;
            }

            _missionDialogueView?.Shutdown();
            _dialogueViewModel.Dispose();
            _dialogueViewModel = null;
            _dialogueController = null;
        }

        /// <summary> シナリオ再生関連のコントローラーと表示を破棄します。 </summary>
        public void DisposeScenario()
        {
            if (_scenarioController != null)
            {
                _scenarioController.OnScenarioPlaybackStarted -= HandleScenarioPlaybackStarted;
                _scenarioController.OnScenarioPlaybackEnded -= HandleScenarioPlaybackEnded;
                _scenarioController.Dispose();
                _scenarioController = null;
            }

            if (_scenarioView != null) { _scenarioView.EndPlayback(); }
            SetScenarioDisplayActive(false);

            _scenarioUsecase = null;
            _scenarioInputController = null;
            _scenarioViewModel = null;
        }

        /// <summary> 会話とシナリオ再生に関連するすべての状態を破棄します。 </summary>
        public void Shutdown()
        {
            DisposeDialogue();
            DisposeScenario();
        }

        /// <summary> シナリオ再生開始時に表示を有効化します。 </summary>
        private void HandleScenarioPlaybackStarted()
        {
            SetScenarioDisplayActive(true);
            _scenarioInputView.RestoreUIForPlayback();
            _scenarioView.PrepareForPlayback();
        }

        /// <summary> シナリオ再生終了時に表示を無効化します。 </summary>
        private void HandleScenarioPlaybackEnded()
        {
            _scenarioView.EndPlayback();
            SetScenarioDisplayActive(false);
        }

        /// <summary> シナリオ表示用のルートを有効(true)または無効(false)にします。 </summary>
        private void SetScenarioDisplayActive(bool isActive)
        {
            if (isActive)
            {
                if (_scenarioRoot != null && !_scenarioRoot.activeSelf)
                {
                    _scenarioRoot.SetActive(true);
                }

                if (_scenarioView != null && !_scenarioView.gameObject.activeSelf)
                {
                    _scenarioView.gameObject.SetActive(true);
                }
                return;
            }

            if (_scenarioView != null && _scenarioView.gameObject.activeSelf)
            {
                _scenarioView.gameObject.SetActive(false);
            }

            if (_scenarioRoot != null && _scenarioRoot.activeSelf)
            {
                _scenarioRoot.SetActive(false);
            }
        }

        /// <summary> シナリオ再生で使用するInspector参照を検証します。 </summary>
        private bool ValidateScenarioPlaybackReferences()
        {
            if (_scenarioRoot == _owner.gameObject
                || _scenarioRoot == null
                || _scenarioView == null
                || _scenarioInputView == null
                || string.IsNullOrWhiteSpace(_backgroundCatalogKey)
                || string.IsNullOrWhiteSpace(_animationCatalogKey)
                || string.IsNullOrWhiteSpace(_portraitCatalogKey)
                || string.IsNullOrWhiteSpace(_scenarioSettingsKey))
            {
                Debug.LogError($"[{nameof(MissionScenarioPlaybackAssembler)}] シナリオ表示関連の参照か、Addressablesキーの設定が不足です。", _owner);
                return false;
            }
            return true;
        }

        /// <summary> カタログの各エントリから、アセットキーをキーにしたアセット参照用の辞書を構築します。IDが0または未設定のアセットは除きます。 </summary>
        private static IReadOnlyDictionary<string, TAsset> BuildAssetMap<TEntry, TAsset>(
            IReadOnlyList<TEntry> entries,
            Func<TEntry, int> idSelector,
            Func<TEntry, TAsset> assetSelector,
            Func<TEntry, string> keySelector)
            where TAsset : UnityEngine.Object
        {
            Dictionary<string, TAsset> map = new(StringComparer.Ordinal);
            if (entries == null)
            {
                return map;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                TEntry entry = entries[i];
                TAsset asset = assetSelector(entry);
                if (idSelector(entry) == 0 || asset == null)
                {
                    continue;
                }

                string assetKey = keySelector(entry);
                string key = string.IsNullOrWhiteSpace(assetKey) ? asset.name : assetKey;
                map[key] = asset;
            }

            return map;
        }
    }
}
