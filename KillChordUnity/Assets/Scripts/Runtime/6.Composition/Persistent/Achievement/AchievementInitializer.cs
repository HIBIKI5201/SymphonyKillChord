using KillChord.Runtime.Adaptor.Persistent.Achievement;
using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Platform;
using KillChord.Runtime.InfraStructure.Persistent.Achievement;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.Persistent.Achievement;
using KillChord.Runtime.View.Persistent.Localization;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Achievement
{
    /// <summary>
    ///     実績の進み具合を読み込み、判定・送信・解除バナーをつないで公開するモジュール。
    ///     <para> 実績を用意できなくても、ゲームの起動は止めない。 </para>
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Achievement/AchievementInitializer")]
    public sealed class AchievementInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(AchievementInitializer);

        /// <summary> 実行順です。セーブデータと言語の設定が済んだ後に実行します。 </summary>
        public override int Order => 250;

        /// <summary>
        ///     保存されている実績の進み具合を読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 常にtrue。読み込めない場合は実績だけを使わずに起動を続けます。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            if (_master == null || _bannerView == null)
            {
                Debug.LogError($"[{nameof(AchievementInitializer)}] 実績のマスターデータまたは解除バナーが未設定です。", this);
                return true;
            }

            try
            {
                AchievementProgressService progressService = new(
                    _master.CreateDefinitions(),
                    new ManuscriptAchievementProgressStore());
                await progressService.LoadAsync(cancellationToken);
                _progressService = progressService;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            return true;
        }

        /// <summary>
        ///     実績の判定・送信・解除バナーを組み立て、Containerを登録します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (_progressService == null || !_bannerView.Initialize())
            {
                return true;
            }

            // Steam版以外と体験版では送信先が登録されないため、何も送らない窓口を使う。
            IAchievementPlatformGateway platformGateway = Partitura.TryGet(out SteamworksModuleContainer steamworks)
                ? steamworks.AchievementGateway
                : new NoOpAchievementGateway();

            AchievementPresenter presenter = new(
                _progressService,
                new MasterTextProvider(),
                new UiCommonTextProvider());
            _controller = new AchievementController(
                _progressService,
                new EvaluateAchievementUseCase(_progressService, new ManuscriptSaveDataStore()),
                new SyncAchievementUseCase(_progressService, platformGateway),
                new AchievementBannerCoordinator(presenter, _bannerView));
            _moduleContainer = new AchievementModuleContainer(_controller, presenter);
            return Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
        }

        /// <summary>
        ///     これまでのセーブデータで実績を評価します。バナーはホーム画面を開いたときに表示します。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (_controller != null)
            {
                _ = _controller.EvaluateSaveDataAsync();
            }

            return true;
        }

        /// <summary>
        ///     Containerの登録を解除し、実行中の表示と送信を止めます。
        /// </summary>
        public override void Shutdown()
        {
            if (Partitura.TryGet(out AchievementModuleContainer registeredContainer)
                && ReferenceEquals(registeredContainer, _moduleContainer))
            {
                Partitura.Unregister<AchievementModuleContainer>();
            }

            _controller?.Dispose();
            _controller = null;
            _moduleContainer = null;
            _progressService = null;
        }

        [SerializeField, Tooltip("実績のマスターデータ。")]
        private AchievementMasterAsset _master;
        [SerializeField, Tooltip("実績の解除バナーを表示するビュー。")]
        private AchievementBannerView _bannerView;

        private AchievementProgressService _progressService;
        private AchievementController _controller;
        private AchievementModuleContainer _moduleContainer;

        /// <summary>
        ///     アプリが背面へ回るときに、まだ保存していない進み具合を保存します。
        /// </summary>
        /// <param name="isPaused"> 背面へ回る場合はtrue。 </param>
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused && _controller != null)
            {
                _ = _controller.SaveAsync();
            }
        }
    }
}
