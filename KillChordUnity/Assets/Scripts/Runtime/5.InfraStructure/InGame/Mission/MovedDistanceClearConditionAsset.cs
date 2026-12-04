using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.InGame.Mission
{
    /// <summary>
    ///     移動距離クリア条件のアセットクラス。
    /// </summary>
    [Serializable]
    public class MovedDistanceClearConditionAsset : MissionClearConditionAssetBase
    {
        /// <summary>
        ///     クリア条件を生成します。
        /// </summary>
        /// <returns>クリア条件。</returns>
        public override IMissionClearCondition Create(EnemyMissionKeyRepository missionKeyRepository)
        {
            if (_requiredDistance <= 0f)
            {
                throw new InvalidOperationException($"{nameof(_requiredDistance)} must be greater than 0.");
            }

            return new MovedDistanceClearCondition(_requiredDistance);
        }

        /// <summary>
        ///     サマリーを構築します。
        /// </summary>
        /// <returns>サマリー文字列。</returns>
        protected override string BuildSummary()
        {
            return $"{_requiredDistance}m以上移動する条件";
        }

        [SerializeField, Min(0.1f), Tooltip("クリアに必要な移動距離（m）。")] private float _requiredDistance = 5f;
    }
}
