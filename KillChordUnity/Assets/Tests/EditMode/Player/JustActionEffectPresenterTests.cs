using System;
using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Player;
using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Player
{
    /// <summary>
    ///     ジャスト攻撃・ジャスト回避の足元の演出が、成立したときだけ再生されることを検証します。
    /// </summary>
    public sealed class JustActionEffectPresenterTests
    {
        /// <summary>
        ///     テストごとに通知元と演出の反映先を作り直します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _signal = new StubAttackSignal();
            _viewModel = new SpyViewModel();
            _player = new CharacterEntity(
                new CharacterName("player"),
                new HealthEntity(100f),
                new CharacterCombatSpec(Array.Empty<AttackDefinition>()),
                new Damage(10f),
                new StatusEffectSystem(() => 0f),
                new CriticalChance(0f));
            _presenter = new JustActionEffectPresenter(_signal, _player, _viewModel);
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
        ///     ジャスト攻撃のときだけ、攻撃の音波リングを出すことを検証します。
        /// </summary>
        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void AttackExecuted_ジャストのときだけ攻撃の演出を出す(bool isJustHit, int expectedCount)
        {
            _signal.Push(new PlayerAttackDto(4, isJustHit));

            Assert.That(_viewModel.JustAttackCount, Is.EqualTo(expectedCount));
            Assert.That(_viewModel.JustDodgeCount, Is.Zero);
        }

        /// <summary>
        ///     無敵中に攻撃を受けたときだけ、ジャスト回避の演出を出すことを検証します。
        /// </summary>
        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void DamageAvoided_回避したときだけ回避の演出を出す(bool isInvincible, int expectedCount)
        {
            _player.SetInvincible(isInvincible);

            _player.TakeDamage(new Damage(1f));

            Assert.That(_viewModel.JustDodgeCount, Is.EqualTo(expectedCount));
            Assert.That(_viewModel.JustAttackCount, Is.Zero);
        }

        /// <summary>
        ///     破棄したあとは、通知を受けても演出を出さないことを検証します。
        /// </summary>
        [Test]
        public void Dispose_破棄後は演出を出さない()
        {
            _presenter.Dispose();
            _player.SetInvincible(true);

            _signal.Push(new PlayerAttackDto(4, true));
            _player.TakeDamage(new Damage(1f));

            Assert.That(_viewModel.JustAttackCount, Is.Zero);
            Assert.That(_viewModel.JustDodgeCount, Is.Zero);
        }

        private StubAttackSignal _signal;
        private SpyViewModel _viewModel;
        private CharacterEntity _player;
        private JustActionEffectPresenter _presenter;

        /// <summary>
        ///     受け取った表示データをそのまま通知するテスト用Signal。
        /// </summary>
        private sealed class StubAttackSignal : IPlayerAttackSignal
        {
            /// <summary> 攻撃成立時の通知です。 </summary>
            public event Action<int, bool> OnAttackExecuted;

            /// <summary>
            ///     表示データを通知します。
            /// </summary>
            public void Push(in PlayerAttackDto dto)
            {
                OnAttackExecuted?.Invoke(dto.BeatCount, dto.IsJustHit);
            }
        }

        /// <summary>
        ///     再生の回数を数えるテスト用ViewModel。
        /// </summary>
        private sealed class SpyViewModel : IJustActionEffectViewModel
        {
            /// <summary> ジャスト攻撃の演出を再生した回数です。 </summary>
            public int JustAttackCount { get; private set; }

            /// <summary> ジャスト回避の演出を再生した回数です。 </summary>
            public int JustDodgeCount { get; private set; }

            /// <summary>
            ///     ジャスト攻撃の再生回数を数えます。
            /// </summary>
            public void PlayJustAttack()
            {
                JustAttackCount++;
            }

            /// <summary>
            ///     ジャスト回避の再生回数を数えます。
            /// </summary>
            public void PlayJustDodge()
            {
                JustDodgeCount++;
            }
        }
    }
}
