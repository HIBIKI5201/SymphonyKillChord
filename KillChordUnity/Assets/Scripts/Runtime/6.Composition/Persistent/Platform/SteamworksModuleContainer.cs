using KillChord.Runtime.Application.Persistent.Achievement;
using System;

namespace KillChord.Runtime.Composition.Persistent.Platform
{
    /// <summary>
    ///     Steam連携モジュールの公開物を保持するContainer。
    /// </summary>
    public sealed class SteamworksModuleContainer
    {
        /// <summary>
        ///     Steam連携モジュールの公開物を初期化する。
        /// </summary>
        /// <param name="achievementGateway"> 実績の解除をSteamへ送る窓口。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        public SteamworksModuleContainer(IAchievementPlatformGateway achievementGateway)
        {
            AchievementGateway = achievementGateway ?? throw new ArgumentNullException(nameof(achievementGateway));
        }

        /// <summary> 実績の解除をSteamへ送る窓口。 </summary>
        public IAchievementPlatformGateway AchievementGateway { get; }
    }
}
