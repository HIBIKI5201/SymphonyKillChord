using System.Collections.Generic;
using KillChord.Training.Capstone.Adaptor;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;
using KillChord.Training.Capstone.View;
using NUnit.Framework;

namespace KillChord.Training.Capstone.Tests.EditMode
{
    /// <summary>
    ///     Adaptor 層の画面の進行と、ViewModel への受け渡しを確かめる。
    /// </summary>
    public sealed class CapstoneAdaptorTests
    {
        /// <summary>
        ///     タイトルから開始し、召喚・勝利・やり直しまで画面が切り替わることを確かめる。
        /// </summary>
        [Test]
        public void Screen_GoesFromTitleToVictoryAndRetry()
        {
            BattleEntity battle = new BattleFactory().Create();
            BattleTestFactory.FakeMasterRepository repository = new();
            BattleTestFactory.FixedRandomGateway random = new(0.9f);
            BattleQueryService query = new(battle, repository);
            FakeLifecycle lifecycle = new();
            ScreenTransitionSignal transitionSignal = new();
            UnitSpawnSignal spawnSignal = new();
            using ScreenStateViewModel screen = new();
            using BattleHudViewModel hud = new();
            using UnitCardViewModel card = new();
            BattleHudPresenter presenter = new(query, hud);
            presenter.RegisterCard(BattleTestFactory.UNIT_ID, card);
            using UnitSpawnController spawnController = new(
                spawnSignal,
                new SpawnUnitUseCase(battle, repository, new CharacterFactory(repository), random),
                lifecycle);
            using BattleScreenCoordinator coordinator = new(
                transitionSignal,
                screen,
                new GameFlowController(new StartBattleUseCase(battle), lifecycle),
                presenter,
                new CharacterRegistry(),
                lifecycle,
                new BattleTickSystem(
                    battle,
                    new AttackUseCase(random),
                    new BattleTestFactory.FixedTimeGateway(1f)),
                query);

            coordinator.ShowTitle();
            coordinator.Tick();
            Assert.AreEqual(ScreenKind.Title, screen.Current.CurrentValue);
            Assert.AreEqual(0f, hud.ArmyPoint.CurrentValue);

            transitionSignal.Request(new ScreenTransitionRequestDto(ScreenKind.InGame));
            coordinator.Tick();
            Assert.AreEqual(ScreenKind.InGame, screen.Current.CurrentValue);
            Assert.IsFalse(card.CanSpawn.CurrentValue);

            coordinator.Tick();
            Assert.IsTrue(card.CanSpawn.CurrentValue);
            Assert.AreEqual(0.2f, hud.ArmyPointRate.CurrentValue, 0.0001f);

            spawnSignal.Request(new UnitSpawnRequestDto(BattleTestFactory.UNIT_ID));
            Assert.AreEqual(5, lifecycle.CreatedCount);

            battle.EnemyCastle.TakeDamage(1000f);
            coordinator.Tick();
            Assert.AreEqual(ScreenKind.Victory, screen.Current.CurrentValue);
            Assert.AreEqual(0f, hud.EnemyCastleHealth.CurrentValue);

            transitionSignal.Request(new ScreenTransitionRequestDto(ScreenKind.InGame));
            Assert.AreEqual(ScreenKind.InGame, screen.Current.CurrentValue);
            Assert.AreEqual(2, lifecycle.RemoveAllCount);
        }

        /// <summary>
        ///     ミニオンの表示の生成と破棄の回数だけを数える。
        /// </summary>
        private sealed class FakeLifecycle : ICharacterLifecycle
        {
            /// <summary> 生成した数。 </summary>
            public int CreatedCount { get; private set; }

            /// <summary> すべて取り除いた回数。 </summary>
            public int RemoveAllCount { get; private set; }

            /// <inheritdoc />
            public void Create(CharacterEntity character)
            {
                CreatedCount++;
            }

            /// <inheritdoc />
            public void Remove(CharacterId id)
            {
            }

            /// <inheritdoc />
            public void RemoveAll()
            {
                RemoveAllCount++;
            }
        }
    }
}
