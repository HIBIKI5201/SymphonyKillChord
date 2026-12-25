using KillChord.Runtime.Adaptor.Persistent.Environment;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Savedata;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.Persistent.Environment;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Environment
{
    /// <summary>
    ///     環境設定を読み込み、Persistentシーンへ公開するモジュール。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Environment/EnvironmentSettingsInitializer")]
    public sealed class EnvironmentSettingsInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名。 </summary>
        public override string ModuleName => nameof(EnvironmentSettingsInitializer);

        /// <summary> 実行順。 </summary>
        public override int Order => 37;

        /// <summary>
        ///     保存済みの環境設定を読み込む。
        /// </summary>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            _environmentSettingsRepository = new EnvironmentSettingsRepository(_defaultAsset);
            _environmentSettingsService = new EnvironmentSettingsService(_environmentSettingsRepository);
            _environmentSettingsService.OnSaveFailed += HandleSaveFailed;
            _loadedSettings = await _environmentSettingsService.LoadAsync(cancellationToken);
            return _loadedSettings != null;
        }

        /// <summary>
        ///     各適用先へ保存値を適用し、環境設定Containerを登録する。
        /// </summary>
        public override bool Build()
        {
            // 各設定の適用先を取得する。
            IResolutionApplier resolutionApplier = ServiceLookup.GetOrNull<IResolutionApplier>();
            QualityApplier qualityApplier = ServiceLookup.GetOrNull<QualityApplier>();
            BrightnessApplier brightnessApplier = ServiceLookup.GetOrNull<BrightnessApplier>();
            LanguageApplier languageApplier = ServiceLookup.GetOrNull<LanguageApplier>();
            if (resolutionApplier == null
                || qualityApplier == null
                || brightnessApplier == null
                || languageApplier == null)
            {
                Debug.LogError(
                    $"[{nameof(EnvironmentSettingsInitializer)}] 環境設定の適用先を取得できませんでした。",
                    this);
                return false;
            }

            // 環境設定の ViewModel・プレゼンター・コントローラーを作り、読み込んだ設定を表示に反映する。
            _environmentSettingsViewModel = new EnvironmentSettingsViewModel();
            _environmentSettingsPresenter = new EnvironmentSettingsPresenter(
                _environmentSettingsViewModel,
                resolutionApplier,
                qualityApplier);
            _environmentSettingsController = new EnvironmentSettingsController(
                _loadedSettings,
                _environmentSettingsService,
                _environmentSettingsPresenter,
                resolutionApplier,
                qualityApplier,
                brightnessApplier,
                languageApplier);
            _environmentSettingsPresenter.Push(_loadedSettings);
            // コンテナを登録する。
            _moduleContainer = new EnvironmentSettingsModuleContainer(
                _environmentSettingsViewModel,
                _environmentSettingsController);

            return Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
        }

        /// <summary>
        ///     環境設定Containerの登録を解除する。
        /// </summary>
        public override void Shutdown()
        {
            if (Partitura.TryGet(out EnvironmentSettingsModuleContainer registeredContainer)
                && ReferenceEquals(registeredContainer, _moduleContainer))
            {
                Partitura.Unregister<EnvironmentSettingsModuleContainer>();
            }

            _environmentSettingsViewModel?.Dispose();
            _environmentSettingsService?.Dispose();
            _moduleContainer = null;
            _environmentSettingsController = null;
            _environmentSettingsPresenter = null;
            _environmentSettingsViewModel = null;
            _environmentSettingsService = null;
            _environmentSettingsRepository = null;
            _loadedSettings = null;
        }

        [SerializeField, Tooltip("セーブデータが存在しない初回起動時に適用する環境設定の既定値")]
        private EnvironmentSettingsDefaultAsset _defaultAsset;

        /// <summary>
        ///     保存が上限回数まで失敗したときに、ほかのセーブデータと同じ通知でプレイヤーへ伝える。
        /// </summary>
        /// <param name="exception"> 最後の保存で起きた例外。 </param>
        private void HandleSaveFailed(Exception exception)
        {
            _ = SaveFailureNotification.ShowAsync(this, destroyCancellationToken);
        }

        private IEnvironmentSettingsRepository _environmentSettingsRepository;
        private EnvironmentSettingsService _environmentSettingsService;
        private EnvironmentSettingsViewModel _environmentSettingsViewModel;
        private EnvironmentSettingsPresenter _environmentSettingsPresenter;
        private EnvironmentSettingsController _environmentSettingsController;
        private EnvironmentSettingsModuleContainer _moduleContainer;
        private EnvironmentSettingsData _loadedSettings;
    }
}
