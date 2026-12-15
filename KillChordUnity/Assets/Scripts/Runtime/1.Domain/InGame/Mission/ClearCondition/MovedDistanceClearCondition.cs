using System;

namespace KillChord.Runtime.Domain.InGame.Mission.ClearCondition
{
    /// <summary>
    ///     プレイヤーが一定の距離を移動するとクリアとなる条件。
    ///     目標ステップで使う場合は、ステップを始めた時点からの距離で判定します。
    /// </summary>
    public sealed class MovedDistanceClearCondition : IMissionClearCondition, IObjectiveSequenceStepCondition
    {
        /// <summary>
        ///     必要な移動距離を指定して生成します。
        /// </summary>
        /// <param name="requiredDistance"> クリアに必要な移動距離（m）です。0より大きい有限の値です。 </param>
        public MovedDistanceClearCondition(float requiredDistance)
        {
            if (requiredDistance <= 0f || float.IsNaN(requiredDistance) || float.IsInfinity(requiredDistance))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(requiredDistance),
                    requiredDistance,
                    "必要な移動距離は0より大きい有限の値である必要があります。");
            }

            _requiredDistance = requiredDistance;
        }

        /// <summary>
        ///     ステップを始めてから移動した距離を取得します。必要な距離を超えた分は含めません。
        /// </summary>
        /// <param name="progress"> ミッションの進行状況。 </param>
        /// <returns> 移動した距離（m）。0以上、必要な距離以下です。 </returns>
        public float GetCurrentDistance(MissionProgress progress)
        {
            return Math.Clamp(progress.MovedDistance.Value - _baselineDistance, 0f, _requiredDistance);
        }

        /// <summary> クリアに必要な移動距離（m）です。 </summary>
        public float RequiredDistance => _requiredDistance;

        /// <summary>
        ///     条件の説明文を取得します。
        /// </summary>
        /// <returns> 説明文。 </returns>
        public string GetDescription()
        {
            return $"{_requiredDistance}m以上移動する。";
        }

        /// <summary>
        ///     条件が満たされているかどうかを判定します。
        /// </summary>
        /// <param name="progress"> ミッションの進行状況。 </param>
        /// <returns> 条件を満たしている場合は true、そうでない場合は false。 </returns>
        public bool IsSatisfied(MissionProgress progress)
        {
            return progress.MovedDistance.Value - _baselineDistance >= _requiredDistance;
        }

        /// <summary>
        ///     ステップを始めてから移動した距離を取得します。必要な距離を超えた分は数えません。
        /// </summary>
        /// <param name="progress"> ミッションの進行状況。 </param>
        /// <returns> ステップを始めてから移動した距離（m）。0から必要な距離までの値です。 </returns>
        public float GetStepDistance(MissionProgress progress)
        {
            float distance = progress.MovedDistance.Value - _baselineDistance;
            return Math.Clamp(distance, 0f, _requiredDistance);
        }

        /// <inheritdoc />
        public void BeginStep(MissionProgress progress)
        {
            _baselineDistance = progress.MovedDistance.Value;
        }

        /// <summary> クリアに必要な移動距離（m）。 </summary>
        private readonly float _requiredDistance;
        /// <summary> ステップを始めた時点の移動距離（m）。 </summary>
        private float _baselineDistance;
    }
}
