using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.Achievement
{
    /// <summary>
    ///     セーブデータから求められる条件の実績を、まとめて評価するユースケース。
    ///     <para> 実績機能より前に進めていたセーブデータや、体験版から引き継いだセーブデータでも同じ手順で解除できる。 </para>
    /// </summary>
    public sealed class EvaluateAchievementUseCase
    {
        /// <summary>
        ///     評価に使うサービスを受け取って初期化する。
        /// </summary>
        /// <param name="progressService"> 実績の進み具合のサービス。 </param>
        /// <param name="saveDataStore"> セーブデータの窓口。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        public EvaluateAchievementUseCase(
            AchievementProgressService progressService,
            ISaveDataStore saveDataStore)
        {
            _progressService = progressService ?? throw new ArgumentNullException(nameof(progressService));
            _saveDataStore = saveDataStore ?? throw new ArgumentNullException(nameof(saveDataStore));
        }

        /// <summary>
        ///     現在のセーブデータで実績を評価する。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 新しく解除した実績。無い場合は空の一覧。 </returns>
        public async ValueTask<IReadOnlyList<AchievementProgressEntity>> ExecuteAsync(
            CancellationToken cancellationToken = default)
        {
            SaveData saveData = await _saveDataStore.LoadAsync(cancellationToken);
            return _progressService.RecordEach(progress =>
            {
                if (progress.IsUnlocked)
                {
                    return AchievementRecordResult.Unchanged;
                }

                AchievementDefinition definition = progress.Definition;
                int value = AchievementProgressCalculator.IsSaveDataCondition(definition.ConditionKind)
                    ? AchievementProgressCalculator.CalculateSaveDataValue(saveData, definition)
                    : progress.CurrentCount;
                return progress.RecordValue(value);
            });
        }

        private readonly AchievementProgressService _progressService;
        private readonly ISaveDataStore _saveDataStore;
    }
}
