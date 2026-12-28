using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Achievement
{
    /// <summary>
    ///     テスト用に、ファイルへ書かずにメモリ上で実績の保存データを扱う <see cref="IAchievementProgressStore"/>。
    /// </summary>
    public sealed class InMemoryAchievementProgressStore : IAchievementProgressStore
    {
        /// <summary> メモリ上の保存データ。 </summary>
        public AchievementSaveData Current { get; } = new();

        /// <summary> 保存に成功した回数。 </summary>
        public int SaveCount { get; private set; }

        /// <summary>
        ///     次の1回の保存を失敗させる。
        /// </summary>
        public void FailNextSave()
        {
            _isNextSaveFailing = true;
        }

        /// <summary>
        ///     保存データを返す。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> メモリ上の保存データ。 </returns>
        public ValueTask<AchievementSaveData> LoadAsync(CancellationToken cancellationToken = default)
        {
            return new ValueTask<AchievementSaveData>(Current);
        }

        /// <summary>
        ///     保存した回数を数える。失敗を求められている場合は例外を投げる。
        /// </summary>
        public ValueTask SaveAsync()
        {
            if (_isNextSaveFailing)
            {
                _isNextSaveFailing = false;
                throw new IOException("テスト用の保存失敗です。");
            }

            SaveCount++;
            return default;
        }

        private bool _isNextSaveFailing;
    }
}
