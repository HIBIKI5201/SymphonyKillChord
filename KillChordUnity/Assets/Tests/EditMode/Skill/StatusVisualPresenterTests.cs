using KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Buff;
using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using KillChord.Runtime.Utility.Persistent;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     バリア・強化・弱体化が続いている間の表示が、状態の変化に合わせて出し入れされることを検証します。
    /// </summary>
    public sealed class StatusVisualPresenterTests
    {
        /// <summary>
        ///     テストごとにプレイヤーと敵1体、表示の反映先を作り直します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _time = 0f;
            _player = CreateCharacter("player");
            _enemy = CreateCharacter("enemy");
            _targetSystem = new StubTargetSystem();
            _targetSystem.RegisterTarget(new StubTarget(_enemy.Id, new Vector3(0f, 2f, 5f)));
            TargetEntityRegistry registry = new TargetEntityRegistry();
            registry.RegisterEntity(_enemy.Id, _enemy);
            _spawner = new SpySpawner();
            _presenter = new StatusVisualPresenter(
                _player, () => Vector3.zero, _targetSystem, registry, _spawner);
        }

        /// <summary>
        ///     購読を残さないよう、テストごとにPresenterを破棄します。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
        }

        /// <summary>
        ///     バリアを持っている間だけ保持の表示を出し、毎フレーム出し直さないことを検証します。
        /// </summary>
        [Test]
        public void Tick_バリアを持っている間だけ保持の表示を出す()
        {
            _presenter.Tick();
            Assert.That(_spawner.Visible, Is.Empty);

            _player.AddBarrier(30f);
            _presenter.Tick();
            _presenter.Tick();
            Assert.That(_spawner.Visible, Is.EquivalentTo(new[] { (_player.Id, StatusVisualType.Barrier) }));
            Assert.That(_spawner.ShowCount, Is.EqualTo(1));

            _player.ClearBarrier();
            _presenter.Tick();
            Assert.That(_spawner.Visible, Is.Empty);
        }

        /// <summary>
        ///     ダメージの処理が無くても、効果時間が切れたらバリアの表示を消し、枯渇の表示は出さないことを検証します。
        /// </summary>
        [Test]
        public void Tick_バリアの効果時間が切れたら枯渇の表示を出さずに消す()
        {
            _player.StatusEffectSystem.Add(
                new BarrierGainBuff(_player, 0.5f, 5f, StatusEffectReapplyPolicy.RefreshDuration));
            _player.AddBarrier(30f);
            _presenter.Tick();

            _time = 5.1f;
            _presenter.Tick();

            Assert.That(_spawner.Visible, Is.Empty);
            Assert.That(_spawner.OneShots, Is.Empty);
        }

        /// <summary>
        ///     バリアが攻撃を防いだとき、攻撃した敵の水平方向へ防御の表示を出すことを検証します。
        /// </summary>
        [Test]
        public void BarrierAbsorbed_攻撃を受けた方向へ防御の表示を出す()
        {
            _player.AddBarrier(30f);

            Attack(10f);

            Assert.That(_player.CurrentBarrier, Is.EqualTo(20f));
            Assert.That(_spawner.OneShots, Is.EqualTo(new[] { (StatusVisualType.BarrierGuard, Vector3.forward) }));
        }

        /// <summary>
        ///     攻撃でバリアが無くなったとき、防御に続けて枯渇の表示を出すことを検証します。
        /// </summary>
        [Test]
        public void BarrierAbsorbed_バリアが無くなったら枯渇の表示も出す()
        {
            _player.AddBarrier(5f);

            Attack(10f);

            Assert.That(_spawner.OneShots, Is.EqualTo(new[]
            {
                (StatusVisualType.BarrierGuard, Vector3.forward),
                (StatusVisualType.BarrierBreak, Vector3.zero),
            }));
        }

        /// <summary>
        ///     プレイヤーの強化と敵の弱体化を、付いている間だけそれぞれの対象に出すことを検証します。
        /// </summary>
        [Test]
        public void Tick_強化と弱体化を効果時間の間だけ対象に出す()
        {
            _player.StatusEffectSystem.Add(
                new AttackPowerIncreaseBuff(10f, 4f));
            _enemy.StatusEffectSystem.Add(
                new AttackPowerReductionDebuff(10f, 8f));
            _presenter.Tick();
            Assert.That(_spawner.Visible, Is.EquivalentTo(new[]
            {
                (_player.Id, StatusVisualType.AttackPowerIncrease),
                (_enemy.Id, StatusVisualType.AttackPowerReduction),
            }));

            _time = 5f;
            _presenter.Tick();
            Assert.That(
                _spawner.Visible,
                Is.EquivalentTo(new[] { (_enemy.Id, StatusVisualType.AttackPowerReduction) }));
        }

        /// <summary>
        ///     敵の現在位置が体の中心を指していても、表示は足元に出すことを検証します。
        /// </summary>
        [Test]
        public void Tick_敵の表示は表示範囲の下端の高さに出す()
        {
            _enemy.StatusEffectSystem.Add(
                new AttackPowerReductionDebuff(10f, 8f));

            _presenter.Tick();

            Assert.That(_spawner.LastShowPosition, Is.EqualTo(new Vector3(0f, 1f, 5f)));
            Assert.That(_spawner.LastMovedPosition, Is.EqualTo(new Vector3(0f, 1f, 5f)));
        }

        /// <summary>
        ///     敵の登録が外れたら、弱体化が残っていても表示を消すことを検証します。
        /// </summary>
        [Test]
        public void Tick_敵の登録が外れたら表示を消す()
        {
            _enemy.StatusEffectSystem.Add(
                new AttackPowerReductionDebuff(10f, 8f));
            _presenter.Tick();
            Assert.That(_spawner.Visible, Has.Count.EqualTo(1));

            _targetSystem.Targets.Clear();
            _presenter.Tick();

            Assert.That(_spawner.Visible, Is.Empty);
        }

        /// <summary>
        ///     バリア量が実際に変わったときだけ、変化後の量を通知することを検証します。
        /// </summary>
        [Test]
        public void OnBarrierChanged_量が変わったときだけ通知する()
        {
            List<float> notified = new List<float>();
            _player.OnBarrierChanged += notified.Add;

            _player.ClearBarrier();
            _player.AddBarrier(30f);
            _player.AbsorbBarrier(new Damage(10f), out _);
            _player.Reset();

            Assert.That(notified, Is.EqualTo(new[] { 30f, 20f, 0f }));
        }

        private float _time;
        private CharacterEntity _player;
        private CharacterEntity _enemy;
        private StubTargetSystem _targetSystem;
        private SpySpawner _spawner;
        private StatusVisualPresenter _presenter;

        /// <summary>
        ///     敵からプレイヤーへの攻撃を1回処理します。
        /// </summary>
        /// <param name="damage"> 与えるダメージ。 </param>
        private void Attack(float damage)
        {
            DamageExecutor.Execute(
                _enemy, _player, new AttackResult(new Damage(damage), false), DamageAttackType.Normal);
        }

        /// <summary>
        ///     テスト用の時刻で動くキャラクターを生成します。
        /// </summary>
        /// <param name="name"> キャラクターの名前。 </param>
        /// <returns> 生成したキャラクター。 </returns>
        private CharacterEntity CreateCharacter(string name)
        {
            return new CharacterEntity(
                new CharacterName(name),
                new HealthEntity(100f),
                new CharacterCombatSpec(Array.Empty<AttackDefinition>()),
                new Damage(10f),
                new StatusEffectSystem(() => _time));
        }

        /// <summary>
        ///     出ている表示を記録するテスト用の反映先。
        /// </summary>
        private sealed class SpySpawner : IStatusVisualSpawner
        {
            /// <summary> 出ている続く表示。 </summary>
            public List<(Guid OwnerId, StatusVisualType Type)> Visible { get; } = new();

            /// <summary> 再生した一度だけの表示。 </summary>
            public List<(StatusVisualType Type, Vector3 Direction)> OneShots { get; } = new();

            /// <summary> 続く表示を出した回数。 </summary>
            public int ShowCount { get; private set; }

            /// <summary> 最後に続く表示を出した位置。 </summary>
            public Vector3 LastShowPosition { get; private set; }

            /// <summary> 最後に表示を動かした位置。 </summary>
            public Vector3 LastMovedPosition { get; private set; }

            /// <inheritdoc />
            public void Show(Guid ownerId, StatusVisualType type, Vector3 position)
            {
                ShowCount++;
                LastShowPosition = position;
                Visible.Add((ownerId, type));
            }

            /// <inheritdoc />
            public void Hide(Guid ownerId, StatusVisualType type)
            {
                Visible.Remove((ownerId, type));
            }

            /// <inheritdoc />
            public void PlayOnce(Guid ownerId, StatusVisualType type, Vector3 position, Vector3 direction)
            {
                OneShots.Add((type, direction));
            }

            /// <inheritdoc />
            public void MoveOwner(Guid ownerId, Vector3 position)
            {
                LastMovedPosition = position;
            }

            /// <inheritdoc />
            public void Clear()
            {
                Visible.Clear();
            }
        }

        /// <summary>
        ///     位置が固定のテスト用ターゲット。
        /// </summary>
        private sealed class StubTarget : ITargetableViewModel, ITargetBoundsViewModel
        {
            /// <summary>
            ///     IDと位置を指定して生成します。
            /// </summary>
            /// <param name="targetId"> ターゲットのID。 </param>
            /// <param name="position"> ターゲットの位置。 </param>
            public StubTarget(Guid targetId, Vector3 position)
            {
                TargetId = targetId;
                Position = position;
            }

            /// <inheritdoc />
            public Guid TargetId { get; }

            /// <inheritdoc />
            public Vector3 Position { get; }

            /// <summary> 高さ2の体の中心に現在位置がある範囲。 </summary>
            public Bounds WorldBounds => new Bounds(Position, new Vector3(1f, 2f, 1f));

            /// <inheritdoc />
            public bool IsAlive => true;

            /// <inheritdoc />
            public float CurrentHealth => 100f;
        }

        /// <summary>
        ///     登録の一覧だけを扱うテスト用ターゲットシステム。
        /// </summary>
        private sealed class StubTargetSystem : ITargetSystemViewModel
        {
            /// <summary> 登録中のターゲット。 </summary>
            public List<ITargetableViewModel> Targets { get; } = new();

            /// <inheritdoc />
            public void RegisterTarget(ITargetableViewModel targetable) => Targets.Add(targetable);

            /// <inheritdoc />
            public void UnregisterTarget(ITargetableViewModel targetable) => Targets.Remove(targetable);

            /// <inheritdoc />
            public ITargetableViewModel[] GetRegisteredTargetsSnapshot() => Targets.ToArray();

            /// <inheritdoc />
            public void CopyRegisteredTargetsTo(List<ITargetableViewModel> destination)
            {
                destination.Clear();
                destination.AddRange(Targets);
            }

            /// <inheritdoc />
            public bool TryGetCurrentTarget(out ITargetableViewModel targetable)
            {
                targetable = null;
                return false;
            }

            /// <inheritdoc />
            public bool TryGetCurrentTargetId(out Guid targetId)
            {
                targetId = Guid.Empty;
                return false;
            }

            /// <inheritdoc />
            public bool TryGetCurrentTargetPosition(out Vector3 result)
            {
                result = Vector3.zero;
                return false;
            }

            /// <inheritdoc />
            public bool TryGetCurrentCandidate(out ITargetableViewModel targetable) => TryGetCurrentTarget(out targetable);

            /// <inheritdoc />
            public bool TryGetCurrentCandidateId(out Guid targetId) => TryGetCurrentTargetId(out targetId);

            /// <inheritdoc />
            public bool TryGetCurrentCandidatePosition(out Vector3 result) => TryGetCurrentTargetPosition(out result);

            /// <inheritdoc />
            public void ChangeTarget(
                in Vector3 playerPosition, in Vector3 direction, bool notifyLockOn = true, bool allowOutOfView = false)
            {
            }

            /// <inheritdoc />
            public void UpdateCandidate(in Vector3 playerPosition, in Vector3 direction)
            {
            }

            /// <inheritdoc />
            public bool TrySwitchTarget(in Vector3 playerPosition, in Vector3 direction) => false;

            /// <inheritdoc />
            public bool TrySwitchToNextTarget(in Vector3 playerPosition, in Vector3 direction) => false;

            /// <inheritdoc />
            public bool TrySwitchTargetInScreenDirection(
                in Vector2 screenDirection, Func<Vector3, Vector3> worldToViewport) => false;

            /// <inheritdoc />
            public bool TrySetCurrentTarget(Guid targetId, bool notifyLockOn = true) => false;

            /// <inheritdoc />
            public void ClearTarget()
            {
            }

            /// <inheritdoc />
            public void SetViewFilter(Func<Vector3, bool> isWithinView)
            {
            }
        }
    }
}
