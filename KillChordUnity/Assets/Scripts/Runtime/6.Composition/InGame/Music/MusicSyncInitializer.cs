using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.Environment;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.InGame.Music;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.InGame.Music;
using KillChord.Runtime.View.InGame.Sequence;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Music
{
    /// <summary>
    ///     音楽同期機能の初期化を行うクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Music/MusicSyncInitializer")]
    public class MusicSyncInitializer : InGameInitializationModuleBase, IGameplayControllable
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(MusicSyncInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 200;

        /// <summary> 音楽同期コントローラー。 </summary>
        public MusicSyncController MusicSyncController { get; private set; }
        /// <summary> 音楽同期サービス。 </summary>
        public MusicSyncService MusicSyncService { get; private set; }
        /// <summary> 音楽同期の状態。 </summary>
        public MusicSyncState MusicSyncState { get; private set; }

        /// <summary>
        ///     音楽同期機能を初期化してContainerを登録する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (_musicSyncView == null || _rhythmJudgmentDefinitionAsset == null)
            {
                Debug.LogError($"[{nameof(MusicSyncInitializer)}] {nameof(_musicSyncView)} または {nameof(_rhythmJudgmentDefinitionAsset)} が設定されていません。", this);
                return false;
            }

            Initialize();
            _moduleContainer = new MusicSyncModuleContainer(
                MusicSyncController,
                MusicSyncService,
                MusicSyncState);
            Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            _isModuleRegistered = true;
            return _musicPlayer != null
                && MusicSyncService != null
                && MusicSyncState != null;
        }

        /// <summary>
        ///     音楽同期機能を初期化する。
        /// </summary>
        public void Initialize()
        {
            MusicSyncState = new();
            _musicPlayer = ServiceLookup.GetOrNull<MusicPlayer>();
            MusicSyncService = new MusicSyncService(
                new RhythmDefinition(_testBpm, _testBeatOffsetSeconds),
                CreateRhythmJudgmentDefinition());

            // 環境設定（リズム判定オフセット）は未ロードでも同期機能自体は成立させるため、
            // 取得できない場合はnull（オフセット0秒）のままコントローラーへ渡す。
            IEnvironmentSettingsViewModel environmentSettingsViewModel =
                Partitura.TryGet(out EnvironmentSettingsModuleContainer environmentSettingsContainer)
                    ? environmentSettingsContainer.ViewModel
                    : null;
            if (environmentSettingsViewModel == null)
            {
                Debug.LogWarning(
                    $"[{nameof(MusicSyncInitializer)}] 環境設定を取得できないため、リズム判定オフセットなしで続行します。",
                    this);
            }

            MusicSyncController = new(MusicSyncState, MusicSyncService, environmentSettingsViewModel);
            _musicSyncView.Bind(
                _musicPlayer,
                MusicSyncState,
                MusicSyncController,
                _testBpm,
                _testBeatOffsetSeconds
            );

            Partitura.Register<IMusicSyncService>(MusicSyncService, LifetimeEnum.Persistent);
            Partitura.Register<MusicSyncState>(MusicSyncState, LifetimeEnum.Persistent);

            _isRegistered = true;
        }

        /// <summary>
        ///     登録済みContainerを解除する。
        /// </summary>
        public override void Shutdown()
        {
            _musicSyncView?.SetGameplayActive(false);
            MusicSyncController?.Dispose();
            if (!_isModuleRegistered)
            {
                return;
            }

            Partitura.Unregister<MusicSyncModuleContainer>();
            _moduleContainer = null;
            _isModuleRegistered = false;
        }

        /// <summary>
        ///　    ゲームプレイを開始し、音楽同期機能を有効にする。
        /// </summary>
        public void StartGameplay()
        {
            if (_musicPlayer == null)
            {
                return;
            }

            _musicPlayer.MusicVM.UpdateMusicCue(_testCue);
            _musicSyncView.SetGameplayActive(true);
        }

        /// <summary>
        ///    ゲームプレイを停止し、音楽同期機能を無効にする。
        /// </summary>
        public void StopGameplay()
        {
            _musicSyncView?.SetGameplayActive(false);
            if (_musicPlayer == null)
            {
                return;
            }

            _musicPlayer.MusicVM.UpdateMusicCue(string.Empty);
        }

        [Tooltip("音楽同期View。")]
        [SerializeField] private MusicSyncView _musicSyncView;
        [Tooltip("テスト用のキュー名。")]
        [SerializeField] private string _testCue;
        [Tooltip("BGMのキューからビート同期情報を取れないときに使う予備のBPM。取れるときは Atom Craft のキューのBPMを使う。")]
        [SerializeField] private double _testBpm;
        [Tooltip("音源先頭から最初の小節頭までのオフセット秒数。負数で判定を前倒しできます。")]
        [SerializeField] private double _testBeatOffsetSeconds;
        [Tooltip("リズム判定定義アセット。")]
        [SerializeField] private RhythmJudgmentDefinitionAsset _rhythmJudgmentDefinitionAsset;

        private MusicPlayer _musicPlayer;
        private bool _isRegistered;
        private bool _isModuleRegistered;
        private MusicSyncModuleContainer _moduleContainer;

        /// <summary>
        ///     登録済みの場合、登録したサービスを解除する。
        /// </summary>
        private void OnDestroy()
        {
            if (!_isRegistered)
            {
                return;
            }

            Partitura.Unregister<IMusicSyncService>();
            Partitura.Unregister<MusicSyncState>();

            // 拍の通知ストリームを破棄する。購読側は先にShutdownで解除されている想定。
            MusicSyncState?.Dispose();

            _isRegistered = false;
        }

        /// <summary>
        ///     挑戦中のステージとクリア済みのステージから使える拍子を決め、リズム判定の定義を作る。
        ///     ステージを選ばずにシーンを開いたとき（開発用のシーンなど）は、全ての拍子を使える。
        /// </summary>
        /// <returns> 使える拍子だけで作ったリズム判定の定義。 </returns>
        private RhythmJudgmentDefinition CreateRhythmJudgmentDefinition()
        {
            RhythmJudgmentDefinitionFactory factory = _rhythmJudgmentDefinitionAsset.ToFactory();
            if (!Partitura.TryGet(out SelectedBattleStageState selectedBattleStageState)
                || !selectedBattleStageState.HasSelectedBattleStage)
            {
                return factory.Create(factory.AllBeatTypes);
            }

            // セーブデータが未ロードの場合は、クリア済みのステージが無いものとして扱う。
            IReadOnlyList<StageId> clearedStageIds = SaveDataManuscript.IsLoaded()
                ? new SaveDataClearStageRepository(SaveDataManuscript.Get().StageProgress).GetClearedStageIds()
                : Array.Empty<StageId>();
            BeatTypeUnlockResolver unlockResolver = new(_rhythmJudgmentDefinitionAsset.GetUnlockStageIds());
            IReadOnlyList<BeatType> availableBeatTypes = unlockResolver.ResolveAvailableBeatTypes(
                factory.AllBeatTypes,
                clearedStageIds,
                selectedBattleStageState.CurrentStageDefinition.StageId);
            return factory.Create(availableBeatTypes);
        }
    }
}
