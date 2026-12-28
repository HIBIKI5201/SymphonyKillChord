using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using SymphonyFramework.ManuscriptModule;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.InfraStructure.Persistent.Achievement
{
    /// <summary>
    ///     Manuscript（SymphonyFramework の保存基盤）で実績の進み具合を読み書きする <see cref="IAchievementProgressStore"/> の実装。
    /// </summary>
    public sealed class ManuscriptAchievementProgressStore : IAchievementProgressStore
    {
        /// <summary>
        ///     実績の進み具合を読み込む。読み込み済みの場合はキャッシュを返す。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 実績の保存データ。 </returns>
        public async ValueTask<AchievementSaveData> LoadAsync(CancellationToken cancellationToken = default)
        {
            AchievementSaveDataContent content = Manuscript.IsLoaded<AchievementSaveDataContent>()
                ? Manuscript.Get<AchievementSaveDataContent>()
                : await Manuscript.LoadAsync<AchievementSaveDataContent>(cancellationToken);
            return content.Data;
        }

        /// <summary>
        ///     キャッシュにある実績の保存データを保存する。
        /// </summary>
        public async ValueTask SaveAsync()
        {
            await Manuscript.SaveAsync<AchievementSaveDataContent>();
        }
    }
}
