using KillChord.Runtime.Domain.Persistent.Achievement;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.Achievement
{
    /// <summary>
    ///     Steamなど、ゲームの外にある実績へ解除を送る窓口。
    /// </summary>
    public interface IAchievementPlatformGateway
    {
        /// <summary> 今、解除を送信できる場合はtrue。体験版や未対応のプラットフォームでは常にfalse。 </summary>
        bool IsAvailable { get; }

        /// <summary>
        ///     実績の解除を送信する。すでに解除済みの実績を送っても問題ない。
        /// </summary>
        /// <param name="achievementId"> 解除した実績のID。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 送信に成功した場合はtrue。falseの場合は後で送り直す。 </returns>
        ValueTask<bool> UnlockAsync(AchievementId achievementId, CancellationToken cancellationToken = default);
    }
}
