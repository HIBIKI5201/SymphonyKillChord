using System;
using KillChord.Runtime.Adaptor.OutGame.Skill;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Buff;
using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Application.InGame.Target;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using KillChord.Runtime.Utility.Persistent;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     パラメータ改修で追加したバリア上限およびクリティカル率補正の挙動を検証します。
    /// </summary>
    public sealed class SkillBalanceBuffTests
    {
        /// <summary>
        ///     BarrierGainBuffに上限を指定したとき、累積バリア量が上限を超えないことを確認します。
        /// </summary>
        [Test]
        public void BarrierGainBuff_WithBarrierCap_ClampsAccumulatedBarrier()
        {
            CharacterEntity player = CreateCharacter("Player", 100f, 0f);
            CharacterEntity enemy = CreateCharacter("Enemy", 1000f, 0f);
            BarrierGainBuff buff = new BarrierGainBuff(
                player,
                barrierGainRate: 0.05f,
                durationSeconds: 6f,
                StatusEffectReapplyPolicy.Replace,
                barrierCap: 50f);

            AttackResult hitResult = new AttackResult(
                new Damage(600f),
                isCritical: false,
                appliedDamage: new Damage(600f),
                isJustHit: true);
            DamageDealtContext context = new DamageDealtContext(player, enemy, hitResult, DamageAttackType.Normal);

            buff.OnDamageDealt(context);
            Assert.That(player.CurrentBarrier, Is.EqualTo(30f).Within(TOLERANCE));

            buff.OnDamageDealt(context);
            Assert.That(player.CurrentBarrier, Is.EqualTo(50f).Within(TOLERANCE));
        }

        /// <summary>
        ///     BarrierGainBuffの上限を省略した場合、従来どおり上限なしで加算されることを確認します。
        /// </summary>
        [Test]
        public void BarrierGainBuff_DefaultCap_AllowsBarrierUpToMaxHealth()
        {
            CharacterEntity player = CreateCharacter("Player", 100f, 0f);
            CharacterEntity enemy = CreateCharacter("Enemy", 1000f, 0f);
            BarrierGainBuff buff = new BarrierGainBuff(
                player,
                barrierGainRate: 0.05f,
                durationSeconds: 6f,
                StatusEffectReapplyPolicy.Replace);

            AttackResult hitResult = new AttackResult(
                new Damage(1500f),
                isCritical: false,
                appliedDamage: new Damage(1500f),
                isJustHit: true);
            DamageDealtContext context = new DamageDealtContext(player, enemy, hitResult, DamageAttackType.Normal);

            buff.OnDamageDealt(context);
            Assert.That(player.CurrentBarrier, Is.EqualTo(75f).Within(TOLERANCE));
        }

        /// <summary>
        ///     BarrierGainBuffに負のバリア上限を渡すと例外になることを確認します。
        /// </summary>
        [Test]
        public void BarrierGainBuff_NegativeCap_ThrowsArgumentOutOfRangeException()
        {
            CharacterEntity player = CreateCharacter("Player", 100f, 0f);

            Assert.That(
                () => new BarrierGainBuff(
                    player,
                    barrierGainRate: 0.05f,
                    durationSeconds: 6f,
                    StatusEffectReapplyPolicy.Replace,
                    barrierCap: -1f),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        /// <summary>
        ///     CriticalDamageFieldBuffが範囲内の対象にだけクリティカル率ボーナスを加算することを確認します。
        /// </summary>
        [Test]
        public void CriticalDamageFieldBuff_ModifyCriticalChance_AppliesOnlyWithinRange()
        {
            CharacterEntity player = CreateCharacter("Player", 100f, 0.05f);
            CharacterEntity inRangeEnemy = CreateCharacter("InRange", 1000f, 0f);
            CharacterEntity outOfRangeEnemy = CreateCharacter("OutOfRange", 1000f, 0f);
            StubRangeQuery rangeQuery = new StubRangeQuery(inRangeEnemy);

            CriticalDamageFieldBuff buff = new CriticalDamageFieldBuff(
                rangeQuery,
                range: 14f,
                criticalDamageMultiplier: 5f,
                durationSeconds: 10f,
                StatusEffectReapplyPolicy.Replace,
                criticalChanceBonus: 0.3f);

            CriticalChance boosted = buff.ModifyCriticalChance(player, inRangeEnemy, player.CriticalChance);
            CriticalChance unchanged = buff.ModifyCriticalChance(player, outOfRangeEnemy, player.CriticalChance);

            Assert.That(boosted.Value, Is.EqualTo(0.35f).Within(TOLERANCE));
            Assert.That(unchanged.Value, Is.EqualTo(0.05f).Within(TOLERANCE));
        }

        /// <summary>
        ///     CriticalStepがStatusEffectSystem経由でクリティカル率ボーナスを適用することを確認します。
        /// </summary>
        [Test]
        public void CriticalStep_UsesStatusEffectCriticalChanceModifiers()
        {
            StatusEffectSystem statusEffectSystem = new StatusEffectSystem(() => 0f);
            CharacterEntity player = CreateCharacter("Player", 100f, 0f, statusEffectSystem);
            CharacterEntity inRangeEnemy = CreateCharacter("InRange", 1000f, 0f);
            CharacterEntity outOfRangeEnemy = CreateCharacter("OutOfRange", 1000f, 0f);

            statusEffectSystem.Add(new CriticalDamageFieldBuff(
                new StubRangeQuery(inRangeEnemy),
                range: 14f,
                criticalDamageMultiplier: 5f,
                durationSeconds: 10f,
                StatusEffectReapplyPolicy.Replace,
                criticalChanceBonus: 1f));

            AttackDefinition attackDefinition = new AttackDefinition(
                "TestAttack",
                new AttackSpec(new CriticalMultiplier(1.5f), new Damage(0f)),
                new AttackPipeline(Array.Empty<IAttackStep>()));
            CriticalStep step = new CriticalStep();

            AttackStepContext inRangeResult = step.Execute(new AttackStepContext(
                attackDefinition,
                player,
                inRangeEnemy,
                isJustHit: false,
                new Damage(100f)));
            AttackStepContext outOfRangeResult = step.Execute(new AttackStepContext(
                attackDefinition,
                player,
                outOfRangeEnemy,
                isJustHit: false,
                new Damage(100f)));

            Assert.That(inRangeResult.CriticalCount, Is.EqualTo(1));
            Assert.That(inRangeResult.Damage.Value, Is.EqualTo(500f).Within(TOLERANCE));
            Assert.That(outOfRangeResult.CriticalCount, Is.EqualTo(0));
            Assert.That(outOfRangeResult.Damage.Value, Is.EqualTo(100f).Within(TOLERANCE));
        }

        /// <summary>
        ///     SkillEffectDescriptionFormatterがBarrierCapとCriticalChanceBonusを展開することを確認します。
        /// </summary>
        [Test]
        public void SkillEffectDescriptionFormatter_FormatsNewBalancePlaceholders()
        {
            SkillEffectDescriptionFormatter formatter = new SkillEffectDescriptionFormatter();

            string formatted = formatter.Format(
                "上限{BarrierCap} / 会心率+{CriticalChanceBonus}",
                new[]
                {
                    new SkillEffectParameter(SkillEffectParameterId.BarrierCap, 50d, SkillEffectValueFormat.Number),
                    new SkillEffectParameter(SkillEffectParameterId.CriticalChanceBonus, 0.3d, SkillEffectValueFormat.Percent),
                });

            Assert.That(formatted, Is.EqualTo("上限50 / 会心率+30%"));
        }

        private const float TOLERANCE = 0.0001f;

        /// <summary>
        ///     テスト用のキャラクターエンティティを生成します。
        /// </summary>
        private static CharacterEntity CreateCharacter(
            string name,
            float maxHealth,
            float criticalChance,
            IStatusEffectSystem statusEffectSystem = null)
        {
            return new CharacterEntity(
                new CharacterName(name),
                new HealthEntity(maxHealth),
                new CharacterCombatSpec(Array.Empty<AttackDefinition>()),
                new Damage(100f),
                statusEffectSystem ?? new StatusEffectSystem(() => 0f),
                new CriticalChance(criticalChance));
        }

        /// <summary>
        ///     特定の敵だけを範囲内とみなすテスト用範囲判定。
        /// </summary>
        private sealed class StubRangeQuery : IPlayerTargetRangeQuery
        {
            /// <summary>
            ///     範囲内とする対象を指定して生成します。
            /// </summary>
            public StubRangeQuery(CharacterEntity targetInRange)
            {
                _targetInRange = targetInRange;
            }

            /// <summary>
            ///     指定対象が範囲内かを返します。
            /// </summary>
            public bool IsWithinRange(CharacterEntity target, float range)
            {
                return ReferenceEquals(target, _targetInRange);
            }

            private readonly CharacterEntity _targetInRange;
        }
    }
}
