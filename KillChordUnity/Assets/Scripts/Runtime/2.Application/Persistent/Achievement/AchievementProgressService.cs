using KillChord.Runtime.Domain.Persistent.Achievement;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.Achievement
{
    /// <summary>
    ///     すべての実績の進み具合を保持し、記録と保存を行うサービス。
    ///     <para> メインスレッドから使う。保存に失敗した変更は残し、次の保存でまとめて書き込む。 </para>
    /// </summary>
    public sealed class AchievementProgressService
    {
        /// <summary>
        ///     実績の定義と保存の窓口を受け取って初期化する。
        /// </summary>
        /// <param name="definitions"> 実績の定義の一覧。並び順はそのまま画面の並び順になる。 </param>
        /// <param name="progressStore"> 実績の保存窓口。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        /// <exception cref="ArgumentException"> 同じ実績IDが2件以上ある場合。 </exception>
        public AchievementProgressService(
            IReadOnlyList<AchievementDefinition> definitions,
            IAchievementProgressStore progressStore)
        {
            _definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
            _progressStore = progressStore ?? throw new ArgumentNullException(nameof(progressStore));

            HashSet<AchievementId> ids = new();
            for (int i = 0; i < _definitions.Count; i++)
            {
                if (!ids.Add(_definitions[i].Id))
                {
                    throw new ArgumentException($"実績IDが重複しています。実績ID: {_definitions[i].Id}", nameof(definitions));
                }
            }
        }

        /// <summary> すべての実績の進み具合。読み込む前は空。 </summary>
        public IReadOnlyList<AchievementProgressEntity> Progresses => _progresses;

        /// <summary> 解除済みの実績の数。 </summary>
        public int UnlockedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _progresses.Count; i++)
                {
                    if (_progresses[i].IsUnlocked)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        ///     保存されている進み具合を読み込む。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public async ValueTask LoadAsync(CancellationToken cancellationToken = default)
        {
            _saveData = await _progressStore.LoadAsync(cancellationToken);
            _progresses.Clear();
            for (int i = 0; i < _definitions.Count; i++)
            {
                AchievementDefinition definition = _definitions[i];
                AchievementSaveEntry entry = _saveData.Find(definition.Id);
                _progresses.Add(entry == null
                    ? new AchievementProgressEntity(definition)
                    : new AchievementProgressEntity(
                        definition,
                        entry.CurrentCount,
                        entry.IsUnlocked,
                        entry.IsSyncedToPlatform));
            }
        }

        /// <summary>
        ///     条件の種類が一致する実績へ、これまでの最大値として値を記録する。
        /// </summary>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <param name="value"> 記録する値。 </param>
        /// <returns> 新しく解除した実績。無い場合は空の一覧。 </returns>
        public IReadOnlyList<AchievementProgressEntity> RecordValue(AchievementConditionKind conditionKind, int value)
        {
            return RecordEach(progress => progress.Definition.ConditionKind == conditionKind
                ? progress.RecordValue(value)
                : AchievementRecordResult.Unchanged);
        }

        /// <summary>
        ///     条件の種類が一致する実績の累計へ足す。
        /// </summary>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <param name="amount"> 足す値。 </param>
        /// <returns> 新しく解除した実績。無い場合は空の一覧。 </returns>
        public IReadOnlyList<AchievementProgressEntity> AddCount(AchievementConditionKind conditionKind, int amount)
        {
            return RecordEach(progress => progress.Definition.ConditionKind == conditionKind
                ? progress.AddCount(amount)
                : AchievementRecordResult.Unchanged);
        }

        /// <summary>
        ///     すべての実績へ記録の処理を適用し、変化があれば保存待ちにする。
        /// </summary>
        /// <param name="record"> 実績1件へ記録する処理。 </param>
        /// <returns> 新しく解除した実績。無い場合は空の一覧。 </returns>
        public IReadOnlyList<AchievementProgressEntity> RecordEach(
            Func<AchievementProgressEntity, AchievementRecordResult> record)
        {
            List<AchievementProgressEntity> unlocked = null;
            for (int i = 0; i < _progresses.Count; i++)
            {
                AchievementRecordResult result = record(_progresses[i]);
                if (result == AchievementRecordResult.Unchanged)
                {
                    continue;
                }

                _hasUnsavedChange = true;
                if (result == AchievementRecordResult.Unlocked)
                {
                    unlocked ??= new List<AchievementProgressEntity>();
                    unlocked.Add(_progresses[i]);
                }
            }

            return unlocked ?? (IReadOnlyList<AchievementProgressEntity>)Array.Empty<AchievementProgressEntity>();
        }

        /// <summary>
        ///     解除をプラットフォームへ送信済みにし、保存待ちにする。
        /// </summary>
        /// <param name="progress"> 送信した実績。 </param>
        public void MarkSynced(AchievementProgressEntity progress)
        {
            if (progress.MarkSynced())
            {
                _hasUnsavedChange = true;
            }
        }

        /// <summary>
        ///     保存していない変更があれば保存する。
        /// </summary>
        /// <returns> 保存した場合はtrue。 </returns>
        public async ValueTask<bool> SaveIfChangedAsync()
        {
            await _saveGate.WaitAsync();
            try
            {
                if (!_hasUnsavedChange || _saveData == null)
                {
                    return false;
                }

                // 保存中に増えた変更を次の保存へ回せるよう、書き込む前に印を下ろす。
                _hasUnsavedChange = false;
                for (int i = 0; i < _progresses.Count; i++)
                {
                    _saveData.Write(_progresses[i]);
                }

                try
                {
                    await _progressStore.SaveAsync();
                }
                catch
                {
                    _hasUnsavedChange = true;
                    throw;
                }

                return true;
            }
            finally
            {
                _saveGate.Release();
            }
        }

        private readonly IReadOnlyList<AchievementDefinition> _definitions;
        private readonly IAchievementProgressStore _progressStore;
        private readonly List<AchievementProgressEntity> _progresses = new();
        private readonly SemaphoreSlim _saveGate = new(1, 1);
        private AchievementSaveData _saveData;
        private bool _hasUnsavedChange;
    }
}
