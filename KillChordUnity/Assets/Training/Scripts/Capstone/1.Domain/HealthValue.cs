using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     体力を表す。最大値は1以上、現在値は0以上で最大値以下に保つ。
    /// </summary>
    public readonly struct HealthValue
    {
        /// <summary>
        ///     満タンの体力を作成する。
        /// </summary>
        /// <param name="max"> 最大値。1未満は1として扱う。 </param>
        public HealthValue(float max) : this(MathF.Max(MIN_MAX, max), MathF.Max(MIN_MAX, max))
        {
        }

        private HealthValue(float current, float max)
        {
            Current = current;
            Max = max;
        }

        /// <summary> 現在値。 </summary>
        public float Current { get; }

        /// <summary> 最大値。 </summary>
        public float Max { get; }

        /// <summary> 体力が無くなっているか。 </summary>
        public bool IsEmpty => Current <= 0f;

        /// <summary>
        ///     ダメージを引いた体力を返す。
        /// </summary>
        /// <param name="damage"> ダメージ。マイナスは0として扱う。 </param>
        /// <returns> 新しい体力。 </returns>
        public HealthValue Subtract(float damage)
        {
            float next = MathF.Max(0f, Current - MathF.Max(0f, damage));
            return new HealthValue(next, Max);
        }

        /// <summary>
        ///     満タンに戻した体力を返す。
        /// </summary>
        /// <returns> 新しい体力。 </returns>
        public HealthValue Restore()
        {
            return new HealthValue(Max, Max);
        }

        private const float MIN_MAX = 1f;
    }
}
