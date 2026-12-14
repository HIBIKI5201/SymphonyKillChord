using System.Collections.Generic;
using System.Threading;
using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Enemy
{
    /// <summary>
    ///     敵ごとの砲弾着弾タイミング（砲兵のカウントダウン、マークド敵の2連射）を検証します。
    /// </summary>
    public sealed class ShellDetonateTimingTests
    {
        /// <summary>
        ///     着弾タイミングの指定が無い敵は、既定タイミングの砲弾を1発だけ撃つことを確認します。
        /// </summary>
        [Test]
        public void ExecuteAttack_WithoutDetonateSpecs_SpawnsOneDefaultShell()
        {
            FakeShellSpawner spawner = new FakeShellSpawner();
            EnemyBattleState state = new EnemyBattleState(null, null, null);
            EnemyArtilleryAttackController controller = new EnemyArtilleryAttackController(spawner, state);

            controller.ExecuteAttack();

            CollectionAssert.AreEqual(new[] { -1 }, spawner.ShotIndices);
        }

        /// <summary>
        ///     着弾タイミングを2つ指定した敵は、指定順に2発撃つことを確認します。
        /// </summary>
        [Test]
        public void ExecuteAttack_WithTwoDetonateSpecs_SpawnsShellPerSpec()
        {
            FakeShellSpawner spawner = new FakeShellSpawner();
            MusicSyncSpec[] specs =
            {
                new MusicSyncSpec(0, 4d, 3.5d),
                new MusicSyncSpec(0, 4d, 4d),
            };
            EnemyBattleState state = new EnemyBattleState(null, null, null, false, specs);
            EnemyArtilleryAttackController controller = new EnemyArtilleryAttackController(spawner, state);

            controller.ExecuteAttack();

            CollectionAssert.AreEqual(new[] { 0, 1 }, spawner.ShotIndices);
        }

        /// <summary>
        ///     タイミングを指定した爆発予約は、砲弾の既定タイミングではなく指定タイミングで予約されることを確認します。
        /// </summary>
        [Test]
        public void ReserveDetonate_WithSpec_SchedulesGivenSpec()
        {
            FakeScheduler scheduler = new FakeScheduler();
            ShellEntity entity = new ShellEntity(new ShellAttackSpec(1f), new MusicSyncSpec(1, 4d, 4d), null);
            ShellReservationUseCase usecase = new ShellReservationUseCase(entity, scheduler);

            usecase.ReserveDetonate(new MusicSyncSpec(0, 4d, 3.5d));

            Assert.That(scheduler.Specs.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(scheduler.Specs[0].BarFlag, Is.EqualTo(0));
            Assert.That(scheduler.Specs[0].TargetBeat, Is.EqualTo(3.5d));
            Assert.That(usecase.HasDetonateReservation, Is.True);
            usecase.Dispose();
        }

        /// <summary>
        ///     タイミングを指定しない爆発予約は、砲弾の既定タイミングで予約されることを確認します。
        /// </summary>
        [Test]
        public void ReserveDetonate_WithoutSpec_SchedulesEntitySpec()
        {
            FakeScheduler scheduler = new FakeScheduler();
            ShellEntity entity = new ShellEntity(new ShellAttackSpec(1f), new MusicSyncSpec(1, 4d, 4d), null);
            ShellReservationUseCase usecase = new ShellReservationUseCase(entity, scheduler);

            usecase.ReserveDetonate();

            Assert.That(scheduler.Specs[0].BarFlag, Is.EqualTo(1));
            Assert.That(scheduler.Specs[0].TargetBeat, Is.EqualTo(4d));
            usecase.Dispose();
        }

        /// <summary>
        ///     撃たれた砲弾の番号を記録するテスト用スポナーです。
        /// </summary>
        private sealed class FakeShellSpawner : IShellSpawner
        {
            public List<int> ShotIndices { get; } = new List<int>();

            public void SpawnShell(EnemyBattleState enemyBattleState, int shotIndex)
            {
                ShotIndices.Add(shotIndex);
            }
        }

        /// <summary>
        ///     予約されたタイミングを記録するテスト用スケジューラーです。
        /// </summary>
        private sealed class FakeScheduler : IMusicActionScheduler
        {
            public List<MusicSyncSpec> Specs { get; } = new List<MusicSyncSpec>();

            public double Schedule(in MusicSyncSpec musicSpec, System.Action action, CancellationToken cancellationToken)
            {
                Specs.Add(musicSpec);
                return 0d;
            }
        }
    }
}
