#if KILLCHORD_STEAM && KILLCHORD_STEAMWORKS && UNITY_STANDALONE_WIN && !DISABLESTEAMWORKS
#define KILLCHORD_STEAMWORKS_ENABLED
#endif
using System;
using UnityEngine;
#if KILLCHORD_STEAMWORKS_ENABLED
using Steamworks;
#endif

namespace KillChord.Runtime.InfraStructure.Persistent.Platform
{
    /// <summary>
    ///     Steamworks APIの初期化・コールバック処理・終了を行う。
    ///     <para>
    ///         Steam版（ビルドプロファイルで KILLCHORD_STEAM を定義した Windows。製品版と、Steam で配る体験版）だけでSteamに接続する。
    ///         配布用の体験版・展示版やほかのプラットフォームでは何もしない。
    ///     </para>
    /// </summary>
    public sealed class SteamworksClient
    {
        /// <summary>
        ///     SteamworksClientを生成する。
        /// </summary>
        /// <param name="appId"> SteamのAppID。 </param>
        public SteamworksClient(uint appId)
        {
            _appId = appId;
        }

        /// <summary> Steamworks APIの初期化に成功し、利用できる場合はtrue。 </summary>
        public bool IsInitialized => _isInitialized;

        /// <summary> このプラットフォームでSteamworksを使う場合はtrue。 </summary>
        public static bool IsSupported
        {
            get
            {
#if KILLCHORD_STEAMWORKS_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>
        ///     Steamクライアント経由で起動し直す必要があるか判定する。
        ///     <para> Steam以外から起動された場合、Steamがゲームを起動し直すためtrueを返す。 </para>
        /// </summary>
        /// <returns> 起動し直す必要があり、このプロセスを終了すべき場合はtrue。 </returns>
        public bool ShouldRestartThroughSteam()
        {
#if KILLCHORD_STEAMWORKS_ENABLED
            try
            {
                return SteamAPI.RestartAppIfNecessary(new AppId_t(_appId));
            }
            catch (DllNotFoundException exception)
            {
                // steam_api64.dll が無いビルドは起動し直せないため、そのまま続ける。
                Debug.LogWarning($"[{nameof(SteamworksClient)}] steam_api64.dll を読み込めません。{exception.Message}");
                return false;
            }
#else
            return false;
#endif
        }

        /// <summary>
        ///     Steamworks APIを初期化する。
        /// </summary>
        /// <returns> 初期化に成功した場合はtrue。 </returns>
        public bool Initialize()
        {
#if KILLCHORD_STEAMWORKS_ENABLED
            if (_isInitialized)
            {
                return true;
            }

            if (!Packsize.Test() || !DllCheck.Test())
            {
                Debug.LogWarning($"[{nameof(SteamworksClient)}] Steamworks.NETのバイナリがこのプラットフォームに合っていません。");
                return false;
            }

            try
            {
                _isInitialized = SteamAPI.Init();
            }
            catch (DllNotFoundException exception)
            {
                Debug.LogWarning($"[{nameof(SteamworksClient)}] steam_api64.dll を読み込めません。{exception.Message}");
                _isInitialized = false;
            }

            if (!_isInitialized)
            {
                Debug.LogWarning($"[{nameof(SteamworksClient)}] Steamworks APIを初期化できません。Steamクライアントが起動しているか確認してください。");
            }

            return _isInitialized;
#else
            return false;
#endif
        }

        /// <summary>
        ///     Steamのコールバックを処理する。毎フレーム呼ぶ。
        /// </summary>
        public void RunCallbacks()
        {
#if KILLCHORD_STEAMWORKS_ENABLED
            if (_isInitialized)
            {
                SteamAPI.RunCallbacks();
            }
#endif
        }

        /// <summary>
        ///     Steamworks APIを終了する。
        /// </summary>
        public void Shutdown()
        {
#if KILLCHORD_STEAMWORKS_ENABLED
            if (_isInitialized)
            {
                SteamAPI.Shutdown();
                _isInitialized = false;
            }
#endif
        }

        private readonly uint _appId;
        private bool _isInitialized;
    }
}
