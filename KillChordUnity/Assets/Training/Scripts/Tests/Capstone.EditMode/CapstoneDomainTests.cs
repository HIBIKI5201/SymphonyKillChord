using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;
using NUnit.Framework;

namespace KillChord.Training.Capstone.Tests.EditMode
{
    /// <summary>
    ///     Domain 層の値・状態・計算を確かめる。
    /// </summary>
    public sealed class CapstoneDomainTests
    {
        /// <summary>
        ///     最低値を下回る値が、最低値に直されることを確かめる。
        /// </summary>
        [Test]
        public void Values_BelowMinimum_AreClamped()
        {
            AttackSpecValue attack = new(-1f, -1f, -1f, -1f, 0f);

            Assert.AreEqual(1f, new HealthValue(0f).Max);
            Assert.AreEqual(1f, new DefenceValue(0f).Value);
            Assert.AreEqual(1f, default(DefenceValue).Value);
            Assert.AreEqual(1f, new MoveSpeedValue(0f).Value);
            Assert.AreEqual(0f, attack.AttackPower);
            Assert.AreEqual(0f, attack.AttackRange);
            Assert.AreEqual(0f, attack.CriticalChance);
            Assert.AreEqual(1f, attack.CriticalDamage);
            Assert.IsFalse(attack.IsAttackable);
        }

        /// <summary>
        ///     体力が0より小さくならず、満タンに戻せることを確かめる。
        /// </summary>
        [Test]
        public void Health_Subtract_StopsAtZero()
        {
            HealthValue health = new HealthValue(10f).Subtract(30f);

            Assert.AreEqual(0f, health.Current);
            Assert.IsTrue(health.IsEmpty);
            Assert.AreEqual(10f, health.Restore().Current);
        }

        /// <summary>
        ///     ダメージが「攻撃力 × クリティカル倍率 ÷ 防御力」になることを確かめる。
        /// </summary>
        /// <param name="defence"> 防御力。 </param>
        /// <param name="isCritical"> クリティカルが起きたか。 </param>
        /// <param name="expected"> 期待するダメージ。 </param>
        [TestCase(20f, false, 1f)]
        [TestCase(20f, true, 2f)]
        [TestCase(1f, false, 20f)]
        [TestCase(0f, true, 40f)]
        public void Damage_IsPowerTimesCriticalDividedByDefence(float defence, bool isCritical, float expected)
        {
            AttackSpecValue attack = BattleTestFactory.CreateFighterSpec().Attack;

            float damage = DamageCalculator.Calculate(in attack, new DefenceValue(defence), isCritical);

            Assert.AreEqual(expected, damage, 0.0001f);
        }

        /// <summary>
        ///     兵力が上限で止まり、足りないときは減らないことを確かめる。
        /// </summary>
        [Test]
        public void ArmyPoint_RecoversToMax_AndRejectsShortage()
        {
            ArmyPointEntity armyPoint = new(10f, 1f);

            armyPoint.Recover(1.5f);
            Assert.IsFalse(armyPoint.TryConsume(new UnitCostValue(2)));
            Assert.AreEqual(1.5f, armyPoint.Current, 0.0001f);

            armyPoint.Recover(100f);
            Assert.AreEqual(10f, armyPoint.Current);
            Assert.IsTrue(armyPoint.TryConsume(new UnitCostValue(2)));
            Assert.AreEqual(8f, armyPoint.Current);
        }

        /// <summary>
        ///     城までの距離を、中心ではなく表面で測ることを確かめる。
        /// </summary>
        [Test]
        public void AttackRange_ToCastle_IsMeasuredFromSurface()
        {
            CastleEntity castle = new BattleFactory().Create().EnemyCastle;

            // 敵の城の手前の面は、縦方向6メートルの位置にある。
            CharacterEntity inRange = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, 4f));
            CharacterEntity outOfRange = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, 3.9f));

            Assert.IsTrue(inRange.IsInAttackRange(castle));
            Assert.IsFalse(outOfRange.IsInAttackRange(castle));
        }

        /// <summary>
        ///     城より近い敵のミニオンが、先に狙われることを確かめる。
        /// </summary>
        [Test]
        public void FindNearestOpponent_PrefersCloserCharacter()
        {
            BattleEntity battle = new BattleFactory().Create();
            CharacterEntity attacker = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, 0f), 1);
            CharacterEntity ally = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, 1f), 2);
            CharacterEntity enemy = BattleTestFactory.CreateFighter(BattleSide.Enemy, new PositionValue(0f, 3f), 3);
            battle.Start();
            battle.AddCharacter(attacker);
            battle.AddCharacter(ally);

            Assert.AreSame(battle.EnemyCastle, battle.FindNearestOpponent(attacker));

            battle.AddCharacter(enemy);
            Assert.AreSame(enemy, battle.FindNearestOpponent(attacker));
        }
    }
}
