using KillChord.Runtime.Adaptor.InGame.Animation;
using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Player;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.View.InGame.Player;
using System;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     回避の開始・終了を、無敵・ジャスト回避判定・回避演出・攻撃クールダウンへつなぐクラスです。
    ///     <para> 破棄すると、購読をすべて解除します。 </para>
    /// </summary>
    public sealed class PlayerDodgeEventBinding : IDisposable
    {
        /// <summary>
        ///     回避の購読を始めます。
        /// </summary>
        /// <param name="dodgeMovementApplication"> 回避の開始・終了を通知する回避処理です。 </param>
        /// <param name="characterAnimationSignal"> 回避アニメーションの終了を通知するシグナルです。 </param>
        /// <param name="playerEntity"> 無敵を切り替えるプレイヤーEntityです。 </param>
        /// <param name="justDodgeJudge"> 回避の開始・終了を記録するジャスト回避判定です。 </param>
        /// <param name="playerView"> 回避のマテリアル演出を出すプレイヤーViewです。 </param>
        /// <param name="justActionEffectView"> 回避中の足元の演出です。nullなら出しません。 </param>
        /// <param name="playerAttackController"> 回避アニメーションの終了時に攻撃クールダウンを始める攻撃Controllerです。 </param>
        public PlayerDodgeEventBinding(
            PlayerDodgeMovementApplication dodgeMovementApplication,
            IPlayerCharacterAnimationSignal characterAnimationSignal,
            CharacterEntity playerEntity,
            JustDodgeJudge justDodgeJudge,
            PlayerView playerView,
            JustActionEffectView justActionEffectView,
            PlayerAttackController playerAttackController)
        {
            _dodgeMovementApplication = dodgeMovementApplication;
            _characterAnimationSignal = characterAnimationSignal;
            _playerEntity = playerEntity;
            _justDodgeJudge = justDodgeJudge;
            _playerView = playerView;
            _justActionEffectView = justActionEffectView;
            _playerAttackController = playerAttackController;

            _dodgeMovementApplication.OnDodgeStarted += HandleDodgeStarted;
            _dodgeMovementApplication.OnDodgeEnded += HandleDodgeEnded;
            if (_characterAnimationSignal != null)
            {
                _characterAnimationSignal.OnDodgeEnded += HandleDodgeAnimationEnded;
            }
        }

        /// <summary>
        ///     購読をすべて解除します。
        /// </summary>
        public void Dispose()
        {
            if (_dodgeMovementApplication != null)
            {
                _dodgeMovementApplication.OnDodgeStarted -= HandleDodgeStarted;
                _dodgeMovementApplication.OnDodgeEnded -= HandleDodgeEnded;
                _dodgeMovementApplication = null;
            }

            if (_characterAnimationSignal != null)
            {
                _characterAnimationSignal.OnDodgeEnded -= HandleDodgeAnimationEnded;
                _characterAnimationSignal = null;
            }
        }

        private readonly CharacterEntity _playerEntity;
        private readonly JustDodgeJudge _justDodgeJudge;
        private readonly PlayerView _playerView;
        private readonly JustActionEffectView _justActionEffectView;
        private readonly PlayerAttackController _playerAttackController;
        private PlayerDodgeMovementApplication _dodgeMovementApplication;
        private IPlayerCharacterAnimationSignal _characterAnimationSignal;

        /// <summary>
        ///     回避の開始時に、無敵にして回避のマテリアル演出を再生します。
        /// </summary>
        /// <param name="duration"> 回避の継続時間です。 </param>
        /// <param name="direction"> 回避の方向です。 </param>
        private void HandleDodgeStarted(float duration, Vector3 direction)
        {
            _playerEntity.SetInvincible(true);
            _justDodgeJudge.RecordDodgeStarted();
            _playerView.PlayDodgeMaterialEffect(duration, direction);
            if (_justActionEffectView != null)
            {
                _justActionEffectView.BeginDodge();
            }
        }

        /// <summary>
        ///     回避の終了時に、無敵を解除して回避のマテリアル演出を戻します。
        /// </summary>
        private void HandleDodgeEnded()
        {
            _playerEntity.SetInvincible(false);
            _justDodgeJudge.RecordDodgeEnded();
            _playerView.ResetDodgeMaterialEffect();
            if (_justActionEffectView != null)
            {
                _justActionEffectView.EndDodge();
            }
        }

        /// <summary>
        ///     回避アニメーションの終了時に、攻撃のクールダウンを始めます。
        /// </summary>
        private void HandleDodgeAnimationEnded()
        {
            _playerAttackController.StartAttackCooldown();
        }
    }
}
