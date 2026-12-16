using System;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Player
{
    /// <summary>
    ///     回避で攻撃範囲の外へ出たときの、ジャスト回避の判定を検証します。
    ///     回避は1.0秒に始まり、1.2秒に終わるものとします。
    /// </summary>
    public sealed class JustDodgeJudgeTests
    {
        /// <summary>
        ///     テストごとにプレイヤーを作り直します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _time = 0f;
            _avoidedCount = 0;
            _player = new CharacterEntity(
                new CharacterName("player"),
                new HealthEntity(100f),
                new CharacterCombatSpec(Array.Empty<AttackDefinition>()),
                new Damage(10f),
                new StatusEffectSystem(() => 0f),
                new CriticalChance(0f));
            _player.OnDamageAvoided += _ => _avoidedCount++;
        }

        /// <summary>
        ///     回避で範囲を出てから猶予時間以内に攻撃が来たときだけ、成立することを検証します。
        /// </summary>
        /// <param name="exitTime"> 範囲を出た時刻です。 </param>
        /// <param name="attackTime"> 攻撃が来た時刻です。 </param>
        /// <param name="expected"> 成立するかどうかです。 </param>
        [TestCase(1.1f, 1.15f, true, TestName = "回避中に攻撃が来た")]
        [TestCase(1.1f, 1.28f, true, TestName = "回避が終わったあと、猶予時間以内に攻撃が来た")]
        [TestCase(1.1f, 1.35f, false, TestName = "猶予時間を過ぎてから攻撃が来た")]
        [TestCase(0.9f, 1.05f, false, TestName = "回避の前に歩いて範囲を出ていた")]
        [TestCase(1.3f, 1.35f, false, TestName = "回避のあとに歩いて範囲を出た")]
        public void TryNotifyJustDodge_猶予時間で判定する(float exitTime, float attackTime, bool expected)
        {
            JustDodgeJudge judge = CreateDodgedJudge(GRACE_SECONDS);
            _time = attackTime;

            bool result = judge.TryNotifyJustDodge(new Damage(1f), exitTime);

            Assert.That(result, Is.EqualTo(expected));
            Assert.That(_avoidedCount, Is.EqualTo(expected ? 1 : 0));
        }

        /// <summary>
        ///     範囲に入っていなかった攻撃では、回避していても成立しないことを検証します。
        /// </summary>
        [Test]
        public void TryNotifyJustDodge_範囲に入っていなければ成立しない()
        {
            JustDodgeJudge judge = CreateDodgedJudge(GRACE_SECONDS);

            Assert.That(judge.TryNotifyJustDodge(new Damage(1f), null), Is.False);
            Assert.That(_avoidedCount, Is.Zero);
        }

        /// <summary>
        ///     回避していなければ成立しないことを検証します。
        /// </summary>
        [Test]
        public void TryNotifyJustDodge_回避していなければ成立しない()
        {
            JustDodgeJudge judge = new(_player, new JustDodgeGraceTime(GRACE_SECONDS), () => _time);
            _time = 1.1f;

            Assert.That(judge.TryNotifyJustDodge(new Damage(1f), 1.1f), Is.False);
        }

        /// <summary>
        ///     猶予時間が0なら、範囲の外へ出た回避を対象にしないことを検証します。
        /// </summary>
        [Test]
        public void TryNotifyJustDodge_猶予時間が0なら成立しない()
        {
            JustDodgeJudge judge = CreateDodgedJudge(0f);
            _time = 1.1f;

            Assert.That(judge.TryNotifyJustDodge(new Damage(1f), 1.1f), Is.False);
        }

        private const float GRACE_SECONDS = 0.2f;

        private CharacterEntity _player;
        private float _time;
        private int _avoidedCount;

        /// <summary>
        ///     1.0秒から1.2秒まで回避した状態の判定を作ります。
        /// </summary>
        /// <param name="graceSeconds"> 猶予時間（秒）です。 </param>
        /// <returns> 回避を記録した判定です。 </returns>
        private JustDodgeJudge CreateDodgedJudge(float graceSeconds)
        {
            JustDodgeJudge judge = new(_player, new JustDodgeGraceTime(graceSeconds), () => _time);
            _time = 1f;
            judge.RecordDodgeStarted();
            _time = 1.2f;
            judge.RecordDodgeEnded();
            return judge;
        }
    }
}
