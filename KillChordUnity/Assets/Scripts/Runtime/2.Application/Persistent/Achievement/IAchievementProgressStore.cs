using KillChord.Runtime.Domain.Persistent.Achievement;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.Achievement
{
    /// <summary>
    ///     実績の進み具合の読み込みと保存を行う窓口。
    /// </summary>
    public interface IAchievementProgressStore
    {
        /// <summary>
        ///     実績の進み具合を読み込む。保存済みのデータが無い場合は空のデータを返す。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 実績の保存データ。書き換えて <see cref="SaveAsync"/> を呼ぶと保存される。 </returns>
        ValueTask<AchievementSaveData> LoadAsync(CancellationToken cancellationToken = default);

        /// <summary>
        ///     読み込んだ実績の保存データを、現在の内容で保存する。
        /// </summary>
        ValueTask SaveAsync();
    }
}
