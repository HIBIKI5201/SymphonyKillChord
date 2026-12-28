using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.InfraStructure.Persistent.Achievement
{
    /// <summary>
    ///     プラットフォームへ何も送らない <see cref="IAchievementPlatformGateway"/> の実装。
    ///     <para>
    ///         体験版と、実績の送信に対応していないプラットフォームで使う。
    ///         解除は未送信のまま残るため、製品版へ引き継いだ後に送られる。
    ///     </para>
    /// </summary>
    public sealed class NoOpAchievementGateway : IAchievementPlatformGateway
    {
        /// <summary> 常にfalse。 </summary>
        public bool IsAvailable => false;

        /// <summary>
        ///     何もせずにfalseを返す。
        /// </summary>
        /// <param name="achievementId"> 解除した実績のID。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 常にfalse。 </returns>
        public ValueTask<bool> UnlockAsync(AchievementId achievementId, CancellationToken cancellationToken = default)
        {
            return new ValueTask<bool>(false);
        }
    }
}
