using KillChord.Runtime.Adaptor.Persistent.Music;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Savedata;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.View.Persistent.Voice;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Music
{
    /// <summary>
    ///     共通音量設定を読み込み、Persistentシーンへ公開するモジュール。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Music/AudioSettingsInitializer")]
    public sealed class AudioSettingsInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名。 </summary>
        public override string ModuleName => nameof(AudioSettingsInitializer);

        /// <summary> 実行順。 </summary>
        public override int Order => 35;

        /// <summary>
        ///     保存済みの音量設定を読み込む。
        /// </summary>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            _audioSettingsRepository = new AudioSettingsRepository();
            _audioSettingsService = new AudioSettingsService(_audioSettingsRepository);
            _audioSettingsService.OnSaveFailed += HandleSaveFailed;
            _loadedSettings = await _audioSettingsService.LoadAsync(cancellationToken);
            return _loadedSettings != null;
        }

        /// <summary>
        ///     音量管理へ保存値を適用し、音量設定Containerを登録する。
        /// </summary>
        public override bool Build()
        {
            // 音量を適用する先を取得する。
            MusicPlayer musicPlayer = ServiceLookup.GetOrNull<MusicPlayer>();
            SoundEffectVolumeManager soundEffectVolumeManager = ServiceLookup.GetOrNull<SoundEffectVolumeManager>();
            VoiceVolumeManager voiceVolumeManager = ServiceLookup.GetOrNull<VoiceVolumeManager>();
            if (musicPlayer == null || soundEffectVolumeManager == null || voiceVolumeManager == null)
            {
                Debug.LogError(
                    $"[{nameof(AudioSettingsInitializer)}] 音量管理サービスを取得できませんでした。",
                    this);
                return false;
            }

            // 音量設定の ViewModel・プレゼンター・コントローラーを作り、読み込んだ設定を表示に反映する。
            _audioSettingsViewModel = new AudioSettingsViewModel();
            _audioSettingsPresenter = new AudioSettingsPresenter(_audioSettingsViewModel);
            _audioSettingsController = new AudioSettingsController(
                _loadedSettings,
                _audioSettingsService,
                _audioSettingsPresenter,
                musicPlayer,
                soundEffectVolumeManager,
                voiceVolumeManager);
            _audioSettingsPresenter.Push(_loadedSettings);
            // コンテナを登録する。
            _moduleContainer = new AudioSettingsModuleContainer(
                _audioSettingsViewModel,
                _audioSettingsController);

            return Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
        }

        /// <summary>
        ///     音量設定Containerの登録を解除する。
        /// </summary>
        public override void Shutdown()
        {
            if (Partitura.TryGet(out AudioSettingsModuleContainer registeredContainer)
                && ReferenceEquals(registeredContainer, _moduleContainer))
            {
                Partitura.Unregister<AudioSettingsModuleContainer>();
            }

            _audioSettingsViewModel?.Dispose();
            _audioSettingsService?.Dispose();
            _moduleContainer = null;
            _audioSettingsController = null;
            _audioSettingsPresenter = null;
            _audioSettingsViewModel = null;
            _audioSettingsService = null;
            _audioSettingsRepository = null;
            _loadedSettings = null;
        }

        /// <summary>
        ///     保存が上限回数まで失敗したときに、ほかのセーブデータと同じ通知でプレイヤーへ伝える。
        /// </summary>
        /// <param name="exception"> 最後の保存で起きた例外。 </param>
        private void HandleSaveFailed(Exception exception)
        {
            _ = SaveFailureNotification.ShowAsync(this, destroyCancellationToken);
        }

        private IAudioSettingsRepository _audioSettingsRepository;
        private AudioSettingsService _audioSettingsService;
        private AudioSettingsViewModel _audioSettingsViewModel;
        private AudioSettingsPresenter _audioSettingsPresenter;
        private AudioSettingsController _audioSettingsController;
        private AudioSettingsModuleContainer _moduleContainer;
        private AudioSettingsData _loadedSettings;
    }
}
