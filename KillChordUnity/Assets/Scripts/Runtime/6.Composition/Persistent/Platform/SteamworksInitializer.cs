using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.InfraStructure.Persistent.Achievement;
using KillChord.Runtime.InfraStructure.Persistent.Platform;
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Platform
{
    /// <summary>
    ///     Steam版の起動時にSteamworks APIへ接続し、終了時に切断する。
    ///     <para>
    ///         Steam以外から起動されたマスタービルドは、Steamクライアント経由で起動し直すために終了する。
    ///         Steamに接続できなくてもゲームの起動は止めない。
    ///         Steam 版の体験版（KILLCHORD_STEAM_DEMO）は、体験版アプリの AppID で接続する。
    ///         Steam版以外（配布用の体験版・展示版・ほかのプラットフォーム）では何もしない。
    ///     </para>
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Platform/SteamworksInitializer")]
    public sealed class SteamworksInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SteamworksInitializer);

        /// <summary> 実行順です。起動し直す判定を最初に行うため、他のモジュールより先に実行します。 </summary>
        public override int Order => -100;

        /// <summary>
        ///     Steamworks APIへ接続します。
        /// </summary>
        /// <returns> 起動を続ける場合はtrue。Steam経由で起動し直すために終了する場合はfalse。 </returns>
        public override bool Init()
        {
            if (!SteamworksClient.IsSupported)
            {
                return true;
            }

            _client = new SteamworksClient(GetAppId());

            // 開発ビルドとエディタはSteamの外から動かすため、起動し直さない。
            if (!UnityEngine.Application.isEditor && !Debug.isDebugBuild && _client.ShouldRestartThroughSteam())
            {
                UnityEngine.Application.Quit();
                return false;
            }

            _client.Initialize();
            return true;
        }

        /// <summary>
        ///     実績の送信先を公開します。体験版アプリには実績が無いため公開しません。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
#if !KILLCHORD_STEAM_DEMO
            if (_client != null)
            {
                _moduleContainer = new SteamworksModuleContainer(new SteamAchievementGateway(_client));
                Partitura.Register(_moduleContainer, LifetimeEnum.Persistent);
            }
#endif
            return true;
        }

        /// <summary>
        ///     Steamworks APIから切断します。
        /// </summary>
        public override void Shutdown()
        {
            if (_moduleContainer != null)
            {
                Partitura.Unregister<SteamworksModuleContainer>();
                _moduleContainer = null;
            }

            _client?.Shutdown();
            _client = null;
        }

        [SerializeField, Tooltip("SteamのAppID。Steamworksで発行された値を設定する。")]
        private uint _appId = 5766870;

        // Steam版の体験版ビルドだけで読むため、それ以外のビルドでは未使用の警告を抑える。
#pragma warning disable CS0414
        [SerializeField, Tooltip("Steamで配る体験版アプリのAppID。Steam版の体験版ビルドだけが使う。")]
        private uint _demoAppId = 5816320;
#pragma warning restore CS0414

        private SteamworksClient _client;
        private SteamworksModuleContainer _moduleContainer;

        /// <summary>
        ///     このビルドが接続するAppIDを取得します。
        /// </summary>
        /// <returns> Steam版の体験版は体験版アプリのAppID、それ以外は製品版のAppID。 </returns>
        private uint GetAppId()
        {
#if KILLCHORD_STEAM_DEMO
            return _demoAppId;
#else
            return _appId;
#endif
        }

        /// <summary>
        ///     Steamのコールバックを毎フレーム処理します。
        /// </summary>
        private void Update()
        {
            _client?.RunCallbacks();
        }
    }
}
