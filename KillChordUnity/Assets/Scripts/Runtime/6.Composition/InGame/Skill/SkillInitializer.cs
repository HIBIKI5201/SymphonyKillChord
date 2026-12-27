using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.Adaptor.InGame.StatusEffect;
using KillChord.Runtime.Adaptor.InGame.Skill.Effect;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Skill;
using KillChord.Runtime.Application.Player.SkillEffect;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Music;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.Composition.InGame.Skill.Effect;
using KillChord.Runtime.Composition.InGame.UI;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillBuild;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Mission;
using KillChord.Runtime.InfraStructure.OutGame.SkillBuild;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.Constant;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.View.InGame.Skill;
using KillChord.Runtime.View.InGame.Skill.Effect;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using KillChord.Runtime.Adaptor.InGame.Skill.SkillUI;
using KillChord.Runtime.View.InGame.Skill.SkillUI;

namespace KillChord.Runtime.Composition.InGame.Skill
{
    /// <summary>
    ///     Skillモジュールを初期化して公開するモジュールです。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Skill/SkillInitializer")]
    public sealed class SkillInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SkillInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 450;

        [SerializeField, Tooltip("スキル演出View一覧です。")]
        private SkillView[] _skillVisuals;
        [SerializeField, Tooltip("入力進捗UI設定です。未設定時はPlayer側設定を流用します。")]
        private SkillInputProgressUIConfig _inputProgressUIConfig;
        [SerializeField, SourceDataCollection("Skill")]
        [Tooltip("テスト用の装備スキルID一覧です。未設定時はPlayer側設定を流用します。")]
        private DataID[] _equippedSkills;
        [SerializeField, SourceDataAddress]
        [Tooltip("戦闘開始ごとにセーブデータから装備スキルを読み直すリポジトリの Addressables キーです。")]
        private string _skillBuildRepositoryKey;
        [SerializeField, SourceDataAddress]
        [Tooltip("テスト用装備スキルIDの解決に使うスキルリポジトリの Addressables キーです。")]
        private string _skillRepositoryKey;
        [SerializeField, SourceDataAddress]
        [Tooltip("ミッションごとの装備の上書き（チュートリアルのキルコードなど）を読むミッション定義リポジトリの Addressables キーです。未設定時は上書きしません。")]
        private string _missionDefinitionRepositoryKey;

        /// <summary>
        ///     戦闘開始ごとに現在のセーブデータから装備とレベルを読み直し、共有する装備定義を更新します。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            _saveDataEquippedSkills = null;
            _skillLevels = null;

            if (!string.IsNullOrWhiteSpace(_skillRepositoryKey))
            {
                _loadedSkillRepository = await _skillRepositoryKey.LoadAssetAsync<SkillRepository>(this, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(_skillBuildRepositoryKey))
            {
                return true;
            }

            try
            {
                SkillBuildRepository skillBuildRepository =
                    await _skillBuildRepositoryKey.LoadAssetAsync<SkillBuildRepository>(this, cancellationToken);
                // リセット前のScriptableObjectキャッシュを使わず、SaveStoreの現在の装備から再構築する。
                IReadOnlyList<EquippedSkill> equippedSkills = await skillBuildRepository.LoadSkillBuild();
                _skillLevels = await skillBuildRepository.GetSkillLevelsAsync();
                cancellationToken.ThrowIfCancellationRequested();

                EquippedSkill[] savedEquipment = new EquippedSkill[equippedSkills.Count];
                for (int i = 0; i < equippedSkills.Count; i++)
                {
                    savedEquipment[i] = equippedSkills[i];
                }

                // ミッションが装備を指定している場合（チュートリアルなど）は、保存データを変えずにその装備で戦う。
                EquippedSkill[] currentEquipment = savedEquipment;
                IReadOnlyList<int> overrideSkillIds = await LoadMissionOverrideSkillIdsAsync(cancellationToken);
                if (overrideSkillIds.Count > 0)
                {
                    IReadOnlyList<EquippedSkill> overrideSkills = skillBuildRepository.CreateEquippedSkills(overrideSkillIds);
                    currentEquipment = new EquippedSkill[overrideSkills.Count];
                    for (int i = 0; i < overrideSkills.Count; i++)
                    {
                        currentEquipment[i] = overrideSkills[i];
                    }

                    // 共有する装備定義は戦闘後にアウトゲームでも使うため、終了時に保存されている装備へ戻す。
                    _equipmentToRestore = savedEquipment;
                }

                // 全ResourceLoadの後にBGM等のBuildが走るため、同じ最新構成を先に公開する。
                // 装備定義はOutGameと同様にシーン間で保持し、次の戦闘開始時にも再同期する。
                if (Partitura.TryGet(out SkillBuildDefinition buildDefinition))
                {
                    buildDefinition.UpdateEquippedSkills(currentEquipment);
                }
                else if (!Partitura.Register(new SkillBuildDefinition(currentEquipment), LifetimeEnum.Persistent))
                {
                    Debug.LogError($"[{nameof(SkillInitializer)}] 装備スキル定義を登録できませんでした。", this);
                    return false;
                }

                _saveDataEquippedSkills = ToSkillTemplates(currentEquipment);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{nameof(SkillInitializer)}] セーブデータ由来の装備スキル解決に失敗しました: {exception}", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     スキルモジュールのContainerを登録します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            _skillResultViewModel = new SkillResultViewModel();
            SkillResultView skillResultView = FindAnyObjectByType<SkillResultView>();
            if (skillResultView != null)
            {
                skillResultView.Bind(_skillResultViewModel);
            }
            else
            {
                Debug.LogWarning($"[{nameof(SkillInitializer)}] {nameof(SkillResultView)} が見つからないため、スキル結果を表示できません。", this);
            }

            _moduleContainer = new SkillModuleContainer(_skillResultViewModel);
            Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            _isRegistered = true;
            return true;
        }

        /// <summary>
        ///     他モジュールと結合してスキルを初期化します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            if (playerModuleContainer == null)
            {
                Debug.LogError($"[{nameof(SkillInitializer)}] {nameof(PlayerModuleContainer)} が見つかりません。", this);
                return false;
            }

            TargetSystemModuleContainer targetSystemContainer = ServiceLookup.GetOrNull<TargetSystemModuleContainer>();
            if (targetSystemContainer == null)
            {
                Debug.LogError($"[{nameof(SkillInitializer)}] {nameof(TargetSystemModuleContainer)} が見つかりません。", this);
                return false;
            }

            MusicSyncModuleContainer musicSyncContainer = ServiceLookup.GetOrNull<MusicSyncModuleContainer>();
            if (musicSyncContainer == null || musicSyncContainer.MusicSyncState == null || musicSyncContainer.MusicSyncService == null)
            {
                Debug.LogError($"[{nameof(SkillInitializer)}] MusicSyncモジュールが見つかりません。", this);
                return false;
            }

            _skillInputProgressUIInitializer = ServiceLookup.GetOrNull<SkillInputProgressUIInitializer>();
            if (_skillInputProgressUIInitializer == null)
            {
                Debug.LogError($"[{nameof(SkillInitializer)}] {nameof(SkillInputProgressUIInitializer)} が見つかりません。", this);
                return false;
            }

            _skillCrosshairProgressUIInitializer = ServiceLookup.GetOrNull<SkillCrosshairProgressUIInitializer>();
            _skillListUIInitializer = ServiceLookup.GetOrNull<SkillListUIInitializer>();

            SkillTemplate[] equippedSkills = ResolveEquippedSkills(playerModuleContainer.EquippedSkillIds);
            SkillResultPresenter skillResultPresenter = new SkillResultPresenter(_skillResultViewModel);
            SkillCheckService skillCheckService = new SkillCheckService();
            SkillTargetResolver targetResolver = new SkillTargetResolver(
                targetSystemContainer.TargetSystemViewModel,
                targetSystemContainer.TargetEntityRegistry,
                targetSystemContainer.TargetAreaQuery,
                playerModuleContainer.PlayerView.transform,
                playerModuleContainer.PlayerStatusBonus.AreaAttackRangeAddition);
            PlayerTargetRangeQuery targetRangeQuery = new PlayerTargetRangeQuery(
                targetSystemContainer.TargetSystemViewModel,
                playerModuleContainer.PlayerView.transform);
            TargetRadiusQuery targetRadiusQuery = new TargetRadiusQuery(
                targetSystemContainer.TargetSystemViewModel,
                targetSystemContainer.TargetEntityRegistry);
            SkillAttackController skillAttackController = new SkillAttackController(playerModuleContainer.PlayerEntity, targetResolver);
            PendingAttackEffectService pendingAttackEffectService = new PendingAttackEffectService();
            _skillHitScheduler = new SkillHitScheduler();

            // 演出とダメージの双方へ、BPMに応じた同じ再生速度倍率を適用する。
            float playbackSpeed = MusicConstants.GetPlaybackSpeed(musicSyncContainer.MusicSyncState.Bpm);
            _skillHitScheduler.SetPlaybackSpeed(playbackSpeed);
            SkillEffectExecutorResolver effectExecutorResolver = new SkillEffectExecutorResolver();
            SkillEffectExecutorFactory.RegisterDefaults(
                effectExecutorResolver,
                skillAttackController,
                pendingAttackEffectService,
                targetRangeQuery,
                targetRadiusQuery,
                _skillHitScheduler);
            SkillUseCase skillUsecase = new SkillUseCase(targetResolver, effectExecutorResolver, playerModuleContainer.PlayerEntity);

            IReadOnlyList<SkillView> skillVisuals = ResolveSkillVisuals(playerModuleContainer.SkillVisuals);
            InitializeSkillVisuals(
                skillVisuals,
                ToSkillIds(equippedSkills),
                playerModuleContainer.PlayerView.transform,
                targetSystemContainer.TargetSystemViewModel,
                playbackSpeed);

            // ポーズ中とポーズ解除のカウントダウン中は、クールダウンを進めない時計を使う。
            Func<float> getPlayTime = BattlePlayTimeProvider.Create();
            _skillController = new SkillController(musicSyncContainer.MusicSyncService, getPlayTime);
            _skillController.Initialize(BuildSkillExecutionControllers(
                equippedSkills,
                skillVisuals,
                musicSyncContainer.MusicSyncState,
                skillResultPresenter,
                skillCheckService,
                skillUsecase,
                playerModuleContainer.SkillRecoveryBeatsRate));
            _skillController.OnSkillAnimationRequested += playerModuleContainer.PlayerView.PlaySkillAnimation;

            // スキル発動中も、その拍に対応した武器を構えさせる。
            _attackWeaponView = FindAnyObjectByType<PlayerAttackWeaponView>();
            if (_attackWeaponView != null)
            {
                _skillController.OnSkillWeaponRequested += HandleSkillWeaponRequestedHandler;
            }
            else
            {
                Debug.LogWarning($"[{nameof(SkillInitializer)}] {nameof(PlayerAttackWeaponView)} が見つからないため、スキル中の武器を表示できません。", this);
            }
            _skillController.OnSkillVoiceRequested += playerModuleContainer.PlayerView.PlaySkillVoice;
            _boundPlayerView = playerModuleContainer.PlayerView;
            // 連撃の適用と状態効果の残り時間を毎フレーム進めるループを接続する。
            _skillHitController = new SkillHitController(_skillHitScheduler);
            SkillHitLoopView skillHitLoopView = FindAnyObjectByType<SkillHitLoopView>();
            if (skillHitLoopView != null)
            {
                skillHitLoopView.Initialize(
                    _skillHitController,
                    new StatusEffectTickController(
                        playerModuleContainer.PlayerEntity,
                        targetSystemContainer.TargetEntityRegistry));

                // ゲームプレイ開始通知を受けないと更新が回らないため、Directorへ登録する。
                InGamePlayDirector inGamePlayDirector = FindAnyObjectByType<InGamePlayDirector>();
                if (inGamePlayDirector != null)
                {
                    inGamePlayDirector.AddGamePlayControllable(skillHitLoopView);
                }
                else
                {
                    Debug.LogError($"[{nameof(SkillInitializer)}] {nameof(InGamePlayDirector)} が見つかりません。", this);
                }
            }
            else
            {
                Debug.LogWarning($"[{nameof(SkillInitializer)}] {nameof(SkillHitLoopView)} が見つからないため、連撃と状態効果の残り時間が進みません。", this);
            }

            _moduleContainer.SetSkillController(_skillController);
            _moduleContainer.SetPendingAttackEffectService(pendingAttackEffectService);
            return true;
        }

        /// <summary>
        ///     登録済みサービスとイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // スキルの武器・アニメーション・ボイスの要求の購読を解除する。
            if (_skillController != null && _attackWeaponView != null)
            {
                _skillController.OnSkillWeaponRequested -= HandleSkillWeaponRequestedHandler;
            }

            _attackWeaponView = null;

            if (_skillController != null && _boundPlayerView != null)
            {
                _skillController.OnSkillAnimationRequested -= _boundPlayerView.PlaySkillAnimation;
                _skillController.OnSkillVoiceRequested -= _boundPlayerView.PlaySkillVoice;
            }

            // スキルの制御を破棄し、読み込んだアセットを解放する。
            _skillHitScheduler?.Clear();
            _skillHitScheduler = null;
            _skillHitController = null;
            _boundPlayerView = null;
            _skillController?.Dispose();
            _skillController = null;
            _saveDataEquippedSkills = null;

            // ミッション中だけ差し替えた装備を、保存されている装備へ戻す。
            if (_equipmentToRestore != null
                && Partitura.TryGet(out SkillBuildDefinition skillBuildDefinition))
            {
                skillBuildDefinition.UpdateEquippedSkills(_equipmentToRestore);
            }

            _equipmentToRestore = null;
            _skillBuildRepositoryKey.ReleaseLoadedAsset(this);
            _skillRepositoryKey.ReleaseLoadedAsset(this);
            _loadedSkillRepository = null;
            _skillLevels = null;

            // 登録したコンテナを解除する。
            if (!_isRegistered)
            {
                return;
            }

            Partitura.Unregister<SkillModuleContainer>();
            _moduleContainer = null;
            _isRegistered = false;
        }

        /// <summary>
        ///     スキルで構える武器を表示します。
        /// </summary>
        /// <param name="beatType"> 構える武器を決めるBeatTypeです。 </param>
        private void HandleSkillWeaponRequestedHandler(BeatType beatType)
        {
            _attackWeaponView.Play((int)beatType);
        }

        /// <summary>
        ///     スキル演出Viewへエフェクト再生の依存を注入します。
        /// </summary>
        /// <param name="skillVisuals"> 対象のスキル演出View一覧です。 </param>
        /// <param name="skillIds"> 解決済みの装備スキルID一覧です。 </param>
        /// <param name="playerTransform"> プレイヤーのTransformです。 </param>
        /// <param name="targetSystemViewModel"> ターゲットシステムのViewModelです。 </param>
        /// <param name="playbackSpeed"> BPMに応じた再生速度倍率です。 </param>
        private void InitializeSkillVisuals(
            IReadOnlyList<SkillView> skillVisuals,
            IReadOnlyList<int> skillIds,
            Transform playerTransform,
            ITargetSystemViewModel targetSystemViewModel,
            float playbackSpeed)
        {
            if (skillVisuals == null || skillVisuals.Count == 0)
            {
                return;
            }

            // エフェクトモジュールは任意のため、未登録のシーンでもスキル自体は成立させる。
            SkillEffectModuleContainer skillEffectContainer = ServiceLookup.GetOrNull<SkillEffectModuleContainer>();
            if (skillEffectContainer == null)
            {
                Debug.LogWarning(
                    $"[{nameof(SkillInitializer)}] {nameof(SkillEffectModuleContainer)} が見つからないため、スキルエフェクトを再生しません。",
                    this);
                return;
            }

            // 実行するスキルとプールの対象がずれないよう、解決済みの装備スキルで作り直す。
            skillEffectContainer.Prewarm(skillIds);

            // 武器へエフェクトを取り付けられるよう、プレイヤーの武器表示Viewを供給元にする。
            PlayerAttackWeaponView weaponView = FindAnyObjectByType<PlayerAttackWeaponView>();
            if (weaponView == null)
            {
                Debug.LogWarning($"[{nameof(SkillInitializer)}] {nameof(PlayerAttackWeaponView)} が見つからないため、スキル演出で武器の位置を使えません。", this);
            }

            ISkillEffectWeaponSource weaponSource = weaponView;
            SkillEffectContextFactory contextFactory = new SkillEffectContextFactory(
                playerTransform,
                targetSystemViewModel,
                playbackSpeed,
                weaponSource);
            for (int i = 0; i < skillVisuals.Count; i++)
            {
                skillVisuals[i]?.Initialize(skillEffectContainer.SkillEffectPlayer, contextFactory);
            }
        }

        /// <summary>
        ///     装備中スキル一覧から数値IDの配列を作ります。
        /// </summary>
        /// <param name="equippedSkills"> 解決済みの装備スキル一覧です。 </param>
        /// <returns> 装備スキルのID一覧です。 </returns>
        private static int[] ToSkillIds(IReadOnlyList<SkillTemplate> equippedSkills)
        {
            if (equippedSkills == null || equippedSkills.Count == 0)
            {
                return Array.Empty<int>();
            }

            List<int> skillIds = new List<int>(equippedSkills.Count);
            for (int i = 0; i < equippedSkills.Count; i++)
            {
                if (equippedSkills[i] == null)
                {
                    continue;
                }

                skillIds.Add(equippedSkills[i].Id.Value);
            }

            return skillIds.ToArray();
        }

        /// <summary>
        ///     装備中スキルの実行Controller一覧を構築します。
        /// </summary>
        private SkillExecutionController[] BuildSkillExecutionControllers(
            IReadOnlyList<SkillTemplate> equippedSkills,
            IReadOnlyList<SkillView> skillVisuals,
            MusicSyncState musicSyncState,
            SkillResultPresenter skillResultPresenter,
            SkillCheckService checkService,
            SkillUseCase skillUsecase,
            float recoveryBeatsRate)
        {
            if (equippedSkills == null || equippedSkills.Count == 0)
            {
                return Array.Empty<SkillExecutionController>();
            }

            List<SkillExecutionController> executionControllers = new List<SkillExecutionController>(equippedSkills.Count);
            for (int i = 0; i < equippedSkills.Count; i++)
            {
                SkillTemplate skillTemplate = equippedSkills[i];
                if (skillTemplate == null)
                {
                    continue;
                }

                int currentLevel = _skillLevels != null && _skillLevels.TryGetValue(skillTemplate.Id.Value, out int savedLevel)
                    ? savedLevel
                    : skillTemplate.Level.Value;
                // 成長ステップの編集でMaxLevelが下がった場合に備え、セーブ済みレベルを現在の上限内へ収める。
                currentLevel = Math.Min(currentLevel, skillTemplate.MaxLevel);
                SkillDefinition definition = skillTemplate.ToSkillDefinition(musicSyncState.Bpm, currentLevel);
                SkillView view = FindSkillView(skillVisuals, definition.Id.Value);
                if (view == null)
                {
                    continue;
                }

                SkillCooldownState cooldownState = new SkillCooldownState(definition);
                SkillRhythmState rhythmState = new SkillRhythmState(definition.SkillPattern.Signatures.Length * 2);
                SkillInputProgressController progressController = BuildSkillProgressModules(definition, skillTemplate.Icon);
                SkillExecutionController executionController = new SkillExecutionController(
                    skillResultPresenter,
                    progressController,
                    cooldownState,
                    skillUsecase,
                    checkService,
                    view,
                    definition,
                    rhythmState,
                    recoveryBeatsRate);
                executionControllers.Add(executionController);
            }

            return executionControllers.ToArray();
        }

        /// <summary>
        ///     装備中1スキル分の入力進捗UIモジュール一式を構築する。
        /// </summary>
        /// <param name="definition"> 対象のスキル定義です。 </param>
        /// <param name="skillIcon"> 対象のスキルアイコンです。未設定の場合はnull。 </param>
        /// <returns> 構築した入力進捗Controllerです。 </returns>
        private SkillInputProgressController BuildSkillProgressModules(SkillDefinition definition, Sprite skillIcon)
        {
            ISkillInputProgressRowView rowView = _skillInputProgressUIInitializer.CreateInputProgressRow(definition, skillIcon);

            ISkillCrosshairProgressView crosshairView = null;
            SkillCrosshairProgressController crosshairController = null;
            if (_skillCrosshairProgressUIInitializer != null)
            {
                crosshairView = _skillCrosshairProgressUIInitializer.CreateCrosshairProgressView(definition);
                crosshairController = _skillCrosshairProgressUIInitializer.Controller;
            }

            ISkillInputProgressRowView listRowView = _skillListUIInitializer != null
                ? _skillListUIInitializer.CreateSkillListRow(definition, skillIcon)
                : null;

            SkillInputProgressPresenter presenter = new SkillInputProgressPresenter(
                rowView,
                crosshairView,
                crosshairController,
                _skillInputProgressUIInitializer.GuideProgressController,
                listRowView);
            SkillInputProgressState state = new SkillInputProgressState(definition);
            return new SkillInputProgressController(
                state,
                presenter,
                definition.JustBonus,
                definition.SkillPattern.Signatures.Length);
        }

        /// <summary>
        ///     装備中スキル一覧を解決します。
        /// </summary>
        private SkillTemplate[] ResolveEquippedSkills(IReadOnlyList<SkillId> playerEquippedSkillIds)
        {
            // 空配列も正常な保存済み構成として扱い、以前の装備やテスト用設定へ戻さない。
            if (_saveDataEquippedSkills != null)
            {
                return _saveDataEquippedSkills;
            }

            if (Partitura.TryGet(out SkillBuildDefinition buildDefinition) &&
                buildDefinition.EquippedSkills != null &&
                buildDefinition.EquippedSkills.Count > 0)
            {
                List<SkillTemplate> buildSkills = new List<SkillTemplate>(buildDefinition.EquippedSkills.Count);
                for (int i = 0; i < buildDefinition.EquippedSkills.Count; i++)
                {
                    EquippedSkill equippedSkill = buildDefinition.EquippedSkills[i];
                    if (!equippedSkill.HasSkill)
                    {
                        continue;
                    }

                    buildSkills.Add(equippedSkill.SkillTemplate);
                }

                if (buildSkills.Count > 0)
                {
                    return buildSkills.ToArray();
                }
            }

            IReadOnlyList<SkillId> fallbackIds = ConvertToSkillIds(_equippedSkills);
            if ((fallbackIds == null || fallbackIds.Count == 0) && playerEquippedSkillIds != null)
            {
                fallbackIds = playerEquippedSkillIds;
            }

            if (fallbackIds == null || fallbackIds.Count == 0 || _loadedSkillRepository == null)
            {
                return Array.Empty<SkillTemplate>();
            }

            List<SkillTemplate> templates = new List<SkillTemplate>(fallbackIds.Count);
            for (int i = 0; i < fallbackIds.Count; i++)
            {
                if (_loadedSkillRepository.TryGetSkill(fallbackIds[i], out SkillTemplate template))
                {
                    templates.Add(template);
                }
            }

            return templates.ToArray();
        }

        /// <summary>
        ///     DataID配列をSkillId配列へ変換します。
        /// </summary>
        /// <param name="dataIds"> 変換元のDataID配列です。 </param>
        /// <returns> 変換後のSkillId配列です。 </returns>
        private static SkillId[] ConvertToSkillIds(DataID[] dataIds)
        {
            if (dataIds == null || dataIds.Length == 0)
            {
                return Array.Empty<SkillId>();
            }

            List<SkillId> ids = new List<SkillId>(dataIds.Length);
            for (int i = 0; i < dataIds.Length; i++)
            {
                if (dataIds[i].Id == 0)
                {
                    continue;
                }

                ids.Add(new SkillId(dataIds[i].Id));
            }

            return ids.ToArray();
        }

        /// <summary>
        ///     選択中のミッションが指定する装備スキルID一覧を読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 装備スキルID一覧です。指定が無い場合は空です。 </returns>
        private async UniTask<IReadOnlyList<int>> LoadMissionOverrideSkillIdsAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_missionDefinitionRepositoryKey)
                || !Partitura.TryGet(out SelectedMissionState selectedMissionState)
                || !selectedMissionState.HasSelectedMission)
            {
                return Array.Empty<int>();
            }

            MissionDefinitionRepository missionDefinitionRepository =
                await _missionDefinitionRepositoryKey.LoadAssetAsync<MissionDefinitionRepository>(this, cancellationToken);
            try
            {
                return missionDefinitionRepository != null
                    && missionDefinitionRepository.TryGetAsset(selectedMissionState.CurrentMissionId, out MissionDefinitionAsset missionAsset)
                        ? missionAsset.GetOverrideEquippedSkillIds()
                        : Array.Empty<int>();
            }
            finally
            {
                _missionDefinitionRepositoryKey.ReleaseLoadedAsset(this);
            }
        }

        /// <summary>
        ///     セーブデータから取得した装備スキル一覧を SkillTemplate の配列へ変換します。
        /// </summary>
        /// <param name="equippedSkills"> 変換元の装備スキル一覧です。 </param>
        /// <returns> 変換後の SkillTemplate 配列です。 </returns>
        private static SkillTemplate[] ToSkillTemplates(IReadOnlyList<EquippedSkill> equippedSkills)
        {
            if (equippedSkills == null || equippedSkills.Count == 0)
            {
                return Array.Empty<SkillTemplate>();
            }

            List<SkillTemplate> templates = new List<SkillTemplate>(equippedSkills.Count);
            for (int i = 0; i < equippedSkills.Count; i++)
            {
                if (!equippedSkills[i].HasSkill)
                {
                    continue;
                }

                templates.Add(equippedSkills[i].SkillTemplate);
            }

            return templates.ToArray();
        }

        /// <summary>
        ///     使用するスキル演出View一覧を解決します。
        /// </summary>
        private IReadOnlyList<SkillView> ResolveSkillVisuals(IReadOnlyList<SkillView> playerSkillVisuals)
        {
            if (_skillVisuals != null && _skillVisuals.Length > 0)
            {
                return _skillVisuals;
            }

            return playerSkillVisuals ?? Array.Empty<SkillView>();
        }

        /// <summary>
        ///     スキルIDに対応する演出Viewを検索します。
        /// </summary>
        private SkillView FindSkillView(IReadOnlyList<SkillView> skillVisuals, int skillId)
        {
            if (skillVisuals == null)
            {
                return null;
            }

            for (int i = 0; i < skillVisuals.Count; i++)
            {
                if (skillVisuals[i] != null && skillVisuals[i].Id == skillId)
                {
                    return skillVisuals[i];
                }
            }

            return null;
        }

        private SkillInputProgressUIInitializer _skillInputProgressUIInitializer;
        private SkillCrosshairProgressUIInitializer _skillCrosshairProgressUIInitializer;
        private SkillListUIInitializer _skillListUIInitializer;
        private PlayerAttackWeaponView _attackWeaponView;
        private SkillHitScheduler _skillHitScheduler;
        private SkillHitController _skillHitController;
        private SkillController _skillController;
        private SkillResultViewModel _skillResultViewModel;
        private SkillModuleContainer _moduleContainer;
        private PlayerView _boundPlayerView;
        private bool _isRegistered;
        private SkillTemplate[] _saveDataEquippedSkills;
        private EquippedSkill[] _equipmentToRestore;
        private SkillRepository _loadedSkillRepository;
        private IReadOnlyDictionary<int, int> _skillLevels;
    }
}
