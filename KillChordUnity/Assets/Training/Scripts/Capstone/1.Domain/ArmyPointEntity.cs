using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     ユニットを出すための兵力。時間で回復し、上限を超えない。
    /// </summary>
    public sealed class ArmyPointEntity
    {
        /// <summary>
        ///     兵力を0の状態で作成する。
        /// </summary>
        /// <param name="max"> 上限。 </param>
        /// <param name="recoveryPerSecond"> 1秒間の回復量。 </param>
        public ArmyPointEntity(float max, float recoveryPerSecond)
        {
            Max = MathF.Max(0f, max);
            _recoveryPerSecond = MathF.Max(0f, recoveryPerSecond);
        }

        /// <summary> 現在の兵力。 </summary>
        public float Current => _current;

        /// <summary> 兵力の上限。 </summary>
        public float Max { get; }

        /// <summary>
        ///     時間の経過に合わせて回復する。
        /// </summary>
        /// <param name="deltaTime"> 経過した秒数。 </param>
        public void Recover(float deltaTime)
        {
            _current = MathF.Min(Max, _current + _recoveryPerSecond * MathF.Max(0f, deltaTime));
        }

        /// <summary>
        ///     コストを払えるかを返す。
        /// </summary>
        /// <param name="cost"> 必要なコスト。 </param>
        /// <returns> 払えるならtrue。 </returns>
        public bool CanConsume(UnitCostValue cost)
        {
            return _current >= cost.Value;
        }

        /// <summary>
        ///     コストを払う。足りないときは何も変えない。
        /// </summary>
        /// <param name="cost"> 払うコスト。 </param>
        /// <returns> 払えたならtrue。 </returns>
        public bool TryConsume(UnitCostValue cost)
        {
            if (!CanConsume(cost))
            {
                return false;
            }

            _current -= cost.Value;
            return true;
        }

        /// <summary>
        ///     兵力を0に戻す。
        /// </summary>
        public void Reset()
        {
            _current = 0f;
        }

        private readonly float _recoveryPerSecond;
        private float _current;
    }
}
