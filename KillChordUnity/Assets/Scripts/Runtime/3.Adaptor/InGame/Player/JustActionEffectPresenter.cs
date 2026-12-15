using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Player
{
    /// <summary>
    ///     ジャスト攻撃とジャスト回避の成立を受け、足元の演出をViewModelへ伝えるPresenter。
    /// </summary>
    public sealed class JustActionEffectPresenter : IDisposable
    {
        /// <summary>
        ///     通知元と演出の反映先を受け取り、購読する。
        /// </summary>
        /// <param name="attackSignal"> 攻撃成立の表示データを受け取るSignal。 </param>
        /// <param name="playerEntity"> ジャスト回避の通知元となるプレイヤー。 </param>
        /// <param name="viewModel"> 演出の反映先。 </param>
        public JustActionEffectPresenter(
            IPlayerAttackSignal attackSignal,
            CharacterEntity playerEntity,
            IJustActionEffectViewModel viewModel)
        {
            _attackSignal = attackSignal ?? throw new ArgumentNullException(nameof(attackSignal));
            _playerEntity = playerEntity ?? throw new ArgumentNullException(nameof(playerEntity));
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            _attackSignal.OnAttackExecuted += HandleAttackExecuted;
            _playerEntity.OnDamageAvoided += HandleDamageAvoided;
        }

        /// <summary>
        ///     通知の購読を解除する。
        /// </summary>
        public void Dispose()
        {
            if (_attackSignal == null)
            {
                return;
            }

            _attackSignal.OnAttackExecuted -= HandleAttackExecuted;
            _playerEntity.OnDamageAvoided -= HandleDamageAvoided;
            _attackSignal = null;
            _playerEntity = null;
        }

        private readonly IJustActionEffectViewModel _viewModel;
        private IPlayerAttackSignal _attackSignal;
        private CharacterEntity _playerEntity;

        /// <summary>
        ///     ジャスト攻撃のときだけ演出を再生する。
        /// </summary>
        /// <param name="beatCount"> 入力時に確定した攻撃の拍種の整数値。 </param>
        /// <param name="isJustHit"> 攻撃・スキルに適用したジャスト成否。 </param>
        private void HandleAttackExecuted(int beatCount, bool isJustHit)
        {
            if (!isJustHit)
            {
                return;
            }

            _viewModel.PlayJustAttack();
        }

        /// <summary>
        ///     ジャスト回避が成立したときに演出を再生する。
        /// </summary>
        /// <param name="damage"> 無効化した攻撃のダメージ。 </param>
        private void HandleDamageAvoided(Damage damage)
        {
            _viewModel.PlayJustDodge();
        }
    }
}
