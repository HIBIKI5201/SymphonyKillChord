using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;
using NUnit.Framework;

namespace KillChord.Training.Capstone.Tests.EditMode
{
    /// <summary>
    ///     Application 層の召喚・攻撃・進行の手順を確かめる。
    /// </summary>
    public sealed class CapstoneApplicationTests
    {
        /// <summary>
        ///     コストを払って5体が出現範囲の中に出ることを確かめる。
        /// </summary>
        /// <param name="randomValue"> 乱数の値。 </param>
        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(0.999f)]
        public void SpawnUnit_ConsumesCost_AndSpawnsInsideRange(float randomValue)
        {
            BattleEntity battle = CreateRunningBattle();
            battle.PlayerArmyPoint.Recover(3f);
            List<CharacterEntity> spawned = new();

            Assert.IsTrue(CreateSpawnUseCase(battle, randomValue).TryExecute(BattleTestFactory.UNIT_ID, spawned));

            Assert.AreEqual(5, spawned.Count);
            Assert.AreEqual(5, battle.Characters.Count);
            Assert.AreEqual(1f, battle.PlayerArmyPoint.Current, 0.0001f);
            PositionValue center = new(0f, -5f);
            foreach (CharacterEntity character in spawned)
            {
                Assert.LessOrEqual(character.Position.GetDistanceTo(center), 1.0001f);
            }
        }

        /// <summary>
        ///     兵力の不足・存在しないID・戦闘の開始前では、何も出ないことを確かめる。
        /// </summary>
        [Test]
        public void SpawnUnit_WhenNotAllowed_DoesNothing()
        {
            List<CharacterEntity> spawned = new();
            BattleEntity shortage = CreateRunningBattle();
            shortage.PlayerArmyPoint.Recover(1.9f);
            Assert.IsFalse(CreateSpawnUseCase(shortage, 0f).TryExecute(BattleTestFactory.UNIT_ID, spawned));

            shortage.PlayerArmyPoint.Recover(10f);
            Assert.IsFalse(CreateSpawnUseCase(shortage, 0f).TryExecute("Unknown", spawned));
            Assert.AreEqual(10f, shortage.PlayerArmyPoint.Current);

            BattleEntity notStarted = new BattleFactory().Create();
            notStarted.PlayerArmyPoint.Recover(10f);
            Assert.IsFalse(CreateSpawnUseCase(notStarted, 0f).TryExecute(BattleTestFactory.UNIT_ID, spawned));
            Assert.IsEmpty(spawned);
        }

        /// <summary>
        ///     乱数がクリティカル率を下回ったときだけ、クリティカルになることを確かめる。
        /// </summary>
        /// <param name="randomValue"> 乱数の値。 </param>
        /// <param name="expectedHealth"> 攻撃後の城の体力。 </param>
        [TestCase(0.19f, 960f)]
        [TestCase(0.2f, 980f)]
        public void Attack_UsesCriticalChance(float randomValue, float expectedHealth)
        {
            BattleEntity battle = CreateRunningBattle();
            CharacterEntity attacker = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, 5f));
            AttackUseCase attack = new(new BattleTestFactory.FixedRandomGateway(randomValue));

            Assert.IsTrue(attack.TryExecute(attacker, battle.EnemyCastle));
            Assert.AreEqual(expectedHealth, battle.EnemyCastle.Health.Current, 0.001f);

            // 攻撃速度は毎秒2回なので、0.5秒たつまで次の攻撃はできない。
            Assert.IsFalse(attack.TryExecute(attacker, battle.EnemyCastle));
            attacker.AdvanceCooldown(0.5f);
            Assert.IsTrue(attack.TryExecute(attacker, battle.EnemyCastle));
        }

        /// <summary>
        ///     届かない間は近づき、届いたら止まって攻撃し、城を壊すと勝って終わることを確かめる。
        /// </summary>
        [Test]
        public void Tick_MovesAttacksAndFinishes()
        {
            BattleEntity battle = CreateRunningBattle();
            CharacterEntity fighter = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, -5f));
            battle.AddCharacter(fighter);
            BattleTickSystem system = new(
                battle,
                new AttackUseCase(new BattleTestFactory.FixedRandomGateway(0.9f)),
                new BattleTestFactory.FixedTimeGateway(0.5f));
            List<CharacterId> removed = new();

            system.Tick(removed);
            Assert.IsTrue(fighter.IsMoving);
            Assert.AreEqual(6f, fighter.Destination.Z, 0.0001f);
            Assert.AreEqual(0.5f, battle.PlayerArmyPoint.Current, 0.0001f);

            new UpdateCharacterPositionUseCase(battle).Execute(fighter.Id, new PositionValue(0f, 4.5f));

            // 城の体力1000を20ずつ減らすため、50回の攻撃で壊れる。
            for (int i = 0; i < 49; i++)
            {
                system.Tick(removed);
            }

            Assert.IsFalse(fighter.IsMoving);
            Assert.IsTrue(battle.IsRunning);
            system.Tick(removed);
            Assert.IsTrue(battle.IsPlayerVictory);
            Assert.IsFalse(battle.IsRunning);
        }

        /// <summary>
        ///     倒れたミニオンが戦場から取り除かれ、やり直すと最初の状態に戻ることを確かめる。
        /// </summary>
        [Test]
        public void DeadCharacter_IsRemoved_AndRestartResetsBattle()
        {
            BattleEntity battle = CreateRunningBattle();
            CharacterEntity fighter = BattleTestFactory.CreateFighter(BattleSide.Player, new PositionValue(0f, -5f), 7);
            battle.AddCharacter(fighter);
            fighter.TakeDamage(100f);
            battle.EnemyCastle.TakeDamage(1000f);
            List<CharacterId> removed = new();

            new BattleTickSystem(
                battle,
                new AttackUseCase(new BattleTestFactory.FixedRandomGateway(0f)),
                new BattleTestFactory.FixedTimeGateway(1f)).Tick(removed);
            CollectionAssert.AreEqual(new[] { new CharacterId(7) }, removed);

            new StartBattleUseCase(battle).Execute();
            Assert.IsTrue(battle.IsRunning);
            Assert.IsFalse(battle.IsPlayerVictory);
            Assert.AreEqual(0f, battle.PlayerArmyPoint.Current);
            Assert.IsEmpty(battle.Characters);
        }

        /// <summary>
        ///     開始済みの戦闘を作る。
        /// </summary>
        /// <returns> 開始済みの戦闘。 </returns>
        private static BattleEntity CreateRunningBattle()
        {
            BattleEntity battle = new BattleFactory().Create();
            battle.Start();
            return battle;
        }

        /// <summary>
        ///     ユニットを出す処理を作る。
        /// </summary>
        /// <param name="battle"> 戦闘の状態。 </param>
        /// <param name="randomValue"> 乱数の値。 </param>
        /// <returns> ユニットを出す処理。 </returns>
        private static SpawnUnitUseCase CreateSpawnUseCase(BattleEntity battle, float randomValue)
        {
            BattleTestFactory.FakeMasterRepository repository = new();
            return new SpawnUnitUseCase(
                battle,
                repository,
                new CharacterFactory(repository),
                new BattleTestFactory.FixedRandomGateway(randomValue));
        }
    }
}
