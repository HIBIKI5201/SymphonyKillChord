using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.OutGame.SkillTree.Entity;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Addressables;
using KillChord.Runtime.InfraStructure.InGame.Character;
using KillChord.Runtime.InfraStructure.OutGame.Skill;
using KillChord.Runtime.InfraStructure.OutGame.SkillTree;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.View.InGame.Skill.SkillUI;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace KillChord.Runtime.Composition.OutGame.SkillTree
{
    /// <summary>
    ///     スキルツリーを初期化するクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/SkillTree/SkillTreeInitializer")]
    public sealed class SkillTreeInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SkillTreeInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 120;

        [SerializeField]
        [Tooltip("スキルツリー画面のUIDocumentです。")]
        private UIDocument _uiDocument;

        [SerializeField, Tooltip("表示するプレイヤーの基礎ステータス定義です。")]
        private CharacterDefinitionAsset _playerData;

        [SerializeField, SourceDataAddress]
        [Tooltip("スキルノード定義リポジトリの Addressables キーです。")]
        private string _skillNodeDataRepoKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("スキルノード接続定義リポジトリの Addressables キーです。")]
        private string _skillNodeBindRepoKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("スキルツリー段階定義リポジトリの Addressables キーです。")]
        private string _skillNodePhaseBindRepoKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("ステータスボーナス効果アイコンカタログの Addressables キーです。読み込みに失敗してもアイコンなしで続行します。")]
        private string _statusBonusEffectIconCatalogKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("ノードが解放するスキルの名前解決に使う SkillRepository の Addressables キーです。読み込みに失敗しても名前なしで続行します。")]
        private string _skillRepositoryKey = "OutGameSkillRepository";

        [SerializeField, SourceDataAddress]
        [Tooltip("スキルジャンルアイコンカタログの Addressables キーです。読み込みに失敗してもアイコンなしで続行します。")]
        private string _skillGenreIconCatalogKey;

        [SerializeField, SourceDataAddress]
        [Tooltip("発動コマンドの拍子ごとの色設定(SkillInputProgressUIConfig)の Addressables キーです。読み込みに失敗しても既定色で続行します。")]
        private string _skillInputProgressUIConfigKey;

        [SerializeField]
        [Tooltip("スキルプレビュー動画を再生する VideoPlayer です。")]
        private VideoPlayer _videoPlayer;

        [SerializeField]
        [Tooltip("発動コマンド表示に使う正六角形スプライト（Assets/Arts/UI/UI_hexagon.png）です。")]
        private Sprite _comboHexIcon;

        private SkillUnlockData _skillUnlockData;
        private int _researchPoint;
        private IReadOnlyList<StageId> _clearedStageIds;
        private CancellationTokenSource _cts;
        private SkillNodeDataRepository _loadedSkillNodeDataRepo;
        private SkillNodeBindRepository _loadedSkillNodeBindRepo;
        private SkillNodePhaseBindDataRepository _loadedSkillNodePhaseBindRepo;
        private StatusBonusEffectIconCatalogAsset _loadedStatusBonusEffectIconCatalog;
        private SkillRepository _loadedSkillRepository;
        private SkillGenreIconCatalogAsset _loadedSkillGenreIconCatalog;
        private SkillInputProgressUIConfig _loadedSkillInputProgressUIConfig;
        private bool _isInitialized;
        private readonly SkillTreeAssetMapAssembler _assetMapAssembler = new();
        private readonly SkillTreeNodeGraphAssembler _nodeGraphAssembler = new();
        private readonly SkillTreeInteractionAssembler _interactionAssembler = new();
        private readonly SkillTreeDialogFlowAssembler _dialogFlowAssembler = new();
        private SkillTreeWiringAssembler _wiringAssembler;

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
            _loadedSkillNodeDataRepo = await _skillNodeDataRepoKey.LoadAssetAsync<SkillNodeDataRepository>(this, loadToken);
            _loadedSkillNodeBindRepo = await _skillNodeBindRepoKey.LoadAssetAsync<SkillNodeBindRepository>(this, loadToken);
            _loadedSkillNodePhaseBindRepo =
                await _skillNodePhaseBindRepoKey.LoadAssetAsync<SkillNodePhaseBindDataRepository>(this, loadToken);

            if (_loadedSkillNodeDataRepo == null
                || _loadedSkillNodeBindRepo == null
                || _loadedSkillNodePhaseBindRepo == null)
            {
                return false;
            }

            try
            {
                _loadedStatusBonusEffectIconCatalog =
                    await _statusBonusEffectIconCatalogKey.LoadAssetAsync<StatusBonusEffectIconCatalogAsset>(this, loadToken);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                // アイコンは付加情報のため、読み込みに失敗してもスキルツリー画面自体の初期化は継続する。
                Debug.LogWarning(
                    $"[{nameof(SkillTreeInitializer)}] ステータスボーナス効果アイコンカタログの読み込みに失敗しました。アイコンなしで続行します。{ex.Message}",
                    this);
                _loadedStatusBonusEffectIconCatalog = null;
            }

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
                // スキル名は付加情報のため、読み込みに失敗してもスキルツリー画面自体の初期化は継続する。
                Debug.LogWarning(
                    $"[{nameof(SkillTreeInitializer)}] SkillRepositoryの読み込みに失敗しました。スキル名なしで続行します。{ex.Message}",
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
                // アイコンは付加情報のため、読み込みに失敗してもスキルツリー画面自体の初期化は継続する。
                Debug.LogWarning(
                    $"[{nameof(SkillTreeInitializer)}] SkillGenreIconCatalogの読み込みに失敗しました。アイコンなしで続行します。{ex.Message}",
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
                // 発動コマンドの色は付加情報のため、読み込みに失敗してもスキルツリー画面自体の初期化は継続する。
                Debug.LogWarning(
                    $"[{nameof(SkillTreeInitializer)}] SkillInputProgressUIConfigの読み込みに失敗しました。既定色で続行します。{ex.Message}",
                    this);
                _loadedSkillInputProgressUIConfig = null;
            }

            SaveData saveData = SaveDataManuscript.IsLoaded()
                ? SaveDataManuscript.Get()
                : await SaveDataManuscript.LoadAsync(loadToken);
            if (saveData == null)
            {
                Debug.LogError($"[{nameof(SkillTreeInitializer)}] SaveData が取得できませんでした。", this);
                return false;
            }

            _skillUnlockData = saveData.SkillUnlock;
            _clearedStageIds = new SaveDataClearStageRepository(saveData.StageProgress).GetClearedStageIds();
            _researchPoint = saveData.ResourceInventory.GetAmount(GameResourceIds.ResearchPoint);
            return _skillUnlockData != null;
        }

        /// <summary>
        ///     システムを構築します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            _wiringAssembler ??= new SkillTreeWiringAssembler(this);
            _isInitialized = _wiringAssembler.TryBuild(
                _uiDocument,
                _videoPlayer,
                _playerData,
                _comboHexIcon,
                _loadedSkillNodeDataRepo,
                _loadedSkillNodeBindRepo,
                _loadedSkillNodePhaseBindRepo,
                _loadedStatusBonusEffectIconCatalog,
                _loadedSkillRepository,
                _loadedSkillGenreIconCatalog,
                _loadedSkillInputProgressUIConfig,
                _skillUnlockData,
                _researchPoint,
                _clearedStageIds,
                _assetMapAssembler,
                _nodeGraphAssembler,
                _interactionAssembler,
                _dialogFlowAssembler,
                destroyCancellationToken);
            return _isInitialized;
        }

        /// <summary>
        ///     他モジュールとの結合を行います。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (!_isInitialized)
            {
                return false;
            }

            _cts = new CancellationTokenSource();
            _dialogFlowAssembler.SetCancellationTokenSource(_cts);
            _interactionAssembler.Subscribe(
                _isInitialized,
                _dialogFlowAssembler.HandleSkillUnlocked,
                _dialogFlowAssembler.HandleSkillUnlockConfirmationRequested,
                _dialogFlowAssembler.HandleSkillUnlockConfirmed,
                _dialogFlowAssembler.HandleSkillTreeResetRequested,
                _dialogFlowAssembler.HandleSkillTreeResetConfirmed,
                _dialogFlowAssembler.HandleSkillTreeResetCancelled,
                _dialogFlowAssembler.HandlePreviewButtonClicked,
                _dialogFlowAssembler.HandlePreviewClosed,
                _dialogFlowAssembler.HandleUnlockConfirmDialogCancelledHandler);
            return true;
        }

        /// <summary>
        ///     登録済みサービスやイベント購読を解除します。
        /// </summary>
        public override void Shutdown()
        {
            // 購読とルート要素の操作の登録を解除する。
            _interactionAssembler.Unsubscribe(
                _isInitialized,
                _dialogFlowAssembler.HandleSkillUnlocked,
                _dialogFlowAssembler.HandleSkillUnlockConfirmationRequested,
                _dialogFlowAssembler.HandleSkillUnlockConfirmed,
                _dialogFlowAssembler.HandleSkillTreeResetRequested,
                _dialogFlowAssembler.HandleSkillTreeResetConfirmed,
                _dialogFlowAssembler.HandleSkillTreeResetCancelled,
                _dialogFlowAssembler.HandlePreviewButtonClicked,
                _dialogFlowAssembler.HandlePreviewClosed,
                _dialogFlowAssembler.HandleUnlockConfirmDialogCancelledHandler);
            Partitura.Unregister<SkillTreeStatusEntity>();
            _wiringAssembler?.UnregisterRootCallbacks(_interactionAssembler);
            // ダイアログの状態を戻し、生成したコンポーネントを破棄する。
            _interactionAssembler.ResetState();
            _wiringAssembler?.DisposeComponents(_nodeGraphAssembler, _interactionAssembler, _dialogFlowAssembler);
            CancelAndDisposeCts();

            // 読み込んだアセットを解放し、参照を消す。
            _skillNodeDataRepoKey.ReleaseLoadedAsset(this);
            _skillNodeBindRepoKey.ReleaseLoadedAsset(this);
            _skillNodePhaseBindRepoKey.ReleaseLoadedAsset(this);
            _statusBonusEffectIconCatalogKey.ReleaseLoadedAsset(this);
            _skillRepositoryKey.ReleaseLoadedAsset(this);
            _skillGenreIconCatalogKey.ReleaseLoadedAsset(this);
            _skillInputProgressUIConfigKey.ReleaseLoadedAsset(this);
            _loadedSkillNodeDataRepo = null;
            _loadedSkillNodeBindRepo = null;
            _loadedSkillNodePhaseBindRepo = null;
            _loadedStatusBonusEffectIconCatalog = null;
            _loadedSkillRepository = null;
            _loadedSkillGenreIconCatalog = null;
            _loadedSkillInputProgressUIConfig = null;
            _skillUnlockData = null;
            _clearedStageIds = null;
            _isInitialized = false;
        }

        /// <summary>
        ///     キャンセルトークンを解放します。
        /// </summary>
        private void CancelAndDisposeCts()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
    }
}
