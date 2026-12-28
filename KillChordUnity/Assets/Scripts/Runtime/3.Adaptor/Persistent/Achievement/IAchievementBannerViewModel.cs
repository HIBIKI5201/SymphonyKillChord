using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     実績の解除バナーを表示する契約。
    /// </summary>
    public interface IAchievementBannerViewModel
    {
        /// <summary>
        ///     バナーを1件表示し、消えるまで待つ。
        /// </summary>
        /// <param name="banner"> 表示内容。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        ValueTask ShowAsync(AchievementBannerDto banner, CancellationToken cancellationToken);
    }
}
