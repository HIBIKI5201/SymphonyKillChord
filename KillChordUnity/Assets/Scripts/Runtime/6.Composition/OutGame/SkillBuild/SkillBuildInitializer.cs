using KillChord.Runtime.Adaptor.OutGame.Audio;
using KillChord.Runtime.Adaptor.OutGame.Skill;
using KillChord.Runtime.Adaptor.OutGame.SkillBuild;
using KillChord.Runtime.Application.OutGame.SkillBuild;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.OutGame.Audio;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.OutGame.SkillBuild;
using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.InfraStructure;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.OutGame.Skill;
using KillChord.Runtime.InfraStructure.OutGame.SkillBuild;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.InGame.Skill;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.SkillBuild;
using KillChord.Runtime.View.Persistent.Localization;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using KillChord.Runtime.Domain.OutGame.SkillTree.Entity;
using KillChord.Runtime.View.InGame.Skill.SkillUI;

namespace KillChord.Runtime.Composition.OutGame.SkillBuild
{
    /// <summary>
    ///     改造画面の依存解決と初期化を行うクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/SkillBuild/SkillBuildInitializer")]
    public sealed class SkillBuildInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SkillBuildInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 130;

        private const string SKILL_BUILD_CONTAINER_NAME = "SkillBuildContainer";

        [SerializeField]
        [Tooltip("UI Document コンポーネント。")]
        private UIDocument _uiDocument;

        [SerializeField, SourceDataAddress]
        [Tooltip("セーブデータから入手済みスキルを取得するリポジトリの Addressables キーです。")]
        private string _ownedSkillRepositoryKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("セーブデータから装備済みスキルを取得するリポジトリの Addressables キーです。")]
        private string _skillBuildRepositoryKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("全スキルデータを取得する SkillRepository の Addressables キーです。未開放スキルの一覧表示に使用します。")]
        private string _skillRepositoryKey = "OutGameSkillRepository";

        [SerializeField, SourceDataAddress]
        [Tooltip("スキルジャンルアイコンカタログの Addressables キーです。読み込みに失敗してもアイコンなしで続行します。")]
        private string _skillGenreIconCatalogKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("発動コマンドの拍子ごとの色設定(SkillInputProgressUIConfig)の Addressables キーです。読み込みに失敗しても既定色で続行します。")]
        private string _skillInputProgressUIConfigKey;

        [SerializeField]
        [Tooltip("スキル要素のテンプレート UXML（Skill.uxml）です。")]
        private VisualTreeAsset _skillElementTemplate;

        [SerializeField]
        [Tooltip("発動コマンド表示に使う正六角形スプライト（Assets/Arts/UI/UI_hexagon.png）です。")]
        private Sprite _comboHexIcon;

        private SkillBuildScreenView _skillBuildScreenView;
        private SkillBuildViewModel _skillBuildViewModel;
        private SkillBuildController _skillBuildController;
        private SkillBuildDefinition _skillBuildDefinition;
        private SkillBuildPresenter _skillBuildPresenter;
        private OutGameUIEvent _outGameUIEvent;
        private LanguageChangeNotifier _languageChangeNotifier;
        private SkillElementDragAndDropSetup _skillElementDragAndDropSetup;
        private SkillElementControllerEquipController _skillElementControllerEquipController;
        private OwnedSkillRepository _loadedOwnedSkillRepository;
        private SkillBuildRepository _loadedSkillBuildRepository;
        private SkillRepository _loadedSkillRepository;
        private SkillGenreIconCatalogAsset _loadedSkillGenreIconCatalog;
        private Dictionary<SkillType, Sprite> _skillGenreIcons;
        private SkillInputProgressUIConfig _loadedSkillInputProgressUIConfig;
        private Dictionary<int, Color> _skillBeatColors;
        private IReadOnlyList<EquippedSkill> _loadedEquippedSkills;
        private SkillTemplate[] _loadedOwnedSkillTemplates;
        private IReadOnlyCollection<SkillTemplate> _loadedAllSkillTemplates;
        private int _loadedOwnedPoints;
        private IReadOnlyDictionary<int, int> _loadedSkillLevels;
        private bool _isInitialized;
        private bool _isSubscribed;
        private int _refreshGeneration;

        /// <summary>
        ///     非同期のリソースロードを行います。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            // 初期化の中断とこのモジュールの破棄の、どちらでもロードを止める。
            using CancellationTokenSource linkedCts = CreateLinkedCancellationTokenSource(cancellationToken);
            CancellationToken loadToken = linkedCts.Token;

            // 入手済みスキルとスキルビルドのリポジトリを読み込む。
            _loadedOwnedSkillRepository = await _ownedSkillRepositoryKey.LoadAssetAsync<OwnedSkillRepository>(this, loadToken);
            _loadedSkillBuildRepository = await _skillBuildRepositoryKey.LoadAssetAsync<SkillBuildRepository>(this, loadToken);

            if (!ValidateLoadedRepositories())
            {
                return false;
            }

            // 無くても続行できるアセットは、読み込めなかった場合に警告だけ出す。
            try
            {
                _loadedSkillRepository =
                    await _skillRepositoryKey.LoadAssetAsync<SkillRepository>(this, loadToken);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning(
                    $"[{nameof(SkillBuildInitializer)}] SkillRepositoryの読み込みに失敗しました。未開放スキル一覧なしで続行します。{ex.Message}",
                    this);
                _loadedSkillRepository = null;
            }

            try
            {
                _loadedSkillGenreIconCatalog =
                    await _skillGenreIconCatalogKey.LoadAssetAsync<SkillGenreIconCatalogAsset>(this, loadToken);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning(
                    $"[{nameof(SkillBuildInitializer)}] SkillGenreIconCatalogAssetの読み込みに失敗しました。ジャンルアイコンなしで続行します。{ex.Message}",
                    this);
                _loadedSkillGenreIconCatalog = null;
            }

            try
            {
                _loadedSkillInputProgressUIConfig =
                    await _skillInputProgressUIConfigKey.LoadAssetAsync<SkillInputProgressUIConfig>(this, loadToken);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning(
                    $"[{nameof(SkillBuildInitializer)}] SkillInputProgressUIConfigの読み込みに失敗しました。既定色で続行します。{ex.Message}",
                    this);
                _loadedSkillInputProgressUIConfig = null;
            }

            // アイコンと色の対応表を作る。
            BuildSkillGenreIconMap();
            BuildSkillBeatColorMap();

            // 装備中・入手済み・全スキル・ポイント・スキルレベルを読み込む。
            _loadedEquippedSkills = await GetEquippedSkillsAsync();
            IReadOnlyList<EquippedSkill> ownedSkills = await GetOwnedSkillsAsync();
            _loadedOwnedSkillTemplates = BuildOwnedSkills(ownedSkills);
            _loadedAllSkillTemplates = BuildAllSkills();
            _loadedOwnedPoints = await GetOwnedPointsAsync();
            _loadedSkillLevels = await _loadedSkillBuildRepository.GetSkillLevelsAsync();

            return _loadedEquippedSkills != null && _loadedOwnedSkillTemplates != null;
        }

        /// <summary>
        ///     システムを構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            return Initialize();
        }

        /// <summary>
        ///     他モジュールとの結合を行います。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            Subscribe();
            return _isInitialized;
        }

        /// <summary>
        ///     登録済みサービスやイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            _refreshGeneration++;

            // 購読と生成したコンポーネントを破棄する。
            Unsubscribe();
            DisposeComponents();

            // 読み込んだアセットを解放し、参照を消す。
            _ownedSkillRepositoryKey.ReleaseLoadedAsset(this);
            _skillBuildRepositoryKey.ReleaseLoadedAsset(this);
            _skillRepositoryKey.ReleaseLoadedAsset(this);
            _skillGenreIconCatalogKey.ReleaseLoadedAsset(this);
            _skillInputProgressUIConfigKey.ReleaseLoadedAsset(this);
            _loadedOwnedSkillRepository = null;
            _loadedSkillBuildRepository = null;
            _loadedSkillRepository = null;
            _loadedSkillGenreIconCatalog = null;
            _skillGenreIcons = null;
            _loadedSkillInputProgressUIConfig = null;
            _skillBeatColors = null;
            _loadedEquippedSkills = null;
            _loadedOwnedSkillTemplates = null;
            _loadedAllSkillTemplates = null;
            _loadedOwnedPoints = 0;
            _outGameUIEvent = null;
            _isInitialized = false;
            _isSubscribed = false;
        }

        /// <summary>
        ///     スキル編成機能の依存解決を行います。
        /// </summary>
        /// <returns> 初期化に成功した場合はtrue。 </returns>
        private bool Initialize()
        {
            if (_uiDocument == null)
            {
                Debug.LogError($"[{nameof(SkillBuildInitializer)}] UIDocument が設定されていません。", this);
                return false;
            }

            if (_skillElementTemplate == null)
            {
                Debug.LogError($"[{nameof(SkillBuildInitializer)}] SkillElementTemplate が設定されていません。", this);
                return false;
            }

            _outGameUIEvent = ServiceLookup.GetOrNull<OutGameUIEvent>();
            if (_outGameUIEvent == null)
            {
                Debug.LogError($"[{nameof(SkillBuildInitializer)}] OutGameUIEvent が取得できませんでした。", this);
                return false;
            }

            Partitura.TryGet(
                out OutGameUISoundEffectModuleContainer soundEffectContainer);
            IUISoundEffectCommand soundEffectCommand = soundEffectContainer?.Command;

            if (!Partitura.TryGet(out _skillBuildScreenView))
            {
                _skillBuildScreenView = CreateSkillBuildScreenView();
                if (_skillBuildScreenView == null)
                {
                    Debug.LogError($"[{nameof(SkillBuildInitializer)}] SkillBuildScreenView が取得できませんでした。", this);
                    return false;
                }
            }

            int baseSlotCount = SkillBuildDefinition.INITIAL_SLOT_COUNT + ResolveSkillSlotBonus();
            if (!Partitura.TryGet(out _skillBuildDefinition))
            {
                _skillBuildDefinition = new SkillBuildDefinition(ToArray(_loadedEquippedSkills));
                _skillBuildDefinition.EnsureSlotCount(baseSlotCount);
                Partitura.Register(_skillBuildDefinition, LifetimeEnum.Persistent);
            }
            else
            {
                _skillBuildDefinition.EnsureSlotCount(
                    _loadedEquippedSkills.Count > baseSlotCount
                        ? _loadedEquippedSkills.Count
                        : baseSlotCount);
            }

            SkillBuildUseCase skillBuildUseCase =
                new(_skillBuildDefinition, _loadedSkillBuildRepository);
            _skillBuildController = new(skillBuildUseCase, _loadedOwnedSkillTemplates);
            _skillBuildViewModel = new(_skillBuildController);
            UiCommonTextProvider uiTextProvider = new UiCommonTextProvider();
            SkillEffectDescriptionFormatter skillEffectDescriptionFormatter =
                new SkillEffectDescriptionFormatter(uiTextProvider);
            SkillDisplayTextFormatter textFormatter =
                new SkillDisplayTextFormatter(
                    skillEffectDescriptionFormatter, _skillBeatColors, uiTextProvider, new MasterTextProvider());
            _skillBuildPresenter = new(_skillBuildViewModel, textFormatter, _skillGenreIcons);

            _skillElementDragAndDropSetup = new SkillElementDragAndDropSetup(
                _uiDocument,
                _skillBuildViewModel,
                soundEffectCommand);
            _skillElementControllerEquipController = new SkillElementControllerEquipController(
                _uiDocument,
                _skillBuildViewModel,
                soundEffectCommand);

            // 動的に生成されるスキル要素へ、マウスとコントローラーの両方の操作を設定する。
            void SetupSkillElement(VisualElement element)
            {
                _skillElementDragAndDropSetup.SetupDraggable(element);
                _skillElementControllerEquipController.SetupSkillElement(element);
            }

            _skillBuildScreenView.InitializeSkillList(
                _skillElementTemplate,
                SetupSkillElement,
                soundEffectCommand);
            _skillBuildScreenView.Bind(_skillBuildViewModel);
            _skillBuildScreenView.OnSkillListRefreshed += HandleSkillListRefreshedHandler;
            _skillBuildPresenter.Push(
                _skillBuildDefinition.EquippedSkills,
                _loadedOwnedSkillTemplates,
                _loadedAllSkillTemplates,
                _loadedOwnedPoints,
                _loadedSkillLevels);

            _isInitialized = true;
            return true;
        }

        /// <summary>
        ///     ロード済みリポジトリの妥当性を検証します。
        /// </summary>
        /// <returns> 有効な場合はtrue。 </returns>
        private bool ValidateLoadedRepositories()
        {
            if (_loadedSkillBuildRepository == null)
            {
                Debug.LogError($"[{nameof(SkillBuildInitializer)}] SkillBuildRepository が設定されていません。", this);
                return false;
            }

            if (_loadedOwnedSkillRepository == null)
            {
                Debug.LogError($"[{nameof(SkillBuildInitializer)}] OwnedSkillRepository が設定されていません。", this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     初期表示用の入手済みスキル一覧を構築します。
        /// </summary>
        /// <param name="ownedSkills"> 現在所持しているスキル一覧。 </param>
        /// <returns> 入手済みスキル一覧です。 </returns>
        private SkillTemplate[] BuildOwnedSkills(IReadOnlyList<EquippedSkill> ownedSkills)
        {
            SkillTemplate[] result = new SkillTemplate[ownedSkills.Count];

            for (int i = 0; i < ownedSkills.Count; i++)
            {
                result[i] = ownedSkills[i].SkillTemplate;
            }

            return result;
        }

        /// <summary>
        ///     全スキル一覧(未開放を含む)を構築します。
        /// </summary>
        /// <returns> 全スキル一覧です。読み込み失敗時は空。 </returns>
        private IReadOnlyCollection<SkillTemplate> BuildAllSkills()
        {
            if (_loadedSkillRepository == null)
            {
                return System.Array.Empty<SkillTemplate>();
            }

            return _loadedSkillRepository.GetAllSkills();
        }

        /// <summary>
        ///     スキルジャンルとアイコンの対応表を構築します。
        /// </summary>
        private void BuildSkillGenreIconMap()
        {
            _skillGenreIcons = new Dictionary<SkillType, Sprite>();
            if (_loadedSkillGenreIconCatalog == null)
            {
                return;
            }

            foreach (SkillGenreIconCatalogEntry entry in _loadedSkillGenreIconCatalog.Entries)
            {
                if (entry.Icon != null)
                {
                    _skillGenreIcons[entry.Genre] = entry.Icon;
                }
            }
        }

        /// <summary>
        ///     発動コマンドの拍子(BeatType)と色の対応表を構築します。
        ///     実際のインゲーム入力進行UIと同じ色設定(SkillInputProgressUIConfig)を流用します。
        /// </summary>
        private void BuildSkillBeatColorMap()
        {
            _skillBeatColors = new Dictionary<int, Color>();
            if (_loadedSkillInputProgressUIConfig == null)
            {
                return;
            }

            SkillInputProgressViewSetting viewSetting = _loadedSkillInputProgressUIConfig.Create();
            foreach (BeatType beatType in Enum.GetValues(typeof(BeatType)))
            {
                try
                {
                    SkillBeatVisualSetting setting = viewSetting.GetSetting((int)beatType);
                    _skillBeatColors[(int)beatType] = setting.NormalColor;
                }
                catch (InvalidOperationException)
                {
                    // 該当する拍子の設定が存在しない場合はスキップする。
                }
            }
        }

        /// <summary>
        ///     入手済みスキル一覧を取得します。
        /// </summary>
        /// <returns> 入手済みスキル一覧です。 </returns>
        private async ValueTask<IReadOnlyList<EquippedSkill>> GetOwnedSkillsAsync()
        {
            return await _loadedOwnedSkillRepository.LoadOwnedSkillsAsync();
        }

        /// <summary>
        ///     装備済みスキル一覧を取得します。
        /// </summary>
        /// <returns> 装備済みスキル一覧です。 </returns>
        private async ValueTask<IReadOnlyList<EquippedSkill>> GetEquippedSkillsAsync()
        {
            return await _loadedSkillBuildRepository.GetEquippedSkills();
        }

        /// <summary>
        ///     所持ポイントを取得します。
        ///     <para> スキルのレベルアップに使用できるポイントです。 </para>
        /// </summary>
        /// <returns> 現在の所持ポイントです。 </returns>
        private async ValueTask<int> GetOwnedPointsAsync()
        {
            SaveData saveData = SaveDataManuscript.IsLoaded()
                ? SaveDataManuscript.Get()
                : await SaveDataManuscript.LoadAsync(destroyCancellationToken);
            return saveData.ResourceInventory.GetAmount(GameResourceIds.SkillLevelupPoint);
        }

        /// <summary>
        ///     入手済みスキル一覧を再取得して画面へ反映します。
        /// </summary>
        /// <param name="resetsDetailToDefault"> 更新後に装備スロット1を既定表示する場合は true。 </param>
        private async UniTask RefreshOwnedSkillsAsync(bool resetsDetailToDefault)
        {
            try
            {
                int generation = ++_refreshGeneration;

                // 最新の入手済みスキル・装備・ポイント・スキルレベルを読み込む。
                IReadOnlyList<EquippedSkill> ownedSkills = await GetOwnedSkillsAsync();
                IReadOnlyList<EquippedSkill> equippedSkills = await _loadedSkillBuildRepository.LoadSkillBuild();
                int ownedPoints = await GetOwnedPointsAsync();
                IReadOnlyDictionary<int, int> skillLevels = await _loadedSkillBuildRepository.GetSkillLevelsAsync();

                // 新しい再取得が開始済み、または終了済みなら古い結果を捨てる。
                if (generation != _refreshGeneration || !_isInitialized)
                {
                    return;
                }

                _loadedSkillLevels = skillLevels;
                SkillTemplate[] ownedSkillData = BuildOwnedSkills(ownedSkills);
                if (_skillBuildDefinition == null)
                {
                    Debug.LogError($"[{nameof(SkillBuildInitializer)}] SkillBuildDefinition が null です。", this);
                    return;
                }

                // 装備と入手済みスキルを反映し、表示を更新する。
                _skillBuildDefinition.UpdateEquippedSkills(ToArray(equippedSkills));
                _skillBuildDefinition.EnsureSlotCount(
                    SkillBuildDefinition.INITIAL_SLOT_COUNT + ResolveSkillSlotBonus());
                _skillBuildController?.UpdateOwnedSkills(ownedSkillData);
                _skillBuildPresenter?.Push(
                    _skillBuildDefinition.EquippedSkills,
                    ownedSkillData,
                    _loadedAllSkillTemplates,
                    ownedPoints,
                    _loadedSkillLevels);
                if (resetsDetailToDefault)
                {
                    _skillBuildViewModel?.ResetDetailToDefault();
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[{nameof(SkillBuildInitializer)}] 入手済みスキル一覧の更新に失敗しました: {exception}", this);
            }
        }

        /// <summary>
        ///     読み取り専用一覧を配列へ変換します。
        /// </summary>
        /// <param name="equippedSkills"> 変換元のスキル一覧。 </param>
        /// <returns> 配列化したスキル一覧です。 </returns>
        private EquippedSkill[] ToArray(IReadOnlyList<EquippedSkill> equippedSkills)
        {
            EquippedSkill[] result = new EquippedSkill[equippedSkills.Count];

            for (int i = 0; i < equippedSkills.Count; i++)
            {
                result[i] = equippedSkills[i];
            }

            return result;
        }

        /// <summary>
        ///     改造画面の View をその場で生成します。
        /// </summary>
        /// <returns> 生成した View。生成できない場合は null です。 </returns>
        private SkillBuildScreenView CreateSkillBuildScreenView()
        {
            VisualElement skillBuildRoot = _uiDocument.rootVisualElement.Q<VisualElement>(SKILL_BUILD_CONTAINER_NAME);
            if (skillBuildRoot == null)
            {
                return null;
            }

            return new SkillBuildScreenView(skillBuildRoot, _outGameUIEvent, _comboHexIcon);
        }

        /// <summary>
        ///     生成したコンポーネントを解放します。
        /// </summary>
        private void DisposeComponents()
        {
            _skillBuildController = null;

            if (_skillBuildScreenView != null)
            {
                _skillBuildScreenView.OnSkillListRefreshed -= HandleSkillListRefreshedHandler;
                _skillBuildScreenView.Unbind();
                _skillBuildScreenView = null;
            }

            _skillBuildViewModel?.Dispose();
            _skillBuildViewModel = null;
            _skillBuildPresenter = null;
            _skillElementDragAndDropSetup = null;
            _skillElementControllerEquipController?.Dispose();
            _skillElementControllerEquipController = null;
        }

        /// <summary>
        ///     イベントを購読します。
        /// </summary>
        private void Subscribe()
        {
            if (!_isInitialized || _outGameUIEvent == null || _isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnOwnedSkillChanged += HandleOwnedSkillChangedHandler;
            _outGameUIEvent.OnShownSkillBuildScreen += HandleShownSkillBuildScreenHandler;
            _outGameUIEvent.OnSkillLevelUp += HandleSkillLevelUpHandler;
            _languageChangeNotifier = new LanguageChangeNotifier(HandleLanguageChangedHandler);
            _isSubscribed = true;
        }

        /// <summary>
        ///     イベント購読を解除します。
        /// </summary>
        private void Unsubscribe()
        {
            if (_outGameUIEvent == null || !_isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnOwnedSkillChanged -= HandleOwnedSkillChangedHandler;
            _outGameUIEvent.OnShownSkillBuildScreen -= HandleShownSkillBuildScreenHandler;
            _outGameUIEvent.OnSkillLevelUp -= HandleSkillLevelUpHandler;
            _languageChangeNotifier?.Dispose();
            _languageChangeNotifier = null;
            _isSubscribed = false;
        }

        /// <summary>
        ///     入手済みスキル更新イベントを処理します。
        /// </summary>
        private void HandleOwnedSkillChangedHandler()
        {
            _skillBuildDefinition?.EnsureSlotCount(
                SkillBuildDefinition.INITIAL_SLOT_COUNT + ResolveSkillSlotBonus());
            _ = RefreshOwnedSkillsAsync(false);
        }

        /// <summary>
        ///     スキル一覧の再構築を処理します。
        ///     カード要素が作り直されてフォーカスが失われていた場合、選択中スキルへ戻します。
        /// </summary>
        private void HandleSkillListRefreshedHandler()
        {
            _skillElementControllerEquipController?.RestoreFocusIfLost();
        }

        /// <summary>
        ///     改造画面表示イベントを処理します。
        /// </summary>
        private void HandleShownSkillBuildScreenHandler()
        {
            _skillElementControllerEquipController?.ClearCarry();
            _ = RefreshOwnedSkillsAsync(true);
        }

        /// <summary>
        ///     言語の変更を処理します。
        ///     改造画面を開いたまま設定で言語を変えたときに、スキルの文を新しい言語で作り直します。
        ///     編集中の未保存の装備と、表示中のスキルは変えません。
        /// </summary>
        private void HandleLanguageChangedHandler()
        {
            _ = RefreshOwnedSkillsAsync(false);
        }

        /// <summary>
        ///     スキル強化(レベルアップ)イベントを処理します。
        ///     表示中のスキルを対象に、レベルアップの実処理を実行してから画面を再取得します。
        /// </summary>
        private async void HandleSkillLevelUpHandler()
        {
            try
            {
                SkillViewData? displayedSkill = _skillBuildViewModel?.DisplayedSkill.CurrentValue;
                if (displayedSkill == null || _skillBuildController == null)
                {
                    return;
                }

                bool succeeded = await _skillBuildController.LevelUpAsync(displayedSkill.Value.SkillId);
                if (succeeded)
                {
                    _ = RefreshOwnedSkillsAsync(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        ///     スキルツリーで解放済みの「編成枠を増やすノード」の件数を取得します。
        /// </summary>
        /// <returns> 未登録の場合は0。 </returns>
        private int ResolveSkillSlotBonus()
        {
            return Partitura.TryGet(out SkillTreeStatusEntity skillTreeStatus)
                ? skillTreeStatus.SkillSlotBonus
                : 0;
        }
    }
}
