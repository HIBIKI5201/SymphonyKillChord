using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Battle
{
    /// <summary>
    ///     状態効果の残り時間が、時間を進める呼び出しだけで変わることを検証します。
    /// </summary>
    public sealed class StatusEffectSystemTests
    {
        /// <summary>
        ///     残り時間の分だけ進めると、効果が消えて期限切れが1回だけ通知されることを確認します。
        /// </summary>
        [Test]
        public void Tick_EffectExpires_RemovesAndNotifiesOnce()
        {
            StatusEffectSystem system = new StatusEffectSystem();
            FakeStatusEffect effect = new FakeStatusEffect(StatusEffectDuration.FromSeconds(DURATION_SECONDS));
            system.Add(effect);

            system.Tick(DURATION_SECONDS * 0.5f);
            Assert.That(system.TryGet(EFFECT_ID, out _), Is.True);
            Assert.That(effect.ExpiredCount, Is.Zero);

            system.Tick(DURATION_SECONDS * 0.5f);
            Assert.That(system.TryGet(EFFECT_ID, out _), Is.False);
            Assert.That(effect.ExpiredCount, Is.EqualTo(1));

            system.Tick(DURATION_SECONDS);
            Assert.That(effect.ExpiredCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     解除されるまで続く効果は、時間を進めても消えないことを確認します。
        /// </summary>
        [Test]
        public void Tick_UntilRemoved_KeepsEffect()
        {
            StatusEffectSystem system = new StatusEffectSystem();
            system.Add(new FakeStatusEffect(StatusEffectDuration.UntilRemoved));

            system.Tick(LONG_SECONDS);

            Assert.That(system.TryGet(EFFECT_ID, out _), Is.True);
        }

        /// <summary>
        ///     付け直すと、残り時間が効果の長さに戻ることを確認します。
        /// </summary>
        [Test]
        public void Add_RefreshDuration_RestartsRemainingTime()
        {
            StatusEffectSystem system = new StatusEffectSystem();
            StatusEffectDuration duration = StatusEffectDuration.FromSeconds(DURATION_SECONDS);
            system.Add(new FakeStatusEffect(duration));
            system.Tick(DURATION_SECONDS * 0.75f);

            system.Add(new FakeStatusEffect(duration));
            system.Tick(DURATION_SECONDS * 0.75f);

            Assert.That(system.TryGet(EFFECT_ID, out _), Is.True);
        }

        private const float DURATION_SECONDS = 2f;
        private const float LONG_SECONDS = 10000f;
        private static readonly StatusEffectId EFFECT_ID = new("Test.Fake");

        /// <summary>
        ///     期限切れの通知を数えるテスト用の状態効果です。
        /// </summary>
        private sealed class FakeStatusEffect : IStatusEffect, IStatusEffectExpiredHandler
        {
            /// <summary>
            ///     継続時間を指定して生成します。
            /// </summary>
            /// <param name="duration"> 継続時間です。 </param>
            public FakeStatusEffect(StatusEffectDuration duration)
            {
                Duration = duration;
            }

            /// <inheritdoc />
            public StatusEffectId Id => EFFECT_ID;

            /// <inheritdoc />
            public StatusEffectCategory Category => StatusEffectCategory.Buff;

            /// <inheritdoc />
            public StatusEffectDuration Duration { get; }

            /// <inheritdoc />
            public StatusEffectReapplyPolicy ReapplyPolicy => StatusEffectReapplyPolicy.RefreshDuration;

            /// <summary> 期限切れが通知された回数です。 </summary>
            public int ExpiredCount { get; private set; }

            /// <inheritdoc />
            public void OnExpired()
            {
                ExpiredCount++;
            }
        }
    }
}
