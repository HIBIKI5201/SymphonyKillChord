using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using System;

namespace KillChord.Runtime.Adaptor.InGame.PostEffect
{
    /// <summary>
    ///     プレイヤーのジャスト回避（回避中に攻撃を無効化した瞬間）を受け、全画面演出のViewModelへ伝えるPresenter。
    /// </summary>
    public sealed class RhythmGuideJustDodgePostEffectPresenter : IDisposable
    {
        /// <summary>
        ///     ジャスト回避の通知元と演出の反映先を受け取り、購読する。
        /// </summary>
        /// <param name="playerEntity"> 回避の通知元となるプレイヤー。 </param>
        /// <param name="viewModel"> 全画面演出の反映先。 </param>
        public RhythmGuideJustDodgePostEffectPresenter(
            CharacterEntity playerEntity,
            IRhythmGuidePostEffectViewModel viewModel)
        {
            _playerEntity = playerEntity ?? throw new ArgumentNullException(nameof(playerEntity));
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            _playerEntity.OnDamageAvoided += HandleDamageAvoided;
        }

        /// <summary>
        ///     ジャスト回避通知の購読を解除する。
        /// </summary>
        public void Dispose()
        {
            if (_playerEntity == null)
            {
                return;
            }

            _playerEntity.OnDamageAvoided -= HandleDamageAvoided;
            _playerEntity = null;
        }

        private readonly IRhythmGuidePostEffectViewModel _viewModel;
        private CharacterEntity _playerEntity;

        /// <summary>
        ///     ジャスト回避が成立したときに全画面演出を再生する。
        /// </summary>
        /// <param name="damage"> 無効化した攻撃のダメージ。 </param>
        private void HandleDamageAvoided(Damage damage)
        {
            _viewModel.PlayJustDodge();
        }
    }
}
