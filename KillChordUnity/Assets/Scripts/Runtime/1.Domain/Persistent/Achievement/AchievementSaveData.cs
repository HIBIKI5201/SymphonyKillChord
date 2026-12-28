using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績の進み具合の保存データ。
    ///     <para> ゲームの進行とは別のファイルに保存し、セーブデータの初期化では消さない。 </para>
    /// </summary>
    [Serializable]
    public sealed class AchievementSaveData
    {
        /// <summary> 実績ごとの保存データの一覧。 </summary>
        public IReadOnlyList<AchievementSaveEntry> Entries => _entries;

        /// <summary>
        ///     指定した実績の保存データを探す。
        /// </summary>
        /// <param name="achievementId"> 実績ID。 </param>
        /// <returns> 見つかった保存データ。無い場合はnull。 </returns>
        public AchievementSaveEntry Find(AchievementId achievementId)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                AchievementSaveEntry entry = _entries[i];
                if (entry != null && string.Equals(entry.AchievementId, achievementId.Value, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        ///     実績の進み具合を書き込む。マスターに無い実績の記録はそのまま残す。
        /// </summary>
        /// <param name="progress"> 書き込む進み具合。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="progress"/> がnullの場合。 </exception>
        public void Write(AchievementProgressEntity progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            AchievementSaveEntry entry = Find(progress.Definition.Id);
            if (entry == null)
            {
                entry = new AchievementSaveEntry(progress.Definition.Id.Value);
                _entries.Add(entry);
            }

            entry.Set(progress.CurrentCount, progress.IsUnlocked, progress.IsSyncedToPlatform);
        }

        [SerializeField, Tooltip("実績ごとの保存データの一覧。")] private List<AchievementSaveEntry> _entries = new();
    }
}
