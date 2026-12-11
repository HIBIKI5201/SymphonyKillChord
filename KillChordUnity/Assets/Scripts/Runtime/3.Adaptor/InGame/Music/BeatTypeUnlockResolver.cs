using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     ステージの進行状況から、使える拍子を決めるクラス。
    ///     拍子（Music）とステージ（StageSelect）の橋渡しをAdaptor層に閉じ込める。
    /// </summary>
    public sealed class BeatTypeUnlockResolver
    {
        /// <summary>
        ///     新しいリゾルバーを生成する。
        /// </summary>
        /// <param name="unlockStageIds"> 拍子ごとの解放条件のステージ。含まれない拍子は最初から使える。 </param>
        public BeatTypeUnlockResolver(IReadOnlyDictionary<BeatType, StageId> unlockStageIds)
        {
            _unlockStageIds = unlockStageIds ?? throw new ArgumentNullException(nameof(unlockStageIds));
        }

        /// <summary>
        ///     クリア済みのステージと挑戦中のステージから、使える拍子を求める。
        ///     解放条件のステージに挑戦中の場合も、その拍子を使える。
        /// </summary>
        /// <param name="allBeatTypes"> 設定されている全ての拍子。 </param>
        /// <param name="clearedStageIds"> クリア済みのステージID。 </param>
        /// <param name="currentStageId"> 挑戦中のステージID。無い場合はnull。 </param>
        /// <returns> 使える拍子。 </returns>
        public IReadOnlyList<BeatType> ResolveAvailableBeatTypes(
            IReadOnlyList<BeatType> allBeatTypes,
            IReadOnlyCollection<StageId> clearedStageIds,
            StageId? currentStageId)
        {
            if (allBeatTypes == null)
            {
                throw new ArgumentNullException(nameof(allBeatTypes));
            }

            if (clearedStageIds == null)
            {
                throw new ArgumentNullException(nameof(clearedStageIds));
            }

            HashSet<StageId> clearedStages = new(clearedStageIds);
            List<BeatType> availableBeatTypes = new(allBeatTypes.Count);
            for (int i = 0; i < allBeatTypes.Count; i++)
            {
                BeatType beatType = allBeatTypes[i];
                bool isUnlocked = !_unlockStageIds.TryGetValue(beatType, out StageId unlockStageId)
                    || clearedStages.Contains(unlockStageId)
                    || (currentStageId.HasValue && currentStageId.Value.Equals(unlockStageId));
                if (isUnlocked)
                {
                    availableBeatTypes.Add(beatType);
                }
            }

            return availableBeatTypes;
        }

        private readonly IReadOnlyDictionary<BeatType, StageId> _unlockStageIds;
    }
}
