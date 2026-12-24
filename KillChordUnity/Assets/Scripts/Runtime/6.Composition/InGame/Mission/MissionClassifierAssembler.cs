using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Combo;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.InGame.Enemy;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Skill;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.View.InGame.Combo;
using KillChord.Runtime.View.InGame.Mission;
using KillChord.Runtime.View.Persistent.Localization;
using KillChord.Runtime.View.Persistent.Voice;
using SymphonyFramework.PartituraModule;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Mission
{
    /// <summary>
    ///     インゲームミッションのID解決、攻撃判定の分類、ミッション実行サービスとHUDの構築を担うAssemblerです。
    /// </summary>
    internal sealed class MissionClassifierAssembler
    {
        /// <summary>
        ///     ログ出力時のコンテキストを指定して初期化します。
        /// </summary>
        /// <param name="context"> ログのコンテキストとなるコンポーネントです。 </param>
        public MissionClassifierAssembler(UnityEngine.Component context)
        {
            _context = context;
        }

        /// <summary> 時計型のリズムUIを使う場合の状態です。使わない場合はnullです。 </summary>
        public RhythmClockState RhythmClockState => _rhythmClockState;

        /// <summary> 攻撃を拍子の攻撃とJust攻撃に分ける判定です。 </summary>
        public IAttackActionClassifier AttackActionClassifier => _attackActionClassifier;

        /// <summary>
        ///     実際に遊ぶミッションのIDを決めます。
        ///     <para>
        ///         開発用の画面から別のミッションが指定され、その定義がある場合は、そのミッションにします。
        ///         指定されたミッションが一覧にない場合は警告を出し、選ばれたIDのままにします。
        ///         クリアの記録などは、選ばれたミッションのIDのまま扱います。
        ///     </para>
        /// </summary>
        /// <param name="selectedMissionId"> アウトゲームで選ばれたミッションのIDです。 </param>
        /// <param name="missionOverride"> 開発用の画面から指定されたミッションの上書き情報です。未指定の場合はnullです。 </param>
        /// <param name="missionDefinitionRepository"> ミッション定義のリポジトリです。 </param>
        /// <returns> 定義を作るミッションのIDです。 </returns>
        public MissionId ResolvePlayMissionId(
            MissionId selectedMissionId,
            IMissionDefinitionOverride missionOverride,
            MissionDefinitionRepository missionDefinitionRepository)
        {
            if (missionOverride == null)
            {
                return selectedMissionId;
            }

            if (!missionDefinitionRepository.TryGetAsset(missionOverride.MissionId, out _))
            {
                Debug.LogWarning(
                    $"[{nameof(MissionClassifierAssembler)}] 指定されたミッションがミッションの一覧にないため、選ばれたミッションを遊びます。"
                    + $" 指定されたMissionId: {missionOverride.MissionId.Value}",
                    _context);
                return selectedMissionId;
            }

            return missionOverride.MissionId;
        }

        /// <summary>
        ///     攻撃を拍子の攻撃とJust攻撃に分ける判定を作ります。
        ///     <para>
        ///         時計型のリズムUIを切り替えるステップがあるミッションだけ、時計の状態を作り、
        ///         時計を出している間は曲の小節の目印で判定するものを使います。それ以外は通常の間隔の判定です。
        ///     </para>
        /// </summary>
        /// <param name="definition"> 遊ぶミッションの定義です。 </param>
        public void BuildAttackActionClassifier(MissionDefinition definition)
        {
            IAttackActionClassifier intervalClassifier = new IntervalAttackActionClassifier();
            _attackActionClassifier = intervalClassifier;
            _rhythmClockState = null;
            if (!UsesRhythmClock(definition))
            {
                return;
            }

            MusicSyncModuleContainer musicSyncModuleContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            if (musicSyncModuleContainer?.MusicSyncState == null
                || musicSyncModuleContainer.MusicSyncService?.RhythmJudgmentDefinition == null)
            {
                Debug.LogWarning(
                    $"[{nameof(MissionClassifierAssembler)}] 音楽同期を取得できないため、時計型のリズムUIを使わずに進めます。",
                    _context);
                return;
            }

            _rhythmClockState = new RhythmClockState(
                musicSyncModuleContainer.MusicSyncState,
                musicSyncModuleContainer.MusicSyncService.RhythmJudgmentDefinition);
            _attackActionClassifier = new RhythmClockAttackActionClassifier(_rhythmClockState, intervalClassifier);
        }

        /// <summary>
        ///     ミッションイベントのControllerを取得し、攻撃判定の分類を構築して、モジュールコンテナを登録します。取得に失敗した場合はnullを返します。
        /// </summary>
        public MissionModuleContainer TryBuildModuleContainer(
            MissionRuntimeService missionRuntimeService,
            MissionHudVisibilityState hudVisibilityState,
            out MissionEventController missionEventController)
        {
            missionEventController = ServiceLookup.GetOrNull<MissionEventController>();
            if (missionEventController == null)
            {
                Debug.LogError(
                    $"[{nameof(MissionClassifierAssembler)}] {nameof(MissionEventController)} を取得できませんでした。",
                    _context);
                return null;
            }

            // 時計型のリズムUIを使うミッションの場合だけ、その状態と、時計に合わせた攻撃の判定を差し込む。
            // 状態はステップ進入時アクションで切り替え、リズムガイドの初期化で表示に結合する。
            BuildAttackActionClassifier(missionRuntimeService.MissionDefinition);

            MissionModuleContainer moduleContainer = new MissionModuleContainer(
                missionRuntimeService, missionEventController, hudVisibilityState, _rhythmClockState);
            Partitura.Register(moduleContainer, LifetimeEnum.Persistent);

            return moduleContainer;
        }

        /// <summary>
        ///     Ready()で結合に使うモジュールコンテナ群を取得します。すべて取得できた場合はtrueを返します。
        /// </summary>
        public bool TryResolveReadyModules(
            out PlayerModuleContainer playerModuleContainer,
            out SkillModuleContainer skillModuleContainer,
            out MusicSyncModuleContainer musicSyncModuleContainer,
            out TargetSystemController targetSystemController)
        {
            playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            skillModuleContainer = ServiceLookup.GetOrNull<SkillModuleContainer>();
            musicSyncModuleContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            targetSystemController = ServiceLookup.GetOrNull<TargetSystemController>();
            if (playerModuleContainer == null
                || playerModuleContainer.PlayerEntity == null
                || playerModuleContainer.PlayerController == null
                || playerModuleContainer.PlayerAttackController == null
                || skillModuleContainer?.SkillController == null
                || musicSyncModuleContainer?.MusicSyncService == null
                || targetSystemController == null)
            {
                Debug.LogError(
                    $"[{nameof(MissionClassifierAssembler)}] プレイヤー戦闘モジュールまたは音楽同期サービスを取得できませんでした。",
                    _context);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     メトロノーム型のリズムUIに合わせて攻撃を判定する処理を作ります。
        /// </summary>
        /// <returns> 作った判定です。UIを使わないミッションや、選択中のステージが無い場合はnullです。 </returns>
        public IAttackRhythmJudge CreateRhythmClockAttackJudge()
        {
            if (_rhythmClockState == null
                || !Partitura.TryGet(out SelectedBattleStageState selectedBattleStageState))
            {
                return null;
            }

            return new RhythmClockAttackJudge(
                _rhythmClockState,
                () => TutorialAttackTargetQuery.GetTargetBeatCount(
                    selectedBattleStageState,
                    Partitura.TryGet(out MissionRuntimeService mission) ? mission : null));
        }

        /// <summary>
        ///     Inspector参照を検証します。
        /// </summary>
        /// <param name="missionHudView"> ミッション情報を表示するHUDのビューです。 </param>
        /// <param name="missionLoopView"> ミッションの更新処理を行うループのビューです。 </param>
        /// <param name="comboHudView"> 現在のコンボ数を表示するビューです。 </param>
        /// <returns> 参照が有効な場合はtrue。 </returns>
        public bool ValidateReferences(
            MissionHudView missionHudView,
            MissionLoopView missionLoopView,
            ComboHudView comboHudView)
        {
            if (missionHudView == null)
            {
                Debug.LogError(
                    $"[{nameof(MissionClassifierAssembler)}] _missionHudViewが設定されていません。",
                    _context);

                return false;
            }

            if (missionLoopView == null)
            {
                Debug.LogError(
                    $"[{nameof(MissionClassifierAssembler)}] _missionLoopViewが設定されていません。",
                    _context);

                return false;
            }
            if (comboHudView == null)
            {
                Debug.LogError(
                    $"[{nameof(MissionClassifierAssembler)}] _comboHudViewが設定されていません。",
                    _context);

                return false;
            }

            return true;
        }

        /// <summary>
        ///     ミッション実行サービスとHUD・コンボ表示を構築し、ビューを初期化します。
        /// </summary>
        public MissionRuntimeService TryBuildRuntimeAndViews(
            MissionDefinition definition,
            MissionHudView missionHudView,
            MissionLoopView missionLoopView,
            ComboHudView comboHudView,
            int comboVisibleCount,
            out ComboHudPresenter comboHudPresenter)
        {
            MissionProgress progress = new MissionFactory().CreateMissionProgress();

            MissionRuntimeService missionRuntimeService = new MissionRuntimeService(
                definition,
                progress,
                new MissionTimeAdvanceUseCase(),
                new MissionEnemyKilledUseCase(),
                new MissionActionPerformedUseCase(),
                new MissionPlayerDeadUseCase(),
                new MissionRuleRunner(definition),
                new MissionEvaluationRunner());

            // HUD・イベント・コンボ表示を作り、ビューを初期化する。
            MissionHudViewModel missionHudViewModel = new MissionHudViewModel();

            MissionHudPresenter missionHudPresenter = new MissionHudPresenter(
                missionRuntimeService,
                missionHudViewModel,
                new UiCommonTextProvider());

            MissionEventController missionEventController = new MissionEventController(
                missionRuntimeService,
                missionHudPresenter);

            ComboHudViewModel comboHudViewModel = new ComboHudViewModel();
            comboHudPresenter = new ComboHudPresenter(comboHudViewModel);

            missionHudView.Initialize(missionHudViewModel);
            missionLoopView.Initialize(missionEventController);
            comboHudView.Initialize(comboHudViewModel, comboVisibleCount);

            missionHudPresenter.Present();

            // 他のモジュールから使えるよう登録する。
            Partitura.Register(missionRuntimeService, LifetimeEnum.Persistent);
            Partitura.Register(missionEventController, LifetimeEnum.Persistent);

            return missionRuntimeService;
        }

        /// <summary>
        ///     プレイヤーの行動をミッションの進行へ記録するコントローラーを作り、各モジュールに結合します。
        /// </summary>
        public MissionProgressRecorderController CreateAndBindRecorderController(
            MissionModuleContainer moduleContainer,
            ComboHudPresenter comboHudPresenter,
            PlayerModuleContainer playerModuleContainer,
            SkillModuleContainer skillModuleContainer,
            TargetSystemController targetSystemController,
            MusicSyncModuleContainer musicSyncModuleContainer)
        {
            MissionProgressRecorderController recorderController =
                new MissionProgressRecorderController(
                    moduleContainer.MissionRuntimeService.MissionProgress,
                    moduleContainer.MissionEventController,
                    comboHudPresenter,
                    _attackActionClassifier);
            recorderController.Bind(
                playerModuleContainer.PlayerEntity,
                playerModuleContainer.PlayerController,
                playerModuleContainer.PlayerAttackController,
                skillModuleContainer.SkillController,
                targetSystemController,
                musicSyncModuleContainer.MusicSyncService);

            return recorderController;
        }

        /// <summary>
        ///     ステップ開始時のアクションを実行する処理の一覧を作ります。時計型のリズムUIを使うミッションの場合は、その切り替えも加えます。
        /// </summary>
        public List<IMissionStepEntryActionExecutor> BuildStepEntryActionExecutors(
            PlayerModuleContainer playerModuleContainer,
            EnemyModuleContainer enemyModuleContainer,
            VoiceSource missionVoiceSource,
            MissionHudVisibilityState hudVisibilityState)
        {
            List<IMissionStepEntryActionExecutor> entryActionExecutors = new()
            {
                new SetSkillExecutionEnabledStepEntryActionExecutor(playerModuleContainer.PlayerActionRestrictionState),
                new ToggleEnemyBattleAiStepEntryActionExecutor(enemyModuleContainer.EnemyBattleAIRegistry),
                new SetEnemyInvincibleStepEntryActionExecutor(enemyModuleContainer.EnemyInvincibilityRegistry),
                new PlayVoiceStepEntryActionExecutor(missionVoiceSource),
                new SetHudVisibilityStepEntryActionExecutor(hudVisibilityState)
            };
            if (_rhythmClockState != null)
            {
                entryActionExecutors.Add(new SetRhythmClockStepEntryActionExecutor(_rhythmClockState));
            }

            return entryActionExecutors;
        }

        /// <summary>
        ///     ミッション中のプレイヤーのバフを制御するコントローラーを作ります。
        /// </summary>
        public MissionPlayerBuffController CreatePlayerBuffController(
            MissionModuleContainer moduleContainer,
            PlayerModuleContainer playerModuleContainer)
        {
            return new MissionPlayerBuffController(
                moduleContainer.MissionRuntimeService,
                moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                playerModuleContainer.PlayerEntity);
        }

        /// <summary>
        ///     ステップ開始時のアクションを実行するコントローラーを作ります。
        /// </summary>
        public MissionStepEntryActionController CreateStepEntryActionController(
            MissionModuleContainer moduleContainer,
            List<IMissionStepEntryActionExecutor> entryActionExecutors)
        {
            return new MissionStepEntryActionController(
                moduleContainer.MissionRuntimeService,
                moduleContainer.MissionRuntimeService.MissionDefinition.ClearCondition,
                entryActionExecutors);
        }

        /// <summary>
        ///     ミッションに、時計型のリズムUIを切り替えるステップ進入時アクションがあるか調べます。
        /// </summary>
        /// <param name="definition"> 調べるミッションの定義です。 </param>
        /// <returns> 時計型のリズムUIを切り替えるアクションがある場合はtrue。 </returns>
        private static bool UsesRhythmClock(MissionDefinition definition)
        {
            ObjectiveSequenceClearCondition sequence = definition?.ClearCondition;
            if (sequence == null)
            {
                return false;
            }

            for (int i = 0; i < sequence.StepCount; i++)
            {
                ObjectiveSequenceStep step = sequence.GetStep(i);
                if (step == null)
                {
                    continue;
                }

                for (int j = 0; j < step.EntryActions.Count; j++)
                {
                    if (step.EntryActions[j] is SetRhythmClockStepEntryAction)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private readonly UnityEngine.Component _context;
        private RhythmClockState _rhythmClockState;
        private IAttackActionClassifier _attackActionClassifier;
    }
}
