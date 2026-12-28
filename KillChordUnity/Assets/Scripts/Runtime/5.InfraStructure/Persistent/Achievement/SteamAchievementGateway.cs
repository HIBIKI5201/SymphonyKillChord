#if KILLCHORD_STEAM && KILLCHORD_STEAMWORKS && UNITY_STANDALONE_WIN && !DISABLESTEAMWORKS
#define KILLCHORD_STEAMWORKS_ENABLED
#endif
using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.InfraStructure.Persistent.Platform;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
#if KILLCHORD_STEAMWORKS_ENABLED
using Steamworks;
#endif

namespace KillChord.Runtime.InfraStructure.Persistent.Achievement
{
    /// <summary>
    ///     実績の解除をSteamへ送る <see cref="IAchievementPlatformGateway"/> の実装。
    ///     <para> オフラインの間の解除は、Steamクライアントが保存して次の接続時に送る。 </para>
    /// </summary>
    public sealed class SteamAchievementGateway : IAchievementPlatformGateway
    {
        /// <summary>
        ///     Steamへの接続を受け取って初期化する。
        /// </summary>
        /// <param name="client"> Steamworks APIへの接続。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="client"/> がnullの場合。 </exception>
        public SteamAchievementGateway(SteamworksClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary> Steamworks APIを利用できる場合はtrue。 </summary>
        public bool IsAvailable => _client.IsInitialized;

        /// <summary>
        ///     実績の解除をSteamへ送る。
        /// </summary>
        /// <param name="achievementId"> 解除した実績のID。Steamworksに登録したAPI名と同じ。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> Steamが受け付けた場合はtrue。Steamworksに未登録の実績などはfalse。 </returns>
        public ValueTask<bool> UnlockAsync(AchievementId achievementId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
#if KILLCHORD_STEAMWORKS_ENABLED
            if (!IsAvailable)
            {
                return new ValueTask<bool>(false);
            }

            bool isAccepted = SteamUserStats.SetAchievement(achievementId.Value) && SteamUserStats.StoreStats();
            if (!isAccepted)
            {
                Debug.LogWarning($"[{nameof(SteamAchievementGateway)}] Steamが実績の解除を受け付けませんでした。実績ID: {achievementId}");
            }

            return new ValueTask<bool>(isAccepted);
#else
            return new ValueTask<bool>(false);
#endif
        }

        private readonly SteamworksClient _client;
    }
}
