using System;

namespace KillChord.Runtime.Domain.InGame.StatusEffect
{
    /// <summary>
    ///     付与中の状態効果と残り時間を保持するエンティティです。
    /// </summary>
    public class StatusEffectRuntimeEntity
    {
        /// <summary>
        ///     状態効果を指定して生成し、その継続時間を残り時間に設定する。
        /// </summary>
        /// <param name="effect"> 付与する状態効果です。 </param>
        public StatusEffectRuntimeEntity(IStatusEffect effect)
        {
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));

            RefreshDuration(effect.Duration);
        }

        /// <summary> 付与中の状態効果です。 </summary>
        public IStatusEffect Effect { get; private set; }

        /// <summary> 残りの継続時間（秒）です。解除されるまで続く効果では無限大です。 </summary>
        public float RemainingSeconds { get; private set; }

        /// <summary> 期限切れの場合はtrueです。 </summary>
        public bool IsExpired => RemainingSeconds <= 0f;

        /// <summary>
        ///     残りの継続時間を進めます。
        /// </summary>
        /// <param name="deltaTime"> 進める時間（秒）です。 </param>
        public void Advance(float deltaTime)
        {
            RemainingSeconds = Math.Max(0f, RemainingSeconds - deltaTime);
        }

        /// <summary>
        ///     効果時間を延長します。
        /// </summary>
        /// <param name="duration"> 延長する継続時間。 </param>
        public void ExtendDuration(StatusEffectDuration duration)
        {
            RemainingSeconds += ToSeconds(duration);
        }

        /// <summary>
        ///     効果時間を更新します。
        /// </summary>
        /// <param name="duration"> 更新する継続時間。 </param>
        public void RefreshDuration(StatusEffectDuration duration)
        {
            RemainingSeconds = ToSeconds(duration);
        }

        /// <summary>
        ///     状態効果を置き換えます。
        /// </summary>
        /// <param name="effect"> 置き換える状態効果。 </param>
        public void Replace(IStatusEffect effect)
        {
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));

            RefreshDuration(effect.Duration);
        }

        /// <summary>
        ///     継続時間を秒数に直します。
        /// </summary>
        /// <param name="duration"> 直す継続時間です。 </param>
        /// <returns> 秒数です。解除されるまで続く場合は無限大です。 </returns>
        private static float ToSeconds(StatusEffectDuration duration)
        {
            return duration.IsUntilRemoved ? float.PositiveInfinity : duration.Seconds;
        }
    }
}
